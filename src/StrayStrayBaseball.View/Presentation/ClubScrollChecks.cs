using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class ClubScrollChecks
{
    public static void Run(){
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        foreach(var club in Clubs.All){
            var p=new ClubDataPanel(null!,null!,null!,null!,null!){ClubId=club.Id};
            p.Move(100);Check(p.Selected==10&&p.TopRow==3,"Keyboard end/reveal");
            p.Move(-100);Check(p.Selected==0&&p.TopRow==0,"Keyboard beginning");
            p.ScrollWheel(-60);Check(p.TopRow==0,"Partial wheel notch");p.ScrollWheel(-60);Check(p.TopRow==3&&p.Selected==3,"Wheel down");
            p.ScrollWheel(120);Check(p.TopRow==0,"Wheel up");
            p.Click(ClubDataPanel.ScrollDown.Center);Check(p.TopRow==1,"Down arrow");p.Click(ClubDataPanel.ScrollUp.Center);Check(p.TopRow==0,"Up arrow");
            p.Click(new Point(598,486));Check(p.TopRow==3,"Track page down");p.Scroll(-100);
            p.Click(p.ScrollThumb.Center);p.UpdateDrag(new Point(598,600),true);Check(p.TopRow==3,"Thumb drag bottom");p.UpdateDrag(new Point(598,400),false);Check(p.TopRow==3,"Drag release");
            p.Move(100);var id=p.SelectedPerson.Id;p.Click(ClubDataPanel.DetailButton.Center);
            Check(p.IsDetail&&p.DetailedPerson!.Id==id,"Button identity");p.Move(-1);p.ScrollWheel(120);p.MoveGroup(1);Check(p.Selected==10&&p.TopRow==3&&p.Group==0,"Detail preserves list");
            p.Click(ClubDataPanel.ClubButton.Center);Check(!p.IsDetail&&p.Selected==10&&p.TopRow==3,"Back preserves list");
            Check(ClubDataPanel.Ability(club,p.SelectedPerson)==TimingRules.Profile(club.Id,p.SelectedPerson.MatchMember!.Value),"Existing ability values");
            p.MoveGroup(1);p.Move(100);Check(p.Selected==8&&p.TopRow==1,"Farm scroll");p.ToggleDetail();Check(p.IsDetail&&ClubDataPanel.Ability(club,p.DetailedPerson!) is null,"Farm ability remains unset");p.ToggleDetail();Check(p.TopRow==1&&p.Selected==8,"Farm return");
            p.MoveGroup(1);p.Scroll(100);Check(p.MaximumTop==0&&p.TopRow==0,"Disabled staff bar");
            p.Move(100);p.OpenDetail();Check(p.DetailedPerson!.Id==p.SelectedPerson.Id,"Staff/interpreter identity");
            if(!p.DetailedPerson.Player)Check(ClubDataPanel.Ability(club,p.DetailedPerson) is null,"Support has no invented ability");
        }
        var live=new LiveLeague(new SeriesSchedule());var age=live.Primary.Age;live.Tick(2);Check(live.Primary.Age!=age||live.Primary.Play is not null,"Live progression");
        Console.WriteLine("Club scroll PASS: seven clubs, keyboard, wheel accumulation, arrows, track, thumb/release, button/detail identity, preserved selection, farm/support unset values and live progression.");
    }
}
