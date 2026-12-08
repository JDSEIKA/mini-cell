using System;
using System.Drawing;
using System.IO;
using MiniCell;

internal static class ImageProbe
{
    private static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "img-test.xlsx";
        Workbook wb = new Workbook();
        Sheet s = wb.Sheets[0];
        s.SetTextLiteral(0, 0, "Con imagen");
        using (Bitmap bmp = new Bitmap(40, 30))
        {
            using (Graphics g = Graphics.FromImage(bmp)) g.Clear(Color.Red);
            SheetImage image = new SheetImage();
            image.Image = new Bitmap(bmp);
            image.FromRow = 1; image.FromCol = 1; image.WidthPx = 40; image.HeightPx = 30;
            s.Images.Add(image);
            XlsxIO.SaveNew(wb, path);
        }
        Console.WriteLine("creado=" + new FileInfo(path).Length);
        return 0;
    }
}
