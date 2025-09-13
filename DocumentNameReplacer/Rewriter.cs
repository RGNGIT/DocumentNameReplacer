using System.Text.RegularExpressions;
using System.Text;

namespace RGNSoft.DocumentNameReplacer
{
    public static class Rewriter
    {
        private static readonly Regex DateLeftRegex = new Regex(
          @"от\s*\d{2}\.\d{2}\.\d{4}|\(б/н,\s*\d{2}\.\d{2}\.\d{4}\)",
          RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex StartBoundaryRegex = new Regex(
          @"(?::\s+|\sпо\s+)",
          RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex EvidenceRegex = new Regex(
          @"№|от\s*\d{2}\.\d{2}\.\d{4}|\(б/н,\s*\d{2}\.\d{2}\.\d{4}\)",
          RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public static string ReplaceDocumentMention(string input, string newTitle, int leftContext = 200)
        {
            if (string.IsNullOrEmpty(input)) return input;
            newTitle ??= string.Empty;

            var (changed, result) = TryReplaceByQuotedTitleHeuristic(input, _ => newTitle, leftContext, replaceOnlyFirst: true);
            if (changed) return result;

            return ReplaceAfterLastBoundary(input, newTitle);
        }

        public static string ReplaceDocumentMentions(string input, Func<string, string> titleProvider,
                                                int leftContext = 200, bool replaceOnlyFirst = false)
        {
            if (string.IsNullOrEmpty(input)) return input;
            if (titleProvider == null) throw new ArgumentNullException(nameof(titleProvider));

            var (changed, result) = TryReplaceByQuotedTitleHeuristic(input, titleProvider, leftContext, replaceOnlyFirst);
            if (changed) return result;

            return ReplaceAfterLastBoundary(input, titleProvider(""));
        }

        private static (bool changed, string output) TryReplaceByQuotedTitleHeuristic(
            string input, Func<string, string> titleProvider, int leftContext, bool replaceOnlyFirst)
        {
            var sb = new StringBuilder(input.Length);
            int i = 0;
            bool any = false;

            while (i < input.Length)
            {
                int open = input.IndexOf('\"', i);
                if (open < 0) { sb.Append(input, i, input.Length - i); break; }

                int close = input.IndexOf('\"', open + 1);
                if (close < 0) { sb.Append(input, i, input.Length - i); break; }

                int ctxStart = Math.Max(0, open - leftContext);
                string leftCtx = input.Substring(ctxStart, open - ctxStart);

                if (DateLeftRegex.IsMatch(leftCtx))
                {
                    string leftAll = input.Substring(0, open);
                    var boundaries = StartBoundaryRegex.Matches(leftAll);
                    int start = 0;
                    if (boundaries.Count > 0)
                    {
                        var last = boundaries[boundaries.Count - 1];
                        start = last.Index + last.Length;
                    }

                    if (start <= open && EvidenceRegex.IsMatch(input.Substring(start, open - start)))
                    {
                        string oldTitle = input.Substring(open + 1, close - open - 1);

                        sb.Append(input, i, start - i);
                        sb.Append(titleProvider(oldTitle) ?? string.Empty);
                        i = close + 1;
                        any = true;

                        if (replaceOnlyFirst)
                        {
                            sb.Append(input, i, input.Length - i);
                            break;
                        }
                        continue;
                    }
                }

                sb.Append(input, i, close + 1 - i);
                i = close + 1;
            }

            return (any, sb.ToString());
        }

        private static string ReplaceAfterLastBoundary(string input, string newTitle)
        {
            int idxColon = input.LastIndexOf(": ", StringComparison.Ordinal);
            int idxPo = input.LastIndexOf(" по ", StringComparison.Ordinal);
            int idx = Math.Max(idxColon, idxPo);
            if (idx < 0) return input;

            int cut = idx + (idx == idxColon ? 2 : 4);
            return input.Substring(0, cut) + newTitle;
        }
    }
}
