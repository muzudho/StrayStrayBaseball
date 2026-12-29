using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

internal static class DuskSky
{
    public static WorldMesh Build(int time=2)
    {
        var mesh = new WorldMesh();
        const int latitude = 28, longitude = 72;
        Vector3 Point(int row, int col)
        {
            var polar = row / (float)latitude * MathF.PI;
            var azimuth = col / (float)longitude * MathF.Tau;
            return new Vector3(MathF.Sin(polar) * MathF.Cos(azimuth), MathF.Cos(polar), MathF.Sin(polar) * MathF.Sin(azimuth)) * 1600;
        }
        Color Paint(Vector3 position)
        {
            var elevation = position.Y / 1600;
            var height = Math.Clamp(elevation * 2.3f, 0, 1);
            var azimuth = MathF.Atan2(position.X, -position.Z);
            var color = Color.Lerp(DaylightPalette.Horizon(time), DaylightPalette.Zenith(time), height);
            var warm = MathF.Max(0, -MathF.Sin(azimuth)) * MathF.Exp(-MathF.Pow(elevation - .05f, 2) * 70);
            color = Color.Lerp(color, new(253, 175, 143), warm * (time==2?.65f:time==0?.35f:0));
            var ribbon = .14f + .045f * MathF.Sin(azimuth * 3);
            var cloud = MathF.Exp(-MathF.Pow(elevation - ribbon, 2) * 550) * (.5f + .5f * MathF.Sin(azimuth * 8));
            // Midday uses sunlit white clouds; the original purple-hour palette stays intact.
            var cloudColor=time==1?new Color(245,249,255):new Color(227,154,173);
            var cloudOpacity=time==1?.45f:time==3?.08f:.3f;
            return Color.Lerp(color, cloudColor, cloud * cloudOpacity);
        }
        for (var y = 0; y < latitude; y++) for (var x = 0; x < longitude; x++)
        {
            var a = Point(y, x); var b = Point(y + 1, x); var c = Point(y + 1, x + 1); var d = Point(y, x + 1);
            mesh.Vertices.AddRange(new[] { new VertexPositionColor(a, Paint(a)), new(b, Paint(b)), new(c, Paint(c)), new(a, Paint(a)), new(c, Paint(c)), new(d, Paint(d)) });
        }
        if(time==3)for(var i=0;i<80;i++){
            var angle=i*2.399963f;var elevation=.15f+(i%19)/24f;
            var p=new Vector3(MathF.Cos(angle),elevation,MathF.Sin(angle));p=Vector3.Normalize(p)*1550;
            mesh.Triangle(p+new Vector3(-1.7f,0,0),p+new Vector3(1.7f,0,0),p+new Vector3(0,2.8f,0),new Color(238,233,201));
        }
        return mesh;
    }
}
