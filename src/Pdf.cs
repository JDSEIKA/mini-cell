using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CalcRapido
{
    /// <summary>Escritor PDF minimo: texto, lineas, rectangulos, recortes e imagenes JPEG.</summary>
    internal sealed class PdfDoc
    {
        private sealed class Page
        {
            public double Width;
            public double Height;
            public MemoryStream Content = new MemoryStream();
        }

        private sealed class ImageRef
        {
            public byte[] Jpeg;
            public int Width;
            public int Height;
        }

        private readonly List<Page> _pages = new List<Page>();
        private readonly List<ImageRef> _images = new List<ImageRef>();
        private Page _page;
        private readonly List<int> _clipStack = new List<int>();
        public string Title = "Mini Excel";
        /// <summary>Caracteres que no caben en WinAnsi y se sustituyeron por ?.</summary>
        public int UnsupportedCharacters;

        public void AddPage(double width, double height)
        {
            _page = new Page();
            _page.Width = width;
            _page.Height = height;
            _pages.Add(_page);
            _clipStack.Clear();
        }

        private void Write(string text)
        {
            byte[] data = Encoding.ASCII.GetBytes(text);
            _page.Content.Write(data, 0, data.Length);
        }

        private void WriteText(string text)
        {
            if (!string.IsNullOrEmpty(text))
                for (int c = 0; c < text.Length; c++) if (text[c] > 255) UnsupportedCharacters++;
            byte[] data = Encoding.GetEncoding(1252).GetBytes(text ?? "");
            for (int i = 0; i < data.Length; i++)
            {
                byte b = data[i];
                if (b == (byte)'(' || b == (byte)')' || b == (byte)'\\') _page.Content.WriteByte((byte)'\\');
                _page.Content.WriteByte(b);
            }
        }

        private static string Num(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public void Text(double x, double y, string text, double size, bool bold, bool italic,
                         int red, int green, int blue)
        {
            if (_page == null || string.IsNullOrEmpty(text)) return;
            string font = bold && italic ? "/F4" : bold ? "/F2" : italic ? "/F3" : "/F1";
            Write("BT " + font + " " + Num(size) + " Tf " +
                  Num(red / 255.0) + " " + Num(green / 255.0) + " " + Num(blue / 255.0) + " rg 1 0 0 1 " +
                  Num(x) + " " + Num(_page.Height - y - size * 0.8) + " Tm (");
            WriteText(text);
            Write(") Tj ET\n");
        }

        public void Line(double x1, double y1, double x2, double y2, double width, int gray)
        {
            if (_page == null) return;
            double v = gray / 255.0;
            Write("q " + Num(v) + " G " + Num(width) + " w " + Num(x1) + " " + Num(_page.Height - y1) +
                  " m " + Num(x2) + " " + Num(_page.Height - y2) + " l S Q\n");
        }

        public void FillRect(double x, double y, double width, double height, int red, int green, int blue)
        {
            if (_page == null) return;
            Write("q " + Num(red / 255.0) + " " + Num(green / 255.0) + " " + Num(blue / 255.0) + " rg " +
                  Num(x) + " " + Num(_page.Height - y - height) + " " + Num(width) + " " + Num(height) + " re f Q\n");
        }

        public void StrokeRect(double x, double y, double width, double height, double lineWidth, int gray)
        {
            if (_page == null) return;
            double v = gray / 255.0;
            Write("q " + Num(v) + " G " + Num(lineWidth) + " w " + Num(x) + " " + Num(_page.Height - y - height) +
                  " " + Num(width) + " " + Num(height) + " re S Q\n");
        }

        public void BeginClip(double x, double y, double width, double height)
        {
            if (_page == null) return;
            Write("q " + Num(x) + " " + Num(_page.Height - y - height) + " " + Num(width) + " " + Num(height) + " re W n\n");
            _clipStack.Add(1);
        }

        public void EndClip()
        {
            if (_page == null || _clipStack.Count == 0) return;
            _clipStack.RemoveAt(_clipStack.Count - 1);
            Write("Q\n");
        }

        public int AddImage(byte[] jpeg, int width, int height)
        {
            ImageRef image = new ImageRef();
            image.Jpeg = jpeg;
            image.Width = Math.Max(1, width);
            image.Height = Math.Max(1, height);
            _images.Add(image);
            return _images.Count;
        }

        public void Image(int index, double x, double y, double width, double height)
        {
            if (_page == null || index < 1 || index > _images.Count) return;
            Write("q " + Num(width) + " 0 0 " + Num(height) + " " + Num(x) + " " +
                  Num(_page.Height - y - height) + " cm /Im" + index + " Do Q\n");
        }

        public int PageCount { get { return _pages.Count; } }

        public void Save(string path)
        {
            if (_pages.Count == 0) throw new InvalidOperationException("El PDF no tiene páginas.");
            byte[] bytes = Build();
            string full = Path.GetFullPath(path);
            string temp = full + ".tmp-" + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(temp, bytes);
            if (File.Exists(full)) File.Replace(temp, full, null);
            else File.Move(temp, full);
        }

        public byte[] Build()
        {
            List<long> offsets = new List<long>();
            using (MemoryStream output = new MemoryStream())
            {
                Action<string> put = delegate(string s)
                {
                    byte[] data = Encoding.ASCII.GetBytes(s);
                    output.Write(data, 0, data.Length);
                };
                put("%PDF-1.4\n");
                output.WriteByte((byte)'%'); output.WriteByte(0xE2); output.WriteByte(0xE3);
                output.WriteByte(0xCF); output.WriteByte(0xD3); output.WriteByte((byte)'\n');

                int firstPage = 8;
                int firstImage = firstPage + _pages.Count * 2;
                int objectCount = firstImage + _images.Count - 1;

                offsets.Add(output.Position);
                put("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
                offsets.Add(output.Position);
                string[] kids = new string[_pages.Count];
                for (int i = 0; i < _pages.Count; i++) kids[i] = (firstPage + i * 2) + " 0 R";
                put("2 0 obj\n<< /Type /Pages /Count " + _pages.Count + " /Kids [" + string.Join(" ", kids) + "] >>\nendobj\n");
                offsets.Add(output.Position);
                put("3 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
                offsets.Add(output.Position);
                put("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n");
                offsets.Add(output.Position);
                put("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Oblique /Encoding /WinAnsiEncoding >>\nendobj\n");
                offsets.Add(output.Position);
                put("6 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-BoldOblique /Encoding /WinAnsiEncoding >>\nendobj\n");
                offsets.Add(output.Position);
                put("7 0 obj\n<< /Title (" + EscapeInfo(Title) + ") /Producer (Mini Excel) /Creator (Mini Excel) >>\nendobj\n");

                StringBuilder xobjects = new StringBuilder();
                for (int i = 0; i < _images.Count; i++)
                    xobjects.Append("/Im").Append(i + 1).Append(' ').Append(firstImage + i).Append(" 0 R ");

                for (int i = 0; i < _pages.Count; i++)
                {
                    int pageObj = firstPage + i * 2;
                    int contentObj = pageObj + 1;
                    byte[] content = _pages[i].Content.ToArray();
                    offsets.Add(output.Position);
                    put(pageObj + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " +
                        Num(_pages[i].Width) + " " + Num(_pages[i].Height) +
                        "] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R /F4 6 0 R >> /XObject << " +
                        xobjects + ">> >> /Contents " + contentObj + " 0 R >>\nendobj\n");
                    offsets.Add(output.Position);
                    put(contentObj + " 0 obj\n<< /Length " + content.Length + " >>\nstream\n");
                    output.Write(content, 0, content.Length);
                    put("\nendstream\nendobj\n");
                }

                for (int i = 0; i < _images.Count; i++)
                {
                    ImageRef image = _images[i];
                    offsets.Add(output.Position);
                    put((firstImage + i) + " 0 obj\n<< /Type /XObject /Subtype /Image /Width " + image.Width +
                        " /Height " + image.Height + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " +
                        image.Jpeg.Length + " >>\nstream\n");
                    output.Write(image.Jpeg, 0, image.Jpeg.Length);
                    put("\nendstream\nendobj\n");
                }

                long xref = output.Position;
                put("xref\n0 " + (objectCount + 1) + "\n");
                put("0000000000 65535 f \n");
                for (int i = 0; i < offsets.Count; i++)
                    put(offsets[i].ToString("0000000000") + " 00000 n \n");
                put("trailer\n<< /Size " + (objectCount + 1) + " /Root 1 0 R /Info 7 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
                return output.ToArray();
            }
        }

        private static string EscapeInfo(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
            {
                if (c == '(' || c == ')' || c == '\\') sb.Append('\\');
                sb.Append(c < 128 ? c : '?');
            }
            return sb.ToString();
        }
    }
}
