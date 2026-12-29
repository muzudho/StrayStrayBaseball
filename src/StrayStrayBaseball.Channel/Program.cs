// Adapted from the user-owned FolderVerse.Channel implementation; see README.md.
namespace StrayStrayBaseball.Channel;
internal static class Program
{
    [STAThread] private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if(args.Contains("--setup") || args.Contains("--install-only") || args.Contains("--create-desktop-shortcut")){
            try{
                if(args.Contains("--setup") || args.Contains("--install-only")){
                    string exe=DesktopSetup.Install(AppContext.BaseDirectory);
                    if(!args.Contains("--install-only"))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe){UseShellExecute=true});
                }else{DesktopSetup.CreateShortcut(Environment.ProcessPath!);MessageBox.Show("デスクトップにショートカットを作成しました。",DesktopSetup.Name);}
            }catch(Exception e){Environment.ExitCode=1;MessageBox.Show(e.Message,DesktopSetup.Name,MessageBoxButtons.OK,MessageBoxIcon.Error);}
            return;
        }
        using var singleton=new Mutex(true,"Local\\StrayStrayBaseball.Channel",out bool first);
        if(!first){MessageBox.Show("ストレイストレイベースボール・チャンネルは起動済みです。通知領域のアイコンを開いてください。","ストレイストレイベースボール・チャンネル");return;}
        Application.Run(new ChannelWindow());
    }
}
