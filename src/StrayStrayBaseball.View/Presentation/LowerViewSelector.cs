using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
// Persisted IDs remain stable; visual menu order is independent.
public enum LowerView { Owner=0, Players=1, Standings=2, Stadiums=3, LiveGames=4, ClubData=5, Camera=6, BattingOrder=7, Pitchers=8 }
public sealed class LowerViewSelector(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui)
{
    private static readonly LowerView[] Choices=[LowerView.Owner,LowerView.Camera,LowerView.BattingOrder,LowerView.Pitchers,LowerView.Players,LowerView.Standings,LowerView.Stadiums,LowerView.LiveGames,LowerView.ClubData];
    public static int IndexOf(LowerView choice)=>Array.IndexOf(Choices,choice);
    public bool IsOpen {get;private set;}
    public int Focused {get;private set;}
    public static Rectangle Header=>new(752,GameLayout.Scoreboard.Bottom-26,196,22);
    public static Rectangle Popup=>new(Header.X,GameLayout.Scoreboard.Bottom,Header.Width,Choices.Length*23+4);
    public static Rectangle Item(int index)=>new(Popup.X+2,Popup.Y+2+index*23,Popup.Width-4,21);
    public void Close()=>IsOpen=false;
    public void Open(LowerView current=LowerView.Owner){Focused=IndexOf(current);IsOpen=true;}
    public void Move(int delta)=>Focused=(Focused+delta+Choices.Length)%Choices.Length;
    public LowerView Confirm(){IsOpen=false;return Choices[Focused];}
    // An outside click closes the popup and is consumed, so it cannot also skip dialogue.
    public bool Click(Point point,LowerView current,out LowerView selected){
        selected=current;
        if(Header.Contains(point)){if(IsOpen)Close();else Open(current);return true;}
        if(!IsOpen)return false;
        IsOpen=false;
        for(var i=0;i<Choices.Length;i++)if(Item(i).Contains(point)){selected=Choices[i];break;}
        return true;
    }
    public void Draw(SpriteBatch batch,LowerView current){
        var ink=new Color(26,28,48);var paper=new Color(255,240,212);var mint=new Color(123,239,222);
        string Label(LowerView view)=>ui[view switch{LowerView.Owner=>"tabBallpark",LowerView.Camera=>"tabCamera",LowerView.Players=>"tabPlayers",LowerView.BattingOrder=>"dataBattingOrder",LowerView.Pitchers=>"dataPitchers",LowerView.Standings=>"tabStandings",LowerView.Stadiums=>"tabStadiums",LowerView.LiveGames=>"tabLiveGames",_=>"tabClubData"}];
        batch.Draw(pixel,Header,mint);text.Draw(ui.Format("lowerViewHeading",Label(current)),new(Header.X+8,Header.Y+1,Header.Width-16,20),ink,12);
        if(!IsOpen)return;
        batch.Draw(pixel,Popup,paper);
        for(var i=0;i<Choices.Length;i++){
            var item=Item(i);var active=i==Focused;batch.Draw(pixel,item,active?new Color(54,71,84):ink);
            text.Draw(Label(Choices[i]),new(item.X+12,item.Y+1,item.Width-20,item.Height-2),active?mint:paper,12);
        }
    }
}
