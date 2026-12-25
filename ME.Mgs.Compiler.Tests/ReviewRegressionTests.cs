using ME.Mgs.Compiler;

namespace ME.Mgs.Compiler.Tests;

internal static partial class Program
{
    private static void RunReviewRegressions()
    {
        Run("BUG-001 原审核脚本 LF 保留 b 与 txt 的 AST", () => Bug001("\n"));
        Run("BUG-001 原审核脚本 CRLF 保留 b 与 txt 的 AST", () => Bug001("\r\n"));

        Run("BUG-001 完整操作数后缺右括号，后续声明/表达式恢复", () =>
        {
            var tree = Bad("Label Main {\n int a = (1 + 2\n b = 3\n int c = 4\n txt {c}\n}");
            var statements = Label(tree).Body.Statements;
            Equal(4, statements.Count);
            True(Node<ParenthesizedExpressionSyntax>(Node<VariableDeclarationSyntax>(statements[0]).Initializer).CloseParen.IsMissing);
            var assignment = Node<AssignmentExpressionSyntax>(Node<ExpressionStatementSyntax>(statements[1]).Expression);
            Equal("b", Node<IdentifierExpressionSyntax>(assignment.Target).Name.Lexeme);
            Equal("c", Node<VariableDeclarationSyntax>(statements[2]).Name.Lexeme);
            Equal("c", Node<InterpolationSyntax>(Node<TextStatementSyntax>(statements[3]).Parts.Single()).Name);
            True(tree.Diagnostics.All(d => d.Line <= 2), Describe(tree));
            Equal(1, tree.Diagnostics.Count);
        });

        Run("BUG-001 损坏括号不吞后续关键字语句", () =>
        {
            foreach (var (following, expectedType) in new (string, Type)[]
            {
                ("string 中文 = \"你好\"", typeof(VariableDeclarationSyntax)),
                ("var c = 3", typeof(VariableDeclarationSyntax)),
                ("txt hello", typeof(TextStatementSyntax)),
                ("end", typeof(EndStatementSyntax)),
                ("if (a > 0) {}", typeof(IfStatementSyntax))
            })
            {
                var tree = Bad("Label Main {\n int a = (1 +\n // 恢复边界前注释\n\n " + following + "\n}");
                var statements = Label(tree).Body.Statements;
                Equal(2, statements.Count);
                Equal(expectedType, statements[1].GetType());
                True(tree.Diagnostics.Count <= 2 && tree.Diagnostics.All(d => d.Line <= 2), Describe(tree));
            }
        });

        Run("BUG-001 条件缺操作数与括号，不吞下一声明", () =>
        {
            var tree = Bad("Label Main {\n if (1 +\n int b = 2\n txt {b}\n}");
            var statements = Label(tree).Body.Statements;
            Equal(3, statements.Count);
            var branch = Node<IfStatementSyntax>(statements[0]);
            True(branch.CloseParen.IsMissing && branch.Then.OpenBrace.IsMissing);
            Equal("b", Node<VariableDeclarationSyntax>(statements[1]).Name.Lexeme);
            True(statements[2] is TextStatementSyntax);
            // Missing operand, right paren, and then-block are distinct required syntax.
            True(tree.Diagnostics.Count <= 3, Describe(tree));
            True(tree.Diagnostics.All(d => d.Line <= 3), Describe(tree));
        });

        Run("BUG-001 保留合法跨行括号、运算、注释、前后缀及赋值", () =>
        {
            foreach (var expression in new[]
            {
                "(\n 1 +\n 2 *\n (3 +\n 4)\n)",
                "(1\n // 仍在括号中\n + 2\r\n)",
                "(a\n +=\n b)",
                "(\n -\n a\n ++\n)",
                "(a\n ==\n b\n &&\n !c\n)"
            })
            {
                var tree = Good("Label Main {\n int a = " + expression + "\n int b = 2\n txt {b}\n}");
                Equal(3, Label(tree).Body.Statements.Count);
                var result = Node<ParenthesizedExpressionSyntax>(Node<VariableDeclarationSyntax>(
                    Label(tree).Body.Statements[0]).Initializer);
                True(!result.CloseParen.IsMissing);
            }
            var condition = Good("Label Main {\n if (\n a >\n 0\n &&\n b != 2\n) { end }\n}");
            True(Label(condition).Body.Statements.Single() is IfStatementSyntax);
        });

        Run("RISK-001 左结合 10000 项：安全前序与后序遍历", () =>
        {
            const int operations = 10000;
            var tree = Good("int value=1" + string.Concat(Enumerable.Repeat("+1", operations)));
            var metrics = Traverse(tree.Root);
            Equal(operations * 2 + 3, metrics.Nodes);
            Equal(operations, metrics.Binary);
            Equal(operations + 1, metrics.Literals);
            Equal(operations + 3, metrics.Depth);
            Console.WriteLine($"AST_METRIC left_chain operations={operations} nodes={metrics.Nodes} depth={metrics.Depth} preorder/postorder=verified");
        });

        Run("RISK-001 长后置运算和 else-if：同一非递归遍历策略", () =>
        {
            var postfix = Good("int a=x" + string.Concat(Enumerable.Repeat("++", 10000)));
            var p = Traverse(postfix.Root);
            Equal(10000, p.Unary);
            Equal(10003, p.Depth);
            var conditional = Good("Label Main { if(a){} " + string.Concat(Enumerable.Repeat("else if(a){} ", 2000)) + "else{} }");
            var c = Traverse(conditional.Root);
            Equal(2001, c.Conditions);
            True(c.Depth > 2000);
            Console.WriteLine($"AST_METRIC postfix nodes={p.Nodes} depth={p.Depth}; elseif nodes={c.Nodes} depth={c.Depth}");
        });

        Run("RISK-002 精确递归边界：合法临界值及下一层拒绝", () =>
        {
            int max = Parser.MaxNesting;
            var cases = new (string Name, Func<int, string> Generate, int Legal)[]
            {
                ("parentheses", n => "int a=" + new string('(', n) + "1" + new string(')', n), max-1),
                ("prefix", n => "int a=" + new string('!', n) + "1", max-1),
                ("assignment", n => "int a=" + string.Concat(Enumerable.Repeat("b=", n)) + "1", max-1),
                ("blocks", n => "Label Z {" + new string('{', n) + "end" + new string('}', n+1), max-1),
                ("conditions", n => "Label Z {" + string.Concat(Enumerable.Repeat("if(a){", n)) + "end" + new string('}', n+1), max-1)
            };
            foreach (var (name, generate, legal) in cases)
            {
                var ok = Good(generate(legal));
                var bad = Bad(generate(legal+1));
                Has(bad, DiagnosticCode.NestingLimit);
                // Balanced rejected constructs must not invent missing delimiters.
                True(bad.Diagnostics.All(d => d.Code == DiagnosticCode.NestingLimit), Describe(bad));
                True(bad.Diagnostics.Count <= 2, Describe(bad));
                Console.WriteLine($"NESTING_BOUNDARY {name} accepted={legal} rejected={legal+1} diagnostics={bad.Diagnostics.Count}");
            }
        });

        Run("RISK-002 10000 层条件与代码块不会栈溢出", () =>
        {
            Extreme("conditions-10000", "Label Main {" + string.Concat(Enumerable.Repeat("if(a){", 10000)) + "end" + new string('}', 10001));
            Extreme("blocks-10000", "Label Main {" + new string('{', 10000) + "end" + new string('}', 10001));
        });

        Run("RISK-002 多种混合递归占用同一保护预算", () =>
        {
            string OpenMix(int n) => string.Concat(Enumerable.Repeat("if(a){\n{\n", n));
            var legal = "Label Main {\n" + OpenMix(20) + "int a= " + new string('(', 20) +
                new string('!', 20) + string.Concat(Enumerable.Repeat("b=", 20)) + "1" +
                new string(')', 20) + "\n" + new string('}', 41);
            Good(legal);
            var extreme = "Label Main {\n" + OpenMix(45) + "int a= " + new string('(', 150) +
                new string('!', 150) + string.Concat(Enumerable.Repeat("b=", 150)) + "1" +
                new string(')', 150) + "\n" + new string('}', 91);
            Extreme("mixed-shared-budget", extreme);
        });

        Run("RISK-002 损坏和不完整嵌套仍能终止并诊断", () =>
        {
            Extreme("missing-parentheses-10000", "Label Main {\nint a=" + new string('(', 10000) + "1");
            Extreme("missing-operand-prefix-10000", "int a=" + new string('!', 10000));
            Extreme("missing-operand-assignment-10000", "int a=" + string.Concat(Enumerable.Repeat("b=", 10000)));
            Extreme("missing-blocks-10000", "Label Main {" + new string('{', 10000) + "end");
            Extreme("missing-conditions-10000", "Label Main {" + string.Concat(Enumerable.Repeat("if(a){", 10000)) + "int a=");
            Extreme("damaged-mixed", "Label Main {" + string.Concat(Enumerable.Repeat("if((!a)){\n{\n", 1000)) +
                "int a = " + new string('(', 1000) + "\n");
        });

        Run("RISK-002 超限表达式结束与不完整跨行恢复", () =>
        {
            var cases = new[]
            {
                "Label Main {\nint a=" + new string('(', 10000) + "1" + new string(')', 10000) + "\nint b=2\ntxt {b}\n}",
                "Label Main {\nint a=" + new string('(', 10000) + "1+\nint b=2\ntxt {b}\n}"
            };
            foreach (var input in cases)
            {
                var tree = Bad(input);
                Has(tree, DiagnosticCode.NestingLimit);
                var statements = Label(tree).Body.Statements;
                Equal(3, statements.Count);
                Equal("b", Node<VariableDeclarationSyntax>(statements[1]).Name.Lexeme);
                True(statements[2] is TextStatementSyntax);
                True(tree.Diagnostics.Count <= 3, Describe(tree));
            }
        });

        Run("RISK-002 超限损坏块恢复到下一顶层 Label", () =>
        {
            var tree = Bad("Label Deep {" + new string('{', 10000) + "end\nLabel Next { txt ok }");
            Has(tree, DiagnosticCode.NestingLimit);
            var labels = tree.Root.Members.OfType<LabelDeclarationSyntax>().ToArray();
            Equal(2, labels.Length); Equal("Next", labels[1].Name.Lexeme);
            True(labels[1].Body.Statements.Single() is TextStatementSyntax);
            True(tree.Diagnostics.Count <= 3, Describe(tree));
        });

        Run("RISK-002 被拒绝的平衡深层块之后保留下一 Label", () =>
        {
            var tree = Bad("Label Deep {" + new string('{', 10000) + "end" + new string('}', 10001) +
                "\nLabel Next { txt ok }");
            Has(tree, DiagnosticCode.NestingLimit);
            var labels = tree.Root.Members.OfType<LabelDeclarationSyntax>().ToArray();
            Equal(2, labels.Length); Equal("Next", labels[1].Name.Lexeme);
            True(labels[1].Body.Statements.Single() is TextStatementSyntax);
        });
        Run("RISK-001/002 512KiB 线程栈请求下深树遍历及保护复测", () =>
        {
            Exception? failure = null;
            // A requested thread stack size is a runtime/OS hint, not a measured
            // Android thread stack. The external process timeout still applies.
            var worker = new Thread(() =>
            {
                try
                {
                    var flat = Good("int a=1" + string.Concat(Enumerable.Repeat("+1", 10000)));
                    Equal(10003, Traverse(flat.Root).Depth);
                    Good("Label L {" + string.Concat(Enumerable.Repeat("if(a){", 127)) + "end" + new string('}', 128));
                    var nested = Bad("Label L {" + string.Concat(Enumerable.Repeat("if(a){", 10000)) +
                        "int a=" + new string('(', 10000));
                    Has(nested, DiagnosticCode.NestingLimit);
                    True(nested.Diagnostics.Count <= 5, Describe(nested));
                    Traverse(nested.Root);
                }
                catch (Exception ex) { failure = ex; }
            }, 512 * 1024) { IsBackground = true };
            worker.Start();
            True(worker.Join(TimeSpan.FromSeconds(30)), "bounded-stack probe timed out");
            if (failure is not null) throw new InvalidOperationException("bounded-stack probe failed", failure);
            Console.WriteLine("STACK_PROBE requested_stack_bytes=524288 result=completed (OS/runtime may round the request)");
        });

        foreach (int lines in new[] { 100, 500, 1000 })
            Run($"BUG-001 {lines} 行交替损坏/合法声明恢复性能", () => RecoveryStress(lines));
    }

    private static void RecoveryStress(int lines)
    {
        var source = new SourceText("Label M {\n" + string.Concat(Enumerable.Range(0, lines - 2)
            .Select(i => i % 2 == 0 ? $"int bad{i} = (1 +\n" : $"int good{i} = 2\n")) + "}");
        Equal(lines, source.LineCount);
        var expected = Enumerable.Range(0, lines - 2).Select(i => i % 2 == 0 ? $"bad{i}" : $"good{i}").ToArray();
        _ = SyntaxTree.Parse(source); // warm-up
        var times = new double[5]; var allocations = new long[5];
        SyntaxTree? tree = null;
        for (int i = 0; i < 5; i++)
        {
            long begin = GC.GetAllocatedBytesForCurrentThread();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            tree = SyntaxTree.Parse(source);
            times[i] = watch.Elapsed.TotalMilliseconds;
            allocations[i] = GC.GetAllocatedBytesForCurrentThread() - begin;
            Equal(lines - 2, Label(tree).Body.Statements.Count);
            Sequence(expected, Label(tree).Body.Statements.OfType<VariableDeclarationSyntax>().Select(v => v.Name.Lexeme));
            Equal(lines - 2, tree.Diagnostics.Count); // two diagnostics per damaged line
            True(tree.Diagnostics.All(d => d.Line % 2 == 0), Describe(tree));
        }
        Array.Sort(times); Array.Sort(allocations);
        AssertInvariants(tree!);
        Console.WriteLine($"RECOVERY_METRIC lines={lines} ast_statements={lines-2} diagnostics={tree!.Diagnostics.Count} full_parse_median_ms={times[2]:F3} alloc_median_bytes={allocations[2]}");
    }

    private static void Bug001(string newline)
    {
        string input = string.Join(newline, new[] { "Label Main", "{", "    int a = (1 +", "    int b = 2", "    txt {b}", "}" });
        var tree = Bad(input, "review.mgs");
        var statements = Label(tree).Body.Statements;
        Console.WriteLine("BUG001_AST " + string.Join(" | ", statements.Select(s =>
            s is VariableDeclarationSyntax d ? "Variable:" + d.Name.Lexeme : s.GetType().Name)));
        Console.WriteLine("BUG001_DIAGNOSTICS " + Describe(tree));
        Equal(3, statements.Count);
        var first = Node<VariableDeclarationSyntax>(statements[0]);
        var paren = Node<ParenthesizedExpressionSyntax>(first.Initializer);
        True(paren.CloseParen.IsMissing);
        True(Node<BinaryExpressionSyntax>(paren.Expression).Right is ErrorExpressionSyntax);
        var second = Node<VariableDeclarationSyntax>(statements[1]);
        Equal("b", second.Name.Lexeme);
        Equal("2", Node<LiteralExpressionSyntax>(second.Initializer).Literal.Lexeme);
        Equal("b", Node<InterpolationSyntax>(Node<TextStatementSyntax>(statements[2]).Parts.Single()).Name);
        True(first.Span.End <= second.Span.Start);
        True(tree.Diagnostics.Count <= 2 && tree.Diagnostics.All(d => d.Line == 3), Describe(tree));
    }

    private static string Describe(SyntaxTree tree)
        => string.Join("; ", tree.Diagnostics.Take(15).Select(d => $"{(int)d.Code}@{d.Line}:{d.Column} {d.Message}"));

    private static void Extreme(string name, string input)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var tree = Bad(input, name + ".mgs");
        Has(tree, DiagnosticCode.NestingLimit);
        True(tree.Diagnostics.Count <= 5, "Repeated diagnostic cascade: " + Describe(tree));
        var metrics = Traverse(tree.Root);
        Console.WriteLine($"EXTREME {name} chars={input.Length} diagnostics={tree.Diagnostics.Count} nesting_limit={tree.Diagnostics.Count(d => d.Code == DiagnosticCode.NestingLimit)} ast_nodes={metrics.Nodes} ast_depth={metrics.Depth} ms={clock.Elapsed.TotalMilliseconds:F3}");
    }

    // Explicit frames for both enter and exit. Reference identity avoids the
    // compiler-generated record equality/hash/ToString recursively walking a deep AST.
    private static (int Nodes, int Depth, int Binary, int Literals, int Unary, int Conditions) Traverse(SyntaxNode root)
    {
        var stack = new Stack<(SyntaxNode Node, int Depth, bool Exit)>();
        var entered = new HashSet<SyntaxNode>(ReferenceEqualityComparer.Instance);
        var exited = new HashSet<SyntaxNode>(ReferenceEqualityComparer.Instance);
        stack.Push((root, 1, false));
        int max = 0, binary = 0, literals = 0, unary = 0, conditions = 0;
        int lastLiteral = -1;
        while (stack.TryPop(out var frame))
        {
            var node = frame.Node;
            var children = Children(node);
            if (frame.Exit)
            {
                True(children.All(exited.Contains), "postorder must visit children first");
                True(exited.Add(node), "duplicate exit");
                if (node is LiteralExpressionSyntax literal)
                {
                    True(literal.Span.Start >= lastLiteral, "left-to-right postorder must retain source order");
                    lastLiteral = literal.Span.Start;
                }
                continue;
            }
            True(entered.Add(node), "duplicate entry");
            max = Math.Max(max, frame.Depth);
            if (node is BinaryExpressionSyntax) binary++;
            if (node is LiteralExpressionSyntax) literals++;
            if (node is UnaryExpressionSyntax) unary++;
            if (node is IfStatementSyntax) conditions++;
            stack.Push((node, frame.Depth, true));
            for (int i = children.Length - 1; i >= 0; i--)
                stack.Push((children[i], frame.Depth + 1, false));
        }
        Equal(entered.Count, exited.Count);
        True(exited.Contains(root));
        return (entered.Count, max, binary, literals, unary, conditions);
    }

    private static SyntaxNode[] Children(SyntaxNode node) => node switch
    {
        CompilationUnitSyntax n => n.Members.ToArray(),
        LabelDeclarationSyntax n => [n.Body],
        BlockStatementSyntax n => n.Statements.ToArray(),
        VariableDeclarationSyntax n when n.Initializer is not null => [n.Initializer],
        ExpressionStatementSyntax n => [n.Expression],
        IfStatementSyntax n => n.Else is null ? [n.Condition, n.Then] : [n.Condition, n.Then, n.Else],
        TextStatementSyntax n => n.Parts.ToArray(),
        ParenthesizedExpressionSyntax n => [n.Expression],
        UnaryExpressionSyntax n => [n.Operand],
        BinaryExpressionSyntax n => [n.Left, n.Right],
        AssignmentExpressionSyntax n => [n.Target, n.Value],
        _ => []
    };
}
