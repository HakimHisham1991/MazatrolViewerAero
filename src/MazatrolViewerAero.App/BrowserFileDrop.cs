using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace MazatrolViewerAero;

sealed class BrowserFileDrop : IOleDropTarget
{
    private readonly Action<IReadOnlyList<string>> _open;

    public BrowserFileDrop(Action<IReadOnlyList<string>> open) => _open = open;

    public void Attach(IntPtr host)
    {
        if (host == IntPtr.Zero)
        {
            return;
        }

        AttachOwned(host);
        foreach (var child in ChildWindows(host))
        {
            AttachOwned(child);
        }
    }

    public int DragEnter(ComDataObject data, int keyState, long point, ref int effect)
    {
        effect = HasFiles(data) ? 1 : 0;
        return 0;
    }

    public int DragOver(int keyState, long point, ref int effect)
    {
        effect = 1;
        return 0;
    }

    public int DragLeave() => 0;

    public int Drop(ComDataObject data, int keyState, long point, ref int effect)
    {
        effect = 1;
        var files = FileNames(data);
        if (files.Count > 0)
        {
            var open = _open;
            var list = files.ToArray();
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => open(list));
        }

        return 0;
    }

    private void AttachOwned(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        RevokeDragDrop(hwnd);
        RegisterDragDrop(hwnd, this);
    }

    private static List<IntPtr> ChildWindows(IntPtr parent)
    {
        var children = new List<IntPtr>();
        EnumChildWindows(parent, (hwnd, _) =>
        {
            children.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return children;
    }

    private static bool HasFiles(ComDataObject data) => FileNames(data).Count > 0;

    private static List<string> FileNames(ComDataObject data)
    {
        try
        {
            if (new DataObject(data).GetData(DataFormats.FileDrop) is string[] names && names.Length > 0)
            {
                return names.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
            }
        }
        catch (Exception)
        {
            // Fall through to the HDROP reader.
        }

        var files = new List<string>();
        var format = new FORMATETC
        {
            cfFormat = 15,
            ptd = IntPtr.Zero,
            dwAspect = DVASPECT.DVASPECT_CONTENT,
            lindex = -1,
            tymed = TYMED.TYMED_HGLOBAL
        };

        try
        {
            data.GetData(ref format, out var medium);
            try
            {
                AddDropNames(files, medium.unionmember);
            }
            finally
            {
                ReleaseStgMedium(ref medium);
            }
        }
        catch (Exception)
        {
            return files;
        }

        return files;
    }

    private static void AddDropNames(List<string> files, IntPtr drop)
    {
        if (drop == IntPtr.Zero)
        {
            return;
        }

        int count = DragQueryFile(drop, unchecked((uint)-1), null, 0);
        for (uint index = 0; index < count; index++)
        {
            int size = DragQueryFile(drop, index, null, 0);
            if (size <= 0)
            {
                continue;
            }

            var name = new StringBuilder(size + 1);
            if (DragQueryFile(drop, index, name, name.Capacity) > 0 && name.Length > 0)
            {
                files.Add(name.ToString());
            }
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int DragQueryFile(IntPtr drop, uint index, StringBuilder? name, int capacity);

    [DllImport("ole32.dll")]
    private static extern int RegisterDragDrop(IntPtr hwnd, IOleDropTarget target);

    [DllImport("ole32.dll")]
    private static extern int RevokeDragDrop(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr parameter);

    [DllImport("ole32.dll")]
    private static extern void ReleaseStgMedium(ref STGMEDIUM medium);

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr parameter);
}
