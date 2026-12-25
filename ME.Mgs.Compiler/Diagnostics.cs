namespace ME.Mgs.Compiler;

public enum DiagnosticSeverity { Warning, Error }

/// <summary>Stable A1 diagnostic identifiers. Future semantic and runtime codes are separate.</summary>
public enum DiagnosticCode
{
    InvalidCharacter = 1001,
    UnterminatedString = 1002,
    InvalidEscape = 1003,
    InvalidInterpolation = 1004,
    UnexpectedToken = 2001,
    ExpectedToken = 2002,
    ExpectedStatementEnd = 2003,
    UnsupportedConstruct = 2004,
    NestingLimit = 2005,
    UnexpectedTopLevel = 2006
}

public sealed record Diagnostic(
    DiagnosticCode Code, DiagnosticSeverity Severity, string Message,
    string FilePath, int Line, int Column, SourceSpan Span);

internal sealed class DiagnosticBag(SourceText source)
{
    private readonly List<Diagnostic> _items = [];
    public void Add(DiagnosticCode code, SourceSpan span, string message)
    {
        var location = source.GetLocation(span.Start);
        _items.Add(new(code, DiagnosticSeverity.Error, message,
            source.FilePath, location.Line, location.Column, span));
    }
    public IReadOnlyList<Diagnostic> Freeze() => Array.AsReadOnly(_items.ToArray());
}
