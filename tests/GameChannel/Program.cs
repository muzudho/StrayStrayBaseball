using System.Diagnostics;
using System.Text.Json;
using StrayStrayBaseball;
using StrayStrayBaseball.ChannelLink;
using StrayStrayBaseball.Persistence;
var root=Path.GetFullPath(args[0]);var directory=Path.GetFullPath(args[1]);
Directory.CreateDirectory(root);
var save=Path.Combine(root,"profile","autosave.json");
Process Launch(string session)
{
    var start=new ProcessStartInfo(Path.Combine(directory,"StrayStrayBaseball.exe"))
        {UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=directory};
    foreach(var a in new[]{"--channel-session",session,"--channel-save",save})start.ArgumentList.Add(a);
    return Process.Start(start)!;
}
async Task<ChannelStatus> Ready(Process p,string session)
{
    var limit=DateTimeOffset.UtcNow.AddSeconds(30);
    while(DateTimeOffset.UtcNow<limit)
    {
        if(p.HasExited)throw new Exception("Game exited before ready: "+p.ExitCode);
        var state=ChannelProtocol.Read<ChannelStatus>(Path.Combine(session,"status.json"));
        if(state is {State:"ready"})return state;
        await Task.Delay(50);
    }
    throw new TimeoutException("Game did not report ready.");
}
async Task StopOwn(Process p)
{
    if(p.HasExited)return;
    p.CloseMainWindow();
    var exiting=p.WaitForExitAsync();
    if(await Task.WhenAny(exiting,Task.Delay(10000))!=exiting && !p.HasExited)
        p.Kill(); // exclusively the test-created process held by this Process object
    await p.WaitForExitAsync();
}
var session=Path.Combine(root,"first");Directory.CreateDirectory(session);
using(var p=Launch(session))
{
    try
    {
        await Ready(p,session);
        ChannelProtocol.Write(Path.Combine(session,"command.json"),new ChannelCommand(1,"update",DateTimeOffset.UtcNow));
        await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        if(p.ExitCode!=20 || new SaveStore(save).Load() is null)throw new Exception("Game did not save before update exit.");
    }finally{await StopOwn(p);}
}
var match=new Match(27,SeriesSchedule.At(3));
for(var i=0;i<12;i++)match.Advance();
var snapshot=SaveChecks.Snapshot(match,3,true);
new SaveStore(save).Write(snapshot);
session=Path.Combine(root,"resumed");Directory.CreateDirectory(session);
using(var p=Launch(session))
{
    try
    {
        await Ready(p,session);
        var restored=new SaveStore(save).Load()!;
        if(restored.CompletedGames!=3 || JsonSerializer.Serialize(restored.Match)!=JsonSerializer.Serialize(snapshot.Match) || !restored.ActivePlay)
            throw new Exception("Real game did not resume the saved match and play.");
    }finally{await StopOwn(p);}
}
new SaveStore(save).Write(snapshot with{Paused=true});
session=Path.Combine(root,"paused");Directory.CreateDirectory(session);
using(var p=Launch(session))
{
    try
    {
        var state=await Ready(p,session);if(state.Mode!="manual")throw new Exception("Pause was not restored.");
        ChannelProtocol.Write(Path.Combine(session,"command.json"),new ChannelCommand(1,"update",DateTimeOffset.UtcNow));
        await Task.Delay(2200);
        if(p.HasExited)throw new Exception("Paused game exited for an update.");
    }finally{await StopOwn(p);}
}
Console.WriteLine("Real game channel PASS: save-before-exit20, mid-play resume and paused update deferral with isolated profile.");
