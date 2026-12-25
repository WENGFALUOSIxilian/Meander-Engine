using System.Diagnostics;
using ME.Mgs.Compiler;

namespace ME.Mgs.Compiler.Tests;

internal static partial class Program
{
    private static int _passed, _failed;
    private static int Main()
    {
        Run("空文件 EOF", () =>
        {
            var tree = Good("");
            Equal(0, tree.Root.Members.Count);
            Equal(TokenKind.Eof, tree.Tokens.Single().Kind);
            Equal(new SourceSpan(0, 0), tree.Root.Span);
        });
        Run("仅注释与空白", () =>
        {
            var tree = Good("  // Label fake {\r\n\t// txt 不是语句\n\n");
            Equal(0, tree.Root.Members.Count);
            Equal(2, tree.Tokens.Count(t => t.Kind == TokenKind.Comment));
        });
        Run("LF CRLF CR 与 UTF-16 定位", () =>
        {
            var source = new SourceText("甲😀\r\n乙\n丙\r", "test.mgs");
            Equal(4, source.LineCount);
            Equal(new SourceLocation(1, 4), source.GetLocation(3));
            Equal(new SourceLocation(2, 1), source.GetLocation(5));
            Equal(7, source.GetLineStart(3));
            Equal(new SourceLocation(4, 1), source.GetLocation(source.Length));
        });
        Run("Unicode 中文及补充平面标识符", () =>
        {
            var tree = Good("int 金币 = 100\nstring 玩家𠀀_名 = \"玩家😀\"\nLabel 剧情_一 {\n txt 欢迎{玩家𠀀_名}\n}");
            Equal("金币", Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Name.Lexeme);
            Equal("玩家𠀀_名", Node<VariableDeclarationSyntax>(tree.Root.Members[1]).Name.Lexeme);
            var label = Node<LabelDeclarationSyntax>(tree.Root.Members[2]);
            Equal("剧情_一", label.Name.Lexeme);
            Equal("玩家𠀀_名", Node<InterpolationSyntax>(Node<TextStatementSyntax>(label.Body.Statements[0]).Parts[1]).Name);
        });
        Run("MGS 22 运算符及括号最长匹配", () =>
        {
            var result = Lexer.Lex(new SourceText("+ - * / % = += -= *= /= %= ++ -- == != > < >= <= && || ! ( )"));
            Equal(0, result.Diagnostics.Count);
            Equal(25, result.Tokens.Count);
            var actual = result.Tokens.Take(22).Select(t => t.Kind).ToArray();
            Equal(22, actual.Distinct().Count());
            Sequence(new[] { TokenKind.Plus, TokenKind.Minus, TokenKind.Star, TokenKind.Slash, TokenKind.Percent,
                TokenKind.Assign, TokenKind.PlusAssign, TokenKind.MinusAssign, TokenKind.StarAssign, TokenKind.SlashAssign,
                TokenKind.PercentAssign, TokenKind.PlusPlus, TokenKind.MinusMinus, TokenKind.EqualEqual, TokenKind.BangEqual,
                TokenKind.Greater, TokenKind.Less, TokenKind.GreaterEqual, TokenKind.LessEqual, TokenKind.AndAnd,
                TokenKind.OrOr, TokenKind.Bang }, actual);
        });
        Run("紧邻运算符与关键字边界", () =>
        {
            var result = Lexer.Lex(new SourceText("a+++=b--!=c&&d||!e intx Label名 txtName"));
            Equal(0, result.Diagnostics.Count);
            Sequence(new[] { TokenKind.Identifier, TokenKind.PlusPlus, TokenKind.PlusAssign, TokenKind.Identifier,
                TokenKind.MinusMinus, TokenKind.BangEqual, TokenKind.Identifier, TokenKind.AndAnd, TokenKind.Identifier,
                TokenKind.OrOr, TokenKind.Bang, TokenKind.Identifier, TokenKind.Identifier, TokenKind.Identifier,
                TokenKind.Identifier, TokenKind.Eof }, result.Tokens.Select(t => t.Kind));
        });
        Run("字符串内 // 关键字 运算符 大括号", () =>
        {
            var tree = Good("string 文本 = \"if { Label // += == end }\" // 真注释\n");
            var token = Node<LiteralExpressionSyntax>(Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Initializer).Literal;
            Equal("if { Label // += == end }", token.Value);
            Equal(1, tree.Tokens.Count(t => t.Kind == TokenKind.Comment));
            Equal(0, tree.Tokens.Count(t => t.Kind == TokenKind.IfKeyword));
        });
        Run("基础字符串转义", () =>
        {
            var tree = Good("""string s = "a\\b\"c\n\r\t\0\u4E2D" """.Trim());
            Equal("a\\b\"c\n\r\t\0中", Node<LiteralExpressionSyntax>(
                Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Initializer).Literal.Value);
        });
        Run("非法转义与未闭合字符串", () =>
        {
            var tree = Bad("string x = \"abc\\q\nint y = 10\nstring z = \"\\u12\"\nLabel Main {}");
            Has(tree, DiagnosticCode.InvalidEscape);
            Has(tree, DiagnosticCode.UnterminatedString);
            True(tree.Root.Members.OfType<VariableDeclarationSyntax>().Any(v => v.Name.Lexeme == "y"));
            True(tree.Root.Members.OfType<LabelDeclarationSyntax>().Any());
        });
        Run("非法字符与准确行列", () =>
        {
            var tree = Bad("Label Main {\r\n  @😀\r\n}", "测试.mgs");
            var diagnostic = tree.Diagnostics.First(d => d.Code == DiagnosticCode.InvalidCharacter);
            Equal("测试.mgs", diagnostic.FilePath);
            Equal(2, diagnostic.Line); Equal(3, diagnostic.Column);
            Equal("@", tree.Source.Slice(diagnostic.Span));
            True(tree.Diagnostics.Any(d => d.Code == DiagnosticCode.InvalidCharacter && d.Span.Length == 2));
        });
        Run("txt 原文 不误识别代码及两个插值", () =>
        {
            var tree = Good("Label Main {\n txt if // Label ++ {日期} 年 {name}  \n end\n}");
            var statement = Node<TextStatementSyntax>(Label(tree).Body.Statements[0]);
            var parts = statement.Parts;
            Equal(5, parts.Count);
            Equal("if // Label ++ ", Node<LiteralTextSyntax>(parts[0]).Text.Lexeme);
            Equal("日期", Node<InterpolationSyntax>(parts[1]).Name);
            Equal(" 年 ", Node<LiteralTextSyntax>(parts[2]).Text.Lexeme);
            Equal("name", Node<InterpolationSyntax>(parts[3]).Name);
            Equal("  ", Node<LiteralTextSyntax>(parts[4]).Text.Lexeme);
            Equal(0, tree.Tokens.Count(t => t.Kind == TokenKind.IfKeyword || t.Kind == TokenKind.Comment));
        });
        Run("txt 同行闭合块与换行隔离", () =>
        {
            var tree = Good("Label 一 { txt Hello{玩家} }\nLabel 二 { end }");
            Equal(2, tree.Root.Members.Count);
            var parts = Node<TextStatementSyntax>(Label(tree).Body.Statements[0]).Parts;
            Equal(3, parts.Count);
            Equal(" ", Node<LiteralTextSyntax>(parts[2]).Text.Lexeme); // original trailing space preserved
            Equal(TokenKind.CloseBrace, Label(tree).Body.CloseBrace.Kind);
        });
        Run("txt 不合法插值和后续恢复", () =>
        {
            var tree = Bad("Label Main {\n txt {a+1} {} {未闭合\n txt 正常\n end\n}");
            Equal(3, tree.Diagnostics.Count(d => d.Code == DiagnosticCode.InvalidInterpolation));
            Equal(3, Label(tree).Body.Statements.Count);
            True(Label(tree).Body.Statements[2] is EndStatementSyntax);
        });
        Run("类型声明 AST 与原始超界整数", () =>
        {
            var tree = Good("int a = 2147483648\nstring b = \"Hello\"\nvar c = 10\nvar pending\nLabel Main {}");
            Equal(TokenKind.IntKeyword, Node<VariableDeclarationSyntax>(tree.Root.Members[0]).TypeKeyword.Kind);
            Equal("2147483648", Node<LiteralExpressionSyntax>(Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Initializer).Literal.Lexeme);
            Equal(TokenKind.StringKeyword, Node<VariableDeclarationSyntax>(tree.Root.Members[1]).TypeKeyword.Kind);
            Equal(TokenKind.VarKeyword, Node<VariableDeclarationSyntax>(tree.Root.Members[2]).TypeKeyword.Kind);
            True(Node<VariableDeclarationSyntax>(tree.Root.Members[3]).Initializer is null); // semantic stage
        });
        Run("算术优先级 2+3*4 AST", () =>
        {
            var plus = Node<BinaryExpressionSyntax>(Expr("2+3*4"));
            Equal(TokenKind.Plus, plus.Operator.Kind);
            Equal(TokenKind.Star, Node<BinaryExpressionSyntax>(plus.Right).Operator.Kind);
        });
        Run("括号改变优先级 (2+3)*4 AST", () =>
        {
            var star = Node<BinaryExpressionSyntax>(Expr("(2+3)*4"));
            Equal(TokenKind.Star, star.Operator.Kind);
            Equal(TokenKind.Plus, Node<BinaryExpressionSyntax>(Node<ParenthesizedExpressionSyntax>(star.Left).Expression).Operator.Kind);
        });
        Run("除法取余同优先级左结合 AST", () =>
        {
            var mod = Node<BinaryExpressionSyntax>(Expr("7/2%1"));
            Equal(TokenKind.Percent, mod.Operator.Kind);
            Equal(TokenKind.Slash, Node<BinaryExpressionSyntax>(mod.Left).Operator.Kind);
        });
        Run("所有复合赋值 AST", () =>
        {
            foreach (var (word, kind) in new[] {
                ("=", TokenKind.Assign), ("+=", TokenKind.PlusAssign), ("-=", TokenKind.MinusAssign),
                ("*=", TokenKind.StarAssign), ("/=", TokenKind.SlashAssign), ("%=", TokenKind.PercentAssign) })
            {
                var node = Node<AssignmentExpressionSyntax>(Expr("变量" + word + "3"));
                Equal(kind, node.Operator.Kind); Equal("变量", Node<IdentifierExpressionSyntax>(node.Target).Name.Lexeme);
            }
        });
        Run("赋值右结合", () =>
        {
            var first = Node<AssignmentExpressionSyntax>(Expr("a=b=4"));
            True(first.Value is AssignmentExpressionSyntax);
        });
        Run("前后置自增自减与一元正负号", () =>
        {
            foreach (var item in new[] { ("++a", TokenKind.PlusPlus, false), ("--a", TokenKind.MinusMinus, false),
                ("a++", TokenKind.PlusPlus, true), ("a--", TokenKind.MinusMinus, true),
                ("+a", TokenKind.Plus, false), ("-a", TokenKind.Minus, false), ("!a", TokenKind.Bang, false) })
            {
                var unary = Node<UnaryExpressionSyntax>(Expr(item.Item1));
                Equal(item.Item2, unary.Operator.Kind); Equal(item.Item3, unary.IsPostfix);
            }
            var combo = Node<BinaryExpressionSyntax>(Expr("-a++*2"));
            var minus = Node<UnaryExpressionSyntax>(combo.Left);
            True(Node<UnaryExpressionSyntax>(minus.Operand).IsPostfix);
        });
        Run("所有比较运算 AST", () =>
        {
            foreach (var (word, kind) in new[] { ("==", TokenKind.EqualEqual), ("!=", TokenKind.BangEqual),
                (">", TokenKind.Greater), ("<", TokenKind.Less), (">=", TokenKind.GreaterEqual), ("<=", TokenKind.LessEqual) })
                Equal(kind, Node<BinaryExpressionSyntax>(Expr("a" + word + "b")).Operator.Kind);
        });
        Run("逻辑优先级及嵌套括号（未求值）", () =>
        {
            var or = Node<BinaryExpressionSyntax>(Expr("!((a+1)>b)&&c==d||e!=f"));
            Equal(TokenKind.OrOr, or.Operator.Kind);
            var and = Node<BinaryExpressionSyntax>(or.Left);
            Equal(TokenKind.AndAnd, and.Operator.Kind);
            Equal(TokenKind.Bang, Node<UnaryExpressionSyntax>(and.Left).Operator.Kind);
            Equal(TokenKind.EqualEqual, Node<BinaryExpressionSyntax>(and.Right).Operator.Kind);
            Equal(TokenKind.BangEqual, Node<BinaryExpressionSyntax>(or.Right).Operator.Kind);
        });
        Run("括号内跨行表达式", () =>
        {
            var paren = Node<ParenthesizedExpressionSyntax>(Expr("(2+\n 3*4\r\n)"));
            Equal(TokenKind.Plus, Node<BinaryExpressionSyntax>(paren.Expression).Operator.Kind);
        });
        Run("if else if else 与嵌套 AST", () =>
        {
            var tree = Good("Label Main\n{\n if (a>0) {\n  if (b!=0) { end }\n }\n else if (a==0) { txt 零 }\n else if (a<0) { txt 负 } else { end }\n}");
            var first = Node<IfStatementSyntax>(Label(tree).Body.Statements[0]);
            True(first.Then.Statements[0] is IfStatementSyntax);
            var second = Node<IfStatementSyntax>(first.Else);
            var third = Node<IfStatementSyntax>(second.Else);
            True(third.Else is BlockStatementSyntax);
        });
        Run("独立 if 与非固定 Main 入口", () =>
        {
            var tree = Good("Label 其他 {\n if (a==b) { end }\n if (c>d) { end }\n}");
            Equal(2, Label(tree).Body.Statements.Count);
            True(Node<IfStatementSyntax>(Label(tree).Body.Statements[0]).Else is null);
            Equal("其他", Label(tree).Name.Lexeme);
        });
        Run("Label 独立块及 end 语法不执行", () =>
        {
            var tree = Good("Label A {\n end\n txt 之后仍有 AST\n}\nLabel B { end }");
            Equal(2, tree.Root.Members.Count);
            Equal(2, Label(tree).Body.Statements.Count);
            True(Label(tree).Body.Statements[0] is EndStatementSyntax);
        });
        Run("用户商店脚本仅解析结构", () =>
        {
            var tree = Good("""
                string name = "玩家"
                int money = 100
                int price = 30
                var count = 0

                Label Main
                {
                    txt 欢迎进入商店，{name}
                    if (money >= price)
                    {
                        money -= price
                        count++
                        txt 购买成功
                        txt 剩余余额：{money}
                        txt 已购买数量：{count}
                    }
                    else
                    {
                        txt 余额不足
                    }
                    end
                }
                """);
            Equal(5, tree.Root.Members.Count);
            var body = Node<LabelDeclarationSyntax>(tree.Root.Members[4]).Body;
            Equal(3, body.Statements.Count);
            var branch = Node<IfStatementSyntax>(body.Statements[1]);
            Equal(5, branch.Then.Statements.Count);
            Equal(TokenKind.MinusAssign, Node<AssignmentExpressionSyntax>(Node<ExpressionStatementSyntax>(branch.Then.Statements[0]).Expression).Operator.Kind);
            True(branch.Else is BlockStatementSyntax);
        });
        Run("未实现 Choose/Button 明确诊断并恢复", () =>
        {
            var tree = Bad("Label Main {\n Choose\n {\n Button 组件 = P1\n }\n Button 组件2 = end\n end\n}");
            Equal(2, tree.Diagnostics.Count(d => d.Code == DiagnosticCode.UnsupportedConstruct));
            True(Label(tree).Body.Statements.Last() is EndStatementSyntax);
        });
        Run("旧 number/lowercase label 和未开放类型/运算符", () =>
        {
            foreach (string input in new[] { "number a = 1", "label Main {}", "float a = 1", "int a = 1.5",
                "int a = 1&2", "int a=1?2:3", "int a=1;","Label A {\n jump end\n}" })
                True(SyntaxTree.Parse(input).HasErrors, input);
        });
        Run("缺括号大括号与不完整输入", () =>
        {
            foreach (string input in new[] { "Label", "Label Main", "Label Main {", "Label A {\n if (a > ) { end",
                "int", "var a =", "Label A {\n if (a>0) end\n}", "Label M {\n a +\n}" })
                True(Bad(input).Diagnostics.Count > 0);
        });
        Run("缺失块右括号，下一 Label 恢复", () =>
        {
            var tree = Bad("Label A {\n txt 一\nLabel B { end }");
            Has(tree, DiagnosticCode.ExpectedToken);
            Equal(2, tree.Root.Members.OfType<LabelDeclarationSyntax>().Count());
            True(Label(tree).Body.CloseBrace.IsMissing);
        });
        Run("分离语义问题，A1 不冒充类型检查", () =>
        {
            // Syntactically valid, but intentionally NOT type checked at A1.
            var tree = Good("int a = \"Hello\"\nvar a\nLabel Main { if (a) { 1=2 }\n++\"x\"\n txt {未声明}\n}");
            True(!tree.HasErrors);
        });
        Run("错误位置及 AST 源范围", () =>
        {
            var tree = Good("int a = (2+3)*4\r\nLabel Main { end }","a.mgs");
            Equal("int a = (2+3)*4", tree.Source.Slice(tree.Root.Members[0].Span));
            Equal("(2+3)*4", tree.Source.Slice(Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Initializer!.Span));
            AssertInvariants(tree);
        });
        Run("深层括号、前缀、赋值及块保护", () =>
        {
            var cases = new[] { "int a=" + new string('(', 10000) + "1" + new string(')', 10000),
                "int a=" + new string('!', 10000) + "1",
                "Label Z {\n" + string.Concat(Enumerable.Repeat("a=", 10000)) + "1\n}",
                "Label Z {" + new string('{', 10000) + "end" + new string('}', 10001) };
            foreach (var input in cases) Has(Bad(input), DiagnosticCode.NestingLimit);
        });
        Run("2000 个 else-if 迭代解析", () =>
        {
            var tree = Good("Label L { if (a) {} " + string.Concat(Enumerable.Repeat("else if (a) {} ", 2000)) + "else {} }");
            StatementSyntax? node = Label(tree).Body.Statements[0]; int count = 0;
            while (node is IfStatementSyntax condition) { count++; node = condition.Else; }
            Equal(2001, count); True(node is BlockStatementSyntax);
        });
        Run("10000 左结合项不递归解析", () =>
        {
            var tree = Good("int a=1" + string.Concat(Enumerable.Repeat("+1", 10000)));
            ExpressionSyntax? expr = Node<VariableDeclarationSyntax>(tree.Root.Members[0]).Initializer;
            int count = 0;
            while (expr is BinaryExpressionSyntax binary) { count++; expr = binary.Left; }
            Equal(10000, count);
        });
        Run("固定随机种子 2000 个损坏或不完整文本不崩溃", () =>
        {
            var random = new Random(20261224);
            string[] words = ["{", "}", "(", ")", "\r\n", "\uD800", "\0", "int", "if", "Label ", "else", "txt ", "end ", "Choose ", "Button ", "a", "1", " + ", "\"", "\\q", "//", "😀", "{变量}", "@", " "];
            for (int i = 0; i < 2000; i++)
            {
                string text = string.Concat(Enumerable.Range(0, random.Next(0, 60)).Select(_ => words[random.Next(words.Length)]));
                AssertInvariants(SyntaxTree.Parse(text, "fuzz.mgs"));
            }
        });
        RunReviewRegressions();
        foreach (int lines in new[] { 100, 500, 1000 })
        {
            Run($"性能与稳定性 {lines} 行合法", () => Stress(lines, false));
            Run($"性能与稳定性 {lines} 行错误", () => Stress(lines, true));
        }
        Console.WriteLine($"SUMMARY: {_passed} passed; {_failed} failed (MGS A1 lexer/parser/AST; no execution)");
        return _failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action action)
    {
        try { action(); _passed++; Console.WriteLine("PASS " + name); }
        catch (Exception ex) { _failed++; Console.WriteLine("FAIL " + name + "\n" + ex); }
    }
    private static void True(bool value, string? message = null)
    {
        if (!value) throw new InvalidOperationException(message ?? "expected true");
    }
    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"expected {expected}; actual {actual}");
    }
    private static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        => True(expected.SequenceEqual(actual), "sequence mismatch: " + string.Join(",", actual));
    private static T Node<T>(object? value) where T : class
        => value as T ?? throw new InvalidOperationException($"expected {typeof(T).Name}, actual {value?.GetType().Name ?? "null"}");
    private static SyntaxTree Good(string text, string path = "")
    {
        var tree = SyntaxTree.Parse(text, path);
        True(!tree.HasErrors, string.Join("\n", tree.Diagnostics.Select(d => $"{d.Line}:{d.Column} {d.Code} {d.Message}")));
        AssertInvariants(tree); return tree;
    }
    private static SyntaxTree Bad(string text, string path = "")
    {
        var tree = SyntaxTree.Parse(text, path);
        True(tree.HasErrors, "expected error: " + text[..Math.Min(text.Length, 80)]);
        AssertInvariants(tree); return tree;
    }
    private static void Has(SyntaxTree tree, DiagnosticCode code)
        => True(tree.Diagnostics.Any(d => d.Code == code), $"expected diagnostic {code}");
    private static LabelDeclarationSyntax Label(SyntaxTree tree) => tree.Root.Members.OfType<LabelDeclarationSyntax>().First();
    private static ExpressionSyntax Expr(string expression)
        => Node<ExpressionStatementSyntax>(Label(Good("Label Main {\n " + expression + "\n}")).Body.Statements.Single()).Expression;

    private static void AssertInvariants(SyntaxTree tree)
    {
        int end = 0;
        foreach (var token in tree.Tokens)
        {
            True(token.Span.Start >= end && token.Span.End <= tree.Source.Length);
            Equal(token.Lexeme, tree.Source.Slice(token.Span));
            end = token.Span.End;
        }
        Equal(TokenKind.Eof, tree.Tokens.Last().Kind);
        Equal(tree.Source.Length, tree.Tokens.Last().Span.Start);
        // Traverse iteratively: even an intentionally long left-associated AST must be inspectable.
        var pending = new Stack<SyntaxNode>();
        pending.Push(tree.Root);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            True(node.Span.End <= tree.Source.Length, "AST span exceeds source");
            switch (node)
            {
                case CompilationUnitSyntax n: foreach (var m in n.Members) pending.Push(m); break;
                case LabelDeclarationSyntax n: pending.Push(n.Body); break;
                case BlockStatementSyntax n: foreach (var m in n.Statements) pending.Push(m); break;
                case VariableDeclarationSyntax n when n.Initializer is not null: pending.Push(n.Initializer); break;
                case ExpressionStatementSyntax n: pending.Push(n.Expression); break;
                case IfStatementSyntax n: pending.Push(n.Condition); pending.Push(n.Then); if (n.Else is not null) pending.Push(n.Else); break;
                case TextStatementSyntax n: foreach (var part in n.Parts) pending.Push(part); break;
                case ParenthesizedExpressionSyntax n: pending.Push(n.Expression); break;
                case UnaryExpressionSyntax n: pending.Push(n.Operand); break;
                case BinaryExpressionSyntax n: pending.Push(n.Left); pending.Push(n.Right); break;
                case AssignmentExpressionSyntax n: pending.Push(n.Target); pending.Push(n.Value); break;
            }
        }
        foreach (var diagnostic in tree.Diagnostics)
        {
            True(diagnostic.Span.End <= tree.Source.Length);
            var location = tree.Source.GetLocation(diagnostic.Span.Start);
            Equal(location.Line, diagnostic.Line); Equal(location.Column, diagnostic.Column);
            Equal(tree.Source.FilePath, diagnostic.FilePath);
        }
    }
    private static void Stress(int lineCount, bool invalid)
    {
        string text = "Label M {\n" + string.Concat(Enumerable.Range(0, lineCount - 2).Select(i =>
            invalid ? $" int a{i} = @\n" : $" int a{i} = (2+3)*4\n")) + "}";
        var src = new SourceText(text);
        Equal(lineCount, src.LineCount);
        // Separate scanner and parser timings using the same immutable token stream.
        // Warm up once, then report median of 5 measurements; allocation is per-thread.
        var lex = Lexer.Lex(src);
        _ = new Parser(src, lex.Tokens).Parse();
        var lexTimes = new double[5]; var parserTimes = new double[5];
        var lexAllocs = new long[5]; var parserAllocs = new long[5];
        for (int i = 0; i < 5; i++)
        {
            long begin = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();
            lex = Lexer.Lex(src);
            lexTimes[i] = watch.Elapsed.TotalMilliseconds;
            lexAllocs[i] = GC.GetAllocatedBytesForCurrentThread() - begin;
            watch.Restart(); begin = GC.GetAllocatedBytesForCurrentThread();
            var parsed = new Parser(src, lex.Tokens).Parse();
            parserTimes[i] = watch.Elapsed.TotalMilliseconds;
            parserAllocs[i] = GC.GetAllocatedBytesForCurrentThread() - begin;
            True(parsed.Root.Members.Count == 1);
        }
        Array.Sort(lexTimes); Array.Sort(parserTimes); Array.Sort(lexAllocs); Array.Sort(parserAllocs);
        var tree = SyntaxTree.Parse(src);
        Equal(invalid, tree.HasErrors); Equal(lineCount - 2, Label(tree).Body.Statements.Count);
        if (invalid) True(tree.Diagnostics.Count >= lineCount - 2); else Equal(0, tree.Diagnostics.Count);
        AssertInvariants(tree);
        Console.WriteLine($"METRIC lines={lineCount} invalid={invalid} tokens={lex.Tokens.Count} diagnostics={tree.Diagnostics.Count} lex_median_ms={lexTimes[2]:F3} lex_alloc_median_bytes={lexAllocs[2]} parser_median_ms={parserTimes[2]:F3} parser_alloc_median_bytes={parserAllocs[2]}");
    }
}
