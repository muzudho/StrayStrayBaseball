using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

public static class ClubChecks
{
    public static void Run()
    {
        var schedule = new SeriesSchedule();schedule.Restore(0);
        var homes = new HashSet<int>();
        var visits = new Dictionary<(int,bool),int>();
        var first = schedule.Current;
        try { schedule.Complete(new Match(0,first)); throw new Exception("Unfinished fixture was accepted."); }
        catch(InvalidOperationException) { }
        for(var game=0;game<54;game++)
        {
            schedule.Restore(game);
            var fixture=schedule.Current;
            if(fixture.GameInSeries!=game%3+1 || fixture.SeriesNumber!=game/3+1 ||
               fixture.Home.Id==fixture.Away.Id ||
               (fixture.Home.Id!=0 && fixture.Away.Id!=0))
                throw new InvalidOperationException("Fixture identity or three-game series is invalid.");
            var expected=Clubs.Opponents[(game/3)%3];
            if(fixture.Opponent.Id!=expected.Id || fixture.MoonAtHome!=((game/3)%2==0))
                throw new InvalidOperationException("Opponent/venue rotation is invalid.");
            if(game%3!=0 && (fixture.Home!=SeriesSchedule.At(game-1).Home || fixture.Away!=SeriesSchedule.At(game-1).Away))
                throw new InvalidOperationException("Home/away changed within a three-game series.");
            homes.Add(fixture.Home.Id);
            var key=(fixture.Opponent.Id,fixture.MoonAtHome);
            visits[key]=visits.GetValueOrDefault(key)+1;
            var match=new Match(game,fixture);
            for(var i=0;i<1000 && !match.Finished;i++)match.Advance();
            if(!match.Finished || match.Fixture!=fixture)throw new InvalidOperationException("Match lost its fixture.");
            schedule.Complete(match);
            try {schedule.Complete(match);throw new Exception("Fixture advanced twice.");}
            catch(InvalidOperationException) { }
        }
        if(homes.Count!=4 || visits.Count!=6 || visits.Values.Any(n=>n!=9))
            throw new InvalidOperationException("Not all opponents were played at home and away.");
        var venueHashes=new HashSet<int>();
        foreach(var club in Clubs.All)
        {
            var world=BaseballScene.BuildStadium(club);
            if(world.Vertices.Count/3>90000)throw new InvalidOperationException("Venue exceeded geometry budget.");
            foreach(var v in world.Vertices)
                if(!float.IsFinite(v.Position.LengthSquared()) || v.Color.A!=255)
                    throw new InvalidOperationException("Invalid venue vertex.");
            var hash=new HashCode();
            foreach(var v in world.Vertices){hash.Add(v.Position);hash.Add(v.Color);}
            venueHashes.Add(hash.ToHashCode());
            var occupations=Enumerable.Range(0,9).Select(i=>Clubs.Player(club,i)).ToArray();
            if(occupations.Select(p=>p.OccupationKey).Distinct().Count()!=9 || !occupations.Any(p=>p.Robot)
                || !occupations.Any(p=>p.Height<.8f))
                throw new InvalidOperationException("Mixed local roster is missing.");
            foreach(var home in new[]{false,true})foreach(var robot in new[]{false,true})
            {
                var uniform=UniformPlayer.Build(club,home,robot);
                if(uniform.Vertices.Any(v=>!float.IsFinite(v.Position.LengthSquared()) || v.Color.A!=255))
                    throw new InvalidOperationException("Invalid uniform geometry.");
                var kit=home?club.Home:club.Away;
                if(!uniform.Vertices.Any(v=>v.Color==kit.Jersey))
                    throw new InvalidOperationException("Selected jersey did not reach the model.");
            }
            if(club.Home.Jersey==club.Away.Jersey)throw new InvalidOperationException("Home/away kits are indistinguishable.");
            Console.WriteLine($"Club {club.Id}: {world.Vertices.Count/3} venue triangles; home/away and mixed roster checked.");
        }
        foreach(var club in Clubs.All)foreach(var home in new[]{false,true}){
            var rounded=UniformPlayer.Build(club,home,false,female:true);
            var angular=UniformPlayer.Build(club,home,false);
            if(rounded.Vertices.Count<=angular.Vertices.Count||rounded.Vertices.Count/3>6000||rounded.Vertices.Any(v=>!float.IsFinite(v.Position.LengthSquared())||v.Color.A!=255))
                throw new InvalidOperationException("Rounded female geometry is invalid or over budget.");
        }
        if(venueHashes.Count!=Clubs.All.Count)throw new InvalidOperationException("Venue geometry did not differ.");
        Console.WriteLine("Clubs PASS: 54 completed fixtures, 3-game series, six home/away pairings, seven distinct grounds, home/away uniform/body meshes and mixed occupations.");
    }
}
