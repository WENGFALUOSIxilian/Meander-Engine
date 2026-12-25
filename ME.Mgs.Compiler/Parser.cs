namespace ME.Mgs.Compiler;

internal sealed class Parser
{
    internal const int MaxNesting = 128;
    private readonly SourceText _source;
    private readonly Token[] _tokens;
    private readonly DiagnosticBag _diagnostics;
    private int _index;
    private int _depth;
    private int _parentheses;
    // Only allocated on a missing-token error. Recursive unwinding may request
    // the same delimiter many times at one location; report each distinct one once.
    private HashSet<(int Offset, TokenKind Kind, string Expected)>? _missingDiagnostics;

    public Parser(SourceText source, IReadOnlyList<Token> tokens)
    {
        _source = source;
        // Comments remain in SyntaxTree.Tokens, never become statements.
        _tokens = tokens.Where(t => t.Kind != TokenKind.Comment).ToArray();
        _diagnostics = new(source);
    }
    private Token Current => _tokens[Math.Min(_index, _tokens.Length - 1)];
    private TokenKind Kind => Current.Kind;
    private Token Previous => _tokens[Math.Max(0, _index - 1)];
    private bool AtEnd => Kind == TokenKind.Eof;
    private Token Take()
    {
        var token = Current;
        if (!AtEnd) _index++;
        return token;
    }
    private Token Missing(TokenKind kind) => new(kind, new(Current.Span.Start, 0), "", IsMissing: true);
    private Token Expect(TokenKind kind, string expected)
    {
        if (Kind == kind) return Take();
        var missing = Missing(kind);
        if ((_missingDiagnostics ??= []).Add((missing.Span.Start, kind, expected)))
            _diagnostics.Add(DiagnosticCode.ExpectedToken, missing.Span, $"缺少{expected}。");
        return missing;
    }
    private static IReadOnlyList<T> Frozen<T>(List<T> list) => Array.AsReadOnly(list.ToArray());
    private void SkipNewLines() { while (Kind == TokenKind.NewLine) Take(); }
    private enum ExpressionLineContext { Operand, Continuation, ClosingParen }

    private void SkipExpressionNewLines(ExpressionLineContext context)
    {
        if (_parentheses == 0 || Kind != TokenKind.NewLine) return;
        int next = _index;
        while (_tokens[next].Kind == TokenKind.NewLine) next++;
        var nextKind = _tokens[next].Kind;
        // A newline inside parentheses is optional only if the next token
        // can continue the current syntax. Do not erase a synchronization
        // boundary before the next statement when a right paren is missing.
        bool canContinue = context switch
        {
            ExpressionLineContext.Operand => nextKind is TokenKind.Identifier or TokenKind.Integer
                or TokenKind.String or TokenKind.OpenParen or TokenKind.Bad or TokenKind.CloseParen
                || TokenFacts.IsPrefix(nextKind),
            ExpressionLineContext.Continuation => nextKind == TokenKind.CloseParen
                || TokenFacts.IsPostfix(nextKind) || TokenFacts.BinaryPrecedence(nextKind) > 0,
            ExpressionLineContext.ClosingParen => nextKind == TokenKind.CloseParen,
            _ => false
        };
        if (canContinue) _index = next;
    }
    private static bool IsType(TokenKind kind) => kind is TokenKind.IntKeyword or TokenKind.StringKeyword or TokenKind.VarKeyword;
    private static bool IsStatementBoundary(TokenKind kind) => kind is TokenKind.NewLine or TokenKind.CloseBrace or TokenKind.Eof
        or TokenKind.LabelKeyword or TokenKind.ElseKeyword;

    public (CompilationUnitSyntax Root, IReadOnlyList<Diagnostic> Diagnostics) Parse()
    {
        var members = new List<StatementSyntax>();
        SkipNewLines();
        while (!AtEnd)
        {
            int before = _index;
            if (Kind == TokenKind.LabelKeyword) members.Add(ParseLabel());
            else if (IsType(Kind)) members.Add(ParseVariable());
            else
            {
                if (Kind is not TokenKind.ChooseKeyword and not TokenKind.ButtonKeyword)
                    _diagnostics.Add(DiagnosticCode.UnexpectedTopLevel, Current.Span, "文件顶层暂仅允许变量声明或 Label 声明。");
                members.Add(ParseStatement());
            }
            EnsureProgress(before);
            SkipNewLines();
        }
        var root = new CompilationUnitSyntax(Frozen(members), Current, new(0, _source.Length));
        return (root, _diagnostics.Freeze());
    }

    private void EnsureProgress(int before)
    {
        if (_index != before || AtEnd) return;
        var token = Take();
        _diagnostics.Add(DiagnosticCode.UnexpectedToken, token.Span, "无法识别此处的语法。");
    }

    private LabelDeclarationSyntax ParseLabel()
    {
        var keyword = Take();
        var name = Expect(TokenKind.Identifier, " Label 名称");
        SkipNewLines();
        var body = ParseBlock();
        return new(keyword, name, body, SourceSpan.Cover(keyword.Span, body.Span));
    }
    private BlockStatementSyntax ParseBlock()
    {
        var open = Expect(TokenKind.OpenBrace, "左大括号 '{'");
        if (open.IsMissing)
            return new(open, Array.Empty<StatementSyntax>(), Missing(TokenKind.CloseBrace), open.Span);
        if (_depth >= MaxNesting)
        {
            _diagnostics.Add(DiagnosticCode.NestingLimit, open.Span, $"语法嵌套超过 {MaxNesting} 层。");
            // Iterative recovery: do not recurse into a rejected block.
            var closing = SkipBalancedBlock();
            return new(open, Array.Empty<StatementSyntax>(), closing, SourceSpan.Cover(open.Span, closing.Span));
        }
        _depth++;
        try
        {
            var statements = new List<StatementSyntax>();
            SkipNewLines();
            // A new Label or else without a closing brace is a recovery boundary.
            while (!AtEnd && Kind is not TokenKind.CloseBrace and not TokenKind.LabelKeyword and not TokenKind.ElseKeyword)
            {
                int before = _index;
                statements.Add(ParseStatement());
                EnsureProgress(before);
                SkipNewLines();
            }
            var close = Expect(TokenKind.CloseBrace, "右大括号 '}'");
            return new(open, Frozen(statements), close, SourceSpan.Cover(open.Span, close.Span));
        }
        finally { _depth--; }
    }
    private Token SkipBalancedBlock()
    {
        int remaining = 1;
        // A Label cannot be nested; preserve a following top-level declaration
        // even when an over-limit/unsupported block has no closing brace.
        while (!AtEnd && Kind != TokenKind.LabelKeyword)
        {
            var token = Take();
            if (token.Kind == TokenKind.OpenBrace) remaining++;
            if (token.Kind == TokenKind.CloseBrace && --remaining == 0) return token;
        }
        return Missing(TokenKind.CloseBrace);
    }
    private StatementSyntax ParseStatement()
    {
        if (IsType(Kind)) return ParseVariable();
        switch (Kind)
        {
            case TokenKind.IfKeyword: return ParseIf();
            case TokenKind.OpenBrace: return ParseBlock();
            case TokenKind.TxtKeyword: return ParseText();
            case TokenKind.EndKeyword:
                var end = Take();
                ExpectStatementEnd();
                return new EndStatementSyntax(end, end.Span);
            case TokenKind.ChooseKeyword:
            case TokenKind.ButtonKeyword:
                return ParseUnsupported();
            case TokenKind.ElseKeyword:
            case TokenKind.CloseBrace:
            case TokenKind.LabelKeyword:
                var invalid = Take();
                _diagnostics.Add(DiagnosticCode.UnexpectedToken, invalid.Span, "意外的块或分支标记。");
                return new ErrorStatementSyntax(invalid.Span);
            default:
                var expression = ParseExpression();
                ExpectStatementEnd();
                return new ExpressionStatementSyntax(expression, expression.Span);
        }
    }
    private VariableDeclarationSyntax ParseVariable()
    {
        var type = Take();
        var name = Expect(TokenKind.Identifier, "变量名称");
        Token? equals = null;
        ExpressionSyntax? initializer = null;
        if (Kind == TokenKind.Assign)
        {
            equals = Take();
            initializer = ParseExpression();
        }
        var span = SourceSpan.Cover(type.Span, initializer?.Span ?? name.Span);
        ExpectStatementEnd();
        return new(type, name, equals, initializer, span);
    }
    private TextStatementSyntax ParseText()
    {
        var keyword = Take();
        var parts = new List<TextPartSyntax>();
        while (Kind is TokenKind.TextContent or TokenKind.Interpolation or TokenKind.Bad)
        {
            var part = Take();
            parts.Add(part.Kind switch
            {
                TokenKind.TextContent => new LiteralTextSyntax(part, part.Span),
                TokenKind.Interpolation => new InterpolationSyntax(part, part.Value!, part.Span),
                _ => new InvalidTextSyntax(part, part.Span)
            });
        }
        var span = SourceSpan.Cover(keyword.Span, parts.Count == 0 ? keyword.Span : parts[^1].Span);
        ExpectStatementEnd();
        return new(keyword, Frozen(parts), span);
    }
    private ErrorStatementSyntax ParseUnsupported()
    {
        var keyword = Take();
        _diagnostics.Add(DiagnosticCode.UnsupportedConstruct, keyword.Span,
            $"{keyword.Lexeme} 尚未在 MGS 0.2.0 A1 实现。");
        if (keyword.Kind == TokenKind.ChooseKeyword)
        {
            SkipNewLines();
            if (Kind == TokenKind.OpenBrace)
            {
                Take();
                var close = SkipBalancedBlock();
                return new(SourceSpan.Cover(keyword.Span, close.Span));
            }
            // Missing brace: leave next statement available for recovery.
            return new(keyword.Span);
        }
        while (!IsStatementBoundary(Kind)) Take();
        return new(SourceSpan.Cover(keyword.Span, Previous.Span));
    }

    private sealed record IfPart(Token Keyword, Token Open, ExpressionSyntax Condition, Token Close,
        BlockStatementSyntax Then, Token? ElseKeyword);

    private IfStatementSyntax ParseIf()
    {
        // Else-if chains are iterative, not recursive. Nested blocks are depth limited.
        var parts = new List<IfPart>();
        StatementSyntax? tail = null;
        while (true)
        {
            var keyword = Take();
            var open = Expect(TokenKind.OpenParen, "条件左括号 '('");
            _parentheses++;
            ExpressionSyntax condition;
            Token close;
            try
            {
                condition = ParseExpression();
                SkipExpressionNewLines(ExpressionLineContext.ClosingParen);
                close = Expect(TokenKind.CloseParen, "条件右括号 ')'");
            }
            finally { _parentheses--; }
            SkipNewLines();
            var then = ParseBlock();
            SkipNewLines();
            Token? elseToken = null;
            if (Kind == TokenKind.ElseKeyword)
            {
                elseToken = Take();
                SkipNewLines();
                parts.Add(new(keyword, open, condition, close, then, elseToken));
                if (Kind == TokenKind.IfKeyword) continue;
                tail = ParseBlock();
                break;
            }
            parts.Add(new(keyword, open, condition, close, then, null));
            break;
        }
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            var p = parts[i];
            tail = new IfStatementSyntax(p.Keyword, p.Open, p.Condition, p.Close, p.Then,
                p.ElseKeyword, tail, SourceSpan.Cover(p.Keyword.Span, tail?.Span ?? p.Then.Span));
        }
        return (IfStatementSyntax)tail!;
    }
    private void ExpectStatementEnd()
    {
        if (Kind is TokenKind.NewLine or TokenKind.CloseBrace or TokenKind.Eof) return;
        _diagnostics.Add(DiagnosticCode.ExpectedStatementEnd, Current.Span, "语句应以换行或代码块结束。");
        while (!IsStatementBoundary(Kind)) Take();
    }

    private ExpressionSyntax ParseExpression(int minPrecedence = 1)
    {
        SkipExpressionNewLines(ExpressionLineContext.Operand);
        if (_depth >= MaxNesting)
        {
            var token = Current;
            _diagnostics.Add(DiagnosticCode.NestingLimit, token.Span, $"语法嵌套超过 {MaxNesting} 层。");
            return SkipRejectedExpression();
        }
        _depth++;
        try
        {
            var left = ParsePrefix();
            SkipExpressionNewLines(ExpressionLineContext.Continuation);
            while (true)
            {
                int precedence = TokenFacts.BinaryPrecedence(Kind);
                if (precedence < minPrecedence) break;
                var op = Take();
                // C# association: assignment is right-associative; ordinary binary operators are left-associative.
                var right = ParseExpression(TokenFacts.IsAssignment(op.Kind) ? precedence : precedence + 1);
                var span = SourceSpan.Cover(left.Span, right.Span);
                left = TokenFacts.IsAssignment(op.Kind)
                    ? new AssignmentExpressionSyntax(left, op, right, span)
                    : new BinaryExpressionSyntax(left, op, right, span);
                SkipExpressionNewLines(ExpressionLineContext.Continuation);
            }
            return left;
        }
        finally { _depth--; }
    }

    private ErrorExpressionSyntax SkipRejectedExpression()
    {
        var first = Current;
        int before = _index;
        int relativeParens = 0;
        // Skip the rejected subtree iteratively, but leave the first closing
        // paren belonging to an enclosing (accepted) expression for its caller.
        // An actual newline or block boundary is always a recovery stop.
        while (!IsStatementBoundary(Kind) && Kind != TokenKind.OpenBrace)
        {
            if (Kind == TokenKind.CloseParen && relativeParens == 0) break;
            if (Kind == TokenKind.OpenParen) relativeParens++;
            else if (Kind == TokenKind.CloseParen) relativeParens--;
            Take();
        }
        if (_index == before)
        {
            var missing = Missing(TokenKind.Bad);
            return new(missing, missing.Span);
        }
        return new(first, SourceSpan.Between(first.Span.Start, Previous.Span.End));
    }

    private ExpressionSyntax ParsePrefix()
    {
        if (TokenFacts.IsPrefix(Kind))
        {
            var op = Take();
            var operand = ParseExpression(8);
            return new UnaryExpressionSyntax(op, operand, false, SourceSpan.Cover(op.Span, operand.Span));
        }
        ExpressionSyntax expression = ParsePrimary();
        SkipExpressionNewLines(ExpressionLineContext.Continuation);
        while (TokenFacts.IsPostfix(Kind))
        {
            var op = Take();
            expression = new UnaryExpressionSyntax(op, expression, true, SourceSpan.Cover(expression.Span, op.Span));
            SkipExpressionNewLines(ExpressionLineContext.Continuation);
        }
        return expression;
    }
    private ExpressionSyntax ParsePrimary()
    {
        var token = Current;
        switch (Kind)
        {
            case TokenKind.Identifier:
                Take();
                return new IdentifierExpressionSyntax(token, token.Span);
            case TokenKind.Integer:
            case TokenKind.String:
                Take();
                return new LiteralExpressionSyntax(token, token.Span);
            case TokenKind.OpenParen:
                Take();
                _parentheses++;
                try
                {
                    var inside = ParseExpression();
                    SkipExpressionNewLines(ExpressionLineContext.ClosingParen);
                    var close = Expect(TokenKind.CloseParen, "右括号 ')'");
                    return new ParenthesizedExpressionSyntax(token, inside, close, SourceSpan.Cover(token.Span, close.Span));
                }
                finally { _parentheses--; }
            default:
                _diagnostics.Add(DiagnosticCode.UnexpectedToken, token.Span, "此处需要表达式。");
                if (!IsStatementBoundary(Kind) && Kind is not TokenKind.CloseParen and not TokenKind.OpenBrace)
                { Take(); return new ErrorExpressionSyntax(token, token.Span); }
                var missing = Missing(TokenKind.Bad);
                return new ErrorExpressionSyntax(missing, missing.Span);
        }
    }
}
