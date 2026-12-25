namespace ME.Mgs.Compiler;

public abstract record SyntaxNode(SourceSpan Span);
public abstract record StatementSyntax(SourceSpan Span) : SyntaxNode(Span);
public abstract record ExpressionSyntax(SourceSpan Span) : SyntaxNode(Span);
public abstract record TextPartSyntax(SourceSpan Span) : SyntaxNode(Span);

public sealed record CompilationUnitSyntax(IReadOnlyList<StatementSyntax> Members, Token EndOfFile, SourceSpan Span)
    : SyntaxNode(Span);
public sealed record LabelDeclarationSyntax(Token Keyword, Token Name, BlockStatementSyntax Body, SourceSpan Span)
    : StatementSyntax(Span);
public sealed record BlockStatementSyntax(Token OpenBrace, IReadOnlyList<StatementSyntax> Statements,
    Token CloseBrace, SourceSpan Span) : StatementSyntax(Span);
public sealed record VariableDeclarationSyntax(Token TypeKeyword, Token Name, Token? EqualsToken,
    ExpressionSyntax? Initializer, SourceSpan Span) : StatementSyntax(Span);
public sealed record ExpressionStatementSyntax(ExpressionSyntax Expression, SourceSpan Span)
    : StatementSyntax(Span);
public sealed record IfStatementSyntax(Token Keyword, Token OpenParen, ExpressionSyntax Condition, Token CloseParen,
    BlockStatementSyntax Then, Token? ElseKeyword, StatementSyntax? Else, SourceSpan Span) : StatementSyntax(Span);
public sealed record TextStatementSyntax(Token Keyword, IReadOnlyList<TextPartSyntax> Parts, SourceSpan Span)
    : StatementSyntax(Span);
public sealed record LiteralTextSyntax(Token Text, SourceSpan Span) : TextPartSyntax(Span);
public sealed record InterpolationSyntax(Token Reference, string Name, SourceSpan Span) : TextPartSyntax(Span);
public sealed record InvalidTextSyntax(Token Token, SourceSpan Span) : TextPartSyntax(Span);
public sealed record EndStatementSyntax(Token Keyword, SourceSpan Span) : StatementSyntax(Span);
public sealed record ErrorStatementSyntax(SourceSpan Span) : StatementSyntax(Span);

public sealed record LiteralExpressionSyntax(Token Literal, SourceSpan Span) : ExpressionSyntax(Span);
public sealed record IdentifierExpressionSyntax(Token Name, SourceSpan Span) : ExpressionSyntax(Span);
public sealed record ParenthesizedExpressionSyntax(Token OpenParen, ExpressionSyntax Expression,
    Token CloseParen, SourceSpan Span) : ExpressionSyntax(Span);
public sealed record UnaryExpressionSyntax(Token Operator, ExpressionSyntax Operand, bool IsPostfix, SourceSpan Span)
    : ExpressionSyntax(Span);
public sealed record BinaryExpressionSyntax(ExpressionSyntax Left, Token Operator, ExpressionSyntax Right, SourceSpan Span)
    : ExpressionSyntax(Span);
public sealed record AssignmentExpressionSyntax(ExpressionSyntax Target, Token Operator, ExpressionSyntax Value, SourceSpan Span)
    : ExpressionSyntax(Span);
public sealed record ErrorExpressionSyntax(Token Token, SourceSpan Span) : ExpressionSyntax(Span);
