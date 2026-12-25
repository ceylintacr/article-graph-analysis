using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MakaleGrafAnalizi.Core
{
    /// <summary>
    /// Sifirdan yazilmis ozyinelemeli-inisli (recursive-descent) JSON ayristirici.
    /// Harici kutuphane (Newtonsoft, System.Text.Json vb.) KULLANILMAMISTIR.
    /// Donus tipleri: Dictionary&lt;string,object&gt; (nesne), List&lt;object&gt; (dizi),
    /// string, double, bool, null.
    /// </summary>
    public static class JsonParser
    {
        public static object Parse(string text)
        {
            int pos = 0;
            object value = ParseValue(text, ref pos);
            SkipWhitespace(text, ref pos);
            return value;
        }

        private static object ParseValue(string s, ref int pos)
        {
            SkipWhitespace(s, ref pos);
            if (pos >= s.Length) throw new Exception("Beklenmeyen dosya sonu.");
            char c = s[pos];
            switch (c)
            {
                case '{': return ParseObject(s, ref pos);
                case '[': return ParseArray(s, ref pos);
                case '"': return ParseString(s, ref pos);
                case 't':
                case 'f': return ParseBool(s, ref pos);
                case 'n': ParseLiteral(s, ref pos, "null"); return null;
                default: return ParseNumber(s, ref pos);
            }
        }

        private static Dictionary<string, object> ParseObject(string s, ref int pos)
        {
            var dict = new Dictionary<string, object>();
            pos++; // '{'
            SkipWhitespace(s, ref pos);
            if (s[pos] == '}') { pos++; return dict; }
            while (true)
            {
                SkipWhitespace(s, ref pos);
                string key = ParseString(s, ref pos);
                SkipWhitespace(s, ref pos);
                if (s[pos] != ':') throw new Exception("':' bekleniyordu.");
                pos++;
                object val = ParseValue(s, ref pos);
                dict[key] = val;
                SkipWhitespace(s, ref pos);
                if (s[pos] == ',') { pos++; continue; }
                if (s[pos] == '}') { pos++; break; }
                throw new Exception("',' veya '}' bekleniyordu.");
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int pos)
        {
            var list = new List<object>();
            pos++; // '['
            SkipWhitespace(s, ref pos);
            if (s[pos] == ']') { pos++; return list; }
            while (true)
            {
                object val = ParseValue(s, ref pos);
                list.Add(val);
                SkipWhitespace(s, ref pos);
                if (s[pos] == ',') { pos++; continue; }
                if (s[pos] == ']') { pos++; break; }
                throw new Exception("',' veya ']' bekleniyordu.");
            }
            return list;
        }

        private static string ParseString(string s, ref int pos)
        {
            if (s[pos] != '"') throw new Exception("'\"' bekleniyordu.");
            pos++;
            var sb = new StringBuilder();
            while (s[pos] != '"')
            {
                char c = s[pos];
                if (c == '\\')
                {
                    pos++;
                    char esc = s[pos];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            string hex = s.Substring(pos + 1, 4);
                            sb.Append((char)Convert.ToInt32(hex, 16));
                            pos += 4;
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else sb.Append(c);
                pos++;
            }
            pos++; // kapanan '"'
            return sb.ToString();
        }

        private static object ParseNumber(string s, ref int pos)
        {
            int start = pos;
            while (pos < s.Length &&
                   (char.IsDigit(s[pos]) || "+-.eE".IndexOf(s[pos]) >= 0))
            {
                pos++;
            }
            string num = s.Substring(start, pos - start);
            return double.Parse(num, CultureInfo.InvariantCulture);
        }

        private static bool ParseBool(string s, ref int pos)
        {
            if (s[pos] == 't') { ParseLiteral(s, ref pos, "true"); return true; }
            ParseLiteral(s, ref pos, "false");
            return false;
        }

        private static void ParseLiteral(string s, ref int pos, string lit)
        {
            if (pos + lit.Length > s.Length || s.Substring(pos, lit.Length) != lit)
                throw new Exception("'" + lit + "' bekleniyordu.");
            pos += lit.Length;
        }

        private static void SkipWhitespace(string s, ref int pos)
        {
            while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
        }
    }
}
