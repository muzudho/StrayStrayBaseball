using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

public static class MotionChecks
{
    internal static Match Example(PlayKind kind,bool exchange=false,bool final=false)
    {
        var match=new Match(7,SeriesSchedule.At(3));
        if(final)
        {
            for(var i=0;i<54;i++)match.ResolveForCheck(PlayKind.Strikeout);
            return match;
        }
        if(kind is PlayKind.Steal or PlayKind.CaughtStealing or PlayKind.Double or PlayKind.HomeRun)
            match.ResolveForCheck(PlayKind.Single);
        if(kind==PlayKind.HomeRun)match.ResolveForCheck(PlayKind.Single);
        if(exchange)for(var i=0;i<2;i++)match.ResolveForCheck(PlayKind.Strikeout);
        match.ResolveForCheck(kind);return match;
    }
    public static void Run()
    {
        var samples=0;
        foreach(var kind in Enum.GetValues<PlayKind>())
        {
            var match=Example(kind);CheckEvent(match,ref samples);
            if(kind is PlayKind.GroundOut or PlayKind.FlyOut or PlayKind.Strikeout or PlayKind.CaughtStealing)
                CheckEvent(Example(kind,true),ref samples);
        }
        CheckEvent(Example(PlayKind.Strikeout,final:true),ref samples);
        var randomMatches=0;var steals=0;
        for(var seed=0;seed<32;seed++)
        {
            var match=new Match(seed,SeriesSchedule.At(seed%18));
            while(!match.Finished)
            {
                match.Advance();
                if(match.LastEvent!.Kind is PlayKind.Steal or PlayKind.CaughtStealing)steals++;
                var ids=match.BaseRunners.Where(x=>x>=0).ToArray();
                if(ids.Distinct().Count()!=ids.Length || ids.Any(id=>id==match.BatterSlot))
                    throw new InvalidOperationException("A batter/runner identity occupies two live positions.");
                for(var i=0;i<3;i++)if(match.Bases[i]!=(match.BaseRunners[i]>=0))
                    throw new InvalidOperationException("Runner occupancy and identities disagree.");
            }
            randomMatches++;
        }
        if(steals==0)throw new InvalidOperationException("Automatic matches never attempted a steal.");
        foreach(var home in new[]{false,true})for(var slot=0;slot<9;slot++)
        {
            foreach(var path in new[]{PlayMotion.ReturnPath(PlayMotion.Fielders[slot],home,slot),
                PlayMotion.ExitPath(home,slot,PlayMotion.Fielders[slot])})
            {
                var usedStairs=false;
                for(var i=0;i<=300;i++)
                {
                    var p=PlayMotion.Along(path,i/300f);
                    if(p.Y<-.35f&&!Dugouts.Contains(p.X,p.Z))
                        throw new InvalidOperationException("A player moved below unexcavated ground.");
                    if(Vector3.Distance(p,Dugouts.StairBottom(home))<1.5f)usedStairs=true;
                }
                if(!usedStairs)throw new InvalidOperationException("Bench route skipped the stairs.");
            }
        }
        var homer=new RunnerMove(0,0,4);
        var route=new[]{PlayMotion.BatterBox,PlayMotion.Bases[1],PlayMotion.Bases[2],PlayMotion.Bases[3],PlayMotion.Bases[4]};
        var length=Enumerable.Range(1,4).Sum(i=>Vector3.Distance(route[i-1],route[i]));
        var travelled=0f;
        for(var i=1;i<5;i++)
        {
            travelled+=Vector3.Distance(route[i-1],route[i]);
            if(Vector3.Distance(PlayMotion.RunnerPosition(homer,travelled/length),route[i])>.001f)
                throw new InvalidOperationException("A runner cut across a base.");
        }
        Console.WriteLine($"Motion PASS: {samples} play samples, hit/out/steal/exchange/final endpoints, 36 stair routes, base corners, {randomMatches} full matches and {steals} steal attempts.");
    }
    internal static void CheckEvent(Match match,ref int samples)
    {
        var play=match.LastEvent!;
        var duration=PlayMotion.Duration(play);
        Dictionary<(int,int),Vector3>? previous=null;
        Dictionary<(StaffRole,int),Vector3>? priorStaff=null;
        for(var sample=0;sample<=120;sample++)
        {
            var age=sample*duration/120;
            var frame=PlayMotion.Sample(match,play,age);
            if(!float.IsFinite(frame.Ball.LengthSquared()))throw new InvalidOperationException("Nonfinite ball position.");
            if(frame.Actors.Count!=22 || frame.Actors.Select(a=>(a.Club.Id,a.PlayerIndex)).Distinct().Count()!=22)
                throw new InvalidOperationException("Actors were lost or duplicated.");
            var positions=frame.Actors.ToDictionary(a=>(a.Club.Id,a.PlayerIndex),a=>a.Position);
            foreach(var p in positions.Values)
                if(!float.IsFinite(p.LengthSquared()))throw new InvalidOperationException("Nonfinite actor position.");
            if(previous is not null)
                foreach(var (key,p) in positions)
                    if(Vector3.Distance(p,previous[key])/(duration/120)>60)
                        throw new InvalidOperationException($"Actor teleported during {play.Kind}: {key} at {age}.");
            var staff=frame.Staff??throw new InvalidOperationException("Missing officials/coaches.");
            if(staff.Count!=14)throw new InvalidOperationException("Wrong staff count.");
            var staffPositions=staff.ToDictionary(a=>(a.Role,a.Club?.Id??-1),a=>a.Position);
            foreach(var (key,p) in staffPositions){
                if(p.Y<-.35f&&!Dugouts.Contains(p.X,p.Z))throw new InvalidOperationException("Staff moved below solid ground.");
                if(priorStaff is not null&&Vector3.Distance(p,priorStaff[key])/(duration/120)>60)
                    throw new InvalidOperationException("A coach or manager teleported.");
            }
            priorStaff=staffPositions;previous=positions;samples++;
        }
        var end=PlayMotion.Sample(match,play,duration);
        var ready=PlayMotion.Sample(match,null,0);
        foreach(var actor in end.Actors)
        {
            var expected=ready.Actors.Single(a=>a.Club.Id==actor.Club.Id&&a.PlayerIndex==actor.PlayerIndex);
            if(Vector3.Distance(actor.Position,expected.Position)>.01f)
                throw new InvalidOperationException($"Motion did not reconcile with match state: {play.Kind}, {actor.Club.Id}/{actor.Slot}, {actor.Position} vs {expected.Position}.");
        }
        foreach(var actor in end.Staff!){
            var expected=ready.Staff!.Single(a=>a.Role==actor.Role&&a.Club?.Id==actor.Club?.Id);
            if(Vector3.Distance(actor.Position,expected.Position)>.01f)
                throw new InvalidOperationException("Staff did not return to the next formation.");
        }
        if(play.Kind is PlayKind.Steal or PlayKind.CaughtStealing)
        {
            var move=play.Movements.Single();
            if(move.From<1 || move.To!=move.From+1 || move.Out!=(play.Kind==PlayKind.CaughtStealing))
                throw new InvalidOperationException("Steal motion and result disagree.");
            var atArrival=PlayMotion.Sample(match,play,4.4f).Ball;
            var distance=Vector3.Distance(atArrival,PlayMotion.Bases[move.To]+Vector3.Up*1.1f);
            if(play.Kind==PlayKind.Steal?distance<.5f:distance>.01f)
                throw new InvalidOperationException("Steal throw arrived on the wrong side of the safe/out timing.");
        }
    }
}
