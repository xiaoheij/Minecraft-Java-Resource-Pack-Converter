using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace MCResourcePackConverter
{
    /// <summary>
    /// Small JSON facade. Parsing uses JavaScriptSerializer; serialization is
    /// implemented here so we control indentation and UTF-8 output.
    /// </summary>
    public static class JsonUtil
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            if (text.Length > 0 && text[0] == '\uFEFF')
                text = text.Substring(1);
            object value = Serializer.DeserializeObject(text);
            return value;
        }

        public static Dictionary<string, object> ParseObject(string text)
        {
            object value = Parse(text);
            Dictionary<string, object> obj = value as Dictionary<string, object>;
            if (obj == null)
                throw new FormatException("JSON 根节点不是对象。");
            return obj;
        }

        public static string Serialize(object value, bool pretty)
        {
            StringBuilder sb = new StringBuilder(1024);
            WriteValue(sb, value, pretty, 0);
            if (pretty) sb.Append('\n');
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value, bool pretty, int depth)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            string s = value as string;
            if (s != null)
            {
                WriteString(sb, s);
                return;
            }

            if (value is bool)
            {
                sb.Append(((bool)value) ? "true" : "false");
                return;
            }

            if (value is int || value is long || value is short || value is byte ||
                value is uint || value is ulong || value is ushort || value is sbyte)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            if (value is float)
            {
                float f = (float)value;
                if (float.IsNaN(f) || float.IsInfinity(f)) sb.Append('0');
                else sb.Append(f.ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            if (value is double)
            {
                double d = (double)value;
                if (double.IsNaN(d) || double.IsInfinity(d)) sb.Append('0');
                else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            if (value is decimal)
            {
                sb.Append(((decimal)value).ToString(CultureInfo.InvariantCulture));
                return;
            }

            IDictionary<string, object> dict = value as IDictionary<string, object>;
            if (dict != null)
            {
                WriteObject(sb, dict, pretty, depth);
                return;
            }

            IDictionary rawDict = value as IDictionary;
            if (rawDict != null)
            {
                var converted = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (DictionaryEntry entry in rawDict)
                    converted[Convert.ToString(entry.Key, CultureInfo.InvariantCulture)] = entry.Value;
                WriteObject(sb, converted, pretty, depth);
                return;
            }

            IEnumerable enumerable = value as IEnumerable;
            if (enumerable != null)
            {
                WriteArray(sb, enumerable, pretty, depth);
                return;
            }

            WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        private static void WriteObject(StringBuilder sb, IDictionary<string, object> dict, bool pretty, int depth)
        {
            if (dict.Count == 0)
            {
                sb.Append("{}");
                return;
            }

            sb.Append('{');
            bool first = true;
            foreach (KeyValuePair<string, object> pair in dict)
            {
                if (!first) sb.Append(',');
                first = false;
                if (pretty)
                {
                    sb.Append('\n');
                    Indent(sb, depth + 1);
                }
                WriteString(sb, pair.Key);
                sb.Append(':');
                if (pretty) sb.Append(' ');
                WriteValue(sb, pair.Value, pretty, depth + 1);
            }
            if (pretty)
            {
                sb.Append('\n');
                Indent(sb, depth);
            }
            sb.Append('}');
        }

        private static void WriteArray(StringBuilder sb, IEnumerable values, bool pretty, int depth)
        {
            var list = new List<object>();
            foreach (object item in values) list.Add(item);
            if (list.Count == 0)
            {
                sb.Append("[]");
                return;
            }

            // Keep compact arrays of primitives, which reads better for formats
            // like min_format: [69, 0].
            bool primitive = true;
            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                if (item != null && !(item is string) && !(item is bool) &&
                    !(item is int) && !(item is long) && !(item is double) && !(item is decimal))
                {
                    primitive = false;
                    break;
                }
            }

            sb.Append('[');
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(',');
                if (pretty && !primitive)
                {
                    sb.Append('\n');
                    Indent(sb, depth + 1);
                }
                else if (pretty && primitive && i > 0)
                {
                    sb.Append(' ');
                }
                WriteValue(sb, list[i], pretty && !primitive, depth + 1);
            }
            if (pretty && !primitive)
            {
                sb.Append('\n');
                Indent(sb, depth);
            }
            sb.Append(']');
        }

        private static void Indent(StringBuilder sb, int depth)
        {
            sb.Append(' ', depth * 2);
        }

        private static void WriteString(StringBuilder sb, string value)
        {
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ' || c == '\u2028' || c == '\u2029')
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        public static string GetString(Dictionary<string, object> obj, string key)
        {
            object value;
            if (obj != null && obj.TryGetValue(key, out value))
            {
                string s = value as string;
                if (s != null) return s;
            }
            return null;
        }

        public static int GetInt(Dictionary<string, object> obj, string key, int fallback)
        {
            object value;
            if (obj == null || !obj.TryGetValue(key, out value) || value == null)
                return fallback;
            try
            {
                if (value is int) return (int)value;
                if (value is long) return checked((int)(long)value);
                if (value is double) return (int)Math.Round((double)value);
                if (value is decimal) return (int)(decimal)value;
                int parsed;
                if (int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out parsed))
                    return parsed;
            }
            catch
            {
            }
            return fallback;
        }

        /// <summary>
        /// Reads either an integer or a [major, minor] array.
        /// </summary>
        public static int GetFormatMajor(object value, int fallback)
        {
            if (value == null) return fallback;
            if (value is int) return (int)value;
            if (value is long) return checked((int)(long)value);
            if (value is double) return (int)Math.Round((double)value);
            if (value is decimal) return (int)(decimal)value;
            object[] array = value as object[];
            if (array != null && array.Length > 0)
                return GetFormatMajor(array[0], fallback);
            int parsed;
            if (int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out parsed))
                return parsed;
            return fallback;
        }

        public static object[] IntPair(int major, int minor)
        {
            return new object[] { major, minor };
        }
    }
}
