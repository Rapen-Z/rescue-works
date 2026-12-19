// Minimal dependency-free JSON reader used for glTF documents (JsonUtility cannot parse
// glTF's mixed dictionaries). Values are: Dictionary<string, object>, List<object>, string,
// double, bool or null.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RescueWorks.Editor
{
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            int i = 0;
            object value = ParseValue(text, ref i);
            SkipWs(text, ref i);
            if (i != text.Length)
            {
                throw new System.FormatException("Trailing characters at " + i);
            }
            return value;
        }

        public static Dictionary<string, object> Obj(object v)
        {
            return v as Dictionary<string, object>;
        }

        public static List<object> Arr(object v)
        {
            return v as List<object>;
        }

        public static double Num(object v)
        {
            return v is double ? (double)v : 0.0;
        }

        public static int Int(object v)
        {
            return v is double ? (int)(double)v : 0;
        }

        public static string Str(object v)
        {
            return v as string;
        }

        public static List<object> GetList(Dictionary<string, object> o, string key)
        {
            object v;
            return o != null && o.TryGetValue(key, out v) ? v as List<object> : null;
        }

        public static double GetNum(Dictionary<string, object> o, string key, double fallback)
        {
            object v;
            return o != null && o.TryGetValue(key, out v) && v is double ? (double)v : fallback;
        }

        public static float[] Floats(object v)
        {
            var list = v as List<object>;
            if (list == null)
            {
                return new float[0];
            }
            var r = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                r[i] = (float)Num(list[i]);
            }
            return r;
        }

        /// <summary>True when <paramref name="s"/> has <paramref name="word"/> at <paramref name="i"/> (StartsWith has no (string, int) overload).</summary>
        private static bool Lit(string s, int i, string word)
        {
            return i + word.Length <= s.Length && string.CompareOrdinal(s, i, word, 0, word.Length) == 0;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r'))
            {
                i++;
            }
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length)
            {
                throw new System.FormatException("Unexpected end of JSON");
            }
            char c = s[i];
            if (c == '{')
            {
                return ParseObject(s, ref i);
            }
            if (c == '[')
            {
                return ParseArray(s, ref i);
            }
            if (c == '"')
            {
                return ParseString(s, ref i);
            }
            if (c == 't' && Lit(s, i, "true"))
            {
                i += 4;
                return true;
            }
            if (c == 'f' && Lit(s, i, "false"))
            {
                i += 5;
                return false;
            }
            if (c == 'n' && Lit(s, i, "null"))
            {
                i += 4;
                return null;
            }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>();
            i++; // {
            SkipWs(s, ref i);
            if (s[i] == '}')
            {
                i++;
                return dict;
            }
            while (true)
            {
                SkipWs(s, ref i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (s[i] != ':')
                {
                    throw new System.FormatException("Expected ':' at " + i);
                }
                i++;
                dict[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }
                if (s[i] == '}')
                {
                    i++;
                    return dict;
                }
                throw new System.FormatException("Expected ',' or '}' at " + i);
            }
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            if (s[i] == ']')
            {
                i++;
                return list;
            }
            while (true)
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }
                if (s[i] == ']')
                {
                    i++;
                    return list;
                }
                throw new System.FormatException("Expected ',' or ']' at " + i);
            }
        }

        private static string ParseString(string s, ref int i)
        {
            if (s[i] != '"')
            {
                throw new System.FormatException("Expected string at " + i);
            }
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"')
                {
                    return sb.ToString();
                }
                if (c == '\\')
                {
                    char e = s[i++];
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
                            sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber));
                            i += 4;
                            break;
                        default: throw new System.FormatException("Bad escape \\" + e);
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            throw new System.FormatException("Unterminated string");
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
            {
                i++;
            }
            double d;
            if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
            {
                throw new System.FormatException("Bad number at " + start);
            }
            return d;
        }
    }
}
