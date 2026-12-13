namespace MazatrolViewerAero;

public sealed record ViewOptions(
    bool Inch,
    bool InsertProgramInfo,
    bool AddBinaryLine,
    bool ValidDetail,
    int R392,
    int R393,
    int R394,
    string MachineName,
    int Head,
    string? SyntaxLanguage = null);
