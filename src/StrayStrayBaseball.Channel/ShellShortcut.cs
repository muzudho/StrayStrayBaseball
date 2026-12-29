using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
namespace StrayStrayBaseball.Channel;
public sealed record ShortcutInfo(string Target,string WorkingDirectory,string Description,string Icon,int IconIndex=0);
// Explicit Unicode Shell APIs avoid WScript's system-codepage-dependent file names.
// https://learn.microsoft.com/windows/win32/api/shobjidl_core/nn-shobjidl_core-ishelllinkw
public static class ShellShortcut
{
    public static ShortcutInfo Read(string path){
        object raw=new ShellLink();
        try{
            ((IPersistFile)raw).Load(Path.GetFullPath(path),0);var link=(IShellLinkW)raw;
            var target=new StringBuilder(32768);link.GetPath(target,target.Capacity,IntPtr.Zero,0);
            var working=new StringBuilder(32768);link.GetWorkingDirectory(working,working.Capacity);
            var description=new StringBuilder(1024);link.GetDescription(description,description.Capacity);
            var icon=new StringBuilder(32768);link.GetIconLocation(icon,icon.Capacity,out var index);
            return new(target.ToString(),working.ToString(),description.ToString(),icon.ToString(),index);
        }finally{Marshal.FinalReleaseComObject(raw);}
    }
    public static void Write(string path,ShortcutInfo info){
        object raw=new ShellLink();
        try{var link=(IShellLinkW)raw;link.SetPath(info.Target);link.SetWorkingDirectory(info.WorkingDirectory);
            link.SetDescription(info.Description);link.SetIconLocation(info.Icon,info.IconIndex);link.SetArguments("");link.SetShowCmd(1);
            ((IPersistFile)raw).Save(Path.GetFullPath(path),true);
        }finally{Marshal.FinalReleaseComObject(raw);}
    }
    [ComImport,Guid("00021401-0000-0000-C000-000000000046")]private class ShellLink { }
    [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder path,int count,IntPtr data,uint flags);
        void GetIDList(out IntPtr list);void SetIDList(IntPtr list);
        void GetDescription([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder description,int count);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)]string description);
        void GetWorkingDirectory([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder directory,int count);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)]string directory);
        void GetArguments([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder arguments,int count);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)]string arguments);
        void GetHotkey(out short key);void SetHotkey(short key);void GetShowCmd(out int command);void SetShowCmd(int command);
        void GetIconLocation([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder path,int count,out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)]string path,int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)]string path,uint reserved);
        void Resolve(IntPtr window,uint flags);void SetPath([MarshalAs(UnmanagedType.LPWStr)]string path);
    }
}
