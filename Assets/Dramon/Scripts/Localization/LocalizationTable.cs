using System;
using System.Collections.Generic;
using System.Text;

namespace Dramon
{
    /// <summary>
    /// 번역 표 CSV를 읽어 키 → (ko, en) 사전으로 만든다.
    /// 첫 줄은 열 이름(key, ko, en, note). 따옴표로 감싼 칸 안의 쉼표·줄바꿈·"" (따옴표)를 지원해요.
    /// 빈 줄과 key가 비었거나 #으로 시작하는 줄은 건너뛰어요.
    /// </summary>
    public class LocalizationTable
    {
        public struct Entry
        {
            public string ko;
            public string en;
            public string note;
            /// <summary>CSV에서 몇 번째 줄인지 (1부터, 머리 줄 포함)</summary>
            public int line;

            public string Get(GameLanguage language) => language == GameLanguage.English ? en : ko;
        }

        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly List<string> order = new List<string>();
        readonly List<string> duplicateKeys = new List<string>();

        public static readonly LocalizationTable Empty = new LocalizationTable();

        public int Count => entries.Count;
        public IReadOnlyList<string> Keys => order;
        public IReadOnlyList<string> DuplicateKeys => duplicateKeys;

        public bool TryGetEntry(string key, out Entry entry) => entries.TryGetValue(key, out entry);
        public bool Contains(string key) => key != null && entries.ContainsKey(key);

        /// <summary>CSV 글자를 읽어 표를 만든다 (BOM·\r\n 처리)</summary>
        public static LocalizationTable Parse(string csv)
        {
            var table = new LocalizationTable();
            if (string.IsNullOrEmpty(csv)) return table;
            var rows = ReadRows(csv);
            if (rows.Count == 0) return table;

            var header = rows[0].cells;
            int keyCol = Find(header, "key", 0);
            int koCol = Find(header, "ko", 1);
            int enCol = Find(header, "en", 2);
            int noteCol = Find(header, "note", 3);

            for (int r = 1; r < rows.Count; r++)
            {
                var cells = rows[r].cells;
                string key = Cell(cells, keyCol).Trim();
                if (key.Length == 0 || key.StartsWith("#")) continue;
                var entry = new Entry
                {
                    ko = Cell(cells, koCol),
                    en = Cell(cells, enCol),
                    note = Cell(cells, noteCol),
                    line = rows[r].line,
                };
                if (table.entries.ContainsKey(key)) table.duplicateKeys.Add(key);
                else table.order.Add(key);
                table.entries[key] = entry;
            }
            return table;
        }

        static int Find(List<string> header, string name, int fallback)
        {
            for (int i = 0; i < header.Count; i++)
                if (string.Equals(header[i].Trim(), name, StringComparison.OrdinalIgnoreCase)) return i;
            return fallback;
        }

        static string Cell(List<string> cells, int index) => index >= 0 && index < cells.Count ? cells[index] : "";

        struct Row
        {
            public List<string> cells;
            public int line;
        }

        /// <summary>RFC 4180 방식으로 줄·칸 나누기</summary>
        static List<Row> ReadRows(string csv)
        {
            var rows = new List<Row>();
            int i = 0;
            if (csv.Length > 0 && csv[0] == '\uFEFF') i = 1;
            int line = 1;
            var cell = new StringBuilder();
            var cells = new List<string>();
            int rowLine = 1;
            bool quoted = false;
            bool any = false;

            while (i < csv.Length)
            {
                char c = csv[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i += 2; continue; }
                        quoted = false; i++; continue;
                    }
                    if (c == '\r') { i++; continue; } // 칸 안 줄바꿈은 \n 하나로
                    if (c == '\n') line++;
                    cell.Append(c); i++;
                    continue;
                }
                switch (c)
                {
                    case '"':
                        quoted = true; any = true; i++;
                        break;
                    case ',':
                        cells.Add(cell.ToString()); cell.Clear(); any = true; i++;
                        break;
                    case '\r':
                        i++;
                        break;
                    case '\n':
                        cells.Add(cell.ToString()); cell.Clear();
                        if (any || cells.Count > 1 || cells[0].Length > 0) rows.Add(new Row { cells = cells, line = rowLine });
                        cells = new List<string>();
                        any = false;
                        i++; line++; rowLine = line;
                        break;
                    default:
                        cell.Append(c); any = true; i++;
                        break;
                }
            }
            if (any || cell.Length > 0 || cells.Count > 0)
            {
                cells.Add(cell.ToString());
                rows.Add(new Row { cells = cells, line = rowLine });
            }
            return rows;
        }
    }
}
