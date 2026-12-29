using Microsoft.Xna.Framework;
using System.Text.Json;
using StrayStrayBaseball.Persistence;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public static class StaffChecks
{
    internal static Match ChangeExample(bool home){
        var m=new Match(7,SeriesSchedule.At(home?0:3));
        while(m.Inning<4 || m.Bottom==home)m.ResolveForCheck(PlayKind.Strikeout);
        m.Advance();if(m.LastEvent?.Change is null)throw new Exception("Missing inning-start relief.");return m;
    }
    public static void Run(){
        foreach(var home in new[]{false,true}){
            var camera=BaseballScene.ScorerInspectionCamera(home);
            var torso=Matrix.CreateTranslation(0,-.5f,0)*Matrix.CreateScale(.96f)*Matrix.CreateRotationY(home?-MathF.PI/2:MathF.PI/2)*Matrix.CreateTranslation(StaffMotion.ScorerBench(home));
            var view=Matrix.CreateLookAt(camera.Position,camera.Target,Vector3.Up);
            var projection=Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.Fov),(float)GameLayout.UpperHalf.Width/GameLayout.UpperHalf.Height,.1f,2500);
            foreach(var local in new[]{new Vector3(0,1.81f,0),new(0,.99f,.44f),new(0,.9f,0)}){
                var point=Vector3.Transform(local,torso);var clip=Vector4.Transform(new Vector4(point,1),view*projection);
                if(clip.W<=0||Math.Abs(clip.X/clip.W)>.9f||Math.Abs(clip.Y/clip.W)>.9f)throw new Exception("Scorer head/book clipped in inspection camera.");
                foreach(var edge in new[]{21.6f,22f}){
                    var t=((home?edge:-edge)-camera.Position.X)/(point.X-camera.Position.X);var y=MathHelper.Lerp(camera.Position.Y,point.Y,t);
                    if(t is <=0 or >=1||y<=-.3f||y>=1.41f)throw new Exception("Scorer view crosses retaining wall or roof beam.");
                }
            }
        }
        var ui=new UiCatalog();var changes=0;
        foreach(var club in Clubs.All){
            var roster=Enumerable.Range(0,PlayerDirectory.Count).Select(i=>PlayerDirectory.Get(club,i)).ToArray();
            LeagueIdentity.ValidateNumbers(roster);
            foreach(var p in roster){_=ui[p.NameKey];_=ui[p.OccupationKey];}
        }
        foreach(var home in new[]{false,true}){
            var m=ChangeExample(home);var p=m.LastEvent!;var c=p.Change!;
            if(c.Home!=home||c.Outgoing!=0||c.Incoming!=9||m.Outs!=0||m.Bases.Any(b=>b))throw new Exception("Wrong relief identity/boundary.");
            var before=JsonSerializer.Serialize(m.Capture());
            Dictionary<(int,int),Vector3>? previous=null;
            for(var i=0;i<=240;i++){
                var age=i*.1f;var frame=PlayMotion.Sample(m,p,age);
                if(frame.Actors.Count!=22||frame.Actors.Select(a=>(a.Club.Id,a.PlayerIndex)).Distinct().Count()!=22)
                    throw new Exception("Relief duplicated or lost a player.");
                if(frame.Staff?.Count!=14||frame.Staff.Count(a=>a.Club is null)!=4||frame.Staff.Count(a=>a.Role==StaffRole.Scorer)!=2)
                    throw new Exception("Missing staff.");
                var positions=frame.Actors.ToDictionary(a=>(a.Club.Id,a.PlayerIndex),a=>a.Position);
                foreach(var a in frame.Actors){
                    if(!float.IsFinite(a.Position.LengthSquared())||a.Position.Y<-.35f&&!Dugouts.Contains(a.Position.X,a.Position.Z))
                        throw new Exception("Relief player entered unexcavated ground.");
                    if(previous is not null&&Vector3.Distance(previous[(a.Club.Id,a.PlayerIndex)],a.Position)>3.0f)
                        throw new Exception("Relief player teleported.");
                }
                foreach(var a in frame.Staff!){
                    if(!float.IsFinite(a.Position.LengthSquared())||a.Position.Y<-.35f&&!Dugouts.Contains(a.Position.X,a.Position.Z))
                        throw new Exception("Staff entered unexcavated ground.");
                }
                previous=positions;
                var saved=SaveChecks.Snapshot(m,home?0:3,true) with{Elapsed=age};
                var restored=Match.Restore(SaveStore.Parse(JsonSerializer.Serialize(saved)).Match,m.Fixture);
                if(restored.Pitcher(home)!=9||JsonSerializer.Serialize(restored.Capture())!=before)throw new Exception("Mid-relief save lost state.");
            }
            var ending=PlayMotion.Sample(m,p,24);var ready=PlayMotion.Sample(m,null,0);
            foreach(var actor in ending.Actors){
                var target=ready.Actors.Single(a=>a.Club.Id==actor.Club.Id&&a.PlayerIndex==actor.PlayerIndex);
                if(Vector3.Distance(target.Position,actor.Position)>.01f)throw new Exception("Relief endpoint does not match live state.");
            }
            if(before!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Relief rendering changed state.");
            // First batting-order position now belongs to the new pitcher; the outgoing player's record remains unchanged.
            var oldStats=m.IndividualStatistics(home,0);
            while(m.Bottom!=home)m.ResolveForCheck(PlayKind.Strikeout);
            while(m.BatterSlot!=0)m.ResolveForCheck(PlayKind.Strikeout);
            m.ResolveForCheck(PlayKind.Single);
            if(m.IndividualStatistics(home,9).Hits!=1||m.IndividualStatistics(home,0)!=oldStats)
                throw new Exception("Replacement inherited or overwrote outgoing statistics.");
        }
        for(var seed=0;seed<32;seed++){
            var m=new Match(seed);var plate=0;
            while(!m.Finished){
                var runs=m.HomeScore+m.AwayScore;var old=m.Capture();m.Advance();
                if(m.LastEvent!.Change is not null){
                    changes++;if(m.HomeScore+m.AwayScore!=runs||m.Outs!=old.Outs||m.Bottom!=old.Bottom||m.BatterSlot!=(m.Bottom?old.HomeBatter:old.AwayBatter))
                        throw new Exception("Relief changed a batting result.");
                }else if(m.LastEvent.Kind is not (PlayKind.Steal or PlayKind.CaughtStealing))plate++;
            }
            if(m.Pitcher(true)!=10||m.Pitcher(false)!=10||m.Capture().Statistics!.Home.Concat(m.Capture().Statistics!.Away).Sum(s=>s.PlateAppearances)!=plate)
                throw new Exception("Full-match relief or plate appearance totals wrong.");
        }
        // A pre-relief version's nine-entry save still resumes with its original starter and totals.
        var legacy=new Match(7);var ls=legacy.Capture();var stats=ls.Statistics!;
        var resumed=Match.Restore(ls with{Pitchers=null,Statistics=stats with{Home=stats.Home.Take(9).ToArray(),Away=stats.Away.Take(9).ToArray()}},legacy.Fixture);
        if(resumed.Pitcher(true)!=0||resumed.Capture().Statistics!.Home.Length!=PlayerDirectory.Count)throw new Exception("Legacy roster conversion failed.");
        var late=new Match(9);
        while(late.Inning<8)late.ResolveForCheck(PlayKind.Strikeout);
        var lateState=late.Capture();late=Match.Restore(lateState with{Pitchers=null},late.Fixture);
        late.Advance();if(late.LastEvent?.Change is not {Outgoing:0,Incoming:10})throw new Exception("Late legacy save did not choose the late-inning reliever.");
        late.Advance();if(late.LastEvent?.Change is not null)throw new Exception("Late legacy save caused back-to-back visits.");
        Console.WriteLine($"Staff PASS: 112 players, 14 staff, 482 relief/save samples, separate replacement statistics, legacy saves and {changes} automatic pitching changes.");
    }
}
