namespace MazatrolViewerAero;

public readonly record struct UdlStyle(string ForeColor, string BackColor, int FontStyle)
{
    public bool Bold => (FontStyle & 1) != 0;
    public bool Italic => (FontStyle & 2) != 0;
}
