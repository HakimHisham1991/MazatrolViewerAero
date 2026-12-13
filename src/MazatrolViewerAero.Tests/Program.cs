namespace MazatrolViewerAero.Tests;

static class Program
{
    static int Main()
    {
        var failed = 0;
        failed += Test("Eight languages", EightLanguages);
        failed += Test("G-code comments", GcodeComments);
        failed += Test("Keyword groups", KeywordGroups);
        failed += Test("Recent files stay at eight", RecentFiles);
        failed += Test("Old build data folder is dropped", OldBuildDataFolder);
        failed += Test("Open text, HTML, and M6M", OpenDocuments);
        Console.WriteLine(failed == 0 ? "All tests passed." : failed + " failed.");
        return failed == 0 ? 0 : 1;
    }

    static int Test(string name, Action body)
    {
        try
        {
            body();
            Console.WriteLine("PASS " + name);
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL " + name);
            Console.WriteLine(ex.Message);
            return 1;
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    static string LanguageFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "MazatrolViewerAero.App", "user_defined_language");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("user_defined_language folder was not found");
    }

    static void EightLanguages()
    {
        var catalog = UdlCatalog.Load(LanguageFolder());
        var names = catalog.All.Select(language => language.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Check(names.Length == 8, "expected 8 languages, got " + names.Length + ": " + string.Join(", ", names));
        Check(catalog.FindByExtension("sample.H")?.Name == "Heidenhain_V6", "H extension did not select Heidenhain_V6");
    }

    static void GcodeComments()
    {
        var language = UdlCatalog.Load(LanguageFolder()).FindByName("G_code_V10")
            ?? throw new InvalidOperationException("G_code_V10 missing");
        Check(language.LineComments.Contains("%"), "line comment % was not parsed");
        Check(language.BlockCommentOpen == "(", "block comment open was " + language.BlockCommentOpen);
        Check(language.BlockCommentClose == ")", "block comment close was " + language.BlockCommentClose);
        var html = UdlHighlighter.Highlight("(Programme)\r\nN10G40G49\r\n%END", language);
        Check(html.Contains("color:#808080") && html.Contains("(Programme)") && html.Contains("%END"), "comments were not styled");
        Check(html.Contains(">G40</SPAN>") && html.Contains(">G49</SPAN>"), "G40 and G49 were not separate keywords");
    }

    static void KeywordGroups()
    {
        var language = UdlCatalog.Load(LanguageFolder()).FindByName("Heidenhain_V6")
            ?? throw new InvalidOperationException("Heidenhain_V6 missing");
        Check(language.Keywords[1].Contains("TOOL CALL"), "quoted TOOL CALL was split");
        Check(language.PrefixKeywords[6], "Keywords7 prefix mode was off");
        Check(!language.PrefixKeywords[1], "Keywords2 prefix mode was on");
        var html = UdlHighlighter.Highlight("M03\r\nM5", language);
        Check(html.Contains("color:#000080") && html.Contains(">M03</SPAN>"), "M03 did not use Keywords2");
        Check(html.Contains("color:#5022A4") && html.Contains(">M5</SPAN>"), "M5 did not use the Keywords7 prefix");
    }

    static void RecentFiles()
    {
        var settings = new ViewerSettings();
        for (var i = 0; i < 10; i++)
        {
            settings.Remember(@"C:\programs\file" + i + ".m6m");
        }

        Check(settings.Recent.Count == 8, "recent count was " + settings.Recent.Count);
        Check(settings.Recent[0].EndsWith("file9.m6m", StringComparison.OrdinalIgnoreCase), "newest file was not first");
        settings.Remember(@"C:\programs\file9.m6m");
        Check(settings.Recent.Count(item => item.EndsWith("file9.m6m", StringComparison.OrdinalIgnoreCase)) == 1, "recent file was duplicated");
    }

    static void OldBuildDataFolder()
    {
        var settings = new ViewerSettings
        {
            DataPath = @"C:\Users\Public\Documents\Mazatrol_Viewer_Kim\MazatrolViewerAero\bin\Release\net10.0-windows\Data"
        };
        settings.EnsureDefaults();
        var beside = Path.Combine(ViewerSettings.AppDirectory, "Data");
        Check(string.Equals(settings.DataPath, beside, StringComparison.OrdinalIgnoreCase), "old build folder stayed: " + settings.DataPath);

        settings.DataPath = @"D:\Mazak\Programs";
        settings.EnsureDefaults();
        Check(settings.DataPath == @"D:\Mazak\Programs", "a chosen data folder was cleared");
    }

    static void OpenDocuments()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mazatrol-viewer-aero-tests");
        Directory.CreateDirectory(dir);
        var empty = Path.Combine(dir, "empty.nc");
        File.WriteAllBytes(empty, []);
        var opened = MazDocument.TryOpen(empty, out var failure);
        Check(opened == null && failure == OpenFailure.SizeIncorrect, "empty file was " + failure);

        var htmlPath = Path.Combine(dir, "page.html");
        File.WriteAllText(htmlPath, "<html>kept</html>");
        var html = MazDocument.TryOpen(htmlPath, out failure) ?? throw new InvalidOperationException("html " + failure);
        Check(html.HtmlPage && html.Kind == "HTML" && html.ToHtml(SampleOptions()).Contains("kept"), "HTML page was not kept");

        var ncPath = Path.Combine(dir, "cut.nc");
        File.WriteAllText(ncPath, "G00 X0.0 Y0.0\n");
        var text = MazDocument.TryOpen(ncPath, out failure) ?? throw new InvalidOperationException("nc " + failure);
        Check(text.TextProgram && text.Kind == "ISO", "NC text was not recognized");

        var data = new byte[0x200];
        BitConverter.GetBytes(35).CopyTo(data, 0x20);
        var m6mPath = Path.Combine(dir, "sample.m6m");
        File.WriteAllBytes(m6mPath, data);
        var m6m = MazDocument.TryOpen(m6mPath, out failure) ?? throw new InvalidOperationException("m6m " + failure);
        Check(m6m.Kind == "M640M" && m6m.TypeCode == 35, "M6M kind was " + m6m.Kind);
        var page = m6m.ToHtml(SampleOptions());
        Check(page.Contains("M640M") && page.Contains("<HTML", StringComparison.OrdinalIgnoreCase), "M6M page was not built");
    }

    static ViewOptions SampleOptions() => new(false, true, false, false, 0, 0, 0, "MACHINING_(VRX)", 1);
}
