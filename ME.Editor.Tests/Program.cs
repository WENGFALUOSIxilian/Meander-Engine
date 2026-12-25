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

    private static void Complete(string line, int caret, int start, int length, params string[] expected)
    {
        var actual = MgsCompletionProvider.Complete(line, caret);
        if (expected.Length == 0) Equal(actual is null, true, line + " no completion");
        else
        {
            Equal(actual is not null, true, line);
            Equal(actual!.Start,start,line + " replacement start");
            Equal(actual.Length,length,line + " replacement length");
            Equal(string.Join(",",actual.Items.Select(x=>x.Keyword)), string.Join(",",expected),line + " candidates/order");
            Equal(actual.Items.All(x=>x.Description.Length > 0),true,"description");
        }
        Console.WriteLine($"PASS completion: {line} @{caret}"); _passes++;
    }
    private static void CompletionTests()
    {
        foreach (var keyword in new[]{"int","string","var","Label","txt","if","else","end"})
        {
            for (int i=1;i<=keyword.Length;i++)
            {
                string prefix=keyword[..i];
                string[] expected = prefix=="i" ? ["if","int"] : prefix=="e" ? ["else","end"] : [keyword];
                Complete(prefix,i,0,i,expected);
            }
        }
        Complete("label",5,0,0); Complete("INT",3,0,0); Complete("Choose",6,0,0);
        Complete("Button",6,0,0); Complete("num",3,0,0); Complete("jump",4,0,0);
        Complete("xyz",3,0,0); Complete("i",0,0,0);
        Complete("a+strXYZ=b",5,2,6,"string");
        Complete("  LaABC",4,2,5,"Label");
        Complete("int",2,0,3,"int");
        Complete("string a = \"if\"",14,0,0);
        Complete("string a = \"if",14,0,0);
        Complete("// int",6,0,0); Complete("txt int",7,0,0);
        Complete("txt {int}",8,0,0); Complete("txt {in",7,0,0);
        Complete("txt hi } el",11,9,2,"else");
        Complete("txt  ",5,0,0); Complete("中文i",3,0,0);
        Complete("a e",3,2,1,"else","end");
    }
    private static void Performance()
    {
        foreach(int rows in new[]{100,500,1000})
        {
            string source=string.Join("\n",Enumerable.Range(0,rows).Select(i=>$"int 变量{i} = {i} // text"));
            string line="int 变量 = 123 // text";
            _=MgsLexing.Tokenize(source); _=MgsCompletionProvider.Complete("  in",4);
            Measure(rows,"initial lexer+roles",5,()=>MgsLexing.Tokenize(source));
            Measure(rows,"local line lexer+roles",1000,()=>MgsLexing.Tokenize(line));
            Measure(rows,"completion",1000,()=>MgsCompletionProvider.Complete("  in",4));
        }
    }
    private static void Measure(int rows,string label,int repeats,Func<object?> action)
    {
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<repeats;i++) _=action();
        watch.Stop();
        Console.WriteLine($"MEASURE {rows} rows {label}: {watch.Elapsed.TotalMilliseconds/repeats:F4} ms/op; {(GC.GetAllocatedBytesForCurrentThread()-bytes)/repeats} managed bytes/op; n={repeats}");
    }

    private static void Main()
    {
        Tokens("Label P1", ("Label", MgsTokenKind.Flow), ("P1", MgsTokenKind.Node));
        Tokens("  end", ("end", MgsTokenKind.Flow));
        Tokens("int 日期 = 2026", ("int", MgsTokenKind.Instruction), ("日期", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("2026", MgsTokenKind.Number));
        Tokens("int date_2= -1", ("int", MgsTokenKind.Instruction), ("date_2", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("-", MgsTokenKind.Operator), ("1", MgsTokenKind.Number));
        Tokens("number 日期 2026", ("number", MgsTokenKind.Variable), ("日期", MgsTokenKind.Variable), ("2026", MgsTokenKind.Number));
        Tokens("int 2date = 2026", ("int", MgsTokenKind.Instruction), ("2", MgsTokenKind.Number), ("date", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("2026", MgsTokenKind.Number));
        Tokens("int 日期 = abc", ("int", MgsTokenKind.Instruction), ("日期", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("abc", MgsTokenKind.Variable));
        Tokens("txt 今天是{日期}年", ("txt", MgsTokenKind.Instruction), ("今天是", MgsTokenKind.Narrative), ("{日期}", MgsTokenKind.Reference), ("年", MgsTokenKind.Narrative));
        Tokens("txt label jump choose number 2026 = ->", ("txt", MgsTokenKind.Instruction), ("label jump choose number 2026 = ->", MgsTokenKind.Narrative));
        Tokens("txt {date_1}{日期}!", ("txt", MgsTokenKind.Instruction), ("{date_1}", MgsTokenKind.Reference), ("{日期}", MgsTokenKind.Reference), ("!", MgsTokenKind.Narrative));
        Tokens("txt 未闭合{日期", ("txt", MgsTokenKind.Instruction), ("未闭合", MgsTokenKind.Narrative));
        Tokens("txt {2026}", ("txt", MgsTokenKind.Instruction));
        Tokens("choose 继续->P2", ("choose", MgsTokenKind.Variable), ("继续", MgsTokenKind.Variable), ("-", MgsTokenKind.Operator), (">", MgsTokenKind.Operator), ("P2", MgsTokenKind.Variable));
        Tokens("Choose Button");
        Tokens("jump 继续", ("jump", MgsTokenKind.Variable), ("继续", MgsTokenKind.Variable));
        Tokens("Label P1\r", ("Label", MgsTokenKind.Flow), ("P1", MgsTokenKind.Node));
        Tokens("labelled P1", ("labelled", MgsTokenKind.Variable), ("P1", MgsTokenKind.Variable));
        Tokens("other label P1", ("other", MgsTokenKind.Variable), ("label", MgsTokenKind.Variable), ("P1", MgsTokenKind.Variable));
        Tokens("LABEL P1", ("LABEL", MgsTokenKind.Variable), ("P1", MgsTokenKind.Variable));
        Tokens("txt", ("txt", MgsTokenKind.Instruction)); Tokens("");
        Tokens("string 文本 = \"if \\\"Label\\\" // var\" // end", ("string", MgsTokenKind.Instruction), ("文本", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("\"if \\\"Label\\\" // var\"", MgsTokenKind.Narrative), ("// end", MgsTokenKind.Comment));
        Tokens("var 变量 = 2", ("var", MgsTokenKind.Instruction), ("变量", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("2", MgsTokenKind.Number));
        Tokens("if (a != 0) { else end }", ("if", MgsTokenKind.Flow), ("(", MgsTokenKind.Operator), ("a", MgsTokenKind.Variable), ("!=", MgsTokenKind.Operator), ("0", MgsTokenKind.Number), (")", MgsTokenKind.Operator), ("{", MgsTokenKind.Operator), ("else", MgsTokenKind.Flow), ("end", MgsTokenKind.Flow), ("}", MgsTokenKind.Operator));
        Tokens("txt if // Label {中文} endif } else", ("txt", MgsTokenKind.Instruction), ("if // Label ", MgsTokenKind.Narrative), ("{中文}", MgsTokenKind.Reference), (" endif ", MgsTokenKind.Narrative), ("}", MgsTokenKind.Operator), ("else", MgsTokenKind.Flow));
        Tokens("string x = \"unfinished if", ("string", MgsTokenKind.Instruction), ("x", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("\"unfinished if", MgsTokenKind.Narrative));
        Tokens("Label 𐐀名\r\nint _a1=3\n@ // Label", ("Label", MgsTokenKind.Flow), ("𐐀名", MgsTokenKind.Node), ("int", MgsTokenKind.Instruction), ("_a1", MgsTokenKind.Variable), ("=", MgsTokenKind.Operator), ("3", MgsTokenKind.Number), ("// Label", MgsTokenKind.Comment));
        string[] ops = ["+", "-", "*", "/", "%", "=", "+=", "-=", "*=", "/=", "%=", "++", "--", "==", "!=", ">", "<", ">=", "<=", "&&", "||", "!"];
        Tokens(string.Join(" ", ops), ops.Select(op => (op, MgsTokenKind.Operator)).ToArray());
        Tokens("a+++--b>=c", ("a", MgsTokenKind.Variable), ("++", MgsTokenKind.Operator), ("+", MgsTokenKind.Operator), ("--", MgsTokenKind.Operator), ("b", MgsTokenKind.Variable), (">=", MgsTokenKind.Operator), ("c", MgsTokenKind.Variable));
        Range("a\nb\nc",2,1,(2,4));
        Range("a\nb\nc",1,1,(0,4));
        Range("ab\nc",1,0,(0,3));
        Range("a\n",2,0,(2,2));
        Range("a\n\nb",2,0,(2,3));
        Range("",0,0,(0,0));
        Range("a\nb\nc",0,5,(0,5));
        Range("a\rb\r\nc",2,1,(2,4));
        Range("a\r\nb",3,0,(3,4));
        CompletionTests();
        Performance();
        Console.WriteLine($"SUMMARY: {_passes} passed; 0 failed (pure host editor lexical/range tests)");
    }
}
