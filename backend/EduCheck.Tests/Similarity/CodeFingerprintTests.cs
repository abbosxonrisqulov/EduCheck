using EduCheck.Application.Similarity;
using EduCheck.Domain.Enums;

namespace EduCheck.Tests.Similarity;

/// <summary>Kod o'xshashligi algoritmi (sof funksiyalar).</summary>
public sealed class CodeFingerprintTests
{
    private static double Compare(string a, string b, ProgrammingLanguage language = ProgrammingLanguage.Python)
    {
        var fa = CodeFingerprint.Fingerprints(CodeFingerprint.Tokenize(a, language)).Select(f => f.Hash).ToHashSet();
        var fb = CodeFingerprint.Fingerprints(CodeFingerprint.Tokenize(b, language)).Select(f => f.Hash).ToHashSet();
        return CodeFingerprint.Similarity(fa, fb);
    }

    [Fact]
    public void Tokenize_NormalizesNamesNumbersStringsAndDropsComments()
    {
        var tokens = CodeFingerprint.Tokenize("total = 42 # izoh\nprint(\"salom\", total)", ProgrammingLanguage.Python);
        Assert.Equal(["I", "=", "N", "print", "(", "S", ",", "I", ")"], tokens.Select(t => t.Value));
        Assert.Equal(2, tokens[^1].Line);
    }

    [Fact]
    public void Tokenize_HandlesCStyleAndPascalComments()
    {
        Assert.Equal(["int", "I", ";"],
            CodeFingerprint.Tokenize("/* blok\nizoh */ int x; // qator", ProgrammingLanguage.Cpp).Select(t => t.Value));
        Assert.Equal(["begin", "writeln", "(", "I", ")", ";", "end"],
            CodeFingerprint.Tokenize("BEGIN { izoh } WriteLn(x); (* yana *) end", ProgrammingLanguage.Pascal).Select(t => t.Value));
    }

    [Fact]
    public void RenamedCopy_IsIdentical_DifferentCodeIsNot()
    {
        const string a = "int main() { int n; cin >> n; long s = 0; for (int i = 1; i <= n; i++) { s += i * i; } cout << s; }";
        const string b = "int main() {\n  int count; cin >> count;\n  long acc = 0; // yig'indi\n  for (int k = 1; k <= count; k++) { acc += k * k; }\n  cout << acc;\n}";
        const string c = "int main() { string w; while (cin >> w) { if (w.size() > 3) cout << w << endl; } return 0; }";

        Assert.Equal(1.0, Compare(a, b, ProgrammingLanguage.Cpp), 3);
        Assert.True(Compare(a, c, ProgrammingLanguage.Cpp) < 0.3);
        Assert.Equal(0, Compare("", a, ProgrammingLanguage.Cpp));
    }

    [Fact]
    public void MatchedLines_MergesAdjacentRanges()
    {
        var prints = new List<Fingerprint> { new(1, 1, 2), new(2, 3, 4), new(3, 8, 9), new(4, 20, 21) };
        var ranges = CodeFingerprint.MatchedLines(prints, new HashSet<ulong> { 1, 2, 3 });
        Assert.Equal([(1, 4), (8, 9)], ranges);
    }
}
