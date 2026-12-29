using System.Text.Json;
using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class PersonalDataChecks
{
    internal static Match OwnerExample()=>new(7,new Fixture(Clubs.All[1],Clubs.All[0],1,1),new[]{0,15,2,3,4,5,6,7,8});
    public static void Run(){
        var m=OwnerExample();var saved=JsonSerializer.Serialize(m.Capture());
        var panel=new PlayerDataPanel(null!,null!,null!,null!,null!){Selected=1};panel.BindSelection(m,null,0);
        if(!panel.Click(new Point(150,392))||panel.Page!=3||panel.SelectedMember!=15)throw new Exception("Clicked batting slot did not open the displayed person.");
        panel.ToggleDetail();if(panel.Page!=0||panel.Selected!=1)throw new Exception("Return lost batting list selection.");
        panel.Move(1);panel.ToggleDetail();if(panel.SelectedMember!=2)throw new Exception("Keyboard activation used stale portrait selection.");
        panel.ToggleDetail();panel.Page=2;panel.Selected=8;panel.BindSelection(m,null,0);panel.ToggleDetail();
        if(panel.SelectedMember!=8)throw new Exception("Fielder detail identity.");panel.ToggleDetail();if(panel.Page!=2)throw new Exception("Wrong fielder return list.");
        var relief=StaffChecks.ChangeExample(true);var play=relief.LastEvent!;
        var rows=PitcherDataView.Rows(relief,relief.Fixture.Focus,play,18).ToArray();
        panel.Page=1;panel.SelectedPitcher=Array.FindIndex(rows,p=>p.Profile.Id==PlayerDirectory.Get(relief.Fixture.Focus,play.Change!.Incoming).Id);panel.BindSelection(relief,play,18);panel.ToggleDetail();
        if(panel.SelectedMember!=play.Change!.Incoming)throw new Exception("Relief detail identity.");panel.ToggleDetail();if(panel.Page!=1)throw new Exception("Pitcher return list.");
        var standard=new Match(7,new Fixture(Clubs.All[1],Clubs.All[0],1,1));panel.Page=4;panel.SelectedReserve=6;panel.BindSelection(standard,null,0);
        if(!panel.Click(new Point(815,362))||panel.SelectedMember!=15||panel.Page!=3)throw new Exception("Reserve portrait detail.");panel.ToggleDetail();
        if(panel.Page!=4)throw new Exception("Bench return list.");panel.RequestStarter();if(panel.TakeRequest()?.Member!=15)throw new Exception("Bench promotion selection changed.");
        panel.Source=2;panel.Page=0;panel.Selected=3;panel.ToggleDetail();if(panel.Page!=1||panel.Selected!=3)throw new Exception("Official detail.");panel.ToggleDetail();if(panel.Page!=0)throw new Exception("Official return list.");
        if(saved!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Viewing personal data mutated match.");
        foreach(var club in Clubs.All)for(var member=0;member<PlayerDirectory.Count;member++){
            var timing=TimingRules.Profile(club.Id,member);
            if(!float.IsFinite(TimingRules.ArrivalMs(timing.WaitingKph))||TimingRules.ArrivalMs(timing.WaitingKph) is <400 or >700)throw new Exception("Invalid displayed swing timing.");
        }
        var live=new LiveLeague(new SeriesSchedule());var age=live.Primary.Age;panel.Source=0;panel.Page=3;live.Tick(2);
        if(live.Primary.Age==age&&live.Primary.Play is null)throw new Exception("Live match did not progress alongside detail view.");
        Console.WriteLine("Personal data PASS: clicked/keyboard player identities, owner in lineup, fielders, relief, reserves, officials, return navigation, live progression and timing values.");
    }
}
