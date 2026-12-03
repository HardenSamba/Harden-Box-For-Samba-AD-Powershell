using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace SambaAD.Query;

// The -Filter language of the Active Directory cmdlets, translated into an
// LDAP search filter (RFC 4515). The grammar is the PowerShell expression
// subset the cmdlets document: comparisons joined by -and and -or, negated by
// -not, grouped by parentheses; '*' alone matches every object. A property
// name goes through the type's property map, and a value that names a
// variable is read from the caller's scope through the resolver given.
public sealed class FilterTranslator
{
    private static readonly Regex AttributeName = new(@"^[A-Za-z][A-Za-z0-9-]*$", RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> SimpleForms = new()
    {
        ["-eq"] = "({0}={1})",
        ["-ne"] = "(!({0}={1}))",
        ["-le"] = "({0}<={1})",
        ["-ge"] = "({0}>={1})",
        ["-lt"] = "(!({0}>={1}))",
        ["-gt"] = "(!({0}<={1}))",
        ["-approx"] = "({0}~={1})",
    };

    private static readonly Dictionary<string, string> PatternForms = new()
    {
        ["-like"] = "({0}={1})",
        ["-notlike"] = "(!({0}={1}))",
    };

    // Extensible matching rules as published in MS-ADTS 3.1.1.3.4.4.
    private static readonly Dictionary<string, string> MatchingRules = new()
    {
        ["-band"] = "1.2.840.113556.1.4.803",
        ["-bor"] = "1.2.840.113556.1.4.804",
        ["-recursivematch"] = "1.2.840.113556.1.4.1941",
    };

    private static readonly HashSet<string> Logical = new() { "-and", "-or", "-not" };

    private readonly Func<string, FilterTerm> mapProperty;
    private readonly Func<string, object?> resolveVariable;
    private List<Token> tokens = new();
    private int index;

    // mapProperty turns a -Filter property name into the LDAP attribute it
    // stands for and the conversion its values need; resolveVariable reads a
    // $variable or $variable.Property from the caller's scope.
    public FilterTranslator(Func<string, FilterTerm> mapProperty, Func<string, object?> resolveVariable)
    {
        this.mapProperty = mapProperty;
        this.resolveVariable = resolveVariable;
    }

    // Translates one -Filter expression into its LDAP filter.
    public string Translate(string expression)
    {
        if (expression.Trim() == "*")
        {
            return "(objectClass=*)";
        }
        tokens = Tokenize(expression);
        index = 0;
        if (tokens.Count == 0)
        {
            throw new FilterException("The filter is empty.");
        }
        string result = ParseOr();
        if (index != tokens.Count)
        {
            throw new FilterException($"Error parsing query: '{expression}' Error Message: '{tokens[index].Text}' stands after the end of the filter.");
        }
        return result;
    }

    private string ParseOr()
    {
        var parts = new List<string> { ParseAnd() };
        while (TakeOperator("-or"))
        {
            parts.Add(ParseAnd());
        }
        return parts.Count == 1 ? parts[0] : "(|" + string.Concat(parts) + ")";
    }

    private string ParseAnd()
    {
        var parts = new List<string> { ParseNot() };
        while (TakeOperator("-and"))
        {
            parts.Add(ParseNot());
        }
        return parts.Count == 1 ? parts[0] : "(&" + string.Concat(parts) + ")";
    }

    private string ParseNot()
    {
        if (TakeOperator("-not"))
        {
            return "(!" + ParseNot() + ")";
        }
        return ParsePrimary();
    }

    private string ParsePrimary()
    {
        if (!TakeParen("("))
        {
            return ParseComparison();
        }
        string inner = ParseOr();
        if (!TakeParen(")"))
        {
            throw new FilterException("A group in the filter is never closed.");
        }
        return inner;
    }

    private string ParseComparison()
    {
        Token name = Expect("an attribute name");
        if (name.Kind != TokenKind.Word || !AttributeName.IsMatch(name.Text))
        {
            throw new FilterException($"'{name.Text}' is not a valid property name.");
        }
        index++;
        Token op = Expect("an operator");
        string operation = op.Text.ToLowerInvariant();
        if (op.Kind != TokenKind.Operator || Logical.Contains(operation))
        {
            throw new FilterException($"'{op.Text}' is not a supported filter operator.");
        }
        index++;
        Token value = Expect("a value");
        if (value.Kind is TokenKind.Operator or TokenKind.Paren)
        {
            throw new FilterException($"'{value.Text}' is not valid where a value is expected.");
        }
        index++;
        return Comparison(mapProperty(name.Text), operation, value);
    }

    private string Comparison(FilterTerm term, string operation, Token token)
    {
        object? value = token.Kind != TokenKind.Word ? token.Text
            : token.Text.Equals("$null", StringComparison.OrdinalIgnoreCase) ? null
            : token.Text.Equals("$true", StringComparison.OrdinalIgnoreCase) ? true
            : token.Text.Equals("$false", StringComparison.OrdinalIgnoreCase) ? false
            : token.Text.StartsWith("$", StringComparison.Ordinal) ? resolveVariable(token.Text)
            : Literal(token.Text);
        if (value == null)
        {
            return operation switch
            {
                "-eq" => $"(!({term.Attribute}=*))",
                "-ne" => $"({term.Attribute}=*)",
                _ => throw new FilterException($"Operator '{operation}' does not accept a $null value."),
            };
        }
        if (term.Rewrite != null)
        {
            return term.Rewrite(operation, value);
        }
        if (value is Guid guid)
        {
            if (operation is not ("-eq" or "-ne"))
            {
                throw new FilterException($"Operator '{operation}' cannot compare a GUID.");
            }
            string test = $"({term.Attribute}={LdapEscape.Bytes(guid.ToByteArray())})";
            return operation == "-eq" ? test : $"(!{test})";
        }
        string text = term.Encode(value);
        if (MatchingRules.TryGetValue(operation, out string? rule))
        {
            return $"({term.Attribute}:{rule}:={LdapEscape.Value(text)})";
        }
        if (PatternForms.TryGetValue(operation, out string? pattern))
        {
            return string.Format(pattern, term.Attribute, LdapEscape.Pattern(text));
        }
        if (SimpleForms.TryGetValue(operation, out string? simple))
        {
            return string.Format(simple, term.Attribute, LdapEscape.Value(text));
        }
        throw new FilterException($"'{operation}' is not a supported filter operator.");
    }

    // An unquoted word: $true and $false, numbers, or the word itself.
    private static object Literal(string text)
    {
        if (text.Equals("$true", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Equals("$false", StringComparison.OrdinalIgnoreCase)) return false;
        if (long.TryParse(text, out long number)) return number;
        return text;
    }

    private bool TakeOperator(string name)
    {
        if (index < tokens.Count && tokens[index].Kind == TokenKind.Operator &&
            tokens[index].Text.Equals(name, StringComparison.OrdinalIgnoreCase))
        {
            index++;
            return true;
        }
        return false;
    }

    private bool TakeParen(string paren)
    {
        if (index < tokens.Count && tokens[index].Kind == TokenKind.Paren && tokens[index].Text == paren)
        {
            index++;
            return true;
        }
        return false;
    }

    private Token Expect(string what)
    {
        if (index >= tokens.Count)
        {
            throw new FilterException($"The filter ends where {what} is expected.");
        }
        return tokens[index];
    }

    private enum TokenKind { Word, Value, Operator, Paren }

    private readonly record struct Token(TokenKind Kind, string Text);

    private static List<Token> Tokenize(string expression)
    {
        var list = new List<Token>();
        int i = 0;
        while (i < expression.Length)
        {
            char c = expression[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c is '(' or ')') { list.Add(new Token(TokenKind.Paren, c.ToString())); i++; continue; }
            if (c is '\'' or '"') { list.Add(ReadQuoted(expression, ref i)); continue; }
            if (c == '{')
            {
                int close = expression.IndexOf('}', i + 1);
                if (close < 0) throw new FilterException("A script block in the filter is never closed.");
                list.Add(new Token(TokenKind.Value, expression.Substring(i + 1, close - i - 1).Trim()));
                i = close + 1;
                continue;
            }
            int start = i;
            while (i < expression.Length && !char.IsWhiteSpace(expression[i]) && "()'\"".IndexOf(expression[i]) < 0)
            {
                i++;
            }
            string text = expression.Substring(start, i - start);
            string lowered = text.ToLowerInvariant();
            bool isOperator = Logical.Contains(lowered) || SimpleForms.ContainsKey(lowered) ||
                              PatternForms.ContainsKey(lowered) || MatchingRules.ContainsKey(lowered);
            list.Add(new Token(isOperator ? TokenKind.Operator : TokenKind.Word, text));
        }
        return list;
    }

    private static Token ReadQuoted(string expression, ref int i)
    {
        char quote = expression[i];
        var builder = new StringBuilder();
        int cursor = i + 1;
        while (cursor < expression.Length)
        {
            if (expression[cursor] == quote && cursor + 1 < expression.Length && expression[cursor + 1] == quote)
            {
                builder.Append(quote);
                cursor += 2;
                continue;
            }
            if (expression[cursor] == quote)
            {
                i = cursor + 1;
                return new Token(TokenKind.Value, builder.ToString());
            }
            builder.Append(expression[cursor]);
            cursor++;
        }
        throw new FilterException("A quoted value in the filter is never closed.");
    }
}

// What one -Filter property name stands for: the LDAP attribute, how a value
// is written for it, and, for a property that is not an attribute such as
// Enabled, a rewrite of the whole comparison.
public sealed class FilterTerm
{
    public string Attribute { get; }
    public Func<object, string> Encode { get; }
    public Func<string, object, string>? Rewrite { get; }

    public FilterTerm(string attribute, Func<object, string>? encode = null, Func<string, object, string>? rewrite = null)
    {
        Attribute = attribute;
        Encode = encode ?? (value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "");
        Rewrite = rewrite;
    }
}

// A -Filter the translator cannot read, reported with the cmdlet's own
// argument error.
public sealed class FilterException : ArgumentException
{
    public FilterException(string message) : base(message) { }
}

// RFC 4515 section 3 escaping: '\', '*', '(', ')' and NUL become hex pairs;
// in a pattern '*' stays the wildcard.
public static class LdapEscape
{
    public static string Value(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            builder.Append(c switch
            {
                '\\' => @"\5c",
                '*' => @"\2a",
                '(' => @"\28",
                ')' => @"\29",
                '\0' => @"\00",
                _ => c.ToString(),
            });
        }
        return builder.ToString();
    }

    public static string Pattern(string text)
    {
        var parts = text.Split('*');
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = Value(parts[i]);
        }
        return string.Join("*", parts);
    }

    // A byte string as the escaped hex pairs a filter carries it in.
    public static string Bytes(byte[] bytes)
    {
        var builder = new StringBuilder(bytes.Length * 3);
        foreach (byte b in bytes)
        {
            builder.Append('\\').Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }
        return builder.ToString();
    }
}
