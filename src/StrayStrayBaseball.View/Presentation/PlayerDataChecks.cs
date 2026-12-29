using System.Text.Json;
using StrayStrayBaseball.Persistence;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public static class PlayerDataChecks
{
    public static void Run()
    {
        var ui=new UiCatalog();
        CheckClubRosters(ui);CheckPitchersAndHeader();
        foreach(var club in Clubs.All)
        {
            var roster=PlayerDirectory.Roster(club);
            LeagueIdentity.ValidateNumbers(roster);
            if(roster.Count!=9||roster.Select(p=>p.Id).Distinct().Count()!=9||
                roster.Select(p=>p.BattingOrder).Order().SequenceEqual(Enumerable.Range(1,9))==false)
                throw new InvalidOperationException("Invalid named roster.");
            foreach(var p in roster){_=ui[p.NameKey];_=ui[p.OccupationKey];_=ui[p.PositionKey];}
            var replacement=roster.ToArray();replacement[0]=replacement[0] with{Id="replacement"};
            LeagueIdentity.ValidateNumbers(replacement);
        }
        try{LeagueIdentity.RetireNumber(1);throw new Exception("Retirement was accepted.");}catch(InvalidOperationException){}
        var match=MotionChecks.Example(PlayKind.Double);
        var play=match.LastEvent!;
        var offense=play.BattingHome?match.Fixture.Home:match.Fixture.Away;
        var before=JsonSerializer.Serialize(match.Capture());
        var pending=PlayerDataView.Row(match,offense,play.BatterSlot,play,1.2f);
        var done=PlayerDataView.Row(match,offense,play.BatterSlot,play,PlayMotion.ActionSeconds(play)+.1f);
        if(pending.StateKey!="rowRunning"||pending.Stats.Hits!=0||done.Stats.Hits!=1||done.Stats.PlateAppearances!=1)
            throw new InvalidOperationException("Live hit statistics did not follow the play.");
        var steal=MotionChecks.Example(PlayKind.Steal);var sp=steal.LastEvent!;var runner=sp.Movements[0].Slot;
        if(steal.VisibleStatistics(sp.BattingHome,runner,sp,1).Steals!=0||
            steal.VisibleStatistics(sp.BattingHome,runner,sp,PlayMotion.ActionSeconds(sp)+.1f).Steals!=1)
            throw new InvalidOperationException("Live steal statistics were wrong.");
        for(var i=0;i<100;i++)foreach(var club in new[]{match.Fixture.Home,match.Fixture.Away})
            for(var slot=0;slot<9;slot++)_=PlayerDataView.Row(match,club,slot,play,i*.12f);
        if(before!=JsonSerializer.Serialize(match.Capture()))throw new InvalidOperationException("Viewing data changed the match.");
        var legacy=Match.Restore(match.Capture() with{Statistics=null},match.Fixture);
        if(!legacy.PartialStatistics || legacy.Statistics(play.BattingHome,play.BatterSlot).Hits!=0)
            throw new InvalidOperationException("Legacy statistics were fabricated.");
        legacy.Advance();Match.Restore(legacy.Capture(),legacy.Fixture);
        var saved=SaveChecks.Snapshot(match,3,true) with{PlayerDataVisible=true,OpponentData=true,SelectedPlayer=4,PlayerDataPage=1};
        var loaded=SaveStore.Parse(JsonSerializer.Serialize(saved));
        if(!loaded.PlayerDataVisible||!loaded.OpponentData||loaded.SelectedPlayer!=4||loaded.PlayerDataPage!=1)
            throw new InvalidOperationException("Player data view did not persist.");
        for(var seed=0;seed<32;seed++)
        {
            var m=new Match(seed);
            for(var i=0;i<1000&&!m.Finished;i++)m.Advance();
            var s=m.Capture().Statistics!;
            if(s.Home.Sum(p=>p.Runs)!=m.HomeScore||s.Away.Sum(p=>p.Runs)!=m.AwayScore)
                throw new InvalidOperationException("Player runs do not sum to the scoreboard.");
            Match.Restore(m.Capture(),m.Fixture);
        }
        Console.WriteLine("Player data PASS: 63 active profiles, reusable numbers, no retirements, live hit/steal totals, non-mutating views and legacy/save compatibility.");
    }
    private static void CheckClubRosters(UiCatalog ui){
        foreach(var club in Clubs.All){
            var all=ClubRoster.All(club);
            if(all.Select(m=>m.Id).Distinct().Count()!=all.Count||all.Count(m=>m.Squad==ClubSquad.First)!=11||all.Count(m=>m.Squad==ClubSquad.Farm)!=9||all.Count(m=>m.Player)!=25)throw new Exception("Club organization is incomplete.");
            var numbers=all.Where(m=>m.Number is not null).Select(m=>m.Number).ToArray();if(numbers.Distinct().Count()!=numbers.Length)throw new Exception("Duplicate controlled player numbers.");
            foreach(var member in all){_=ui[member.NameKey];_=ui[member.RoleKey];_=ui[member.OccupationKey];_=ui[member.OriginKey];_=ui[member.LanguageKey];
                if(member.InterpreterId is {} id){var interpreter=all.Single(m=>m.Id==id);if(interpreter.Player||interpreter.Squad!=ClubSquad.Staff||interpreter.RoleKey!="roleInterpreter")throw new Exception("Interpreter link is invalid.");}
            }
        }
        var panel=new ClubDataPanel(null!,null!,null!,null!,null!);panel.MoveGroup(1);panel.Move(8);if(panel.Selected!=8||panel.Group!=1)throw new Exception("Farm roster could not scroll.");panel.MoveGroup(1);panel.CycleClub();if(panel.ClubId!=1||panel.Selected!=0)throw new Exception("Club switch did not reset selection.");
    }
    private static void CheckPitchersAndHeader(){
        var m=new Match(7);var club=m.Fixture.Home;
        var idle=PitcherDataView.Rows(m,club,null,0);
        if(idle.Count!=3||idle.Count(p=>p.StateKey=="pitchNotUsed")!=2||idle.Count(p=>p.StateKey=="pitchPreparing")!=1)throw new Exception("Pregame pitching roster differs.");
        m.ResolveForCheck(PlayKind.Strikeout);m.ResolveForCheck(PlayKind.PitchingChange);var play=m.LastEvent!;
        var before=PitcherDataView.Rows(m,club,play,13);var after=PitcherDataView.Rows(m,club,play,14);
        if(before.Single(p=>p.Profile.Number==1).StateKey!="pitchCurrent"||after.Single(p=>p.Profile.Number==1).StateKey!="pitchUsed"||after.Single(p=>p.Profile.Number==10).StateKey!="pitchPreparing")throw new Exception("Relief roster timing differs.");
        var captured=JsonSerializer.Serialize(m.Capture());
        var outgoingBefore=PlayerDataView.MemberRow(m,club,0,play,13);
        var outgoingAfter=PlayerDataView.MemberRow(m,club,0,play,14);
        var incomingAfter=PlayerDataView.MemberRow(m,club,9,play,14);
        if(outgoingBefore.Profile.BattingOrder!=1||outgoingAfter.Profile.BattingOrder!=0||outgoingAfter.Profile.PositionKey!="posReserve"||outgoingAfter.StateKey!="pitchUsed"||incomingAfter.Profile.BattingOrder!=1||captured!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Member detail did not reconcile with the visible pitching lineup.");
        m.ResolveForCheck(PlayKind.Strikeout);
        if(!m.PitchingOrder(true).SequenceEqual(new[]{0,9})||PitcherDataView.Rows(m,club,null,0).Single(p=>p.Profile.Number==10).StateKey!="pitchCurrent")throw new Exception("Actual pitcher appearance was not recorded.");
        var pagePanel=new PlayerDataPanel(null!,null!,null!,null!,null!){Page=2,Selected=7};pagePanel.Move(1);if(pagePanel.Selected!=8)throw new Exception("Fielder selection lost catcher position.");
        var restored=Match.Restore(m.Capture(),m.Fixture);if(!restored.PitchingOrder(true).SequenceEqual(new[]{0,9}))throw new Exception("Pitching history did not resume.");
        var legacy=Match.Restore(m.Capture() with{Pitching=null},m.Fixture);if(legacy.CompletePitchingHistory||PitcherDataView.Rows(legacy,club,null,0).Single(p=>p.Profile.Number==11).StateKey!="pitchUnknown")throw new Exception("Missing legacy history was fabricated.");
        var scoring=new Match(10);scoring.ResolveForCheck(PlayKind.HomeRun);var scorePlay=scoring.LastEvent!;var reveal=PlayTiming.ActionSeconds(scorePlay);
        if(ClubPresentation.ShowScoreHeader(scoring,scorePlay,reveal-.01f)||!ClubPresentation.ShowScoreHeader(scoring,scorePlay,reveal)||ClubPresentation.ShowScoreHeader(scoring,scorePlay,reveal+4)||ClubPresentation.ShowScoreHeader(scoring,null,0))throw new Exception("Score header is not limited to four seconds after scoring.");
        var saved=SaveChecks.Snapshot(m) with{RosterViewVersion=1,PlayerDataPage=4,SelectedMember=15,SelectedPitcher=2,ClubDataClub=4,ClubDataGroup=2,ClubDataSelected=5,BrowserView=5};
        var loaded=SaveStore.Parse(JsonSerializer.Serialize(saved));if(loaded.PlayerDataPage!=4||loaded.SelectedMember!=15||loaded.ClubDataClub!=4||loaded.ClubDataGroup!=2||loaded.ClubDataSelected!=5||loaded.BrowserView!=5)throw new Exception("New roster selection was not saved.");
        Console.WriteLine("Club/pitching data PASS: 175 controlled players, squads, interpreter links, roster scrolling, actual relief history, old saves and four-second scoring header.");
    }}
