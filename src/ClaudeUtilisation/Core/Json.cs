using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ClaudeUtilisation.Core
{
    /// <summary>
    /// Minimal JSON reader/writer (the .NET Framework has no built-in general-purpose one).
    /// Objects become <see cref="Dictionary{TKey,TValue}"/> (string → object), arrays become
    /// <see cref="List{T}"/>, numbers become <see cref="double"/>, plus string, bool and null.
    /// </summary>
    internal static class Json
    {
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var p = new Parser(text);
            p.SkipWs();
            var value = p.ReadValue();
            p.SkipWs();
            if (!p.AtEnd) throw new FormatException("Unexpected trailing characters in JSON at position " + p.Pos);
            return value;
        }

        public static Dictionary<string, object> ParseObject(string text)
        {
            return Parse(text) as Dictionary<string, object>
                ?? throw new FormatException("JSON value is not an object.");
        }

        public static string Serialize(object value, bool indent = true)
        {
            var sb = new StringBuilder();
            Write(sb, value, indent, 0);
            return sb.ToString();
        }

        // ---- Typed accessors -------------------------------------------------

        public static Dictionary<string, object> GetObject(this Dictionary<string, object> o, string key)
        {
            return o != null && o.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        }

        public static string GetString(this Dictionary<string, object> o, string key)
        {
            return o != null && o.TryGetValue(key, out var v) ? v as string : null;
        }

        public static double? GetDouble(this Dictionary<string, object> o, string key)
        {
            if (o == null || !o.TryGetValue(key, out var v) || v == null) return null;
            if (v is double d) return d;
            if (v is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var p)) return p;
            return null;
        }

        public static bool GetBool(this Dictionary<string, object> o, string key)
        {
            return o != null && o.TryGetValue(key, out var v) && v is bool b && b;
        }

        public static DateTimeOffset? GetDate(this Dictionary<string, object> o, string key)
        {
            var s = GetString(o, key);
            if (string.IsNullOrEmpty(s)) return null;
            return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
                ? d : (DateTimeOffset?)null;
        }

        // ---- Parser ----------------------------------------------------------

        private sealed class Parser
        {
            private readonly string _s;
            public int Pos;

            public Parser(string s)
            {
                _s = s;
                if (_s.Length > 0 && _s[0] == '﻿') Pos = 1; // BOM
            }

            public bool AtEnd => Pos >= _s.Length;

            public void SkipWs()
            {
                while (Pos < _s.Length && char.IsWhiteSpace(_s[Pos])) Pos++;
            }

            private char Peek()
            {
                if (Pos >= _s.Length) throw new FormatException("Unexpected end of JSON.");
                return _s[Pos];
            }

            private void Expect(char c)
            {
                if (Peek() != c) throw new FormatException($"Expected '{c}' at position {Pos}.");
                Pos++;
            }

            public object ReadValue()
            {
                SkipWs();
                char c = Peek();
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': ReadLiteral("true"); return true;
                    case 'f': ReadLiteral("false"); return false;
                    case 'n': ReadLiteral("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                        throw new FormatException($"Unexpected character '{c}' at position {Pos}.");
                }
            }

            private void ReadLiteral(string lit)
            {
                if (string.CompareOrdinal(_s, Pos, lit, 0, lit.Length) != 0)
                    throw new FormatException($"Invalid literal at position {Pos}.");
                Pos += lit.Length;
            }

            private Dictionary<string, object> ReadObject()
            {
                Expect('{');
                var o = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipWs();
                if (Peek() == '}') { Pos++; return o; }
                while (true)
                {
                    SkipWs();
                    string key = ReadString();
                    SkipWs();
                    Expect(':');
                    o[key] = ReadValue();
                    SkipWs();
                    if (Peek() == ',') { Pos++; continue; }
                    Expect('}');
                    return o;
                }
            }

            private List<object> ReadArray()
            {
                Expect('[');
                var a = new List<object>();
                SkipWs();
                if (Peek() == ']') { Pos++; return a; }
                while (true)
                {
                    a.Add(ReadValue());
                    SkipWs();
                    if (Peek() == ',') { Pos++; continue; }
                    Expect(']');
                    return a;
                }
            }

            private string ReadString()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (true)
                {
                    char c = Peek();
                    Pos++;
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = Peek();
                    Pos++;
                    switch (e)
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
                            if (Pos + 4 > _s.Length) throw new FormatException("Truncated \\u escape.");
                            sb.Append((char)int.Parse(_s.Substring(Pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            Pos += 4;
                            break;
                        default: throw new FormatException($"Invalid escape '\\{e}' at position {Pos}.");
                    }
                }
            }

            private double ReadNumber()
            {
                int start = Pos;
                while (Pos < _s.Length && "+-0123456789.eE".IndexOf(_s[Pos]) >= 0) Pos++;
                return double.Parse(_s.Substring(start, Pos - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        // ---- Writer ----------------------------------------------------------

        private static void Write(StringBuilder sb, object v, bool indent, int level)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case float f: sb.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case IDictionary<string, object> o:
                    {
                        sb.Append('{');
                        bool first = true;
                        foreach (var kv in o)
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            NewLine(sb, indent, level + 1);
                            WriteString(sb, kv.Key);
                            sb.Append(indent ? ": " : ":");
                            Write(sb, kv.Value, indent, level + 1);
                        }
                        if (!first) NewLine(sb, indent, level);
                        sb.Append('}');
                        break;
                    }
                case System.Collections.IEnumerable e:
                    {
                        sb.Append('[');
                        bool first = true;
                        foreach (var item in e)
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            NewLine(sb, indent, level + 1);
                            Write(sb, item, indent, level + 1);
                        }
                        if (!first) NewLine(sb, indent, level);
                        sb.Append(']');
                        break;
                    }
                default:
                    WriteString(sb, Convert.ToString(v, CultureInfo.InvariantCulture));
                    break;
            }
        }

        private static void NewLine(StringBuilder sb, bool indent, int level)
        {
            if (!indent) return;
            sb.Append("\r\n").Append(' ', level * 2);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
