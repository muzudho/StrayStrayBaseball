using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
internal static class InfieldSeatingMesh
{
    internal static WorldMesh Build(int stadium,Club club){
        var mesh=new WorldMesh();var park=InfieldParks.Get(stadium);
        foreach(var side in new[]{-1,1}){
            Vector3 P(float s,float d,float y=0)=>InfieldParks.Point(side,s,d,y);
            void Box(Vector3 p,Vector3 size,Color color){
                var local=new WorldMesh();local.Box(Vector3.Zero,size,color);var rotation=Matrix.CreateRotationY(-side*MathF.PI/4);
                foreach(var v in local.Vertices)mesh.Vertices.Add(new(Vector3.Transform(v.Position,rotation)+p,v.Color));
            }
            // Flat playable foul strip; the nearest obstruction shares the rules width.
            mesh.Quad(P(38,0,.04f),P(108,0,.04f),P(108,park.FoulWidth,.04f),P(38,park.FoulWidth,.04f),
                Color.Lerp(SurfacePresentation.ColorOf(GroundMaterials.For(stadium).Outfield),new Color(152,150,143),.3f));
            var edge=park.FoulWidth;
            if(park.Seating==InfieldSeating.BuildingWall){
                Box(P(73,edge+3,7),new(6,14,64),new(93,102,125));
                for(var j=0;j<10;j++)for(var row=0;row<3;row++){
                    foreach(var face in new[]{-.04f,6.04f}){
                        var center=P(44+j*6,edge+face,3+row*4);
                        Box(center,new(.12f,1.5f,2.0f),new(227,202,149));
                    }
                }
                continue;
            }
            // Low fence, with open access behind the existing dugouts.
            mesh.Line(P(40,edge,1.1f),P(104,edge,1.1f),.12f,new(191,198,195));
            for(var j=0;j<=16;j++)Box(P(40+j*4,edge,.55f),new(.10f,1.1f,.10f),new(113,139,143));
            if(park.Seating==InfieldSeating.None)continue;
            if(park.Seating==InfieldSeating.Grandstand){
                // Close exposed stepped flanks and the rear down to the flat ground.
                // Without these faces the tier slabs appear to float from outside the park.
                var concrete=Color.Lerp(club.Primary,new Color(105,111,132),.65f);
                for(var row=0;row<park.Rows;row++)foreach(var end in new[]{43.5f,97.5f}){
                    var d=edge+2+row*3.4f;var y=1+row*1.2f;
                    mesh.Quad(P(end,d-1.5f,-.3f),P(end,d+1.9f,-.3f),P(end,d+1.9f,y),P(end,d-1.5f,y),concrete);
                }
                var back=edge+2+(park.Rows-1)*3.4f+1.9f;var height=1+(park.Rows-1)*1.2f;
                mesh.Quad(P(43.5f,back,-.3f),P(97.5f,back,-.3f),P(97.5f,back,height),P(43.5f,back,height),concrete);
            }
            for(var row=0;row<park.Rows;row++)for(var col=0;col<18;col++){
                var s=45+col*3;var d=edge+2+row*3.4f;var y=park.Seating==InfieldSeating.Grandstand?1+row*1.2f:0;
                if(park.Seating==InfieldSeating.Grandstand){
                    mesh.Quad(P(s-1.5f,d-1.5f,y),P(s+1.5f,d-1.5f,y),P(s+1.5f,d+1.9f,y),P(s-1.5f,d+1.9f,y),new(150,141,159));
                    mesh.Quad(P(s-1.5f,d-1.5f,y-1.2f),P(s+1.5f,d-1.5f,y-1.2f),P(s+1.5f,d-1.5f,y),P(s-1.5f,d-1.5f,y),new(93,94,119));
                    Box(P(s,d,y+.35f),new(1.4f,.30f,1.5f),col%4==0?club.Accent:club.Primary);
                    Box(P(s,d+.6f,y+.85f),new(.16f,.95f,1.5f),col%4==0?club.Accent:club.Primary);
                }else{
                    Box(P(s,d,.48f),new(.95f,.15f,2.7f),new(170,133,95));
                    foreach(var offset in new[]{-.9f,.9f})Box(P(s+offset,d,.23f),new(.65f,.46f,.12f),new(85,94,107));
                    Box(P(s,d+.4f,.85f),new(.12f,.65f,2.7f),new(170,133,95));
                }
                if(!InfieldParks.Occupied(stadium,row,col,side))continue;
                Box(P(s,d,y+1.03f),new(.5f,.65f,.6f),new(183,176,198));
                Box(P(s,d,y+1.6f),new(.45f,.45f,.45f),new(230,183,143));
            }
        }
        return mesh;
    }
}
