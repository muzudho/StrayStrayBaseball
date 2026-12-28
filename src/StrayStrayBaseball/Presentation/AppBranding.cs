using System.Diagnostics;
using System.Runtime.InteropServices;
namespace StrayStrayBaseball.Presentation;

// SDL's default icon is replaced explicitly; the executable also embeds the same ICO.
internal sealed class AppBranding : IDisposable
{
    private readonly System.Drawing.Icon small,large;
    public bool Applied {get;private set;}
    public AppBranding()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"Assets","Brand","ssb.ico");
        small=new(path,16,16);large=new(path,48,48);
    }
    public void Apply()
    {
        if(Applied)return;
        using var process=Process.GetCurrentProcess();var window=process.MainWindowHandle;
        if(window==IntPtr.Zero)return;
        SendMessage(window,0x80,IntPtr.Zero,small.Handle);
        SendMessage(window,0x80,(IntPtr)1,large.Handle);
        Applied=SendMessage(window,0x7f,IntPtr.Zero,IntPtr.Zero)==small.Handle&&
            SendMessage(window,0x7f,(IntPtr)1,IntPtr.Zero)==large.Handle;
    }
    [DllImport("user32.dll")]private static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam);
    public void Dispose(){small.Dispose();large.Dispose();}
}
