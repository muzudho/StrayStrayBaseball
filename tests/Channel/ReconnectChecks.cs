using StrayStrayBaseball.Channel;
using StrayStrayBaseball.ChannelLink;
using System.Diagnostics;
using System.Net;
internal static class ReconnectChecks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static async Task Run(string root,string helper){
        foreach(var updating in new[]{false,true}){
            var profile=Path.Combine(root,updating?"reattach-update":"reattach-stop");var started=await Start(profile,helper);
            using var controller=new ChannelController(profile,new EmptyFeed());
            try{
                Check(controller.HasProcess&&controller.Settings.Run?.Pid==started.Pid,"Reattach owns same verified live game");
                if(updating)controller.Settings.Available=new(2,"test-next",helper);controller.SaveSettings();
                ChannelProtocol.Write(Path.Combine(started.Session,"command.json"),new ChannelCommand(1,updating?"update":"stop"));
                await Until(async()=>{await controller.Tick();return updating?controller.Settings.Current?.Id==2&&controller.Settings.Switch is null:controller.Settings.Run is null;});
                Check(updating?controller.HasProcess&&controller.Settings.Watching:!controller.HasProcess&&!controller.Settings.Watching,"Reconnected exit transition");
                Check(!File.Exists(Path.Combine(profile,"channel.log")),"Pinned process retains readable exit code without error loop");
                if(updating)Check(File.ReadAllText(Path.Combine(profile,"profile","autosave.json"))=="boundary-save","Reattached update preserves boundary save");
            }finally{await Stop(controller.Settings.Run);await Stop(started);}
        }
        var recovery=Path.Combine(root,"dead-update");var old=await Start(recovery,helper);
        ChannelProtocol.Write(Path.Combine(old.Session,"command.json"),new ChannelCommand(1,"update"));
        await Until(()=>Task.FromResult(!Exists(old.Pid)));
        var settings=ChannelProtocol.Read<ChannelSettings>(Path.Combine(recovery,"channel.json"))!;settings.Available=new(2,"test-next",helper);ChannelProtocol.Write(Path.Combine(recovery,"channel.json"),settings);
        using(var controller=new ChannelController(recovery,new EmptyFeed())){
            try{Check(controller.Settings.Watching&&!controller.HasProcess,"Saved update recovery stays armed");await Until(async()=>{await controller.Tick();return controller.Settings.Current?.Id==2&&controller.Settings.Switch is null;});Check(controller.HasProcess,"Dead-process update recovered");}
            finally{await Stop(controller.Settings.Run);}
        }
        foreach(var bad in new[]{"ready","wrong-pid","old-time"}){
            var profile=Path.Combine(root,"invalid-status-"+bad);var session=Path.Combine(profile,"session");
            var run=old with{Session=session};var status=new ChannelStatus(1,bad=="wrong-pid"?old.Pid+1:old.Pid,bad=="ready"?"ready":"saved-exit","watching",42,"test","fixture",bad=="old-time"?old.Started.AddMinutes(-1):DateTimeOffset.UtcNow);
            ChannelProtocol.Write(Path.Combine(session,"status.json"),status);ChannelProtocol.Write(Path.Combine(profile,"channel.json"),new ChannelSettings{Watching=true,Current=old.Release,Available=new(2,"test-next",helper),Run=run});
            using var controller=new ChannelController(profile,new EmptyFeed());Check(!controller.Settings.Watching&&!controller.HasProcess&&controller.Settings.Run is null,"Unverified dead-process status must not auto launch");
        }
        Console.WriteLine("Reconnect PASS: detached launcher live reattach, normal exit, update exit20/save/resume, no error loop, dead saved-update recovery, wrong PID/state/time rejection.");
    }
    static async Task<ActiveRun> Start(string profile,string helper){
        var session=Path.Combine(profile,"session");var save=Path.Combine(profile,"profile","autosave.json");Directory.CreateDirectory(session);
        var start=new ProcessStartInfo(Path.Combine(helper,"StrayStrayBaseball.exe")){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=helper};foreach(var arg in new[]{"--channel-session",session,"--channel-save",save})start.ArgumentList.Add(arg);
        var process=Process.Start(start)!;var run=new ActiveRun(new(1,"test-old",helper),session,process.Id,new DateTimeOffset(process.StartTime.ToUniversalTime()));
        try{await Until(()=>Task.FromResult(ChannelProtocol.Read<ChannelStatus>(Path.Combine(session,"status.json"))?.State=="ready"));}
        catch{await Stop(run);throw;}finally{process.Dispose();} // Original launcher's handle is deliberately closed before the tested reattach.
        ChannelProtocol.Write(Path.Combine(profile,"channel.json"),new ChannelSettings{Watching=true,Current=run.Release,Run=run});return run;
    }
    static bool Exists(int pid){try{using var process=Process.GetProcessById(pid);return !process.HasExited;}catch(ArgumentException){return false;}}
    static async Task Until(Func<Task<bool>> predicate){var limit=DateTimeOffset.UtcNow.AddSeconds(90);while(DateTimeOffset.UtcNow<limit){if(await predicate())return;await Task.Delay(100);}throw new TimeoutException("Reconnect transition timed out");}
    static async Task Stop(ActiveRun? run){
        if(run is null)return;
        try{using var process=Process.GetProcessById(run.Pid);if(Math.Abs((process.StartTime.ToUniversalTime()-run.Started.UtcDateTime).TotalSeconds)>2||!string.Equals(process.MainModule?.FileName,Path.Combine(run.Release.Directory,"StrayStrayBaseball.exe"),StringComparison.OrdinalIgnoreCase))throw new Exception("Refuse to stop unowned test process");ChannelProtocol.Write(Path.Combine(run.Session,"command.json"),new ChannelCommand(1,"stop"));var task=process.WaitForExitAsync();if(await Task.WhenAny(task,Task.Delay(10000))!=task&&!process.HasExited)process.Kill();await process.WaitForExitAsync();}catch(ArgumentException){}
    }
    sealed class EmptyFeed:HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[]")});}
}
