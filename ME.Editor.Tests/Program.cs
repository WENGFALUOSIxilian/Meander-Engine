using ME01A1.Controls;

internal static class Program
{
    private static int _passes;
    private static void Equal<T>(T actual, T expected, string label)
    {
        if (!EqualityComparer<T>.Default.Equals(actual, expected))
            throw new Exception($"{label}: expected {expected}, got {actual}");
    }

    private static void Tokens(string input, params (string text, MgsTokenKind kind)[] expected)
    {
        var actual = MgsLexing.Tokenize(input);
        Equal(actual.Count, expected.Length, input);
        int end = 0;
        for (int i = 0; i < actual.Count; i++)
        {
            var t = actual[i];
            Equal(t.Start >= end, true, "non-overlapping ordered token");
            Equal(input.Substring(t.Start, t.Length), expected[i].text, input);
            Equal(t.Kind, expected[i].kind, input);
            end = t.Start + t.Length;
        }
        Console.WriteLine($"PASS tokens: {input}"); _passes++;
    }

    private static void Range(string s, int start, int count, (int,int) expected)
    {
        Equal(MgsLexing.AffectedLines(s.Length,start,count,i=>s[i]), expected,"affected lines");
        Console.WriteLine($"PASS affected range {start},{count}: {expected}"); _passes++;
    }

    private static void Main()
    {
        Tokens("label P1", ("label", MgsTokenKind.Flow), ("P1", MgsTokenKind.Node));
        Tokens("  jump end", ("jump", MgsTokenKind.Flow), ("end", MgsTokenKind.Node));
        Tokens("number 日期 = 2026", ("number", MgsTokenKind.Instruction), ("日期", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("2026", MgsTokenKind.Number));
        Tokens("number date_2= -1.5", ("number", MgsTokenKind.Instruction), ("date_2", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("-1.5", MgsTokenKind.Number));
        Tokens("number 日期 2026", ("number", MgsTokenKind.Instruction), ("日期", MgsTokenKind.Variable)); // old grammar: value not highlighted
        Tokens("number 2date = 2026", ("number", MgsTokenKind.Instruction));
        Tokens("number 日期 = abc", ("number", MgsTokenKind.Instruction), ("日期", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator));
        Tokens("txt 今天是{日期}年", ("txt", MgsTokenKind.Instruction), ("今天是", MgsTokenKind.Narrative), ("{日期}", MgsTokenKind.Reference), ("年", MgsTokenKind.Narrative));
        Tokens("txt label jump choose number 2026 = ->", ("txt", MgsTokenKind.Instruction), ("label jump choose number 2026 = ->", MgsTokenKind.Narrative));
        Tokens("txt {date_1}{日期}!", ("txt", MgsTokenKind.Instruction), ("{date_1}", MgsTokenKind.Reference), ("{日期}", MgsTokenKind.Reference), ("!", MgsTokenKind.Narrative));
        Tokens("txt 未闭合{日期", ("txt", MgsTokenKind.Instruction), ("未闭合{日期", MgsTokenKind.Narrative));
        Tokens("txt {2026}", ("txt", MgsTokenKind.Instruction), ("{2026}", MgsTokenKind.Narrative));
        Tokens("choose 继续->P2", ("choose", MgsTokenKind.Flow), ("继续", MgsTokenKind.Narrative), ("->", MgsTokenKind.Operator), ("P2", MgsTokenKind.Node));
        Tokens("choose label {日期} -> 节点", ("choose", MgsTokenKind.Flow), ("label ", MgsTokenKind.Narrative), ("{日期}", MgsTokenKind.Reference), (" ", MgsTokenKind.Narrative), ("->", MgsTokenKind.Operator), ("节点", MgsTokenKind.Node));
        Tokens("choose 继续", ("choose", MgsTokenKind.Flow), ("继续", MgsTokenKind.Narrative));
        Tokens("label P1\r", ("label", MgsTokenKind.Flow), ("P1", MgsTokenKind.Node));
        Tokens("labelled P1"); Tokens("other label P1"); Tokens("LABEL P1"); Tokens("txt", ("txt", MgsTokenKind.Instruction)); Tokens("");
        Range("a\nb\nc",2,1,(2,4));
        Range("a\nb\nc",1,1,(0,4));
        Range("ab\nc",1,0,(0,3));
        Range("a\n",2,0,(2,2));
        Range("a\n\nb",2,0,(2,3));
        Range("",0,0,(0,0));
        Range("a\nb\nc",0,5,(0,5));
        Console.WriteLine($"SUMMARY: {_passes} passed; 0 failed (pure host editor lexical/range tests)");
    }
}
