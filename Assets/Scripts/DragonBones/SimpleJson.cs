using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CyberPrototype.DragonBones
{
    public static class SimpleJson
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            using var parser = new Parser(json);
            return parser.ParseValue();
        }

        private sealed class Parser : IDisposable
        {
            private StringReader _json;

            public Parser(string jsonString) => _json = new StringReader(jsonString);
            public void Dispose() { _json?.Dispose(); _json = null; }

            private char PeekChar => Convert.ToChar(_json.Peek());
            private char NextChar => Convert.ToChar(_json.Read());

            private void EatWhitespace()
            {
                while (_json.Peek() != -1 && char.IsWhiteSpace(PeekChar))
                    _json.Read();
            }

            private string NextWord()
            {
                var sb = new StringBuilder();
                while (_json.Peek() != -1 && " \t\n\r{}[],:\"".IndexOf(PeekChar) == -1)
                    sb.Append(NextChar);
                return sb.ToString();
            }

            public object ParseValue()
            {
                EatWhitespace();
                if (_json.Peek() == -1) return null;

                char c = PeekChar;
                switch (c)
                {
                    case '"': return ParseString();
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case 't':
                    case 'f':
                    case 'n':
                        string w = NextWord();
                        if (w == "true") return true;
                        if (w == "false") return false;
                        return null;
                    default:
                        return ParseNumber();
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                var table = new Dictionary<string, object>();
                _json.Read(); // '{'
                while (true)
                {
                    EatWhitespace();
                    if (_json.Peek() == -1) return table;
                    if (PeekChar == '}') { _json.Read(); return table; }
                    if (PeekChar == ',') { _json.Read(); continue; }

                    string key = ParseString();
                    EatWhitespace();
                    if (_json.Peek() != -1 && PeekChar == ':') _json.Read();
                    table[key] = ParseValue();
                }
            }

            private List<object> ParseArray()
            {
                var list = new List<object>();
                _json.Read(); // '['
                while (true)
                {
                    EatWhitespace();
                    if (_json.Peek() == -1) return list;
                    if (PeekChar == ']') { _json.Read(); return list; }
                    if (PeekChar == ',') { _json.Read(); continue; }
                    list.Add(ParseValue());
                }
            }

            private string ParseString()
            {
                var sb = new StringBuilder();
                _json.Read(); // '"'
                while (_json.Peek() != -1)
                {
                    char c = NextChar;
                    if (c == '"') break;
                    if (c == '\\')
                    {
                        if (_json.Peek() == -1) break;
                        c = NextChar;
                        switch (c)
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
                                var hex = new char[4];
                                for (int i = 0; i < 4; i++) hex[i] = NextChar;
                                sb.Append((char)Convert.ToInt32(new string(hex), 16));
                                break;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private object ParseNumber()
            {
                string number = NextWord();
                if (number.IndexOf('.') == -1 && number.IndexOf('e') == -1 && number.IndexOf('E') == -1)
                {
                    if (long.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
                        return l;
                }
                if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    return d;
                return 0.0;
            }
        }
    }
}
