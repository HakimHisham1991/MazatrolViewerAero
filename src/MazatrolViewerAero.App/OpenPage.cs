namespace MazatrolViewerAero;

sealed class OpenPage(MazDocument document)
{
    public MazDocument Document { get; } = document;
    public string? FamilyOverride { get; set; }
    public string? SyntaxLanguage { get; set; }
}
