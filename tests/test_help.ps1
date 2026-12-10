# Checks the help of every cmdlet the module exports, as Get-Help shows it:
#
#   pwsh -NoProfile -File tests/test_help.ps1 [-ModulePath <SambaAD.psd1>]
#
# Each cmdlet must have a synopsis, a description, at least one example, a
# description of every parameter it takes and of none it lacks, one syntax per
# parameter set with that set's parameters, and the attribution of the text it
# adapts. Each example must parse; every call it makes to a cmdlet of the
# module must name only parameters that cmdlet has, by name or alias, all from
# one parameter set, and must name the domain controller with -Server, which
# must be a host name, optionally with the port 389 or 3268. Nothing is
# contacted or written.

param(
    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$module = Import-Module -Name $ModulePath -Force -PassThru
$helpFile = Join-Path $module.ModuleBase 'en-US/SambaAD.dll-Help.xml'
if (-not (Test-Path -LiteralPath $helpFile -PathType Leaf)) {
    throw "The module has no help file at '$helpFile'."
}

$common = [System.Collections.Generic.HashSet[string]]::new(
    [string[]]([System.Management.Automation.PSCmdlet]::CommonParameters +
        [System.Management.Automation.PSCmdlet]::OptionalCommonParameters),
    [System.StringComparer]::OrdinalIgnoreCase)
$cmdlets = @{}
foreach ($command in $module.ExportedCmdlets.Values) {
    $cmdlets[$command.Name] = $command
}
$failures = [System.Collections.Generic.List[string]]::new()
$exampleCount = 0
$callCount = 0

function Get-Text($Value) {
    if ($null -eq $Value) { return '' }
    return (@($Value) | ForEach-Object {
            if ($_ -is [string]) { $_ } elseif ($_.PSObject.Properties['Text']) { $_.Text } else { [string]$_ }
        }) -join "`n"
}

# The parameter of a command that a name given on the command line binds to:
# its own name or one of its aliases, ignoring case.
function Resolve-Parameter($Command, [string]$Name) {
    foreach ($parameter in $Command.Parameters.Values) {
        if ($parameter.Name -eq $Name -or $parameter.Aliases -contains $Name) {
            return $parameter.Name
        }
    }
    return $null
}

# Checks one call of a cmdlet of the module, in an example.
function Test-Call($Where, $Call, $Command, [hashtable]$Splats) {
    $script:callCount++
    $named = [System.Collections.Generic.List[string]]::new()
    $server = $null
    $serverGiven = $false
    $elements = $Call.CommandElements
    for ($index = 1; $index -lt $elements.Count; $index++) {
        $element = $elements[$index]
        if ($element -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
            $element.StringConstantType -eq 'BareWord' -and $element.Value -eq '-') {
            # "- Name" passes two positional arguments, not the parameter -Name.
            $failures.Add("${Where}: $($Command.Name) is given a lone '-'")
            continue
        }
        if ($element -is [System.Management.Automation.Language.CommandParameterAst]) {
            $resolved = Resolve-Parameter $Command $element.ParameterName
            if (-not $resolved) {
                $failures.Add("${Where}: $($Command.Name) has no parameter -$($element.ParameterName)")
                continue
            }
            $named.Add($resolved)
            if ($resolved -eq 'Server' -or ($Command.Name -eq 'Sync-ADObject' -and $resolved -eq 'Destination')) {
                $serverGiven = $true
                $value = if ($element.Argument) { $element.Argument }
                    elseif ($index + 1 -lt $elements.Count) { $elements[$index + 1] } else { $null }
                if ($value -is [System.Management.Automation.Language.StringConstantExpressionAst]) {
                    $server = $value.Value
                }
            }
        } elseif ($element -is [System.Management.Automation.Language.VariableExpressionAst] -and $element.Splatted) {
            $hash = $Splats[$element.VariablePath.UserPath]
            if (-not $hash) {
                $failures.Add("${Where}: $($Command.Name) splats @$($element.VariablePath.UserPath), which the example does not define as a hashtable")
                continue
            }
            foreach ($pair in $hash.KeyValuePairs) {
                $key = $pair.Item1.Extent.Text.Trim("'", '"')
                $resolved = Resolve-Parameter $Command $key
                if (-not $resolved) {
                    $failures.Add("${Where}: $($Command.Name) has no parameter -$key (splatted)")
                    continue
                }
                $named.Add($resolved)
                if ($resolved -eq 'Server') {
                    $serverGiven = $true
                    $value = $pair.Item2
                    if ($value -is [System.Management.Automation.Language.PipelineAst] -and $value.PipelineElements.Count -eq 1) {
                        $value = $value.PipelineElements[0]
                    }
                    if ($value -is [System.Management.Automation.Language.CommandExpressionAst]) { $value = $value.Expression }
                    if ($value -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $server = $value.Value }
                }
            }
        }
    }
    if (-not $serverGiven) {
        $failures.Add("${Where}: $($Command.Name) is called without -Server")
    } elseif ($null -ne $server -and ($server -notmatch '^[A-Za-z0-9][A-Za-z0-9.-]*(:(389|3268))?$' -or $server -match '^localhost\b')) {
        $failures.Add("${Where}: $($Command.Name) -Server '$server' is not a domain controller's host name, with the port 389 or 3268 if any")
    }
    $own = @($named | Where-Object { -not $common.Contains($_) } | Select-Object -Unique)
    if ($own.Count) {
        $fits = @($Command.ParameterSets | Where-Object {
                $names = @($_.Parameters | ForEach-Object Name)
                -not @($own | Where-Object { $names -notcontains $_ }).Count
            })
        if (-not $fits.Count) {
            $failures.Add("${Where}: $($Command.Name) -$($own -join ' -') are not all in one parameter set")
        }
    }
}

foreach ($name in ($cmdlets.Keys | Sort-Object)) {
    $command = $cmdlets[$name]
    $help = Get-Help -Name $name -Full
    if ($help -isnot [psobject] -or -not $help.PSObject.Properties['Synopsis'] -or
        $help.PSObject.TypeNames -notcontains 'MamlCommandHelpInfo') {
        $failures.Add("${name}: Get-Help finds no MAML help")
        continue
    }
    $synopsis = [string]$help.Synopsis
    if (-not $synopsis.Trim() -or $synopsis.Trim().StartsWith($name)) {
        $failures.Add("${name}: no synopsis")
    }
    if (-not (Get-Text $help.description).Trim()) {
        $failures.Add("${name}: no description")
    }

    $own = @($command.Parameters.Keys | Where-Object { -not $common.Contains($_) })
    $documented = @{}
    if ($help.PSObject.Properties['parameters'] -and $help.parameters -and $help.parameters.PSObject.Properties['parameter']) {
        foreach ($parameter in @($help.parameters.parameter)) {
            $documented[$parameter.name] = Get-Text $parameter.description
        }
    }
    foreach ($parameter in $own) {
        if (-not $documented.ContainsKey($parameter)) {
            $failures.Add("${name}: -$parameter is not described")
        } elseif (-not $documented[$parameter].Trim()) {
            $failures.Add("${name}: -$parameter has an empty description")
        }
    }
    foreach ($parameter in $documented.Keys) {
        if (-not $command.Parameters.ContainsKey($parameter)) {
            $failures.Add("${name}: the help describes -$parameter, which the cmdlet lacks")
        }
    }

    $sets = @($command.ParameterSets | ForEach-Object {
            (@($_.Parameters | Where-Object { -not $common.Contains($_.Name) } | ForEach-Object Name) | Sort-Object) -join ','
        })
    $items = @($help.syntax.syntaxItem | ForEach-Object {
            (@($_.parameter | ForEach-Object name | Where-Object { -not $common.Contains($_) }) | Sort-Object) -join ','
        })
    foreach ($set in $sets) {
        if ($items -notcontains $set) {
            $failures.Add("${name}: no syntax shows the parameter set -$($set -replace ',', ' -')")
        }
    }
    if ($items.Count -ne $sets.Count) {
        $failures.Add("${name}: $($items.Count) syntaxes for $($sets.Count) parameter sets")
    }

    if ((Get-Text $help.alertSet.alert) -notmatch 'Creative Commons Attribution 4\.0') {
        $failures.Add("${name}: the notes lack the attribution of the adapted documentation")
    }

    $examples = @()
    if ($help.PSObject.Properties['examples'] -and $help.examples -and $help.examples.PSObject.Properties['example']) {
        $examples = @($help.examples.example)
    }
    if (-not $examples.Count) {
        $failures.Add("${name}: no example")
    }
    foreach ($example in $examples) {
        $script:exampleCount++
        $where = "$name, $(([string]$example.title).Trim(' -'))"
        $tokens = $null
        $errors = $null
        $ast = [System.Management.Automation.Language.Parser]::ParseInput([string]$example.code, [ref]$tokens, [ref]$errors)
        if ($errors) {
            $failures.Add("${where}: does not parse: $($errors[0].Message)")
            continue
        }
        $splats = @{}
        foreach ($assignment in $ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.AssignmentStatementAst] }, $true)) {
            if ($assignment.Left -is [System.Management.Automation.Language.VariableExpressionAst] -and
                $assignment.Right -is [System.Management.Automation.Language.CommandExpressionAst] -and
                $assignment.Right.Expression -is [System.Management.Automation.Language.HashtableAst]) {
                $splats[$assignment.Left.VariablePath.UserPath] = $assignment.Right.Expression
            }
        }
        $calls = 0
        foreach ($call in $ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true)) {
            $called = $call.GetCommandName()
            if ($called -and $cmdlets.ContainsKey($called)) {
                $calls++
                Test-Call $where $call $cmdlets[$called] $splats
            } elseif (-not $called) {
                $failures.Add("${where}: calls a command whose name is not a literal: $($call.Extent.Text)")
            } elseif (-not (Get-Command -Name $called -ErrorAction SilentlyContinue)) {
                # An unquoted value such as @{Add=HTTP/web.fabrikam.com} is
                # a command call: the example would fail where it is run.
                $failures.Add("${where}: calls $called, which is no command")
            }
        }
        if (-not $calls) {
            $failures.Add("${where}: calls no cmdlet of the module")
        }
    }
}

if ($failures.Count) {
    $failures | ForEach-Object { Write-Host "FAIL $_" }
    throw "$($failures.Count) help problems in $($cmdlets.Count) cmdlets."
}
Write-Output "Help checked: $($cmdlets.Count) cmdlets, $exampleCount examples, $callCount calls of the module's cmdlets."
