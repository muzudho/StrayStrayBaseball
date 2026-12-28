using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
if(args.Length!=2)throw new ArgumentException("IconBuilder source.png target.ico");
using var source=Image.FromFile(args[0]);
int[] sizes=[16,20,24,32,48,64,128,256];
var frames=new List<byte[]>();
foreach(var size in sizes)
{
    using var bitmap=new Bitmap(size,size,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(bitmap))
    {
        g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.Clear(Color.Transparent);
        g.DrawImage(source,new Rectangle(0,0,size,size));
    }
    using var stream=new MemoryStream();bitmap.Save(stream,ImageFormat.Png);frames.Add(stream.ToArray());
}
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
using(var output=new BinaryWriter(File.Create(args[1])))
{
    output.Write((ushort)0);output.Write((ushort)1);output.Write((ushort)sizes.Length);
    var offset=6+16*sizes.Length;
    for(var i=0;i<sizes.Length;i++)
    {
        output.Write((byte)(sizes[i]==256?0:sizes[i]));output.Write((byte)(sizes[i]==256?0:sizes[i]));
        output.Write((byte)0);output.Write((byte)0);output.Write((ushort)1);output.Write((ushort)32);
        output.Write(frames[i].Length);output.Write(offset);offset+=frames[i].Length;
    }
    foreach(var frame in frames)output.Write(frame);
}
using(var input=new BinaryReader(File.OpenRead(args[1])))
{
    if(input.ReadUInt16()!=0||input.ReadUInt16()!=1||input.ReadUInt16()!=sizes.Length)throw new InvalidDataException("Wrong ICO directory.");
    for(var i=0;i<sizes.Length;i++)
    {
        var width=input.ReadByte();var height=input.ReadByte();input.ReadBytes(6);
        var length=input.ReadInt32();var offset=input.ReadInt32();var next=input.BaseStream.Position;
        input.BaseStream.Position=offset;using var stream=new MemoryStream(input.ReadBytes(length));
        using var bitmap=Image.FromStream(stream);
        if(bitmap.Width!=sizes[i]||bitmap.Height!=sizes[i]||(width==0?256:width)!=sizes[i])
            throw new InvalidDataException("Wrong ICO frame.");
        input.BaseStream.Position=next;
    }
}
using(var check=new Icon(args[1],32,32))Console.WriteLine($"Windows icon loaded: {check.Width}x{check.Height}.");
Console.WriteLine("Icon PASS: original PNG retained; ICO contains 16/20/24/32/48/64/128/256 pixel RGBA frames.");
