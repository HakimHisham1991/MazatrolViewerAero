namespace MazatrolViewerAero;

public sealed class FamilySetup
{
    public List<string> Machines { get; set; } = [];
    public string Current { get; set; } = "";
    public bool Inch { get; set; }
    public bool ValidDetail { get; set; }
    public bool RotarySubmicron { get; set; }
    public int R392 { get; set; }
    public int R393 { get; set; }
    public int R394 { get; set; }
}
