using System.Text;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Similarity;

/// <summary>Kodning normallashtirilgan tokeni va u turgan qator (1 dan boshlanadi).</summary>
public readonly record struct CodeToken(string Value, int Line);

/// <summary>Barmoq izi: k-gram xeshi va u boshlangan/tugagan qatorlar.</summary>
public readonly record struct Fingerprint(ulong Hash, int StartLine, int EndLine);

/// <summary>
/// Kod o'xshashligini aniqlash uchun barmoq izlari (MOSS uslubidagi "winnowing" algoritmi).
/// <list type="number">
/// <item>Izohlar va bo'shliqlar olib tashlanadi.</item>
/// <item>O'zgaruvchi/funksiya nomlari <c>I</c>, sonlar <c>N</c>, satrlar <c>S</c> bilan almashtiriladi
/// (nomlarni o'zgartirish o'xshashlikni yashirmaydi). Kalit so'zlar va operatorlar saqlanadi.</item>
/// <item>Ketma-ket <see cref="K"/> ta tokendan xesh olinadi va har <see cref="Window"/> ta xesh oynasidan eng kichigi tanlanadi.</item>
/// </list>
/// Natija faqat o'qituvchi uchun signal: o'xshashlik ko'chirilganlikni isbotlamaydi.
/// </summary>
public static class CodeFingerprint
{
    /// <summary>k-gram uzunligi (tokenlarda).</summary>
    public const int K = 5;
    /// <summary>Winnowing oynasi.</summary>
    public const int Window = 4;
    /// <summary>Bundan kam tokenli kod solishtirilmaydi: juda qisqa yechimlar tabiiy ravishda bir xil bo'ladi.</summary>
    public const int MinTokens = 15;

    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        // umumiy
        "if", "else", "elif", "for", "while", "do", "return", "break", "continue", "switch", "case", "default", "try", "catch",
        "except", "finally", "throw", "raise", "new", "class", "def", "function", "lambda", "import", "from", "using", "in",
        "is", "not", "and", "or", "true", "false", "True", "False", "None", "null", "nullptr", "void", "int", "long", "double",
        "float", "char", "string", "bool", "boolean", "var", "let", "const", "static", "public", "private", "protected",
        "print", "input", "range", "len", "yield", "with", "pass", "global", "struct", "include", "namespace", "std",
        "cin", "cout", "endl", "Console", "WriteLine", "ReadLine", "System", "Scanner", "foreach", "of", "this", "self",
        // pascal
        "begin", "end", "then", "program", "procedure", "readln", "writeln", "integer", "to", "downto", "repeat", "until",
        "div", "mod", "array"
    };

    public static IReadOnlyList<CodeToken> Tokenize(string source, ProgrammingLanguage language)
    {
        var tokens = new List<CodeToken>();
        var line = 1;
        var i = 0;
        var hashComments = language == ProgrammingLanguage.Python;
        var pascal = language == ProgrammingLanguage.Pascal;

        while (i < source.Length)
        {
            var c = source[i];
            if (c == '\n')
            {
                line++;
                i++;
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // Izohlar
            if (hashComments && c == '#' || !hashComments && c == '/' && Peek(source, i + 1) == '/')
            {
                while (i < source.Length && source[i] != '\n') i++;
                continue;
            }

            if (!hashComments && !pascal && c == '/' && Peek(source, i + 1) == '*')
            {
                i = SkipBlock(source, i + 2, "*/", ref line);
                continue;
            }

            if (pascal && c == '{')
            {
                i = SkipBlock(source, i + 1, "}", ref line);
                continue;
            }

            if (pascal && c == '(' && Peek(source, i + 1) == '*')
            {
                i = SkipBlock(source, i + 2, "*)", ref line);
                continue;
            }

            if (c is '"' or '\'' or '`')
            {
                var startLine = line;
                var quote = c;
                var triple = hashComments && Peek(source, i + 1) == quote && Peek(source, i + 2) == quote;
                i += triple ? 3 : 1;
                while (i < source.Length)
                {
                    if (source[i] == '\\' && !pascal)
                    {
                        i += 2;
                        continue;
                    }

                    if (source[i] == '\n')
                    {
                        line++;
                        if (!triple && quote != '`') break; // yopilmagan satr
                    }

                    if (source[i] == quote && (!triple || Peek(source, i + 1) == quote && Peek(source, i + 2) == quote))
                    {
                        i += triple ? 3 : 1;
                        break;
                    }

                    i++;
                }

                tokens.Add(new CodeToken("S", startLine));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                var word = source[start..i];
                var normalized = pascal ? word.ToLowerInvariant() : word;
                tokens.Add(new CodeToken(Keywords.Contains(normalized) ? normalized : "I", line));
                continue;
            }

            if (char.IsDigit(c))
            {
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '.' || source[i] == '_')) i++;
                tokens.Add(new CodeToken("N", line));
                continue;
            }

            tokens.Add(new CodeToken(c.ToString(), line));
            i++;
        }

        return tokens;
    }

    /// <summary>Winnowing: har bir oynadagi eng kichik k-gram xeshi (teng bo'lsa, eng o'ngdagisi).</summary>
    public static IReadOnlyList<Fingerprint> Fingerprints(IReadOnlyList<CodeToken> tokens)
    {
        if (tokens.Count < K)
        {
            return [];
        }

        var grams = new Fingerprint[tokens.Count - K + 1];
        for (var i = 0; i < grams.Length; i++)
        {
            var hash = 14695981039346656037UL; // FNV-1a
            for (var j = i; j < i + K; j++)
            {
                foreach (var b in Encoding.UTF8.GetBytes(tokens[j].Value))
                {
                    hash = (hash ^ b) * 1099511628211UL;
                }

                hash = (hash ^ 0xFF) * 1099511628211UL; // tokenlar ajratgichi
            }

            grams[i] = new Fingerprint(hash, tokens[i].Line, tokens[i + K - 1].Line);
        }

        if (grams.Length <= Window)
        {
            var min = grams.Select((g, idx) => (g, idx)).OrderBy(x => x.g.Hash).ThenByDescending(x => x.idx).First().g;
            return [min];
        }

        var selected = new List<Fingerprint>();
        var lastIndex = -1;
        for (var start = 0; start + Window <= grams.Length; start++)
        {
            var minIndex = start;
            for (var j = start; j < start + Window; j++)
            {
                if (grams[j].Hash <= grams[minIndex].Hash) minIndex = j;
            }

            if (minIndex != lastIndex)
            {
                selected.Add(grams[minIndex]);
                lastIndex = minIndex;
            }
        }

        return selected;
    }

    /// <summary>Jaccard o'xshashligi (0..1): umumiy barmoq izlari / barcha barmoq izlari.</summary>
    public static double Similarity(IReadOnlyCollection<ulong> a, IReadOnlyCollection<ulong> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var setA = a as HashSet<ulong> ?? a.ToHashSet();
        var common = b.Count(setA.Contains);
        var union = setA.Count + b.Count - common;
        return union == 0 ? 0 : (double)common / union;
    }

    /// <summary>Umumiy barmoq izlari joylashgan qatorlar, birlashtirilgan oraliqlar ko'rinishida.</summary>
    public static IReadOnlyList<(int Start, int End)> MatchedLines(IReadOnlyList<Fingerprint> mine, IReadOnlySet<ulong> common)
    {
        var ranges = mine.Where(f => common.Contains(f.Hash))
            .Select(f => (Start: f.StartLine, End: f.EndLine))
            .OrderBy(r => r.Start).ThenBy(r => r.End)
            .ToList();
        var merged = new List<(int Start, int End)>();
        foreach (var r in ranges)
        {
            if (merged.Count > 0 && r.Start <= merged[^1].End + 1)
            {
                merged[^1] = (merged[^1].Start, Math.Max(merged[^1].End, r.End));
            }
            else
            {
                merged.Add(r);
            }
        }

        return merged;
    }

    private static char Peek(string s, int i) => i < s.Length ? s[i] : '\0';

    private static int SkipBlock(string source, int i, string end, ref int line)
    {
        while (i < source.Length && string.CompareOrdinal(source, i, end, 0, end.Length) != 0)
        {
            if (source[i] == '\n') line++;
            i++;
        }

        return Math.Min(source.Length, i + end.Length);
    }
}
