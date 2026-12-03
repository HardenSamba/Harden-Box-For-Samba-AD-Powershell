# Compares the cmdlets the module exports with the parameter metadata of the
# Windows ActiveDirectory module that csharp/codegen/cmdlets.json records from
# Microsoft Learn: every cmdlet present, every parameter set, and in each set
# every parameter with its type, mandatory flag, position, pipeline binding
# and aliases. It also holds the module to its own rule: every cmdlet takes
# -Server, as a parameter or, as Sync-ADObject's -Destination, an alias. It
# reads nothing from a server.
#
#   pwsh -NoProfile -File tests/test_cmdlet_surface.ps1 [-ModulePath <SambaAD.psd1>]
[CmdletBinding()]
param(
    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
$inventory = Get-Content -Raw -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'csharp/codegen/cmdlets.json') |
    ConvertFrom-Json
Import-Module $ModulePath -Force
$failures = [System.Collections.Generic.List[string]]::new()

# The C# type name a Learn type name stands for, as PowerShell reports it.
function Get-ExpectedType([string]$Name) {
    $map = @{
        'String' = 'String'; 'SwitchParameter' = 'SwitchParameter'; 'Int32' = 'Int32'; 'Boolean' = 'Boolean'
        'Hashtable' = 'Hashtable'; 'TimeSpan' = 'TimeSpan'; 'DateTime' = 'DateTime'; 'Object' = 'Object'
        'SecureString' = 'SecureString'; 'PSCredential' = 'PSCredential'; 'X509Certificate' = 'X509Certificate'
    }
    $array = $Name.EndsWith('[]')
    $bare = $Name.TrimEnd('[', ']')
    $type = if ($map.ContainsKey($bare)) { $map[$bare] } else { $bare }
    if ($array) { "$type[]" } else { $type }
}

foreach ($cmdlet in $inventory.cmdlets) {
    $command = Get-Command -Name $cmdlet.name -Module SambaAD -ErrorAction Ignore
    if (-not $command) {
        $failures.Add("$($cmdlet.name): not exported")
        continue
    }
    $server = $command.Parameters.Values | Where-Object { $_.Name -eq 'Server' -or $_.Aliases -contains 'Server' }
    if (-not $server) {
        $failures.Add("$($cmdlet.name): no -Server parameter")
        continue
    }
    foreach ($set in $command.ParameterSets) {
        if (-not ($set.Parameters | Where-Object { $_.Name -eq 'Server' -or $_.Aliases -contains 'Server' })) {
            $failures.Add("$($cmdlet.name) [$($set.Name)]: no -Server parameter in this set")
        }
    }
    foreach ($expectedSet in $cmdlet.parameterSets) {
        $set = if (@($cmdlet.parameterSets).Count -eq 1) {
            $command.ParameterSets | Select-Object -First 1
        } else {
            $command.ParameterSets | Where-Object Name -eq $expectedSet.name
        }
        if (-not $set) {
            $failures.Add("$($cmdlet.name): no parameter set '$($expectedSet.name)'")
            continue
        }
        foreach ($expected in $expectedSet.parameters) {
            $actual = $set.Parameters | Where-Object Name -eq $expected.name
            if (-not $actual) {
                $failures.Add("$($cmdlet.name) [$($expectedSet.name)]: no -$($expected.name)")
                continue
            }
            $type = $actual.ParameterType
            $shown = if ($type.IsGenericType -and $type.GetGenericTypeDefinition() -eq [Nullable`1]) {
                $type.GetGenericArguments()[0].Name } else { $type.Name }
            if ($shown -ne (Get-ExpectedType $expected.type)) {
                $failures.Add("$($cmdlet.name) -$($expected.name): type $shown, expected $($expected.type)")
            }
            if ($expected.name -notin 'WhatIf', 'Confirm') {
                if ([bool]$actual.IsMandatory -ne [bool]$expected.mandatory) {
                    $failures.Add("$($cmdlet.name) [$($expectedSet.name)] -$($expected.name): mandatory $($actual.IsMandatory), expected $($expected.mandatory)")
                }
                $position = if ($expected.position -eq 'Named') { [int]::MinValue } else { [int]$expected.position }
                if ($actual.Position -ne $position) {
                    $failures.Add("$($cmdlet.name) [$($expectedSet.name)] -$($expected.name): position $($actual.Position), expected $($expected.position)")
                }
                if ([bool]$actual.ValueFromPipeline -ne ($expected.pipeline -like '*ByValue*') -or
                        [bool]$actual.ValueFromPipelineByPropertyName -ne ($expected.pipeline -like '*ByPropertyName*')) {
                    $failures.Add("$($cmdlet.name) [$($expectedSet.name)] -$($expected.name): pipeline binding differs from $($expected.pipeline)")
                }
            }
            foreach ($alias in @($expected.aliases | Where-Object { $_ })) {
                if ($actual.Aliases -notcontains $alias) {
                    $failures.Add("$($cmdlet.name) -$($expected.name): no alias $alias")
                }
            }
        }
    }
}

$extra = @(Get-Command -Module SambaAD | Where-Object Name -notin $inventory.cmdlets.name)
foreach ($command in $extra) {
    $failures.Add("$($command.Name): exported but not a cmdlet of the Windows module")
}
if ($failures.Count) {
    $failures | ForEach-Object { Write-Output "FAILED: $_" }
    throw "$($failures.Count) differences from the Windows module's cmdlet surface."
}
Write-Output "Cmdlet surface matches: $(@($inventory.cmdlets).Count) cmdlets, each with -Server."
