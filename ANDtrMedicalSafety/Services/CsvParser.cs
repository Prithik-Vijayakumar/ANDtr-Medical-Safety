using System.Text;

namespace ANDtrMedicalSafety.Services
{
    /// <summary>Small RFC-4180 style CSV reader/writer (quotes, escaped quotes, commas and line breaks in fields).</summary>
    public static class CsvParser
    {
        public static List<string[]> Parse(TextReader reader)
        {
            var rows = new List<string[]>();
            var fields = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;
            var rowHasContent = false;
            int next;

            while ((next = reader.Read()) != -1)
            {
                var ch = (char)next;

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (reader.Peek() == '"')
                        {
                            field.Append('"');
                            reader.Read();
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(ch);
                    }

                    continue;
                }

                switch (ch)
                {
                    case '"':
                        inQuotes = true;
                        rowHasContent = true;
                        break;
                    case ',':
                        fields.Add(field.ToString());
                        field.Clear();
                        rowHasContent = true;
                        break;
                    case '\r':
                        break;
                    case '\n':
                        if (rowHasContent || field.Length > 0)
                        {
                            fields.Add(field.ToString());
                            rows.Add(fields.ToArray());
                        }

                        fields.Clear();
                        field.Clear();
                        rowHasContent = false;
                        break;
                    default:
                        field.Append(ch);
                        rowHasContent = true;
                        break;
                }
            }

            if (rowHasContent || field.Length > 0)
            {
                fields.Add(field.ToString());
                rows.Add(fields.ToArray());
            }

            return rows;
        }

        /// <summary>Escapes one cell for export. Cells that start with = + - @ are prefixed so Excel cannot run them as formulas.</summary>
        public static string Escape(string? value)
        {
            var text = value ?? string.Empty;

            if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0)
            {
                text = "'" + text;
            }

            if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                text = "\"" + text.Replace("\"", "\"\"") + "\"";
            }

            return text;
        }
    }
}
