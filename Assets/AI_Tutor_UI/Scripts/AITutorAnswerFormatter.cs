using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.AITutor
{
    /// <summary>Renders the subset of Markdown supported by the tutor UI.</summary>
    internal static class AITutorAnswerFormatter
    {
        private static readonly Color Ink = new Color32(29, 43, 64, 255);
        private static readonly Color Navy = new Color32(23, 61, 107, 255);
        private static readonly Color TableHeading = new Color32(214, 230, 249, 255);
        private static readonly Color TableRow = new Color32(250, 252, 255, 255);
        private static readonly Color TableAlt = new Color32(231, 239, 249, 255);
        private static readonly Regex InlineStyle = new Regex(@"\*\*([^*\r\n]+)\*\*|`([^`\r\n]+)`");
        private static readonly Regex ListItem = new Regex(@"^([-+*]|\d+[.)])\s+(.+)$");
        private static readonly Regex Heading = new Regex(@"^#{1,4}\s+(.+)$");
        private static readonly Regex TableRule = new Regex(@"^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)+\|?\s*$");

        public static void Render(Text template, string body)
        {
            template.gameObject.SetActive(false);
            Transform bubble = template.transform.parent;
            var formatted = Container("Formatted answer", bubble);
            formatted.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
            Vertical(formatted, 7, new RectOffset());
            formatted.AddComponent<LayoutElement>().flexibleWidth = 1;

            string[] lines = body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                if (i + 1 < lines.Length && line.Contains("|") && TableRule.IsMatch(lines[i + 1]))
                {
                    string[] columns = Cells(line);
                    if (columns.Length is >= 2 and <= 6)
                    {
                        i += 2;
                        var rows = new List<string[]>();
                        while (i < lines.Length && lines[i].Contains("|"))
                        {
                            string[] cells = Cells(lines[i]);
                            if (cells.Length != columns.Length) break;
                            rows.Add(cells);
                            i++;
                        }
                        AddTable(formatted.transform, template.font, columns, rows);
                        i--;
                        continue;
                    }
                }

                Match heading = Heading.Match(line);
                Match item = ListItem.Match(line);
                if (heading.Success)
                    AddText(formatted.transform, template.font, heading.Groups[1].Value, 24, Navy, true);
                else if (item.Success)
                    AddListItem(formatted.transform, template.font, item.Groups[1].Value, item.Groups[2].Value);
                else
                    AddText(formatted.transform, template.font, line, 22, Ink, false);
            }
        }

        private static void AddListItem(Transform parent, Font font, string marker, string value)
        {
            var row = Container("List item", parent);
            Horizontal(row, 8);
            string prefix = marker.Length == 1 ? "•" : marker;
            var bullet = AddText(row.transform, font, prefix, 22, Navy, true);
            bullet.gameObject.AddComponent<LayoutElement>().preferredWidth = marker.Length == 1 ? 18 : 35;
            var label = AddText(row.transform, font, value, 22, Ink, false);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        private static void AddTable(Transform parent, Font font, string[] columns, List<string[]> rows)
        {
            var table = Container("Answer table", parent);
            Vertical(table, 2, new RectOffset());
            if (columns.Length > 3)
            {
                foreach (var row in rows)
                {
                    var card = Container("Table record", table.transform);
                    card.AddComponent<Image>().color = TableAlt;
                    card.GetComponent<Image>().raycastTarget = false;
                    Vertical(card, 3, new RectOffset(10, 10, 6, 6));
                    for (int i = 0; i < columns.Length; i++)
                        AddText(card.transform, font, "**" + columns[i] + "**  " + row[i], 21, Ink, false);
                }
                return;
            }

            AddTableRow(table.transform, font, columns, true, TableHeading);
            for (int i = 0; i < rows.Count; i++)
                AddTableRow(table.transform, font, rows[i], false, i % 2 == 0 ? TableRow : TableAlt);
        }

        private static void AddTableRow(Transform parent, Font font, string[] values, bool header, Color background)
        {
            var row = Container(header ? "Table header" : "Table row", parent);
            Horizontal(row, 2);
            var fill = row.AddComponent<Image>();
            fill.color = background;
            fill.raycastTarget = false;
            foreach (string value in values)
            {
                var cell = Container("Table cell", row.transform);
                Vertical(cell, 0, new RectOffset(10, 10, 4, 4));
                var width = cell.AddComponent<LayoutElement>();
                width.minWidth = 0;
                width.preferredWidth = 0;
                width.flexibleWidth = 1;
                AddText(cell.transform, font, value, 21, header ? Navy : Ink, header);
            }
        }

        private static string[] Cells(string line)
        {
            string[] cells = line.Trim().Trim('|').Split('|');
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            return cells;
        }

        private static string FormatInline(string input)
        {
            // Neutralize markup supplied by the model before adding the supported styles.
            string text = input.Replace('<', '‹').Replace('>', '›');
            return InlineStyle.Replace(text, match => match.Groups[1].Success
                ? "<b>" + match.Groups[1].Value + "</b>"
                : "<b><color=#174B88>" + match.Groups[2].Value + "</color></b>");
        }

        private static GameObject Container(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            return item;
        }

        private static Text AddText(Transform parent, Font font, string value, int size, Color color, bool bold)
        {
            var text = Container("Text", parent).AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.text = FormatInline(value);
            return text;
        }

        private static void Vertical(GameObject item, float spacing, RectOffset padding)
        {
            var group = item.AddComponent<VerticalLayoutGroup>();
            group.padding = padding;
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
        }

        private static void Horizontal(GameObject item, float spacing)
        {
            var group = item.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
        }
    }
}
