using Microsoft.Xna.Framework;
using System.Text.Json;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball.Presentation;
public static class InfieldChecks
{
    internal static Match Example(int stadium=0,int side=1,bool exchange=false){
        var club=Clubs.All[stadium];var m=new Match(7,new Fixture(Clubs.All[(stadium+1)%Clubs.All.Count],club,1,1));
        m.ResolveForCheck(PlayKind.Single);if(exchange){m.ResolveForCheck(PlayKind.Strikeout);m.ResolveForCheck(PlayKind.Strikeout);}
        var p=InfieldParks.Point(side,56,Math.Min(12,InfieldParks.Get(stadium).FoulWidth-2));
        m.ResolveForCheck(PlayKind.FlyOut,foul:new(p.X,p.Z,side>0?1:2));return m;
    }
    public static void Run(){
        var moon=InfieldParks.Get(0);var occupied=0;var seats=0;
        for(var row=0;row<moon.Rows;row++)for(var col=0;col<18;col++)foreach(var side in new[]{-1,1}){seats++;if(InfieldParks.Occupied(0,row,col,side))occupied++;}
        if(moon.Seating!=InfieldSeating.Grandstand||moon.Rows<6||occupied==0||occupied>=seats/10)throw new Exception("Lavish Moon park is no longer mostly empty.");
        foreach(var site in StadiumDirectory.All){
            var mesh=InfieldSeatingMesh.Build(site.Id,Clubs.All[site.HomeClubId??0]);var width=InfieldParks.Get(site.Id).FoulWidth;
            if(mesh.Vertices.Count==0||mesh.Vertices.Count/3>12000||mesh.Vertices.Any(v=>!float.IsFinite(v.Position.LengthSquared())||v.Position.Y>.2f&&InfieldParks.Depth(v.Position.X,v.Position.Z)<width-.2f))throw new Exception("Seating intrudes into the playable foul strip.");
        }
        var wide=0;var narrow=0;
        for(uint seed=1;seed<=12000;seed++){
            var w=FoulCatchGenerator.Create(PlayKind.Single,0,2,new MatchRandom(seed));var n=FoulCatchGenerator.Create(PlayKind.Single,1,2,new MatchRandom(seed));
            if(w is not null){wide++;FoulCatchRules.Validate(w,0,PlayKind.FlyOut);}if(n is not null){narrow++;if(w is null)throw new Exception("Wider ground lost a catch available in the narrow ground.");}
        }
        if(wide<=narrow||narrow==0)throw new Exception("Foul width has no pitching effect.");
        var samples=0;
        foreach(var club in Clubs.All)foreach(var side in new[]{-1,1})foreach(var exchange in new[]{false,true}){
            var m=Example(club.Id,side,exchange);var play=m.LastEvent!;var f=play.FoulCatch!;FoulCatchRules.Validate(f,club.Id,play.Kind);
            if(play.Kind!=PlayKind.FlyOut||m.HomeScore!=0||m.AwayScore!=0||play.Movements.Any(move=>move.To==4)||exchange!=play.HalfEnded||!exchange&&m.BaseRunners[0]!=0)throw new Exception("Foul catch changed runners or score incorrectly.");
            var at=PlayMotion.Sample(m,play,FoulCatchRules.CatchSeconds);var fielder=at.Actors.Single(a=>a.Club.Id==club.Id&&a.Slot==f.FielderSlot);
            if(Vector2.Distance(new(fielder.Position.X,fielder.Position.Z),new(f.X,f.Z))>.001f||Vector3.Distance(at.Ball,new(f.X,1.4f,f.Z))>.001f)throw new Exception("Fielder and foul popup do not meet.");
            var batter=m.IndividualStatistics(play.BattingHome,m.PlayerIndex(play.BattingHome,play.BatterSlot));
            if(batter.PlateAppearances!=1||batter.Hits!=0)throw new Exception("Foul catch did not count as a hitless plate appearance.");
            var saved=JsonSerializer.Serialize(m.Capture());var restored=Match.Restore(JsonSerializer.Deserialize<MatchState>(saved)!,m.Fixture);
            if(JsonSerializer.Serialize(restored.Capture())!=saved)throw new Exception("Foul catch did not restore.");
            MotionChecks.CheckEvent(m,ref samples);if(JsonSerializer.Serialize(m.Capture())!=saved)throw new Exception("Foul view mutated state.");
        }
        var natural=0;
        for(var seed=1;seed<=16;seed++){
            var m=new Match(seed);while(!m.Finished){m.Advance();if(m.LastEvent?.FoulCatch is {} foul){natural++;FoulCatchRules.Validate(foul,m.Fixture.Home.Id,m.LastEvent.Kind);}}
        }
        if(natural==0)throw new Exception("Automatic matches never produced a foul catch.");
        var invalid=Example();try{_=Match.Restore(invalid.Capture() with{ParkVersion=0},invalid.Fixture);throw new Exception("Legacy state accepted new foul metadata.");}catch(InvalidDataException){}
        var legacy=Match.Restore(new Match(7).Capture() with{ParkVersion=0},Fixture.Default);while(!legacy.Finished){legacy.Advance();if(legacy.LastEvent?.FoulCatch is not null)throw new Exception("Old match acquired new park rules.");}
        Console.WriteLine($"Infield PASS: ten seating/width profiles, Moon {occupied}/{seats} ordinary infield seats occupied, wide/narrow {wide}/{narrow} catches from the same 12000 popups, {samples} motion samples, {natural} automatic foul outs, held runners and exact saves.");
    }
}
