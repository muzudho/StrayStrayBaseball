using Microsoft.Xna.Framework;
using System.Buffers.Binary;
using System.Text.Json;
namespace StrayStrayBaseball.Presentation;
public static class PortraitChecks
{
    internal static Match CoachExample(){var order=new[]{11,1,2,3,4,5,6,7,8};var m=new Match(7,Fixture.Default,order);m.ResolveForCheck(PlayKind.PitchingChange);return m;}
    public static void Run(){
        var identities=new HashSet<FaceIdentity>();
        foreach(var club in Clubs.All)foreach(var member in ClubRoster.All(club)){
            var face=FaceIdentity.Member(club,member);if(!identities.Add(face))throw new Exception("Two registered people share a face identity.");
            if(member.MatchMember is {} active&&FaceIdentity.Profile(PlayerDirectory.Get(club,active) with{Number=99})!=face)throw new Exception("Portrait identity depends on jersey number.");
        }
        for(var i=0;i<Officials.All.Count;i++)if(!identities.Add(FaceIdentity.Official(i)))throw new Exception("Official face collides with a player.");
        if(identities.Count!=182)throw new Exception("Incomplete portrait registry.");
        var directory=Path.Combine(AppContext.BaseDirectory,"Assets","Portraits");long gpu=0;Span<byte> pngHeader=stackalloc byte[24];
        foreach(var name in Enumerable.Range(0,7).Select(i=>$"club{i}-faces-v001.png").Append("support-faces-v001.png")){
            using var stream=File.OpenRead(Path.Combine(directory,name));stream.ReadExactly(pngHeader);
            if(!pngHeader[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))throw new Exception("Invalid portrait PNG.");
            var w=BinaryPrimitives.ReadInt32BigEndian(pngHeader[16..20]);var h=BinaryPrimitives.ReadInt32BigEndian(pngHeader[20..24]);var support=name.StartsWith("support",StringComparison.Ordinal);
            if(w<600||h<400||Math.Abs(w/(double)h-(support?1.5:1))>.01)throw new Exception("Portrait atlas grid aspect is wrong.");
            var tw=Math.Min(1020,w);var th=(int)Math.Round(h*tw/(double)w);gpu+=(long)tw*th*4;
            for(var i=0;i<(support?6:25);i++){var r=FacePortraits.Tile(tw,th,i,support?3:5,support?2:5);if(r.X<0||r.Y<0||r.Right>tw||r.Bottom>th||r.Width<50||r.Height<50)throw new Exception("Face crop crosses its atlas.");}
        }
        if(gpu>32*1024*1024)throw new Exception("Face atlas GPU budget exceeded.");
        foreach(var count in new[]{1,2,4})foreach(var header in new[]{false,true})for(var i=0;i<count;i++)if(!GameLayout.UpperHalf.Contains(FaceCutins.Bounds(count,i,header)))throw new Exception("Cut-in crosses the scoreboard.");
        var m=new Match(7);var saved=JsonSerializer.Serialize(m.Capture());var pair=BallFaces.Select(m,null,.2f);
        if(pair.Count!=2||pair[0].Face!=FaceIdentity.Player(m.Fixture.Home,0)||pair[1].Face!=FaceIdentity.Player(m.Fixture.Away,0)||BallFaces.Select(m,null,.9f).Count!=0)throw new Exception("Pitcher/batter or flight cards are wrong.");
        if(BallFaces.Broadcast(m,null,0).Count!=2||BallFaces.Broadcast(m,null,1.55f).Count!=0)throw new Exception("Broadcast portraits do not follow the pitch/flight cut.");
        if(saved!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Portrait selection mutated the match.");
        foreach(var kind in new[]{PlayKind.GroundOut,PlayKind.FlyOut,PlayKind.Single,PlayKind.Double}){
            var match=MotionChecks.Example(kind);var p=match.LastEvent!;var pickup=PlayMotion.PickupSeconds(p);
            if(BallFaces.Select(match,p,pickup-.1f).Count!=0)throw new Exception("Face holder announced before catch.");
            var catchCards=BallFaces.Select(match,p,pickup+.1f);var club=p.BattingHome?match.Fixture.Away:match.Fixture.Home;
            if(catchCards.Count!=1||catchCards[0].Face!=FaceIdentity.Player(club,match.PlayerIndex(!p.BattingHome,PlayMotion.Fielder(p))))throw new Exception("Wrong fielder face.");
            if(BallFaces.Select(match,p,pickup+.8f).Count!=0)throw new Exception("A throwing ball is still shown as held.");
        }
        foreach(var kind in new[]{PlayKind.GroundOut,PlayKind.FlyOut,PlayKind.Single,PlayKind.Double,PlayKind.Steal,PlayKind.CaughtStealing}){
            var match=MotionChecks.Example(kind);var play=match.LastEvent!;var age=PlayTiming.ActionSeconds(play)+.4f;
            var frame=PlayMotion.Sample(match,play,age);var slot=BallFaces.HolderSlot(play,age)!.Value;
            var club=play.BattingHome?match.Fixture.Away:match.Fixture.Home;var holder=frame.Actors.Single(a=>a.Club.Id==club.Id&&a.Slot==slot);
            var height=kind is PlayKind.Steal or PlayKind.CaughtStealing?1.1f:1.2f;
            if(Vector3.Distance(frame.Ball,holder.Position+Vector3.Up*height)>.001f)throw new Exception("A held ball stopped following the person shown in the cut-in.");
        }
        foreach(var home in new[]{false,true}){
            var change=StaffChecks.ChangeExample(home);var p=change.LastEvent!;var faces=BallFaces.Select(change,p,11);
            if(faces.Count!=4||faces[0].Face.Index!=p.Change!.Outgoing||faces[1].Face.Index!=p.Change.Incoming||faces[2].Face.Index!=11||faces[3].Face!=FaceIdentity.Official(0))throw new Exception("Relief identities are wrong.");
        }
        var coach=CoachExample();var cards=BallFaces.Select(coach,coach.LastEvent,11);var staff=StaffMotion.Sample(coach,coach.LastEvent,11);
        if(cards[2].Face.Index!=13||staff.Single(a=>a.Home&&a.Role==StaffRole.FirstCoach).Position.Z> -17||staff.Single(a=>a.Role==StaffRole.PlateUmpire).Position.Z> -15)throw new Exception("Coach and receiving umpire do not match the cut-in.");
        Dictionary<(int Club,int Person),Vector3> Positions(MotionFrame frame){
            var result=frame.Actors.ToDictionary(a=>(a.Club.Id,a.PlayerIndex),a=>a.Position);
            foreach(var person in frame.Staff??[]){var key=(person.Club?.Id??-1,person.Club is null?100+(int)person.Role:StaffMotion.Member(person.Role));if(!result.TryAdd(key,person.Position))throw new Exception("Staff/player portrait identity duplicated in scene.");}
            return result;
        }
        var samples=0;Dictionary<(int,int),Vector3>? previous=null;
        for(var step=0;step<=120;step++){
            var positions=Positions(PlayMotion.Sample(coach,coach.LastEvent,step*.2f));
            if(positions.Count!=36||positions.Values.Any(p=>!float.IsFinite(p.LengthSquared())))throw new Exception("Coach substitution lost a person.");
            if(previous is not null&&positions.Any(p=>Vector3.Distance(p.Value,previous[p.Key])/.2f>60))throw new Exception("Announcer or umpire teleported.");
            previous=positions;samples++;
        }
        var ready=Positions(PlayMotion.Sample(coach,null,0));
        if(previous!.Any(p=>Vector3.Distance(p.Value,ready[p.Key])>.01f))throw new Exception("Dual-role staff failed to return to the next formation.");
        Console.WriteLine($"Portraits PASS: 182 stable identities, 8 PNG atlases, {gpu} cached GPU bytes, pitcher/batter, catch/flight and four relief faces including coach fallback, {samples} motion samples; model unchanged.");
    }
}

