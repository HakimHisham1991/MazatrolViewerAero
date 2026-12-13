namespace MazatrolViewerAero;

public sealed record ProgramUnit(int Sequence, int Code, IReadOnlyList<double> Values, string Text, string Hex);
