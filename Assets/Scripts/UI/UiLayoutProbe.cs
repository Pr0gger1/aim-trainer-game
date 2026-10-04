using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI
{
    /// <summary>Одна найденная проблема вёрстки.</summary>
    public readonly struct UiLayoutIssue
    {
        public UiLayoutIssue(string kind, string message, string first, string second, string details = "")
        {
            Kind = kind;
            Message = message;
            First = first;
            Second = second;
            Details = details;
        }

        /// <summary>Наложение или переполнение.</summary>
        public string Kind { get; }

        public string Message { get; }
        public string First { get; }
        public string Second { get; }

        /// <summary>Границы пересечения: показывают, где именно элементы налезают.</summary>
        public string Details { get; }

        public override string ToString()
        {
            return Second == null
                ? $"{Kind}: {Message} ({First}{Details})"
                : $"{Kind}: {Message} ({First} ∩ {Second}{Details})";
        }
    }

    /// <summary>
    /// Диагностика вёрстки интерфейса.
    ///
    /// Нужна потому, что наложение элементов в Unity не считается ошибкой:
    /// интерфейс молча выезжает за границы и налезает на соседние подписи.
    /// Инструмент сравнивает реальные размеры текста с отведёнными рамками
    /// и ищет пересечения между подписями.
    ///
    /// Важно: размеры задаются в единицах канваса, а не в пикселях экрана,
    /// поэтому фиксированная ширина элемента на маленьком окне становится
    /// непропорционально большой и наезжает на соседей.
    /// Проверка работает с реальными размерами текста, а не с задуманными.
    /// </summary>
    public static class UiLayoutProbe
    {
        /// <summary>Ищет проблемы вёрстки среди подписей под указанным корнем.</summary>
        public static List<UiLayoutIssue> FindIssues(Transform root)
        {
            var issues = new List<UiLayoutIssue>();
            List<LabelBox> labels = Collect(root);

            CheckOverflow(labels, issues);
            CheckOverlaps(labels, issues);

            return issues;
        }

        /// <summary>Человекочитаемый отчёт для консоли.</summary>
        public static string BuildReport(string sceneName, IReadOnlyList<UiLayoutIssue> issues)
        {
            if (issues.Count == 0)
                return $"[{sceneName}] Проблем вёрстки нет.";

            var report = new StringBuilder();
            report.AppendLine($"[{sceneName}] Проблем вёрстки: {issues.Count}");

            foreach (UiLayoutIssue issue in issues)
                report.AppendLine("  " + issue);

            return report.ToString();
        }

        // ─── Проверки ─────────────────────────────────────────────

        private static void CheckOverflow(List<LabelBox> labels, List<UiLayoutIssue> issues)
        {
            foreach (LabelBox label in labels)
            {
                Rect box = label.Rect.rect;
                bool wraps = label.Text.textWrappingMode != TextWrappingModes.NoWrap;

                Vector2 preferred = label.Text.GetPreferredValues(
                    label.Text.text,
                    wraps ? box.width : float.PositiveInfinity,
                    wraps ? box.height : float.PositiveInfinity);

                // RectTransform.rect и GetPreferredValues используют одинаковые единицы.
                float tolerance = Mathf.Max(2f, box.height * 0.08f);

                if (preferred.x <= box.width + tolerance && preferred.y <= box.height + tolerance)
                    continue;

                issues.Add(new UiLayoutIssue(
                    "ПЕРЕПОЛНЕНИЕ",
                    $"\"{label.Text.text}\" требует {preferred.x:0}×{preferred.y:0}, рамка {box.width:0}×{box.height:0}",
                    label.Path,
                    null));
            }
        }

        private static void CheckOverlaps(List<LabelBox> labels, List<UiLayoutIssue> issues)
        {
            for (int i = 0; i < labels.Count; i++)
            {
                for (int j = i + 1; j < labels.Count; j++)
                {
                    LabelBox a = labels[i];
                    LabelBox b = labels[j];

                    // Вложенные элементы пересекаются по построению и это нормально.
                    if (IsAncestor(a.Rect, b.Rect) || IsAncestor(b.Rect, a.Rect))
                        continue;

                    if (!Intersects(a.TextBounds, b.TextBounds))
                        continue;

                    Rect overlap = a.TextBounds;
                    overlap.xMin = Mathf.Max(overlap.xMin, b.TextBounds.xMin);
                    overlap.xMax = Mathf.Min(overlap.xMax, b.TextBounds.xMax);

                    issues.Add(new UiLayoutIssue(
                        "НАЛОЖЕНИЕ",
                        $"\"{a.Text.text}\" ↔ \"{b.Text.text}\"",
                        a.Path,
                        b.Path,
                        $" -> [{overlap.xMin:0},{overlap.yMin:0} {overlap.width:0}×{overlap.height:0}]" +
                        $" | a=[{a.TextBounds.xMin:0},{a.TextBounds.yMin:0} " +
                        $"{a.TextBounds.width:0}×{a.TextBounds.height:0}]" +
                        $" | b=[{b.TextBounds.xMin:0},{b.TextBounds.yMin:0} " +
                        $"{b.TextBounds.width:0}×{b.TextBounds.height:0}]"));
                }
            }
        }

        /// <summary>
        /// Пересечение с запасом: простое касание границ не является наложением,
        /// иначе соседние элементы, стоящие вплотную, считались бы перекрытыми.
        /// </summary>
        private static bool Intersects(Rect a, Rect b, float tolerance = 1f)
        {
            // Подпись, полностью ушедшая за маску прокрутки, не видна и не перекрывает ничего.
            if (a.width <= tolerance || a.height <= tolerance)
                return false;

            return a.xMin < b.xMax - tolerance
                   && b.xMin < a.xMax - tolerance
                   && a.yMin < b.yMax - tolerance
                   && b.yMin < a.yMax - tolerance;
        }

        // ─── Сбор данных ──────────────────────────────────────────

        private readonly struct LabelBox
        {
            public LabelBox(TextMeshProUGUI text, RectTransform rect)
            {
                Text = text;
                Rect = rect;
                Path = Describe(rect);
                TextBounds = ComputeTextBounds(text, rect);
            }

            public TextMeshProUGUI Text { get; }
            public RectTransform Rect { get; }
            public string Path { get; }

            /// <summary>Мировые границы именно текста, а не его рамки.</summary>
            public Rect TextBounds { get; }
        }

        private static List<LabelBox> Collect(Transform root)
        {
            var boxes = new List<LabelBox>();

            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text))
                    continue;

                boxes.Add(new LabelBox((TextMeshProUGUI)text, (RectTransform)text.transform));
            }

            return boxes;
        }

        private static Rect ComputeTextBounds(TextMeshProUGUI text, RectTransform rect)
        {
            Rect box = WorldRect(rect);

            // GetPreferredValues отдаёт локальные единицы, а границы — мировые.
            Vector2 scale = rect.lossyScale;
            Vector2 preferred = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity) * scale;

            float width = Mathf.Max(box.width, preferred.x);
            float height = Mathf.Max(box.height, preferred.y);

            float x = box.xMin;
            if (IsRightAligned(text.alignment))
                x = box.xMax - width;
            else if (!IsLeftAligned(text.alignment))
                x = box.center.x - width * 0.5f;

            float y = box.yMin;
            if (IsBottomAligned(text.alignment))
                y = box.yMax - height;
            else if (!IsTopAligned(text.alignment))
                y = box.center.y - height * 0.5f;

            return ClampToMask(rect, new Rect(x, y, width, height));
        }

        /// <summary>
        /// Подпись внутри прокручиваемой области видна только в пределах маски.
        /// Без этого ограничения элементы, ушедшие за край списка при прокрутке,
        /// ошибочно считались бы наложенными на шапку и подвал экрана.
        /// </summary>
        private static Rect ClampToMask(RectTransform rect, Rect bounds)
        {
            Transform current = rect.parent;

            while (current != null)
            {
                if (current.GetComponent<RectMask2D>() != null)
                {
                    Rect mask = WorldRect((RectTransform)current);
                    float minX = Mathf.Max(bounds.xMin, mask.xMin);
                    float minY = Mathf.Max(bounds.yMin, mask.yMin);
                    float maxX = Mathf.Min(bounds.xMax, mask.xMax);
                    float maxY = Mathf.Min(bounds.yMax, mask.yMax);

                    if (maxX <= minX || maxY <= minY)
                        return new Rect(bounds.center, Vector2.zero);

                    return new Rect(minX, minY, maxX - minX, maxY - minY);
                }

                current = current.parent;
            }

            return bounds;
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);

            float minX = corners[0].x;
            float minY = corners[0].y;
            float maxX = corners[0].x;
            float maxY = corners[0].y;

            for (int i = 1; i < corners.Length; i++)
            {
                minX = Mathf.Min(minX, corners[i].x);
                minY = Mathf.Min(minY, corners[i].y);
                maxX = Mathf.Max(maxX, corners[i].x);
                maxY = Mathf.Max(maxY, corners[i].y);
            }

            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        private static bool IsAncestor(RectTransform ancestor, RectTransform child)
        {
            Transform current = child.parent;
            while (current != null)
            {
                if (current == ancestor)
                    return true;
                current = current.parent;
            }

            return false;
        }

        // TextAlignmentOptions — перечисление с битовыми флагами:
        // одни биты задают горизонталь (Left/Center/Right), другие — вертикаль.

        private static bool IsLeftAligned(TextAlignmentOptions alignment) =>
            (alignment & TextAlignmentOptions.Left) != 0;

        private static bool IsRightAligned(TextAlignmentOptions alignment) =>
            (alignment & TextAlignmentOptions.Right) != 0;

        private static bool IsTopAligned(TextAlignmentOptions alignment) =>
            (alignment & TextAlignmentOptions.Top) != 0;

        private static bool IsBottomAligned(TextAlignmentOptions alignment) =>
            (alignment & TextAlignmentOptions.Bottom) != 0;

        private static string Describe(Transform transform)
        {
            var parts = new List<string>();

            Transform current = transform;
            while (current != null)
            {
                parts.Add(current.name);
                current = current.parent;
            }

            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}