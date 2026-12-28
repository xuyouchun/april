/*
 *  System.Forms.dll
 *
 *  The components of a form that have no face and are not a dialog: ToolTip (the delay of the tool tips, and a place to give a tip to a control) and BackgroundWorker (work on
 *  another thread, with the events on the thread of the window). Their events are `Action`s, so a form file gives them handlers without arguments: the handler reads the
 *  properties of the worker.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;
using System.Threading;

// The tool tips of the window: a control shows its ToolTipText after Delay milliseconds.
public class ToolTip : Component
{
    public override IconKind DefaultIcon => IconKind.CmpTip;

    // The milliseconds that the mouse stays on a control before the tip shows (for all the windows).
    [Property("The time that the mouse stays on a control before its tip is shown, in milliseconds.", Category = "Behavior")]
    public int Delay
    {
        get => Window.ToolTipDelay;
        set => Window.ToolTipDelay = value;
    }

    public void SetToolTip(Control control, string? text)
    {
        control.ToolTipText = text;
    }

    public string? GetToolTip(Control control) => control.ToolTipText;
}

// Runs DoWork on another thread; ProgressChanged and RunWorkerCompleted come on the thread of the window (Application.Invoke).
public class BackgroundWorker : Component
{
    private bool __busy, __cancel;

    public override IconKind DefaultIcon => IconKind.CmpWorker;

    // The work (on the thread of the worker): read Argument, set Result, ask CancellationPending, call ReportProgress.
    public event Action DoWork;
    public event Action ProgressChanged;
    public event Action RunWorkerCompleted;

    public object? Argument;
    public object? Result;
    public Exception? Error;
    public int Progress;

    public bool IsBusy => __busy;
    public bool CancellationPending => __cancel;

    // Whether the work was cancelled (set before RunWorkerCompleted).
    public bool Cancelled;

    public void RunWorkerAsync()
    {
        if (__busy)
            return;

        __busy = true;
        __cancel = false;
        Cancelled = false;
        Error = null;
        Result = null;
        Progress = 0;
        Thread t = new Thread(Work);
        t.Start();
    }

    public void RunWorkerAsync(object? argument)
    {
        Argument = argument;
        RunWorkerAsync();
    }

    public void CancelAsync()
    {
        if (__busy)
            __cancel = true;
    }

    // From the work: tells the window how far it is (0-100).
    public void ReportProgress(int percent)
    {
        Progress = percent;
        Application.Invoke(RaiseProgress);
    }

    private void RaiseProgress()
    {
        if (ProgressChanged != null)
            ProgressChanged();
    }

    private void Work()
    {
        try
        {
            if (DoWork != null)
                DoWork();
        }
        catch (Exception e)
        {
            Error = e;
        }

        Application.Invoke(Done);
    }

    private void Done()
    {
        Cancelled = __cancel;
        __busy = false;
        if (RunWorkerCompleted != null)
            RunWorkerCompleted();
    }

    protected override void OnDispose()
    {
        __cancel = true;
    }
}

// An icon in the notification area of the system (the tray): a picture, a tip, and the events of its clicks. The icon is shown while Visible is true.
public class NotifyIcon : Component
{
    private static long __next = 1;
    private static Dictionary<long, NotifyIcon> __all = new Dictionary<long, NotifyIcon>();

    private long __id;
    private bool __visible;
    private string __text = "";
    private Bitmap? __icon;

    public override IconKind DefaultIcon => IconKind.CmpTray;

    public event Action Click;
    public event Action RightClick;
    public event Action DoubleClick;

    // The menu that opens when the icon is clicked by the right button (after RightClick, where the program can make its items as they should be).
    [Property("The menu that the right button opens on the icon.", Category = "Behavior")]
    public ContextMenu? ContextMenu;

    public NotifyIcon()
    {
        __id = __next++;
        __all[__id] = this;
    }

    // The number that the icon has in the platform events (Tray).
    public long Id => __id;

    // The picture (16 x 16 is the usual size); the logo of April while none is given.
    [Property("The image of the icon in the tray.", Category = "Appearance")]
    public Bitmap? Icon
    {
        get => __icon;
        set { __icon = value; Update(); }
    }

    // The tip that the system shows when the mouse stays on the icon.
    [Property("The text associated with the control.", Category = "Appearance")]
    public string Text
    {
        get => __text;
        set { __text = value == null ? "" : value; Update(); }
    }

    [Property("Whether the icon is shown in the tray.", Category = "Behavior")]
    public bool Visible
    {
        get => __visible;
        set
        {
            __visible = value;
            Update();
        }
    }

    private void Update()
    {
        Application.EnsureInitialized();
        Bitmap picture = __icon != null ? __icon : Icons.Get(IconKind.AppLogo, 16, Color.White);
        Host.TraySet(__id, picture, __text, __visible);
    }

    internal static void Raise(long id, int action)
    {
        if (!__all.ContainsKey(id))
            return;

        NotifyIcon n = __all[id];
        if (action == 0 && n.Click != null)
        {
            n.Click();
        }
        else if (action == 1)
        {
            if (n.RightClick != null)
                n.RightClick();

            if (n.ContextMenu != null)
                n.ContextMenu.ShowAtCursor();
        }
        else if (action == 2 && n.DoubleClick != null)
        {
            n.DoubleClick();
        }
    }

    protected override void OnDispose()
    {
        if (__visible)
            Host.TrayRemove(__id);

        __visible = false;
        __all.Remove(__id);
    }
}

// A list of pictures of one size, by position and by name: the controls that show pictures take them from it.
public class ImageList : Component
{
    private List<Bitmap> __images = new List<Bitmap>();
    private List<string> __names = new List<string>();

    public override IconKind DefaultIcon => IconKind.CmpImages;

    // The size that the pictures are shown at (a picture of another size is scaled when it is added).
    [Property("The width of the images of the list, in pixels.", Category = "Appearance")]
    public int ImageWidth { get; set; } = 16;
    [Property("The height of the images of the list, in pixels.", Category = "Appearance")]
    public int ImageHeight { get; set; } = 16;

    public int Count => __images.Count;

    // Adds the picture (scaled to the size of the list when it has another one); the name is "" for none. Returns its position.
    public int Add(string name, Bitmap image)
    {
        Bitmap b = image;
        if (image.Width != ImageWidth || image.Height != ImageHeight)
        {
            b = new Bitmap(ImageWidth, ImageHeight);
            Graphics g = new Graphics(b);
            g.DrawImage(image, new Rectangle(0, 0, ImageWidth, ImageHeight), true);
        }

        __images.Add(b);
        __names.Add(name);
        return __images.Count - 1;
    }

    public int Add(Bitmap image) => Add("", image);

    public Bitmap this[int index] => __images[index];

    public Bitmap this[string name]
    {
        get
        {
            int i = IndexOf(name);
            if (i < 0)
                throw new ArgumentException("no image '" + name + "'");

            return __images[i];
        }
    }

    public string NameAt(int index) => __names[index];

    // The picture that an item shows: by its name when it has one, else by its position (null when there is none: the item has no picture of the list).
    public Bitmap? Find(int index, string key)
    {
        if (key.Length > 0)
        {
            int i = IndexOf(key);
            return i < 0 ? null : __images[i];
        }

        return index >= 0 && index < __images.Count ? __images[index] : null;
    }

    public int IndexOf(string name)
    {
        for (int i = 0; i < __names.Count; i++)
            if (__names[i] == name)
                return i;

        return -1;
    }

    public bool Contains(string name) => IndexOf(name) >= 0;

    public void RemoveAt(int index)
    {
        __images.RemoveAt(index);
        __names.RemoveAt(index);
    }

    public void Clear()
    {
        __images.Clear();
        __names.Clear();
    }
}
