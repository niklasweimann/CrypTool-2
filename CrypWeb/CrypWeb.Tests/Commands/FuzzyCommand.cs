using CrypTool.Web.Core;

namespace CrypWeb.Tests;

/// <summary>Checks of <see cref="FuzzyMatch" />; with a query, prints the templates it finds, best first.</summary>
public static class FuzzyCommand
{
    public static bool Run(string root, string[] args)
    {
        if (args.Length > 2)
        {
            var query = string.Join(" ", args.Skip(2));
            var found = Directory.EnumerateFiles(root, "*.cwm", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
                .Select(t => (t, score: FuzzyMatch.Score(query, Path.GetFileNameWithoutExtension(t))))
                .Where(x => x.score != null).OrderByDescending(x => x.score).Take(15);
            foreach (var (t, score) in found) Console.WriteLine($"{score,4}  {t}");
            return true;
        }

        var ok = true;

        void Check(bool condition, string what)
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ") + what);
            ok &= condition;
        }

        Check(FuzzyMatch.Score("caesar", "Caesar") != null, "whole word");
        Check(FuzzyMatch.Score("CAESAR", "caesar") != null, "case is ignored");
        Check(FuzzyMatch.Score("t9", "T9Code") != null, "digits");
        Check(FuzzyMatch.Score("cana", "Caesar_Analysis_Using-character-frequencies") != null, "letters in order with gaps");
        Check(FuzzyMatch.Score("caesar analysis", "Caesar_Analysis_Using-character-frequencies") != null, "spaces in the query");
        Check(FuzzyMatch.Score("vigenere", "Vigenère") != null && FuzzyMatch.Score("vigenère", "Vigenere") != null, "accents are ignored");
        Check(FuzzyMatch.Score("aesc", "Caesar") == null, "letters out of order do not match");
        Check(FuzzyMatch.Score("caesarx", "Caesar") == null, "a letter that is missing");
        Check(FuzzyMatch.Score("", "anything") == 0, "an empty query matches everything");
        Check(FuzzyMatch.Score("caesar", "Caesar") > FuzzyMatch.Score("caesar", "Caesar_ExhaustiveKeySearch"), "the shorter text first when the rest is equal");
        Check(FuzzyMatch.Score("caesar", "Caesar") > FuzzyMatch.Score("caesar", "CryptAnalysisEnigmaSARtest"), "letters together beat scattered letters");
        Check(FuzzyMatch.Score("eks", "Caesar_ExhaustiveKeySearch") > FuzzyMatch.Score("eks", "Geeks"), "word starts beat letters inside a word");
        Check(FuzzyMatch.Score("aes", "AES") > FuzzyMatch.Score("aes", "Caesar"), "start of the text beats the middle");
        var names = new[] { "AES_Analyzer_Entropy", "Caesar_ExhaustiveKeySearch", "Caesar", "CapitalLettersBinarySteg" };
        var ranked = FuzzyMatch.Rank(names, "caesar", n => new[] { n }).ToList();
        Check(ranked.SequenceEqual(new[] { "Caesar", "Caesar_ExhaustiveKeySearch" }), "Rank: best first, scattered matches left out");
        Check(FuzzyMatch.Rank(names, " ", n => new[] { n }).SequenceEqual(names), "Rank: an empty query keeps all in their order");
        return ok;
    }
}
