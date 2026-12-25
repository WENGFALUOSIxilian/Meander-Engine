namespace ME.Mgs.Compiler;

/// <summary>A1 public parsing entry point. No semantic binding or code execution is performed.</summary>
public sealed class SyntaxTree
{
    public const string LanguageVersion = "0.2.0";
    public const string DevelopmentStage = "0.1.1A1";

    public SourceText Source { get; }
    public IReadOnlyList<Token> Tokens { get; }
    public CompilationUnitSyntax Root { get; }
    public IReadOnlyList<Diagnostic> Diagnostics { get; }
    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);

    private SyntaxTree(SourceText source, LexResult lex, CompilationUnitSyntax root,
        IReadOnlyList<Diagnostic> parserDiagnostics)
    {
        Source = source;
        Tokens = lex.Tokens;
        Root = root;
        Diagnostics = Array.AsReadOnly(lex.Diagnostics.Concat(parserDiagnostics)
            .OrderBy(d => d.Span.Start).ThenBy(d => d.Code).ToArray());
    }

    public static SyntaxTree Parse(string text, string filePath = "") => Parse(new SourceText(text, filePath));
    public static SyntaxTree Parse(SourceText source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var lex = Lexer.Lex(source);
        var (root, diagnostics) = new Parser(source, lex.Tokens).Parse();
        return new(source, lex, root, diagnostics);
    }
}
