using StrayStrayBaseball.Channel;
using StrayStrayBaseball.ChannelLink;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;

internal static class Checks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    [STAThread] static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        string setupSource=Path.Combine(args[0],"setup-source"),desktop=Path.Combine(args[0],"test-desktop");Directory.CreateDirectory(setupSource);
        File.WriteAllText(Path.Combine(setupSource,"StrayStrayBaseball.Channel.exe"),"shortcut fixture, never executed");
        File.Copy(typeof(ChannelWindow).Assembly.Location,Path.Combine(setupSource,"StrayStrayBaseball.Channel.dll"));
        string installedExe=DesktopSetup.Install(setupSource,Path.Combine(args[0],"programs"),desktop);
        string shortcut=DesktopSetup.CreateShortcut(installedExe,desktop);
        Check(Directory.GetFiles(desktop,"*.lnk").Length==1,"Repeated setup updates its own shortcut");
        var link=ShellShortcut.Read(shortcut);
        Check(link.Target==installedExe&&link.WorkingDirectory==Path.GetDirectoryName(installedExe),"Unicode shortcut target and working directory");
        ShellShortcut.Write(shortcut,link with{Description="unrelated shortcut"});
        byte[] unrelated=File.ReadAllBytes(shortcut);string alternative=DesktopSetup.CreateShortcut(installedExe,desktop);
        Check(shortcut!=alternative && unrelated.SequenceEqual(File.ReadAllBytes(shortcut)),"Unrelated existing shortcut is preserved");
        ChannelProtocol.Write(Path.Combine(args[0],"ui","channel.json"),new ChannelSettings{Failed=new(){2}});
        using(var window=new ChannelWindow(Path.Combine(args[0],"ui"),preview:true)){
            window.StartPosition=FormStartPosition.Manual;window.Location=new(-30000,-30000);window.Show();Application.DoEvents();
            Check(window.Visible&&window.ShowInTaskbar,"Initial channel window appears in taskbar");
            IEnumerable<Control> Descendants(Control parent){foreach(Control child in parent.Controls){yield return child;foreach(var nested in Descendants(child))yield return nested;}}
            var minimize=Descendants(window).OfType<Button>().Single(b=>b.Text=="トレイに収納する");
            var tray=(NotifyIcon)typeof(ChannelWindow).GetField("tray",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(window)!;
            var open=tray.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text=="チャンネルを開く");
            var settingsPath=Path.Combine(args[0],"ui","channel.json");var settings=File.ReadAllBytes(settingsPath);
            minimize.PerformClick();Application.DoEvents();
            Check(!window.Visible&&!window.ShowInTaskbar&&!window.IsDisposed&&tray.Visible,"Tray button hides taskbar window without disposing channel/icon");
            Check(settings.SequenceEqual(File.ReadAllBytes(settingsPath)),"Tray storage leaves settings unchanged");
            open.PerformClick();Application.DoEvents();Check(window.Visible&&window.ShowInTaskbar&&window.WindowState==FormWindowState.Normal,"Tray menu restores taskbar window");
            window.Close();Application.DoEvents();Check(!window.Visible&&!window.ShowInTaskbar&&!window.IsDisposed&&tray.Visible,"Close button also stores in tray");
            open.PerformClick();Application.DoEvents();Check(window.Visible&&window.ShowInTaskbar,"Restore after close-to-tray");
            using var bitmap=new Bitmap(window.Width,window.Height);window.DrawToBitmap(bitmap,new Rectangle(Point.Empty,window.Size));bitmap.Save(Path.Combine(args[0],"channel.png"));minimize.PerformClick();Application.DoEvents();
            Console.WriteLine("Tray UI PASS: storage button, taskbar removal, icon remains alive, restore menu, close-to-tray and unchanged settings.");
        }
        if(args.Contains("--ui-only"))return;
        Run(args).GetAwaiter().GetResult();
    }
    static async Task Run(string[] args)
    {
        string root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);
        object Release(int id,bool pre,bool marker=true)=>new{id,tag_name=$"v0.{id}.0",draft=false,prerelease=pre,published_at=$"2026-12-{id:00}T00:00:00Z",assets=marker?new[]{new{name=$"StrayStrayBaseball-v0.{id}.0-win-x64.zip",id=1,browser_download_url=$"https://github.com/muzudho/StrayStrayBaseball/releases/download/v0.{id}.0/game.zip",size=1,digest="sha256:"+new string('0',64)},new{name="StrayStrayBaseball-channel-protocol-v1.json",id=2,browser_download_url="",size=1,digest=""}}:new[]{new{name=$"StrayStrayBaseball-v0.{id}.0-win-x64.zip",id=1,browser_download_url="",size=1,digest=""}}};
        string json=JsonSerializer.Serialize(new[]{Release(1,false),Release(2,true),Release(3,false,false)});
        Check(ReleaseInstaller.Select(json,false)?.Id==1 && ReleaseInstaller.Select(json,true)?.Id==2,"Stable/prerelease policy and unsupported releases");
        string zip=Path.Combine(root,"good.zip");
        using(var archive=ZipFile.Open(zip,ZipArchiveMode.Create)){
            void FileInZip(string path,string data){using var writer=new StreamWriter(archive.CreateEntry(path).Open());writer.Write(data);}
            FileInZip("StrayStrayBaseball.exe","fixture");FileInZip("channel-protocol.json","{\"protocol\":1,\"product\":\"StrayStrayBaseball\",\"saveSchema\":1,\"executable\":\"StrayStrayBaseball.exe\"}");
        }
        byte[] bytes=File.ReadAllBytes(zip);string digest="sha256:"+Convert.ToHexString(SHA256.HashData(bytes));
        using var http=new HttpClient(new Reply(bytes));
        var installer=new ReleaseInstaller(http,Path.Combine(root,"install"));
        var release=new ChannelRelease(100,"v1.0.0",DateTimeOffset.UtcNow,new(1,"StrayStrayBaseball-v1.0.0-win-x64.zip","https://github.com/muzudho/StrayStrayBaseball/releases/download/v1.0.0/game.zip",bytes.Length,digest));
        var installed=await installer.Install(release,default);Check(File.Exists(Path.Combine(installed.Directory,"StrayStrayBaseball.exe")),"Verified install commits complete directory");
        try{await installer.Install(release with{Id=101,Asset=release.Asset with{Digest="sha256:"+new string('0',64)}},default);throw new Exception("Bad digest accepted");}catch(InvalidDataException){}
        string bad=Path.Combine(root,"bad.zip");using(var a=ZipFile.Open(bad,ZipArchiveMode.Create)){a.CreateEntry("../escape.txt");}
        try{ReleaseInstaller.Extract(bad,Path.Combine(root,"bad"));throw new Exception("Traversal accepted");}catch(InvalidDataException){}
        Check(!File.Exists(Path.Combine(root,"escape.txt")),"ZIP cannot escape destination");
        string profile=Path.Combine(root,"controller");using var controller=new ChannelController(profile);
        try{
            string imported=Path.Combine(root,"source-save.json.gz");
            File.WriteAllText(imported,"{\"Schema\":1,\"Product\":\"StrayStrayBaseball\"}");
            byte[] original=File.ReadAllBytes(imported);controller.ImportSave(imported);controller.ImportSave(imported);
            Check(original.SequenceEqual(File.ReadAllBytes(imported)) && original.SequenceEqual(File.ReadAllBytes(Path.Combine(profile,"profile","autosave.json"))),"Save import copies without changing source");
            await controller.RegisterLocal(args[1]);await controller.Tick();
            await Until(async()=>{await controller.Tick();return controller.Settings.Switch==null && controller.Settings.Current!=null;});
            var old=controller.Settings.Current!;
            using(var reconnected=new ChannelController(profile))
                Check(reconnected.HasProcess && reconnected.Settings.Run?.Pid==controller.Settings.Run?.Pid,"Channel reconnects to its own running child without restarting it");
            string broken=Path.Combine(root,"broken");Directory.CreateDirectory(broken);
            foreach(string f in Directory.GetFiles(args[1]))File.Copy(f,Path.Combine(broken,Path.GetFileName(f)));
            File.WriteAllText(Path.Combine(broken,"fail-startup"),"");
            controller.Settings.Available=new(999,"broken",broken);controller.SaveSettings();
            await Until(async()=>{await controller.Tick();return controller.Settings.Failed.Contains(999) && controller.HasProcess && controller.Settings.Switch==null;});
            Check(controller.Settings.Current==old,"Failed startup rolls version back once");
            Check(File.ReadAllText(Path.Combine(profile,"profile","autosave.json"))=="boundary-save","Rollback restores the boundary save, not the failed replacement");
            Check(Directory.GetFiles(Path.Combine(profile,"backups"),"failed-autosave.json",SearchOption.AllDirectories).Length==1,"Failed save retained for diagnosis");
            controller.StopWatching();Check(!controller.Settings.Watching && controller.HasProcess,"Stopping channel leaves game alive");
        }finally{
            if(controller.Settings.Run is {} run){ChannelProtocol.Write(Path.Combine(run.Session,"command.json"),new ChannelCommand(1,"stop"));
                using var p=Process.GetProcessById(run.Pid);if(!p.WaitForExit(5000))p.Kill();}
        }
        await RetryChecks.Run(root,args[1]);
        await ReconnectChecks.Run(root,args[1]);
        Console.WriteLine("PASS: release channels, SHA-256 install/rejection, ZIP traversal, real helper startup/update/rollback, save recovery, stop leaves game alive, UI render.");
    }
    static async Task Until(Func<Task<bool>> predicate)
    {var limit=DateTimeOffset.UtcNow.AddSeconds(90);while(DateTimeOffset.UtcNow<limit){if(await predicate())return;await Task.Delay(100);}throw new TimeoutException("Channel transition timed out");}
    sealed class Reply(byte[] bytes):HttpMessageHandler
    {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)});}
}
