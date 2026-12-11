using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MiniCell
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

        /// <summary>Fuente Unicode embebida (Type0/CIDFontType2) con los glifos usados.</summary>
        internal sealed class EmbeddedFont
        {
            public TrueTypeFace Face;
            public readonly List<int> Used = new List<int>();
            public readonly Dictionary<int, int> CodeOf = new Dictionary<int, int>();
            public string Resource;
            public string Tag;
        }

        private readonly List<EmbeddedFont> _fonts = new List<EmbeddedFont>();

        private EmbeddedFont FontFor(TrueTypeFace face)
        {
            for (int i = 0; i < _fonts.Count; i++) if (_fonts[i].Face == face) return _fonts[i];
            EmbeddedFont font = new EmbeddedFont();
            font.Face = face;
            font.Resource = "/FU" + (_fonts.Count + 1);
            font.Tag = "MEX" + (_fonts.Count + 1).ToString("00");
            _fonts.Add(font);
            return font;
        }

        private readonly List<Page> _pages = new List<Page>();
        private readonly List<ImageRef> _images = new List<ImageRef>();
        private Page _page;
        private readonly List<int> _clipStack = new List<int>();
        public string Title = "Mini Cell";
        /// <summary>Caracteres que no caben en WinAnsi y se sustituyeron por ?.</summary>
        public int UnsupportedCharacters;

        public int MaxPages = 5000;
        public const int MaxPageContentBytes = 64 * 1024 * 1024;

        public void AddPage(double width, double height)
        {
            if (_pages.Count >= MaxPages)
                throw new InvalidOperationException("El PDF supera el máximo de " + MaxPages + " páginas.");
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
            WriteUnicode(x, y, text, size, bold, italic, red, green, blue);
        }

        private static bool HasUnicode(string text)
        {
            for (int i = 0; i < text.Length; i++) if (text[i] > 255) return true;
            return false;
        }

        private void WriteUnicode(double x, double y, string text, double size, bool bold, bool italic,
                                  int red, int green, int blue)
        {
            text = TextShaper.Prepare(text);
            string matrix = italic ? "1 0 0.21 1 " : "1 0 0 1 "; // cursiva sintética
            int i = 0;
            while (i < text.Length)
            {
                TrueTypeFace face = UnicodeFonts.Pick(text[i], bold);
                if (face == null || !face.AllowsEmbedding)
                {
                    string f = bold ? "/F2" : "/F1";
                    UnsupportedCharacters++;
                    Write("BT " + f + " " + Num(size) + " Tf " + Num(red / 255.0) + " " +
                        Num(green / 255.0) + " " + Num(blue / 255.0) + " rg " + matrix + Num(x) + " " +
                        Num(_page.Height - y - size * 0.8) + " Tm (?) Tj ET\n");
                    x += size * 0.5;
                    i++;
                    continue;
                }
                EmbeddedFont embedded = FontFor(face);
                StringBuilder hex = new StringBuilder();
                double advance = 0;
                int j = i;
                while (j < text.Length)
                {
                    TrueTypeFace next = UnicodeFonts.Pick(text[j], bold);
                    if (next != face) break;
                    int glyph = face.Glyph(text[j]);
                    if (glyph == 0) glyph = face.Glyph(63);
                    if (glyph != 0)
                    {
                        if (!embedded.CodeOf.ContainsKey(glyph)) { embedded.CodeOf[glyph] = text[j]; embedded.Used.Add(glyph); }
                        advance += face.Advance(glyph);
                        hex.Append(glyph.ToString("X4"));
                    }
                    j++;
                }
                if (hex.Length > 0)
                    Write("BT " + embedded.Resource + " " + Num(size) + " Tf " + Num(red / 255.0) + " " +
                        Num(green / 255.0) + " " + Num(blue / 255.0) + " rg " + matrix + Num(x) + " " +
                        Num(_page.Height - y - size * 0.8) + " Tm <" + hex + "> Tj ET\n");
                x += advance * size / Math.Max(1, face.UnitsPerEm);
                i = j;
            }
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
            Save(path, true);
        }

        public void Save(string path, bool allowOverwrite)
        {
            if (_pages.Count == 0) throw new InvalidOperationException("El PDF no tiene páginas.");
            string full = Path.GetFullPath(path);
            if (!allowOverwrite && File.Exists(full))
                throw new IOException("El archivo PDF ya existe.");
            string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write,
                    FileShare.None, 65536))
                    BuildTo(stream);
                if (allowOverwrite && File.Exists(full)) File.Replace(temp, full, null);
                else File.Move(temp, full);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        public byte[] Build()
        {
            using (MemoryStream output = new MemoryStream())
            {
                BuildTo(output);
                return output.ToArray();
            }
        }

        /// <summary>Escribe el PDF directamente en el flujo, sin copia intermedia.</summary>
        public void BuildTo(Stream output)
        {
            List<long> offsets = new List<long>();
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
                int firstFont = firstImage + _images.Count;
                int objectCount = firstImage + _images.Count - 1;
                if (_fonts.Count > 0) objectCount = firstFont + _fonts.Count * 6 - 1;

                string iccPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "spool\\drivers\\color\\sRGB Color Space Profile.icm");
                bool hasIcc = File.Exists(iccPath);
                int metaObj = objectCount + 1;
                int outObj = hasIcc ? metaObj + 1 : 0;
                objectCount = hasIcc ? outObj + 1 : metaObj;

                offsets.Add(output.Position);
                put("1 0 obj\n<< /Type /Catalog /Pages 2 0 R /Metadata " + metaObj + " 0 R" +
                    (hasIcc ? " /OutputIntents [" + outObj + " 0 R]" : "") + " >>\nendobj\n");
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
                put("7 0 obj\n<< /Title (" + EscapeInfo(Title) + ") /Producer (Mini Cell) /Creator (Mini Cell) >>\nendobj\n");

                StringBuilder xobjects = new StringBuilder();
                for (int i = 0; i < _images.Count; i++)
                    xobjects.Append("/Im").Append(i + 1).Append(' ').Append(firstImage + i).Append(" 0 R ");
                StringBuilder embedded = new StringBuilder();
                for (int i = 0; i < _fonts.Count; i++)
                    embedded.Append("/FU").Append(i + 1).Append(' ').Append(firstFont + i * 6).Append(" 0 R ");

                for (int i = 0; i < _pages.Count; i++)
                {
                    int pageObj = firstPage + i * 2;
                    int contentObj = pageObj + 1;
                    byte[] content = _pages[i].Content.ToArray();
                    offsets.Add(output.Position);
                    put(pageObj + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " +
                        Num(_pages[i].Width) + " " + Num(_pages[i].Height) +
                        "] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R /F4 6 0 R " + embedded +
                        ">> /XObject << " + xobjects + ">> >> /Contents " + contentObj + " 0 R >>\nendobj\n");
                    offsets.Add(output.Position);
                    if (content.Length > MaxPageContentBytes)
                        throw new InvalidOperationException("Una página del PDF supera los " + (MaxPageContentBytes / (1024 * 1024)) + " MB.");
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

                for (int i = 0; i < _fonts.Count; i++)
                {
                    EmbeddedFont ef = _fonts[i];
                    int baseObj = firstFont + i * 6;
                    int[] widths;
                    int[] newToOld;
                    byte[] subset = ef.Face.Subset(ef.Used, out widths, out newToOld);
                    double unit = 1000.0 / ef.Face.UnitsPerEm;
                    int ascent = (int)Math.Round(ef.Face.Ascent * unit);
                    int descent = (int)Math.Round(ef.Face.Descent * unit);
                    int xMin = (int)Math.Round(ef.Face.XMin * unit);
                    int yMin = (int)Math.Round(ef.Face.YMin * unit);
                    int xMax = (int)Math.Round(ef.Face.XMax * unit);
                    int yMax = (int)Math.Round(ef.Face.YMax * unit);
                    string name = "/" + ef.Tag + "+" + CleanName(ef.Face.Family);
                    StringBuilder widthsArray = new StringBuilder("[");
                    for (int ni = 0; ni < newToOld.Length; ni++)
                    {
                        int advance = (int)Math.Round(widths[ni] * unit);
                        if (advance <= 0) continue;
                        widthsArray.Append(' ').Append(newToOld[ni]).Append(" [").Append(advance).Append(']');
                    }
                    widthsArray.Append(" ]");
                    offsets.Add(output.Position);
                    put(baseObj + " 0 obj\n<< /Type /Font /Subtype /Type0 /BaseFont " + name +
                        " /Encoding /Identity-H /DescendantFonts [" + (baseObj + 1) + " 0 R] /ToUnicode " +
                        (baseObj + 4) + " 0 R >>\nendobj\n");
                    offsets.Add(output.Position);
                    put((baseObj + 1) + " 0 obj\n<< /Type /Font /Subtype /CIDFontType2 /BaseFont " + name +
                        " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor " +
                        (baseObj + 2) + " 0 R /CIDToGIDMap /Identity /DW 1000 /W " + widthsArray + " >>\nendobj\n");
                    offsets.Add(output.Position);
                    put((baseObj + 2) + " 0 obj\n<< /Type /FontDescriptor /FontName " + name +
                        " /Flags 4 /FontBBox [" + xMin + " " + yMin + " " + xMax + " " + yMax +
                        "] /ItalicAngle 0 /Ascent " + ascent + " /Descent " + descent +
                        " /CapHeight " + ascent + " /StemV 80 /FontFile2 " + (baseObj + 3) + " 0 R >>\nendobj\n");
                    offsets.Add(output.Position);
                    put((baseObj + 3) + " 0 obj\n<< /Length " + subset.Length + " /Length1 " + subset.Length +
                        " >>\nstream\n");
                    output.Write(subset, 0, subset.Length);
                    put("\nendstream\nendobj\n");
                    string cmap = BuildToUnicode(ef, newToOld);
                    offsets.Add(output.Position);
                    put((baseObj + 4) + " 0 obj\n<< /Length " + Encoding.ASCII.GetByteCount(cmap) +
                        " >>\nstream\n" + cmap + "\nendstream\nendobj\n");
                    byte[] cidMap = BuildCidToGid(ef, newToOld);
                    offsets.Add(output.Position);
                    put((baseObj + 5) + " 0 obj\n<< /Length " + cidMap.Length + " >>\nstream\n");
                    output.Write(cidMap, 0, cidMap.Length);
                    put("\nendstream\nendobj\n");
                }


                string xmp = "<?xpacket begin=\"\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>" +
                    "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">" +
                    "<rdf:Description rdf:about=\"\" xmlns:pdfaid=\"http://www.aiim.org/pdfa/ns/id/\" pdfaid:part=\"3\" pdfaid:conformance=\"B\"/>" +
                    "<rdf:Description rdf:about=\"\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:title><rdf:Alt><rdf:li xml:lang=\"x-default\">" +
                    XmlEscape(Title) + "</rdf:li></rdf:Alt></dc:title></rdf:Description>" +
                    "<rdf:Description rdf:about=\"\" xmlns:xmp=\"http://ns.adobe.com/xap/1.0/\" xmp:CreatorTool=\"Mini Cell\"/>" +
                    "</rdf:RDF></x:xmpmeta><?xpacket end=\"w\"?>";
                if (!hasIcc) xmp = xmp.Replace("<rdf:Description rdf:about=\"\" xmlns:pdfaid=\"http://www.aiim.org/pdfa/ns/id/\" pdfaid:part=\"3\" pdfaid:conformance=\"B\"/>", "");
                byte[] xmpBytes = Encoding.UTF8.GetBytes(xmp);
                offsets.Add(output.Position);
                put(metaObj + " 0 obj\n<< /Type /Metadata /Subtype /XML /Length " + xmpBytes.Length + " >>\nstream\n");
                output.Write(xmpBytes, 0, xmpBytes.Length);
                put("\nendstream\nendobj\n");
                if (hasIcc)
                {
                    byte[] icc = File.ReadAllBytes(iccPath);
                    offsets.Add(output.Position);
                    put(outObj + " 0 obj\n<< /Type /OutputIntent /S /GTS_PDFA1 /OutputConditionIdentifier (sRGB) /Info (sRGB IEC61966-2.1) /DestOutputProfile " + (outObj + 1) + " 0 R >>\nendobj\n");
                    offsets.Add(output.Position);
                    put((outObj + 1) + " 0 obj\n<< /N 3 /Length " + icc.Length + " >>\nstream\n");
                    output.Write(icc, 0, icc.Length);
                    put("\nendstream\nendobj\n");
                }

                long xref = output.Position;
                put("xref\n0 " + (objectCount + 1) + "\n");
                put("0000000000 65535 f \n");
                for (int i = 0; i < offsets.Count; i++)
                    put(offsets[i].ToString("0000000000") + " 00000 n \n");
                string id;
                using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(Encoding.ASCII.GetBytes("MiniCell|" + (Title ?? "") + "|" + _pages.Count));
                    StringBuilder hex = new StringBuilder(hash.Length * 2);
                    for (int i = 0; i < hash.Length; i++) hex.Append(hash[i].ToString("X2"));
                    id = hex.ToString();
                }
                put("trailer\n<< /Size " + (objectCount + 1) + " /Root 1 0 R /Info 7 0 R /ID [<" + id + "><" + id + ">] >>\nstartxref\n" + xref + "\n%%EOF\n");
        }

        private static string XmlEscape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unicode";
            StringBuilder clean = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char ch = name[i];
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) clean.Append(ch);
            }
            return clean.Length == 0 ? "Unicode" : clean.ToString();
        }

        private static byte[] BuildCidToGid(EmbeddedFont font, int[] newToOld)
        {
            int maxCid = 0;
            for (int i = 0; i < newToOld.Length; i++) if (newToOld[i] > maxCid) maxCid = newToOld[i];
            byte[] map = new byte[(maxCid + 1) * 2];
            for (int ni = 0; ni < newToOld.Length; ni++)
            {
                int cid = newToOld[ni];
                map[cid * 2] = (byte)(ni >> 8);
                map[cid * 2 + 1] = (byte)ni;
            }
            return map;
        }

        private static string BuildToUnicode(EmbeddedFont font, int[] newToOld)
        {
            StringBuilder map = new StringBuilder();
            map.Append("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n");
            map.Append("/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n");
            map.Append("/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n");
            map.Append("1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
            List<string> lines = new List<string>();
            for (int i = 0; i < newToOld.Length; i++)
            {
                int code;
                if (!font.CodeOf.TryGetValue(newToOld[i], out code)) continue;
                lines.Add("<" + newToOld[i].ToString("X4") + "> <" + code.ToString("X4") + ">");
            }
            for (int start = 0; start < lines.Count; start += 100)
            {
                int count = Math.Min(100, lines.Count - start);
                map.Append(count).Append(" beginbfchar\n");
                for (int i = 0; i < count; i++) map.Append(lines[start + i]).Append('\n');
                map.Append("endbfchar\n");
            }
            map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
            return map.ToString();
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
