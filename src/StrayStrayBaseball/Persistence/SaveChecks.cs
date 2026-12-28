using System.Text.Json;
namespace StrayStrayBaseball.Persistence;
public static class SaveChecks
{
    public static SessionSave Snapshot(Match match,int completed=0,bool active=false)=>new(
        1,SaveStore.Product,completed,match.Capture(),true,false,true,true,false,7,active,active?1.1:0,
        false,0,false,0,0,false,false,true,0,0,DateTimeOffset.UtcNow);
    public static void Run()
    {
        var directory=Path.Combine(Path.GetFullPath("artifacts"),"save-checks",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);var store=new SaveStore(Path.Combine(directory,"autosave.json"));
        for(var seed=1;seed<=32;seed++)
        {
            var completed=seed%18;var match=new Match(seed,SeriesSchedule.At(completed));
            for(var i=0;i<seed+3&&!match.Finished;i++){match.FavorRookie=i%3==0;match.Advance();}
            var snap=Snapshot(match,completed,match.LastEvent is not null);
            store.Write(snap);var loaded=store.Load()!;
            var restored=Match.Restore(loaded.Match,SeriesSchedule.At(loaded.CompletedGames));
            for(var i=0;i<200&&!match.Finished;i++)
            {
                match.Advance();restored.Advance();
                if(JsonSerializer.Serialize(match.Capture())!=JsonSerializer.Serialize(restored.Capture()))
                    throw new InvalidOperationException("Random continuation changed after restore.");
            }
            if(!restored.Finished)throw new InvalidOperationException("Restored match did not finish.");
        }
        var good=Snapshot(new Match(7));store.Write(good);store.Write(good with{Paused=true});
        File.WriteAllText(store.PathName,"broken JSON");
        if(store.Load()!.Paused)throw new InvalidOperationException("Backup recovery failed.");
        File.WriteAllText(store.PathName,JsonSerializer.Serialize(good with{Schema=2}));
        try{store.Load();throw new Exception("Future save accepted.");}catch(FutureSaveException){}
        if(!File.ReadAllText(store.PathName).Contains("\"Schema\":2"))throw new InvalidOperationException("Future save was overwritten.");
        try{SaveStore.Validate(good with{Match=good.Match with{RandomState=0}});throw new Exception("Invalid RNG accepted.");}
        catch(InvalidDataException){}
        try{SaveStore.Validate(good with{Elapsed=double.NaN});throw new Exception("Nonfinite timer accepted.");}
        catch(InvalidDataException){}
        Console.WriteLine("Save PASS: 32 complete deterministic continuations, atomic backup recovery, future-schema protection and invalid state rejection.");
    }
}
