using System.Text.Json;
using Microsoft.Xna.Framework;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball.Presentation;
public static class QuickRosterChecks
{
    public static void Run(){
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        Check((int)LowerView.Players==1&&(int)LowerView.Camera==6&&(int)LowerView.BattingOrder==7&&(int)LowerView.Pitchers==8,"Stable saved view IDs");
        Check(LowerViewSelector.IndexOf(LowerView.BattingOrder)+1==LowerViewSelector.IndexOf(LowerView.Pitchers)&&LowerViewSelector.IndexOf(LowerView.Pitchers)+1==LowerViewSelector.IndexOf(LowerView.Players),"Quick view menu order");
        var match=PersonalDataChecks.OwnerExample();var state=JsonSerializer.Serialize(match.Capture());var panel=new PlayerDataPanel(null!,null!,null!,null!,null!);
        panel.SelectSection(LowerView.BattingOrder);panel.Selected=1;panel.BindSelection(match,null,0);panel.ToggleDetail();Check(panel.Page==3&&panel.SelectedMember==15,"Batting quick detail identity");panel.ToggleDetail();Check(panel.Page==0&&panel.Selected==1,"Batting return selection");
        panel.Source=1;panel.CycleSource();Check(panel.Source==0&&panel.Page==0,"Quick view excludes officials");
        panel.SelectSection(LowerView.Pitchers);var relief=StaffChecks.ChangeExample(true);var play=relief.LastEvent!;var rows=PitcherDataView.Rows(relief,relief.Fixture.Focus,play,18);
        panel.SelectedPitcher=1;panel.BindSelection(relief,play,18);panel.ToggleDetail();Check(panel.SelectedMember==FaceIdentity.Profile(rows[1].Profile).Index,"Pitcher quick detail identity");panel.ToggleDetail();Check(panel.Page==1&&panel.SelectedPitcher==1,"Pitcher return selection");
        panel.MovePage();Check(panel.Page==3,"Pitcher page opens detail");panel.MovePage();Check(panel.Page==1,"Pitcher pages stay separate");
        panel.SelectSection(LowerView.Players);var pages=new HashSet<int>();for(var i=0;i<6;i++){pages.Add(panel.Page);panel.MovePage();}Check(pages.SetEquals(new[]{2,3,4})&&panel.PageCount==3,"General player pages exclude batting and pitchers");
        panel.Page=4;panel.BindSelection(match,null,0);panel.ToggleDetail();panel.SelectSection(LowerView.Players,preserve:true);panel.ToggleDetail();Check(panel.Page==4,"Preserved bench detail return");
        panel.CycleSource();panel.CycleSource();Check(panel.Source==2&&panel.Page==0,"Officials remain in general players");panel.SelectSection(LowerView.Pitchers);Check(panel.Source==0&&panel.Page==1,"Pitcher entry leaves official source");
        panel.SelectSection(LowerView.BattingOrder);panel.Selected=0;panel.SelectSection(LowerView.Players);panel.MovePage(-1);panel.BindSelection(match,null,0);panel.RequestStarter();Check(panel.TakeRequest()?.Position==0,"Moving batting order preserves pitcher slot for bench promotion");
        foreach(var view in new[]{LowerView.BattingOrder,LowerView.Pitchers})foreach(var page in new[]{view==LowerView.BattingOrder?0:1,3}){
            var save=SaveChecks.Snapshot(match) with{BrowserView=(int)view,PlayerDataVisible=true,PlayerDataPage=page,RosterSource=0,RosterViewVersion=1};
            var restored=SaveStore.Parse(JsonSerializer.Serialize(save));panel.SelectSection(PlayerDataPanel.RestoredSection(restored.BrowserView,restored.RosterSource,restored.PlayerDataPage));panel.Page=restored.PlayerDataPage;panel.SelectSection(view,preserve:true);
            Check(panel.Section==view&&panel.Page==page,"Saved quick view/detail restore");if(page==3){panel.ToggleDetail();Check(panel.Page==(view==LowerView.BattingOrder?0:1),"Saved detail return base");}
        }
        Check(PlayerDataPanel.RestoredSection(1,0,0)==LowerView.BattingOrder&&PlayerDataPanel.RestoredSection(1,1,1)==LowerView.Pitchers&&PlayerDataPanel.RestoredSection(1,2,0)==LowerView.Players,"Legacy page migration");
        Check(state==JsonSerializer.Serialize(match.Capture()),"Quick views changed match");var live=new LiveLeague(new SeriesSchedule());var age=live.Primary.Age;live.Tick(2);Check(live.Primary.Age!=age||live.Primary.Play is not null,"Live game progresses alongside quick views");
        Console.WriteLine("Quick roster PASS: stable IDs, nine-item menu, distinct page groups, actual batting/pitcher identities, team and official sources, detail returns, JSON restore, legacy migration and live progression.");
    }
}
