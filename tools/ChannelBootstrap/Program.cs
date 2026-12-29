using System.Diagnostics;
using StrayStrayBaseball;
using StrayStrayBaseball.Persistence;
using StrayStrayBaseball.Channel;
internal static class Program
{
    [STAThread] static void Main(string[] args)
    {
        if(args.Length<1)throw new ArgumentException("Pass the published channel directory.");
        if(args.Contains("--install-only")){
            var installed=DesktopSetup.Install(Path.GetFullPath(args[0]));Console.WriteLine("Installed channel: "+installed);return;
        }
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var root=Path.Combine(local,"StrayStrayBaseball.Channel");
        var save=Path.Combine(root,"profile","autosave.json");
        if(!File.Exists(save))
        {
            var normal=Path.Combine(local,"StrayStrayBaseball","autosave.json");
            var previous=new SaveStore(normal).Load();
            var initial=previous??(SaveChecks.Snapshot(new Match(7)) with{
                Playing=false,MatchStarted=false,IntroAge=0,ActionCamera=false});
            new SaveStore(save).Write(initial);
        }
        using(var controller=new ChannelController(root))
        {
            if(args.Contains("--stage-latest"))
            {
                using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(15)};
                http.DefaultRequestHeaders.UserAgent.ParseAdd("StrayStrayBaseball.Channel/0.1.0");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                var installer=new ReleaseInstaller(http,root);
                var release=installer.Latest(true,default).GetAwaiter().GetResult()??throw new InvalidOperationException("No compatible release.");
                controller.Settings.Available=installer.Install(release,default).GetAwaiter().GetResult();
                controller.SaveSettings();Console.WriteLine("Verified game release ready: "+release.Tag);
            }
            if(args.Contains("--watch"))controller.StartWatching();
        }
        var executable=DesktopSetup.Install(Path.GetFullPath(args[0]));
        Process.Start(new ProcessStartInfo(executable){UseShellExecute=true});
        Console.WriteLine("Installed channel: "+executable);
        Console.WriteLine("Profile: "+root);
    }
}
