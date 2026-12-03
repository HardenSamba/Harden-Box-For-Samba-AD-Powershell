using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SambaAD.Query;

// Evaluates an LDAP filter, as FilterTranslator writes it, against the
// properties of an object the module computed rather than read, such as a
// domain controller, so -Filter works on those objects as on the others.
// Attribute names are property names; values compare as text without regard
// to case, as numbers when both sides are numbers, and booleans as TRUE/FALSE.
public sealed class LdapMatcher
{
    private readonly string filter;
    private int index;

    private LdapMatcher(string filter) => this.filter = filter;

    public static bool Matches(string ldapFilter, Func<string, object?> valueOf)
    {
        var matcher = new LdapMatcher(ldapFilter.Trim());
        bool result = matcher.Evaluate(valueOf);
        if (matcher.index != matcher.filter.Length)
        {
            throw new FilterException($"The filter '{ldapFilter}' has text after its end.");
        }
        return result;
    }

    private bool Evaluate(Func<string, object?> valueOf)
    {
        Expect('(');
        bool result;
        char kind = Peek();
        if (kind == '&' || kind == '|')
        {
            index++;
            var parts = new List<bool>();
            while (Peek() == '(')
            {
                parts.Add(Evaluate(valueOf));
            }
            result = kind == '&' ? parts.All(p => p) : parts.Any(p => p);
        }
        else if (kind == '!')
        {
            index++;
            result = !Evaluate(valueOf);
        }
        else
        {
            result = Item(valueOf);
        }
        Expect(')');
        return result;
    }

    private bool Item(Func<string, object?> valueOf)
    {
        int start = index;
        while (index < filter.Length && filter[index] != '=' && filter[index] != '>' && filter[index] != '<' && filter[index] != '~')
        {
            index++;
        }
        string attribute = filter.Substring(start, index - start);
        string op = "=";
        if (Peek() != '=')
        {
            op = filter[index] + "=";
            index++;
        }
        Expect('=');
        start = index;
        while (index < filter.Length && filter[index] != ')')
        {
            index++;
        }
        string raw = filter.Substring(start, index - start);
        int colon = attribute.IndexOf(':');
        if (colon >= 0)
        {
            throw new FilterException($"The matching rule in '{attribute}' cannot be applied to this object type.");
        }
        var values = Flatten(valueOf(attribute)).ToList();
        if (op == "=" && raw == "*")
        {
            return values.Count > 0;
        }
        if (op == "=" && raw.Contains('*'))
        {
            string[] pieces = raw.Split('*').Select(Unescape).ToArray();
            return values.Any(v => Wildcard(v, pieces));
        }
        string wanted = Unescape(raw);
        return values.Any(v => Compare(v, wanted, op));
    }

    private static IEnumerable<string> Flatten(object? value)
    {
        if (value == null)
        {
            yield break;
        }
        if (value is IEnumerable many && value is not string)
        {
            foreach (object? item in many)
            {
                if (item != null)
                {
                    yield return Text(item);
                }
            }
            yield break;
        }
        yield return Text(value);
    }

    private static string Text(object value) => value switch
    {
        bool b => b ? "TRUE" : "FALSE",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    private static bool Compare(string actual, string wanted, string op)
    {
        int order;
        if (decimal.TryParse(actual, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal a) &&
            decimal.TryParse(wanted, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal w))
        {
            order = a.CompareTo(w);
        }
        else
        {
            order = string.Compare(actual, wanted, StringComparison.OrdinalIgnoreCase);
        }
        return op switch
        {
            ">=" => order >= 0,
            "<=" => order <= 0,
            _ => order == 0,
        };
    }

    private static bool Wildcard(string actual, string[] pieces)
    {
        int position = 0;
        for (int i = 0; i < pieces.Length; i++)
        {
            string piece = pieces[i];
            if (piece.Length == 0)
            {
                continue;
            }
            if (i == 0)
            {
                if (!actual.StartsWith(piece, StringComparison.OrdinalIgnoreCase)) return false;
                position = piece.Length;
                continue;
            }
            if (i == pieces.Length - 1)
            {
                return actual.Length - piece.Length >= position &&
                       actual.EndsWith(piece, StringComparison.OrdinalIgnoreCase);
            }
            int found = actual.IndexOf(piece, position, StringComparison.OrdinalIgnoreCase);
            if (found < 0) return false;
            position = found + piece.Length;
        }
        return true;
    }

    private static string Unescape(string text)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 2 < text.Length &&
                byte.TryParse(text.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                bytes.Add(b);
                i += 2;
            }
            else
            {
                bytes.AddRange(Encoding.UTF8.GetBytes(text[i].ToString()));
            }
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    private char Peek() => index < filter.Length ? filter[index] : '\0';

    private void Expect(char wanted)
    {
        if (Peek() != wanted)
        {
            throw new FilterException($"The filter '{filter}' is malformed at position {index}.");
        }
        index++;
    }
}
