using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
internal static class PersonalAbilityCards
{
    public static void Draw(SpriteBatch batch,Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,TimingProfile? timing,string statusKey,string occupationKey,SpinProfile? spin=null){
        var mint=new Color(123,239,222);var gold=new Color(255,211,142);var paper=new Color(255,240,212);
        void Cell(string value,int x,int y,int width,Color? color=null,int size=12)=>text.Draw(value,new(x,y,width,17),color??paper,size);
        batch.Draw(pixel,new Rectangle(14,385,374,112),new Color(35,38,60));batch.Draw(pixel,new Rectangle(403,385,381,112),new Color(35,38,60));
        Cell(ui["personalBatHeading"],24,388,354,mint,14);Cell(ui["personalPitchHeading"],413,388,360,mint,14);
        var unset=ui["clubAbilityUnset"];
        var batting=new (string,string)[]{("personalStance",timing is null?unset:ui[timing.Batting==BatSide.Left?"timingLeft":timing.Batting==BatSide.Switch?"timingSwitch":"timingRight"]),("personalWait",timing is null?unset:$"{timing.WaitingKph} km/h"),("personalContactMs",timing is null?unset:ui.Format("personalMilliseconds",TimingRules.ArrivalMs(timing.WaitingKph).ToString("0",System.Globalization.CultureInfo.InvariantCulture))),("personalTimingSpread",timing is null?unset:$"±{TimingRules.TimingJitterMs} ms")};
        var pitching=new (string,string)[]{("personalPitchStatus",ui[statusKey]),("timingPitchProfile",timing is null?unset:$"{Math.Max(100,timing.MaxKph-18)}–{timing.MaxKph} km/h"),("personalMaximum",timing is null?unset:$"{timing.MaxKph} km/h"),("dataJob",ui[occupationKey])};
        for(var i=0;i<4;i++){var y=408+i*14;Cell(ui[batting[i].Item1],24,y,140,gold,10);Cell(batting[i].Item2,169,y,210,null,11);var py=411+i*21;Cell(ui[pitching[i].Item1],413,py,142,gold,11);Cell(pitching[i].Item2,560,py,214);}
        Cell(ui["spinHabit"],24,464,140,gold,10);Cell(spin is null?unset:ui[SpinRules.HabitKey(spin.Tendency)],169,464,210,null,11);
        Cell(ui["spinTendency"],24,478,140,gold,10);Cell(spin is null?unset:ui[SpinRules.Key(spin.Tendency)],169,478,210,null,11);
    }
}
