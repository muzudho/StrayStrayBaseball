using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public enum LowerView { Owner, Players, Standings, Stadiums, LiveGames, ClubData }
public sealed class LowerViewSelector(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui)
{
    public bool IsOpen {get;private set;}
    public int Focused {get;private set;}
    public static Rectangle Header=>new(752,GameLayout.Scoreboard.Bottom-26,196,22);
    public static Rectangle Popup=>new(Header.X,GameLayout.Scoreboard.Bottom,Header.Width,160);
    public static Rectangle Item(int index)=>new(Popup.X+2,Popup.Y+2+index*26,Popup.Width-4,24);
    public void Close()=>IsOpen=false;
    public void Open(LowerView current=LowerView.Owner){Focused=(int)current;IsOpen=true;}
    public void Move(int delta)=>Focused=(Focused+delta+6)%6;
    public LowerView Confirm(){IsOpen=false;return (LowerView)Focused;}
    // An outside click closes the popup and is consumed, so it cannot also skip dialogue.
    public bool Click(Point point,LowerView current,out LowerView selected){
        selected=current;
        if(Header.Contains(point)){if(IsOpen)Close();else Open(current);return true;}
        if(!IsOpen)return false;
        IsOpen=false;
        for(var i=0;i<6;i++)if(Item(i).Contains(point)){selected=(LowerView)i;break;}
        return true;
    }
    public void Draw(SpriteBatch batch,LowerView current){
        var ink=new Color(26,28,48);var paper=new Color(255,240,212);var mint=new Color(123,239,222);
        string Label(int index)=>ui[index switch{0=>"tabBallpark",1=>"tabPlayers",2=>"tabStandings",3=>"tabStadiums",4=>"tabLiveGames",_=>"tabClubData"}];
        batch.Draw(pixel,Header,mint);text.Draw(ui.Format("lowerViewHeading",Label((int)current)),new(Header.X+8,Header.Y+1,Header.Width-16,20),ink,12);
        if(!IsOpen)return;
        batch.Draw(pixel,Popup,paper);
        for(var i=0;i<6;i++){
            var item=Item(i);var active=i==Focused;batch.Draw(pixel,item,active?new Color(54,71,84):ink);
            text.Draw(Label(i),new(item.X+12,item.Y+2,item.Width-20,20),active?mint:paper,13);
        }
    }
}
