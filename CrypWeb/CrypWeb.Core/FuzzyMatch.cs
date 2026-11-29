using System.Globalization;
using System.Text;

namespace CrypTool.Web.Core;

/// <summary>
///     Fuzzy search as in fzf or the "Go to file" box of code editors: a text matches when it contains the letters of the
///     query in the same order, with anything in between ("cana" finds "Caesar_Analysis", "t9" finds "T9Code").
///     The score ranks the matches: letters that follow each other directly, and letters at the start of a word
///     ("CA" in "Caesar_Analysis", "C" in "T9Code"), count most; gaps between the letters cost a little.
///     Case, accents ("Vigenère" = "vigenere") and spaces in the query are ignored.
/// </summary>
public static class FuzzyMatch
{
    private const int Letter = 1;          // every matched letter
    private const int FollowsDirectly = 6; // the letter right after the previous match
    private const int WordStart = 8;       // at the start of the text or of a word
    private const int TextStart = 4;       // additionally, at the very start of the text
    private const int Gap = 1;             // per letter skipped between two matches (at most MaxGap)
    private const int MaxGap = 6;

    /// <summary>The score of the best way to find the query in the text, or null when the text does not contain it.</summary>
    public static int? Score(string query, string text)
    {
        var q = Fold(query.Replace(" ", ""));
        if (q.Length == 0) return 0;
        var t = Fold(text);
        if (q.Length > t.Length) return null;

        // best[j]: the best score so far for the query up to the current letter, with that letter matched at text position j
        // (dynamic programming over the query letters; a greedy left-to-right match would miss "CA" in "Caesar_Analysis")
        var best = new int?[t.Length];
        var next = new int?[t.Length];
        for (var i = 0; i < q.Length; i++)
        {
            int? far = null; // the best previous match more than MaxGap letters back (its gap costs MaxGap)
            for (var j = 0; j < t.Length; j++)
            {
                if (i > 0 && j - MaxGap - 2 >= 0) far = Max(far, best[j - MaxGap - 2]);
                next[j] = null;
                if (t[j] != q[i]) continue;
                var here = Letter + (IsWordStart(text, t, j) ? WordStart : 0) + (j == 0 ? TextStart : 0);
                if (i == 0)
                {
                    next[j] = here - Math.Min(j, MaxGap) / 2; // a late first letter costs a little
                    continue;
                }

                // the previous letter of the query: right before this one, a few letters before, or far before
                int? previous = j > 0 && best[j - 1] is { } d ? d + FollowsDirectly : null;
                for (var k = Math.Max(0, j - MaxGap - 1); k < j - 1; k++)
                    if (best[k] is { } b) previous = Max(previous, b - (j - k - 1) * Gap);
                if (far is { } f) previous = Max(previous, f - MaxGap * Gap);
                next[j] = previous + here;
            }

            (best, next) = (next, best);
        }

        // letters left after the last match cost a little, so that "Caesar" ranks above "Caesar_ExhaustiveKeySearch"
        int? result = null;
        for (var j = 0; j < t.Length; j++)
            if (best[j] is { } b) result = Max(result, b - Math.Min(t.Length - j - 1, MaxGap) / 2);
        return result;
    }

    /// <summary>
    ///     The entries that match the query, best first (equal ones in their given order); all entries for an empty query.
    ///     Entries far below the best one (less than half its score: a few letters scattered over a long text) are left
    ///     out, so "caesar" lists the Caesar templates and not every name that happens to contain c, a, e, s, a and r.
    /// </summary>
    public static IEnumerable<T> Rank<T>(IEnumerable<T> entries, string query, Func<T, string[]> texts)
    {
        if (query.Trim().Length == 0) return entries;
        var scored = entries.Select(e => (Entry: e, Score: Score(query, texts(e)))).Where(x => x.Score != null).ToList();
        if (scored.Count == 0) return Enumerable.Empty<T>();
        var threshold = scored.Max(x => x.Score!.Value) / 2;
        return scored.Where(x => x.Score >= threshold).OrderByDescending(x => x.Score).Select(x => x.Entry);
    }

    /// <summary>The best score over several texts of one entry (its name, its folder, ...), or null when none matches.</summary>
    public static int? Score(string query, params string[] texts)
    {
        int? result = null;
        foreach (var text in texts) result = Max(result, Score(query, text));
        return result;
    }

    private static int? Max(int? a, int? b) => a == null ? b : b == null ? a : Math.Max(a.Value, b.Value);

    /// <summary>
    ///     A word starts at the start of the text, after a separator ("_", " ", "/", "-", ...), at a capital after a small
    ///     letter ("ExhaustiveKeySearch") and where letters and digits meet ("T9Code").
    /// </summary>
    private static bool IsWordStart(string original, string folded, int j)
    {
        if (j == 0) return true;
        char before = folded[j - 1], c = folded[j];
        if (!char.IsLetterOrDigit(before)) return true;
        if (char.IsDigit(before) != char.IsDigit(c)) return true;
        // the case is taken from the original text (Fold keeps the length for the texts used here)
        return j < original.Length && char.IsUpper(original[j]) && char.IsLower(original[j - 1]);
    }

    /// <summary>Lower case without accents, one character per character of the text where possible.</summary>
    private static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c < 128)
            {
                sb.Append(char.ToLowerInvariant(c));
                continue;
            }

            var d = c.ToString().Normalize(NormalizationForm.FormD);
            sb.Append(char.ToLowerInvariant(CharUnicodeInfo.GetUnicodeCategory(d[0]) == UnicodeCategory.NonSpacingMark ? c : d[0]));
        }

        return sb.ToString();
    }
}
