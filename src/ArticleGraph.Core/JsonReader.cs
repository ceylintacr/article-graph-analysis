using System.Globalization;
using System.Text;

namespace ArticleGraph.Core;

/// <summary>
/// A small recursive JSON parser. Objects become dictionaries, arrays become lists,
/// and the rest becomes string, double, bool or null.
/// </summary>
public sealed class JsonReader
{
    private const int MaxDepth = 200;

    private readonly string _text;
    private int _position;
    private int _depth;

    private JsonReader(string text) => _text = text;

    public static object? Parse(string text)
    {
        var reader = new JsonReader(text);
        object? value = reader.ReadValue();
        reader.SkipSpaces();
        if (reader._position < text.Length)
        {
            throw reader.Error("nothing more");
        }
        return value;
    }

    private object? ReadValue()
    {
        SkipSpaces();
        if (++_depth > MaxDepth)
        {
            throw Error("fewer nested levels");
        }
        object? value = Peek() switch
        {
            '{' => ReadObject(),
            '[' => ReadArray(),
            '"' => ReadString(),
            't' => ReadWord("true", true),
            'f' => ReadWord("false", false),
            'n' => ReadWord("null", null),
            _ => ReadNumber(),
        };
        _depth--;
        return value;
    }

    private Dictionary<string, object?> ReadObject()
    {
        var result = new Dictionary<string, object?>();
        Expect('{');
        if (TryTake('}'))
        {
            return result;
        }
        do
        {
            SkipSpaces();
            string key = ReadString();
            Expect(':');
            result[key] = ReadValue();
        }
        while (TryTake(','));
        Expect('}');
        return result;
    }

    private List<object?> ReadArray()
    {
        var result = new List<object?>();
        Expect('[');
        if (TryTake(']'))
        {
            return result;
        }
        do
        {
            result.Add(ReadValue());
        }
        while (TryTake(','));
        Expect(']');
        return result;
    }

    private string ReadString()
    {
        Expect('"');
        var result = new StringBuilder();
        while (true)
        {
            char c = Take();
            if (c == '"')
            {
                return result.ToString();
            }
            result.Append(c == '\\' ? ReadEscape() : c);
        }
    }

    private char ReadEscape()
    {
        char c = Take();
        switch (c)
        {
            case 'b': return '\b';
            case 'f': return '\f';
            case 'n': return '\n';
            case 'r': return '\r';
            case 't': return '\t';
            case '"' or '\\' or '/': return c;
            case 'u':
                if (_position + 4 <= _text.Length && ushort.TryParse(_text.AsSpan(_position, 4),
                        NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
                {
                    _position += 4;
                    return (char)code;
                }
                throw Error("four hexadecimal digits");
            default:
                throw Error("a valid escape");
        }
    }

    private double ReadNumber()
    {
        int start = _position;
        while (_position < _text.Length && (char.IsAsciiDigit(_text[_position]) || "+-.eE".Contains(_text[_position])))
        {
            _position++;
        }
        if (double.TryParse(_text.AsSpan(start, _position - start), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value))
        {
            return value;
        }
        _position = start;
        throw Error("a value");
    }

    private object? ReadWord(string word, object? value)
    {
        if (string.CompareOrdinal(_text, _position, word, 0, word.Length) != 0)
        {
            throw Error(word);
        }
        _position += word.Length;
        return value;
    }

    private char Peek() => _position < _text.Length ? _text[_position] : throw Error("more text");

    private char Take()
    {
        char c = Peek();
        _position++;
        return c;
    }

    private bool TryTake(char wanted)
    {
        SkipSpaces();
        if (_position < _text.Length && _text[_position] == wanted)
        {
            _position++;
            return true;
        }
        return false;
    }

    private void Expect(char wanted)
    {
        if (!TryTake(wanted))
        {
            throw Error($"'{wanted}'");
        }
    }

    private void SkipSpaces()
    {
        while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
        {
            _position++;
        }
    }

    private FormatException Error(string wanted)
    {
        int end = Math.Min(_position, _text.Length);
        int line = 1 + _text.AsSpan(0, end).Count('\n');
        return new FormatException($"Line {line}: expected {wanted}");
    }
}
