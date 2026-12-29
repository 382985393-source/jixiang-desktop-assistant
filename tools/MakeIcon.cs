using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// The sail mark is generated at build time. No network or artwork downloads.
static class MakeIcon
{
    static void Main(string[] args)
    {
        using (var png = new MemoryStream())
        using (var b = new Bitmap(256,256))
        using (var g = Graphics.FromImage(b))
        using (var square = new GraphicsPath())
        using (var bg = new LinearGradientBrush(new Rectangle(0,0,256,256),
            Color.FromArgb(13,110,105), Color.FromArgb(8,52,62), 55f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i=0; i<4; i++) square.AddArc((i==1||i==2)?144:4, i<2?4:144,108,108,180+i*90,90);
            square.CloseFigure();
            g.FillPath(bg,square);
            g.FillPolygon(Brushes.White, new[] {new Point(42,167),new Point(151,37),new Point(123,167)});
            using (var mint = new SolidBrush(Color.FromArgb(127,231,195)))
            {
                g.FillPolygon(mint,new[] {new Point(139,167),new Point(160,69),new Point(211,167)});
                g.FillPolygon(mint,new[] {new Point(44,183),new Point(214,183),new Point(178,210),new Point(70,210)});
            }
            b.Save(png,ImageFormat.Png);
            using (var w = new BinaryWriter(File.Create(args[0])))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);
                w.Write(0); w.Write((short)1); w.Write((short)32);
                w.Write((int)png.Length); w.Write(22); w.Write(png.ToArray());
            }
        }
    }
}
