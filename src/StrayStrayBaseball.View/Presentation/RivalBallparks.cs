using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;

// Static, low-cost neighborhood grounds. Identical diamond/fence dimensions keep the current
// home-run prototype valid; the venue personality lives outside playable territory.
internal static class RivalBallparks
{
    private static readonly Color Rail=new(31,44,70), Copper=new(226,145,75), Leaf=new(68,111,81),
        Apricot=new(237,164,91), Teal=new(47,116,129), Coral=new(239,116,102);
    private static Vector3 G(float x,float z)=>new(x,DuskBallpark.GroundHeight(x,z),z);
    public static void Build(WorldMesh m,int id)
    {
        switch(id){case 1:Railway(m);break;case 2:Garden(m);break;case 3:Harbor(m);break;case 4:ClockRidge(m);break;case 5:Canal(m);break;case 6:WeatherMesa(m);break;}
    }
    private static void Building(WorldMesh m,Vector3 p,Vector3 size,Color color,Color light)
    {
        m.Box(p+Vector3.Up*size.Y/2,size,color);
        m.Box(p+Vector3.Up*(size.Y+.3f),new(size.X+1,.6f,size.Z+1),WorldMesh.Shade(color,.65f));
        for(var i=-1;i<=1;i++)
            m.Box(p+new Vector3(i*size.X*.28f,size.Y*.55f,size.Z/2+.08f),new(size.X*.2f,size.Y*.4f,.15f),light);
    }
    private static void ClockRidge(WorldMesh m){
        var copper=new Color(174,103,67);var cream=new Color(246,218,157);
        for(var i=0;i<5;i++)Building(m,G(-95+i*27,-163),new(18,12+i%2*7,16),copper,DuskPalette.Amber);
        var center=new Vector3(-42,29,-151);
        for(var i=0;i<24;i++){
            var a=i*MathF.Tau/24;var b=(i+1)*MathF.Tau/24;
            var x=center+new Vector3(MathF.Cos(a)*10,MathF.Sin(a)*10,0);var y=center+new Vector3(MathF.Cos(b)*10,MathF.Sin(b)*10,0);
            m.Triangle(center,x,y,cream);if(i%2==0)m.Box(center+new Vector3(MathF.Cos(a)*11,MathF.Sin(a)*11,0),new(2,2,1),copper);
        }
        m.Box(center+new Vector3(0,2,.2f),new(.5f,5,.5f),Rail);m.Box(center+new Vector3(2.5f,0,.2f),new(5,.5f,.5f),Rail);
        Building(m,G(88,18),new(13,19,13),copper,DuskPalette.Amber);
    }
    private static void Canal(WorldMesh m){
        m.Quad(new(-120,.02f,-147),new(130,.02f,-147),new(130,.02f,-195),new(-120,.02f,-195),new(58,118,157));
        foreach(var x in new[]{-82f,16f,83f}){
            m.Box(new(x,2.7f,-170),new(11,1.2f,64),new(138,146,159));
            Building(m,new(x+9,0,-159),new(9,13,9),Teal,DuskPalette.Mint);
            m.Box(new(x-9,3,-175),new(4,6,22),Copper);
        }
        for(var i=0;i<4;i++)Building(m,G(-112+i*25,24),new(16,8+i*2,12),Teal,DuskPalette.Amber);
    }
    private static void WeatherMesa(WorldMesh m){
        for(var i=0;i<7;i++){
            var x=-110+i*34;var p=G(x,-161);var h=18+i%3*6;
            m.Cylinder(p,.65f,h,Rail,10);m.Box(p+new Vector3(0,h,0),new(4,.5f,4),Copper);
            var kite=p+new Vector3(8,h+9,2);m.Line(p+Vector3.Up*h,kite,.08f,new(238,218,171));
            m.Triangle(kite+new Vector3(-3,0,0),kite+new Vector3(0,5,0),kite+new Vector3(3,0,0),i%2==0?Apricot:Teal);
            m.Triangle(kite+new Vector3(-3,0,0),kite+new Vector3(3,0,0),kite+new Vector3(0,-4,0),Copper);
        }
        Building(m,G(85,18),new(20,12,16),Rail,DuskPalette.Amber);
        m.Cylinder(G(85,18)+Vector3.Up*12,5,3,new(214,220,205),12);
    }
    private static void Railway(WorldMesh m)
    {
        // A real elevated looping railway runs behind the outfield, with visible sleepers.
        for(var i=0;i<72;i++)
        {
            var a=-1.1f+i*2.2f/72;var b=a+2.2f/72;
            Vector3 P(float angle,float r,float y)=>new(MathF.Sin(angle)*r,y,-MathF.Cos(angle)*r);
            m.Quad(P(a,190,21),P(b,190,21),P(b,202,21),P(a,202,21),new(103,99,122));
            m.Quad(P(a,190,19),P(b,190,19),P(b,190,21),P(a,190,21),new(159,132,137));
            m.Quad(P(a,202,19),P(b,202,19),P(b,202,21),P(a,202,21),Copper);
            foreach(var r in new[]{193f,199f})m.Line(P(a,r,21.3f),P(b,r,21.3f),.3f,Copper);
            m.Line(P(a,191,21.15f),P(a,201,21.15f),.3f,Rail);
            if(i%5==0){var p=P(a,196,0);m.Box(p+new Vector3(0,10,0),new(2.5f,22,3),Rail);}
        }
        foreach(var x in new[]{-49f,-37f,-25f})
        {
            var p=new Vector3(x,21,-MathF.Sqrt(196*196-x*x));
            Building(m,p,new(10,6,5),Copper,DuskPalette.Amber);
        }
        Building(m,G(-72,-165),new(38,12,18),Rail,DuskPalette.Amber);
        Building(m,G(-40,-170),new(17,8,16),new(117,109,132),Copper);
        Building(m,G(-128,12),new(12,7,22),Rail,DuskPalette.Amber);
        m.Box(G(-128,12)+new Vector3(0,8,0),new(18,.8f,27),Copper);
        // Signal tower and small turntable at the side entrance.
        var tower=G(85,18);
        m.Box(tower+new Vector3(0,8,0),new(3,16,3),Rail);
        Building(m,tower+Vector3.Up*15,new(10,5,9),Copper,DuskPalette.Amber);
        m.Ring(tower+new Vector3(0,.5f,17),9,.25f,Copper);
        Town(m,1);
    }
    private static void Greenhouse(WorldMesh m,Vector3 p,float width=20)
    {
        m.Box(p+new Vector3(0,1,0),new(width,2,14),Leaf);
        // Pale glass roof panels and green ribs; fully opaque stylized glass avoids sorting cost.
        m.Quad(p+new Vector3(-width/2,2,-7),p+new Vector3(width/2,2,-7),p+new Vector3(width/2,10,0),p+new Vector3(-width/2,10,0),new(131,172,162));
        m.Quad(p+new Vector3(-width/2,10,0),p+new Vector3(width/2,10,0),p+new Vector3(width/2,2,7),p+new Vector3(-width/2,2,7),new(170,191,173));
        for(var x=-width/2;x<=width/2;x+=width/4)
        {
            m.Line(p+new Vector3(x,2,-7),p+new Vector3(x,10,0),.24f,Leaf);
            m.Line(p+new Vector3(x,10,0),p+new Vector3(x,2,7),.24f,Leaf);
        }
        m.Box(p+new Vector3(0,3,7.1f),new(width,3,.15f),new(95,142,115));
    }
    private static void Garden(WorldMesh m)
    {
        for(var i=0;i<5;i++)Greenhouse(m,G(-88+i*40,-176),27);
        Building(m,G(85,18),new(17,7,16),Apricot,DuskPalette.Amber);
        // A neighborhood windmill marks the field-side lane.
        var p=G(-128,12);
        m.Cylinder(p,4.3f,19,new(180,163,143),10);
        m.Cone(p+Vector3.Up*19,6,5,Leaf);
        var hub=p+new Vector3(0,17,4.8f);
        for(var i=0;i<4;i++)
        {
            var a=i*MathF.PI/2+.3f;
            var end=hub+new Vector3(MathF.Sin(a)*11,MathF.Cos(a)*11,0);
            var side=new Vector3(MathF.Cos(a)*1.3f,-MathF.Sin(a)*1.3f,0);
            m.Quad(hub-side*.3f,end-side,end+side,hub+side*.3f,new(237,216,173));
        }
        // Terraced fields on the hills, using terrain height at every corner.
        for(var row=0;row<8;row++)for(var col=0;col<9;col++)
        {
            var x=-280+col*65;var z=-265-row*45;
            m.Quad(G(x,z)+Vector3.Up*.3f,G(x+56,z)+Vector3.Up*.3f,G(x+56,z-28)+Vector3.Up*.3f,G(x,z-28)+Vector3.Up*.3f,
                (row+col)%2==0?new Color(106,135,100):new(150,145,111));
            for(var j=0;j<4;j++)m.Box(G(x+8+j*12,z-12)+new Vector3(0,1,0),new(2.5f,2,2.5f),j%2==0?Leaf:Apricot);
        }
        for(var i=0;i<18;i++)
        {
            var q=G(-230+i*28,180+i%3*35);
            m.Box(q+new Vector3(0,3,0),new(.8f,6,.8f),new(103,86,95));
            m.Cone(q+Vector3.Up*4,6,8,Leaf,8);
        }
        Town(m,2);
    }
    private static void Crane(WorldMesh m,Vector3 p)
    {
        m.Box(p+new Vector3(0,12,0),new(2,24,2),Coral);
        m.Box(p+new Vector3(8,24,0),new(24,1.5f,2),Coral);
        m.Box(p+new Vector3(18,17,0),new(.25f,14,.25f),new(61,63,87));
        m.Box(p+new Vector3(18,10,0),new(1.5f,1,1.5f),DuskPalette.Amber);
        Building(m,p+new Vector3(0,14,0),new(5,4,5),Teal,DuskPalette.Mint);
    }
    private static void Harbor(WorldMesh m)
    {
        // Water starts outside the shared field/stands plateau, with actual negative elevation.
        m.Quad(new(-1900,-1,-205),new(1900,-1,-205),new(1900,-1,-1900),new(-1900,-1,-1900),new(49,87,118));
        for(var i=0;i<24;i++)
        {
            var z=-220-i*35;
            m.Line(new(-550,-.95f,z),new(600,-.95f,z+7),.5f,new(93,135,154));
        }
        m.Box(new(0,-.8f,-177),new(300,2,52),new(107,112,131));
        for(var i=0;i<6;i++)
        {
            var p=new Vector3(-115+i*45,0,-176);
            Building(m,p,new(23,6+i%2*5,12),i%2==0?Teal:Coral,DuskPalette.Mint);
        }
        Crane(m,G(-128,12));Crane(m,new(-125,0,-193));Crane(m,new(125,0,-193));
        Building(m,G(85,18),new(21,7,18),Teal,DuskPalette.Mint);
        for(var i=0;i<6;i++)m.Box(G(72+i*4,30)+new Vector3(0,.8f,0),new(1.4f,1.5f,1.4f),new(208,212,196));
        // Low cargo barge and illuminated container piles beyond the outfield.
        m.Box(new(10,1,-245),new(75,5,22),new(44,52,78));
        for(var row=0;row<2;row++)for(var col=0;col<5;col++)
            m.Box(new(-18+col*13,5+row*5,-245),new(12,5,17),col%2==0?Teal:Coral);
        Town(m,3);
    }
    private static void Town(WorldMesh m,int id)
    {
        for(var i=0;i<20;i++)
        {
            var p=G(-320+i*34,190+i%4*37);
            Building(m,p,new(12,8+i%4*4,12),id==1?Rail:id==2?Leaf:Teal,DuskPalette.Amber);
        }
        for(var i=0;i<12;i++)
        {
            var p=id==3 ? new Vector3(-300+i*54,0,-470-i%3*50) : G(-300+i*54,-470-i%3*50);
            if(id==3)m.Box(p+new Vector3(0,-.3f,0),new(55,2,110),new(109,119,137));
            Building(m,p,new(18,16+i%3*11,20),id==1?new(124,111,139):id==2?new(144,150,126):new(88,132,144),DuskPalette.Amber);
        }
    }
}
