using Microsoft.Xna.Framework;
using System.Text.Json;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball.Presentation;
public static class SurfaceChecks
{
    internal static Match Example(int stadium=0){
        var club=Clubs.All[stadium];var fixture=new Fixture(Clubs.All[(stadium+1)%Clubs.All.Count],club,1,1);
        var match=new Match(7,fixture);var result=GroundBallGenerator.Create(PlayKind.GroundOut,stadium,1,new MatchRandom(9),force:true);
        match.ResolveForCheck(result.Kind,result.Path);return match;
    }
    public static void Run(){
        var moon=GroundMaterials.For(0);if(moon.Infield!=GroundMaterial.Soil||moon.Outfield!=GroundMaterial.NaturalGrass||!StadiumConditions.Get(0).Lavish)throw new Exception("Moonstrays ground or lavish facilities changed.");
        foreach(var site in StadiumDirectory.All){var pair=GroundMaterials.For(site.Id);
            if(GroundMaterials.At(site.Id,new(0,-20))!=pair.Infield||GroundMaterials.At(site.Id,new(0,-80))!=pair.Outfield)throw new Exception("Surface classification differs from field boundary.");
            var mesh=BaseballScene.BuildStadium(site.HomeClubId is {} home?Clubs.All[home]:Clubs.Moonstrays,site.HomeClubId is null?site.Id:null);
            if(mesh.Vertices.Count/3>90000||!mesh.Vertices.Any(v=>v.Color==SurfacePresentation.ColorOf(pair.Infield))||!mesh.Vertices.Any(v=>v.Color==SurfacePresentation.ColorOf(pair.Outfield)))throw new Exception("Surface color missing or venue budget exceeded.");
            var condition=StadiumConditions.Get(site.Id);
            if(condition.Shape==StadiumShape.RiverBank&&ConstrainedStadium.Rows(site.Id,0,site.HomeClubId is null)!=0||condition.Shape==StadiumShape.BuildingWalls&&ConstrainedStadium.Rows(site.Id,0,site.HomeClubId is null)!=0)throw new Exception("Stands still cover constrained land.");
        }
        var samples=0;
        foreach(var club in Clubs.All){var match=Example(club.Id);var play=match.LastEvent!;var ground=play.GroundBall!;var contact=ground.Boundary!;
            if(!contact.Irregular||!contact.CausedHit||play.Kind!=PlayKind.Single||match.Outs!=0||match.AwayScore!=0||match.BaseRunners[0]!=0)throw new Exception("Irregular ground ball did not become a live single.");
            var time=GroundBallTrajectory.ContactSeconds(ground);var before=GroundBallTrajectory.Sample(ground,time-.0001f,club.Id);var after=GroundBallTrajectory.Sample(ground,time+.0001f,club.Id);
            if(Vector3.Distance(before,after)>.05f||SurfacePresentation.IrregularVisible(play,time-.01f)||!SurfacePresentation.IrregularVisible(play,time))throw new Exception("Boundary contact teleported or was announced early.");
            if(SurfacePresentation.IrregularMessageKey(play,time)!="irregularBounce"||SurfacePresentation.IrregularMessageKey(play,PlayTiming.ActionSeconds(play))!="irregularHit")throw new Exception("Irregular hit was revealed before the play finished.");
            var saved=JsonSerializer.Serialize(match.Capture());var restored=Match.Restore(JsonSerializer.Deserialize<MatchState>(saved)!,match.Fixture);
            if(JsonSerializer.Serialize(restored.Capture())!=saved)throw new Exception("Ground-ball metadata did not round-trip.");
            MotionChecks.CheckEvent(match,ref samples);if(JsonSerializer.Serialize(match.Capture())!=saved)throw new Exception("Drawing changed surface outcome.");
            for(var step=0;step<=200;step++){var p=GroundBallTrajectory.Sample(ground,ground.PickupSeconds*step/200,club.Id);if(!float.IsFinite(p.LengthSquared())||p.Y<.19f)throw new Exception("Ground ball went below the surface.");}
        }
        var irregular=0;var converted=0;var ordinary=0;
        for(var seed=1;seed<=24;seed++){var m=new Match(seed,new Fixture(Clubs.Moonstrays,Clubs.All[seed%Clubs.All.Count],1,1));
            if(m.Fixture.Away.Id==m.Fixture.Home.Id)m=new Match(seed);
            for(var turn=0;turn<1000&&!m.Finished;turn++){m.Advance();if(m.LastEvent?.GroundBall is {} g){GroundBallTrajectory.Validate(g,m.Fixture.Home.Id,m.LastEvent.Kind);if(g.Boundary?.Irregular==true){irregular++;if(g.Boundary.CausedHit)converted++;}else ordinary++;}}
            if(!m.Finished)throw new Exception("Surface match never completed.");
        }
        if(irregular==0||converted==0||ordinary==0)throw new Exception("Automatic games did not contain normal and irregular ground balls.");
        var legacy=Match.Restore(new Match(7).Capture() with{SurfaceVersion=0},Fixture.Default);
        for(var i=0;i<60&&!legacy.Finished;i++){legacy.Advance();if(legacy.LastEvent?.GroundBall is not null)throw new Exception("Old match acquired new random surface rolls.");}
        Console.WriteLine($"Surfaces PASS: ten material/condition profiles, {samples} motion samples, exact saved bounces, {irregular} natural irregulars/{converted} boundary hits, {ordinary} ordinary grounders and legacy rules.");
    }
}
