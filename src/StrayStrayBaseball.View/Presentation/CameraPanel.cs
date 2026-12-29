using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public enum CameraPreset { Wide, Action, Center, Uniform, HomeBench, AwayBench, Garage, Bus, Magic, Town, Supporters, HomeRun }
public sealed record CameraConfiguration(bool Center=false,bool Uniform=false,bool Action=false,int Venue=0,int Dugout=0,bool Supporters=false,bool Broadcast=false);
public sealed class CameraPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui)
{
    public int Focused {get;set;}
    private CameraPreset? request;
    public static IReadOnlyList<CameraPreset> Presets {get;}=Enum.GetValues<CameraPreset>();
    public static Rectangle Button(int index)=>new(14+index%4*236,371+index/4*43,224,34);
    public static CameraConfiguration Configuration(CameraPreset preset)=>preset switch{
        CameraPreset.Action=>new(Action:true),CameraPreset.Center=>new(Center:true),CameraPreset.Uniform=>new(Uniform:true),
        CameraPreset.HomeBench=>new(Dugout:1),CameraPreset.AwayBench=>new(Dugout:2),
        CameraPreset.Garage=>new(Venue:1),CameraPreset.Bus=>new(Venue:2),CameraPreset.Magic=>new(Venue:3),CameraPreset.Town=>new(Venue:4),
        CameraPreset.Supporters=>new(Supporters:true),CameraPreset.HomeRun=>new(Broadcast:true),_=>new()};
    public static CameraPreset Current(BaseballScene scene,bool center,bool television)=>television?CameraPreset.HomeRun:
        scene.SupporterCamera?CameraPreset.Supporters:scene.DugoutCamera?scene.AwayDugout?CameraPreset.AwayBench:CameraPreset.HomeBench:
        scene.UniformCamera?CameraPreset.Uniform:center?CameraPreset.Center:scene.VenueView>0?(CameraPreset)(5+scene.VenueView):scene.ActionCamera?CameraPreset.Action:CameraPreset.Wide;
    public static CameraPreset VenuePreset(int venue)=>venue==0?CameraPreset.Wide:(CameraPreset)(5+venue);
    public void Move(int horizontal,int vertical)=>Focused=(Focused+horizontal+vertical*4+Presets.Count)%Presets.Count;
    public void Select(CameraPreset preset){Focused=(int)preset;request=preset;}
    public void Confirm()=>Select(Presets[Focused]);
    public CameraPreset? TakeRequest(){var result=request;request=null;return result;}
    public bool Click(Point point){
        if(!GameLayout.StoryArea.Contains(point))return false;
        for(var i=0;i<Presets.Count;i++)if(Button(i).Contains(point)){Select(Presets[i]);break;}
        return true;
    }
    public static string LabelKey(CameraPreset preset)=>preset switch{
        CameraPreset.Wide=>"viewWide",CameraPreset.Action=>"viewAction",CameraPreset.Center=>"viewCenter",CameraPreset.Uniform=>"viewUniform",
        CameraPreset.HomeBench=>"viewHomeBench",CameraPreset.AwayBench=>"viewAwayBench",CameraPreset.Garage=>"cameraSpot1",CameraPreset.Bus=>"cameraSpot2",
        CameraPreset.Magic=>"cameraSpot3",CameraPreset.Town=>"cameraSpot4",CameraPreset.Supporters=>"cameraSupporters",_=>"cameraHomerDemo"};
    public void Draw(SpriteBatch batch,CameraPreset current,bool demo=false){
        var ink=new Color(26,28,48);var paper=new Color(255,240,212);var mint=new Color(123,239,222);var gold=new Color(255,211,142);
        batch.Draw(pixel,GameLayout.StoryArea,ink);
        void Label(string value,Rectangle bounds,Color color,int size=12)=>text.Draw(value,bounds,color,size);
        Label(ui["tabCamera"],new(16,331,150,24),mint,16);
        Label(ui.Format("cameraCurrent",ui[current==CameraPreset.HomeRun&&!demo?"cameraBroadcast":LabelKey(current)]),new(185,333,758,22),gold,14);
        Label(ui["cameraDescription"],new(16,351,926,18),paper,11);
        for(var i=0;i<Presets.Count;i++){
            var button=Button(i);var selected=Presets[i]==current;var focused=i==Focused;
            batch.Draw(pixel,button,focused?mint:selected?gold:new Color(47,61,78));
            if(focused||selected)batch.Draw(pixel,new Rectangle(button.X+2,button.Y+2,button.Width-4,button.Height-4),new Color(47,61,78));
            Label(ui[LabelKey(Presets[i])],new(button.X+9,button.Y+8,button.Width-18,22),selected?gold:paper,12);
        }
        Label(ui["cameraHelp"],new(16,506,927,18),gold,10);
        Label(ui["cameraShortcuts"],new(16,523,495,14),paper,9);
    }
}
