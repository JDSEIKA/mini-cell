using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CalcRapido
{
    /// <summary>Lector mínimo de TrueType/OpenType (TTF y colecciones TTC) con subsetting.</summary>
    internal sealed class TrueTypeFace
    {
        public string Path;
        public string Family = "Unicode";
        public byte[] Data;
        public int FaceOffset;
        public int UnitsPerEm = 1000;
        public int NumGlyphs;
        public int Ascent, Descent;
        public int XMin, YMin, XMax, YMax;
        public bool AllowsEmbedding = true;
        private int _indexToLocFormat;
        private int _numberOfHMetrics;
        private int _glyfOffset, _locaOffset, _hmtxOffset;
        private int[] _loca;
        private Dictionary<string, int[]> _tables = new Dictionary<string, int[]>(StringComparer.Ordinal);

        private int[] _fmt4End, _fmt4Start, _fmt4Delta, _fmt4RangeOffset, _fmt4RangePos;
        private int[] _fmt12Start, _fmt12End, _fmt12Glyph;

        public static TrueTypeFace Load(string path, bool bold)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            byte[] data = File.ReadAllBytes(path);
            int face = 0;
            if (data.Length > 12 && data[0] == (byte)'t' && data[1] == (byte)'t' && data[2] == (byte)'c' && data[3] == (byte)'f')
            {
                int count = ReadU32(data, 8);
                if (count <= 0) return null;
                face = ReadU32(data, 12);
            }
            TrueTypeFace result = new TrueTypeFace();
            result.Path = path;
            result.Data = data;
            result.FaceOffset = face;
            if (!result.Parse()) return null;
            result.Family = System.IO.Path.GetFileNameWithoutExtension(path);
            if (bold) result.Family = result.Family + " Bold";
            return result;
        }

        private static int ReadU16(byte[] d, int p) { return (d[p] << 8) | d[p + 1]; }
        private static int ReadU32(byte[] d, int p) { return (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3]; }
        private static short ReadS16(byte[] d, int p) { return (short)ReadU16(d, p); }

        private bool Parse()
        {
            byte[] d = Data;
            int b = FaceOffset;
            if (b + 12 > d.Length) return false;
            int numTables = ReadU16(d, b + 4);
            int dir = b + 12;
            for (int i = 0; i < numTables; i++)
            {
                int p = dir + i * 16;
                if (p + 16 > d.Length) break;
                string tag = "" + (char)d[p] + (char)d[p + 1] + (char)d[p + 2] + (char)d[p + 3];
                _tables[tag] = new int[] { ReadU32(d, p + 8), ReadU32(d, p + 12) };
            }
            int[] head, hhea, maxp, hmtx, loca, cmap, os2;
            if (!_tables.TryGetValue("head", out head)) return false;
            if (!_tables.TryGetValue("hhea", out hhea)) return false;
            if (!_tables.TryGetValue("maxp", out maxp)) return false;
            if (!_tables.TryGetValue("hmtx", out hmtx)) return false;
            if (!_tables.TryGetValue("loca", out loca)) return false;
            if (!_tables.TryGetValue("glyf", out _glyfDummyTable)) return false;
            _glyfOffset = _glyfDummyTable[0];
            if (!_tables.TryGetValue("cmap", out cmap)) return false;

            UnitsPerEm = ReadU16(d, head[0] + 18);
            if (UnitsPerEm <= 0) UnitsPerEm = 1000;
            XMin = ReadS16(d, head[0] + 36); YMin = ReadS16(d, head[0] + 38);
            XMax = ReadS16(d, head[0] + 40); YMax = ReadS16(d, head[0] + 42);
            _indexToLocFormat = ReadS16(d, head[0] + 50);
            Ascent = ReadS16(d, hhea[0] + 4);
            Descent = ReadS16(d, hhea[0] + 6);
            _numberOfHMetrics = ReadU16(d, hhea[0] + 34);
            NumGlyphs = ReadU16(d, maxp[0] + 4);
            _hmtxOffset = hmtx[0];
            _locaOffset = loca[0];
            if (_tables.TryGetValue("OS/2", out os2))
            {
                int fsType = ReadU16(d, os2[0] + 8);
                AllowsEmbedding = (fsType & 0x0002) == 0;
            }

            _loca = new int[NumGlyphs + 1];
            for (int i = 0; i <= NumGlyphs; i++)
            {
                if (_indexToLocFormat == 0) _loca[i] = ReadU16(d, _locaOffset + i * 2) * 2;
                else _loca[i] = ReadU32(d, _locaOffset + i * 4);
            }
            return ParseCmap(cmap[0]);
        }

        private int[] _glyfDummyTable;

        private bool ParseCmap(int cmapOffset)
        {
            byte[] d = Data;
            int count = ReadU16(d, cmapOffset + 2);
            int best = -1, bestScore = -1;
            for (int i = 0; i < count; i++)
            {
                int p = cmapOffset + 4 + i * 8;
                int platform = ReadU16(d, p);
                int encoding = ReadU16(d, p + 2);
                int sub = ReadU32(d, p + 4);
                int format = ReadU16(d, cmapOffset + sub);
                int score = 0;
                if (format == 12) score = 4;
                else if (format == 4) score = 2;
                else continue;
                if (platform == 3 && encoding == 10) score += 4;
                else if (platform == 3 && encoding == 1) score += 2;
                else if (platform == 0) score += 1;
                if (score > bestScore) { bestScore = score; best = cmapOffset + sub; }
            }
            if (best < 0) return false;
            int fmt = ReadU16(d, best);
            if (fmt == 12)
            {
                int groups = ReadU32(d, best + 12);
                _fmt12Start = new int[groups]; _fmt12End = new int[groups]; _fmt12Glyph = new int[groups];
                for (int i = 0; i < groups; i++)
                {
                    int p = best + 16 + i * 12;
                    _fmt12Start[i] = ReadU32(d, p);
                    _fmt12End[i] = ReadU32(d, p + 4);
                    _fmt12Glyph[i] = ReadU32(d, p + 8);
                }
                return true;
            }
            int segCount = ReadU16(d, best + 6) / 2;
            _fmt4End = new int[segCount]; _fmt4Start = new int[segCount];
            _fmt4Delta = new int[segCount]; _fmt4RangeOffset = new int[segCount]; _fmt4RangePos = new int[segCount];
            int endPos = best + 14;
            int startPos = endPos + segCount * 2 + 2;
            int deltaPos = startPos + segCount * 2;
            int rangePos = deltaPos + segCount * 2;
            for (int i = 0; i < segCount; i++)
            {
                _fmt4End[i] = ReadU16(d, endPos + i * 2);
                _fmt4Start[i] = ReadU16(d, startPos + i * 2);
                _fmt4Delta[i] = ReadS16(d, deltaPos + i * 2);
                _fmt4RangeOffset[i] = ReadU16(d, rangePos + i * 2);
                _fmt4RangePos[i] = rangePos + i * 2;
            }
            return true;
        }

        public int Glyph(int code)
        {
            if (code < 0) return 0;
            if (code > 0xFFFF)
            {
                if (_fmt12Start == null) return 0;
                int lo = 0, hi = _fmt12Start.Length - 1;
                while (lo <= hi)
                {
                    int mid = (lo + hi) / 2;
                    if (code < _fmt12Start[mid]) hi = mid - 1;
                    else if (code > _fmt12End[mid]) lo = mid + 1;
                    else return _fmt12Glyph[mid] + (code - _fmt12Start[mid]);
                }
                return 0;
            }
            if (_fmt12Start != null)
            {
                int lo = 0, hi = _fmt12Start.Length - 1;
                while (lo <= hi)
                {
                    int mid = (lo + hi) / 2;
                    if (code < _fmt12Start[mid]) hi = mid - 1;
                    else if (code > _fmt12End[mid]) lo = mid + 1;
                    else return _fmt12Glyph[mid] + (code - _fmt12Start[mid]);
                }
            }
            if (_fmt4End != null)
            {
                for (int i = 0; i < _fmt4End.Length; i++)
                {
                    if (code > _fmt4End[i]) continue;
                    if (code < _fmt4Start[i]) return 0;
                    if (_fmt4RangeOffset[i] == 0)
                        return (code + _fmt4Delta[i]) & 0xFFFF;
                    int pos = _fmt4RangePos[i] + _fmt4RangeOffset[i] + (code - _fmt4Start[i]) * 2;
                    if (pos + 1 >= Data.Length) return 0;
                    int gid = ReadU16(Data, pos);
                    if (gid == 0) return 0;
                    return (gid + _fmt4Delta[i]) & 0xFFFF;
                }
                return 0;
            }
            byte[] d = Data;
            return 0;
        }

        public int Advance(int gid)
        {
            if (gid < 0 || gid >= NumGlyphs) return 0;
            int index = gid < _numberOfHMetrics ? gid : _numberOfHMetrics - 1;
            if (index < 0) return 0;
            return ReadU16(Data, _hmtxOffset + index * 4);
        }

        private int GlyphStart(int gid) { return gid >= 0 && gid + 1 < _loca.Length ? _loca[gid] : 0; }
        private int GlyphEnd(int gid) { return gid >= 0 && gid + 1 < _loca.Length ? _loca[gid + 1] : 0; }

        private void ExpandComponents(int gid, HashSet<int> set)
        {
            int start = GlyphStart(gid), end = GlyphEnd(gid);
            if (end <= start) return;
            int p = _glyfOffset + start;
            if (p + 10 > Data.Length) return;
            int contours = (short)ReadU16(Data, p);
            if (contours >= 0) return;
            p += 10;
            while (p + 4 <= _glyfOffset + end)
            {
                int flags = ReadU16(Data, p);
                int component = ReadU16(Data, p + 2);
                p += 4;
                p += (flags & 0x0001) != 0 ? 4 : 2;
                if ((flags & 0x0008) != 0) p += 2;
                else if ((flags & 0x0040) != 0) p += 4;
                else if ((flags & 0x0080) != 0) p += 8;
                if (component < NumGlyphs && set.Add(component)) ExpandComponents(component, set);
                if ((flags & 0x0020) == 0) break;
            }
        }

        public byte[] Subset(List<int> glyphs, out int[] widths, out int[] newToOld)
        {
            glyphs.Sort();
            HashSet<int> set = new HashSet<int>();
            set.Add(0);
            for (int i = 0; i < glyphs.Count; i++)
            {
                if (glyphs[i] >= 0 && glyphs[i] < NumGlyphs) set.Add(glyphs[i]);
            }
            List<int> all = new List<int>(set);
            all.Sort();
            for (int i = 0; i < all.Count; i++)
            {
                int gid = all[i];
                int start = GlyphStart(gid), end = GlyphEnd(gid);
                if (end <= start) continue;
                int p = _glyfOffset + start;
                if (p + 10 > Data.Length) continue;
                if ((short)ReadU16(Data, p) < 0) ExpandComponents(gid, set);
            }
            all = new List<int>(set);
            all.Sort();
            newToOld = all.ToArray();
            Dictionary<int, int> map = new Dictionary<int, int>();
            for (int i = 0; i < all.Count; i++) map[all[i]] = i;

            int count = all.Count;
            MemoryStream glyf = new MemoryStream();
            List<int> offsets = new List<int>();
            for (int i = 0; i < count; i++)
            {
                offsets.Add((int)glyf.Length);
                int gid = all[i];
                int start = GlyphStart(gid), end = GlyphEnd(gid);
                if (end <= start) continue;
                byte[] glyph = new byte[end - start];
                Array.Copy(Data, _glyfOffset + start, glyph, 0, glyph.Length);
                RemapComposite(glyph, map);
                glyf.Write(glyph, 0, glyph.Length);
                while (glyf.Length % 4 != 0) glyf.WriteByte(0);
            }
            offsets.Add((int)glyf.Length);

            MemoryStream loca = new MemoryStream();
            for (int i = 0; i < offsets.Count; i++) WriteU32(loca, offsets[i]);

            MemoryStream hmtx = new MemoryStream();
            widths = new int[count];
            for (int i = 0; i < count; i++)
            {
                int advance = Advance(all[i]);
                widths[i] = advance;
                WriteU16(hmtx, advance);
                int xMin = 0;
                int gs = GlyphStart(all[i]), ge = GlyphEnd(all[i]);
                if (ge > gs && _glyfOffset + gs + 4 <= Data.Length) xMin = ReadS16(Data, _glyfOffset + gs + 2);
                WriteU16(hmtx, xMin & 0xFFFF);
            }

            byte[] head = TableBytes("head", 54);
            head[8] = 0; head[9] = 0; head[10] = 0; head[11] = 0;
            head[50] = 0; head[51] = 1; // long loca
            byte[] hhea = TableBytes("hhea", 36);
            hhea[34] = (byte)(count >> 8); hhea[35] = (byte)count;
            byte[] maxp = TableBytes("maxp", 32);
            maxp[4] = (byte)(count >> 8); maxp[5] = (byte)count;

            return Assemble(new string[] { "head", "hhea", "maxp", "hmtx", "loca", "glyf" },
                new byte[][] { head, hhea, maxp, hmtx.ToArray(), loca.ToArray(), glyf.ToArray() });
        }

        private void RemapComposite(byte[] glyph, Dictionary<int, int> map)
        {
            if (glyph.Length < 10) return;
            int contours = (short)((glyph[0] << 8) | glyph[1]);
            if (contours >= 0) return;
            int p = 10;
            while (p + 4 <= glyph.Length)
            {
                int flags = (glyph[p] << 8) | glyph[p + 1];
                int component = (glyph[p + 2] << 8) | glyph[p + 3];
                int mapped;
                int value = map.TryGetValue(component, out mapped) ? mapped : 0;
                glyph[p + 2] = (byte)(value >> 8);
                glyph[p + 3] = (byte)value;
                p += 4;
                p += (flags & 0x0001) != 0 ? 4 : 2;
                if ((flags & 0x0008) != 0) p += 2;
                else if ((flags & 0x0040) != 0) p += 4;
                else if ((flags & 0x0080) != 0) p += 8;
                if ((flags & 0x0020) == 0) break;
            }
        }

        private byte[] TableBytes(string tag, int length)
        {
            byte[] result = new byte[length];
            int[] info;
            if (!_tables.TryGetValue(tag, out info)) return result;
            int available = Math.Min(length, Math.Min(info[1], Data.Length - info[0]));
            if (available > 0) Array.Copy(Data, info[0], result, 0, available);
            return result;
        }

        private static void WriteU16(Stream s, int value)
        {
            s.WriteByte((byte)(value >> 8)); s.WriteByte((byte)value);
        }

        private static void WriteU32(Stream s, int value)
        {
            s.WriteByte((byte)(value >> 24)); s.WriteByte((byte)(value >> 16));
            s.WriteByte((byte)(value >> 8)); s.WriteByte((byte)value);
        }

        private static byte[] Assemble(string[] tags, byte[][] tables)
        {
            int count = tags.Length;
            int entrySelector = 0;
            while ((1 << (entrySelector + 1)) <= count) entrySelector++;
            int searchRange = (1 << entrySelector) * 16;
            int rangeShift = count * 16 - searchRange;
            using (MemoryStream ms = new MemoryStream())
            {
                WriteU32(ms, 0x00010000);
                WriteU16(ms, count); WriteU16(ms, searchRange);
                WriteU16(ms, entrySelector); WriteU16(ms, rangeShift);
                int offset = 12 + count * 16;
                for (int i = 0; i < count; i++)
                {
                    ms.Write(Encoding.ASCII.GetBytes(tags[i]), 0, 4);
                    WriteU32(ms, 0);
                    WriteU32(ms, offset);
                    WriteU32(ms, tables[i].Length);
                    offset += tables[i].Length;
                    while (offset % 4 != 0) offset++;
                }
                for (int i = 0; i < count; i++)
                {
                    ms.Write(tables[i], 0, tables[i].Length);
                    while (ms.Length % 4 != 0) ms.WriteByte(0);
                }
                return ms.ToArray();
            }
        }
    }

    /// <summary>Selecciona la fuente instalada adecuada para cada carácter.</summary>
    internal static class UnicodeFonts
    {
        private static readonly Dictionary<string, TrueTypeFace> Cache = new Dictionary<string, TrueTypeFace>();
        private static readonly object CacheLock = new object();
        private static long _cachedBytes;

        public static TrueTypeFace Pick(int code, bool bold)
        {
            TrueTypeFace face = TryFace(FileFor(code, bold), bold, code);
            if (face != null) return face;
            // Reserva si falta la fuente del idioma (Wine, Windows sin CJK, CI).
            string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string[] fallbacks = { bold ? "segoeuib.ttf" : "segoeui.ttf", "arial.ttf", "tahoma.ttf" };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                string candidate = System.IO.Path.Combine(fonts, fallbacks[i]);
                face = TryFace(File.Exists(candidate) ? candidate : null, bold, code);
                if (face != null) return face;
            }
            return null;
        }

        private static TrueTypeFace TryFace(string file, bool bold, int code)
        {
            if (string.IsNullOrEmpty(file)) return null;
            TrueTypeFace face = Load(file, bold);
            if (face == null) return null;
            return face.Glyph(code) != 0 ? face : null;
        }

        private static string FileFor(int code, bool bold)
        {
            string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (string.IsNullOrEmpty(fonts)) fonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts");
            if ((code >= 0x0590 && code <= 0x05FF) || (code >= 0x0600 && code <= 0x06FF) ||
                (code >= 0x0750 && code <= 0x077F) || (code >= 0xFB50 && code <= 0xFDFF) ||
                (code >= 0xFE70 && code <= 0xFEFF))
                return Existing(Path.Combine(fonts, bold ? "segoeuib.ttf" : "segoeui.ttf"));
            if (code >= 0x3040 && code <= 0x30FF)
                return Existing(Path.Combine(fonts, bold ? "YuGothB.ttc" : "YuGothR.ttc"));
            if ((code >= 0xAC00 && code <= 0xD7AF) || (code >= 0x1100 && code <= 0x11FF) || (code >= 0x3130 && code <= 0x318F))
                return Existing(Path.Combine(fonts, bold ? "malgunbd.ttf" : "malgun.ttf"));
            if ((code >= 0x4E00 && code <= 0x9FFF) || (code >= 0x3400 && code <= 0x4DBF) ||
                (code >= 0x3000 && code <= 0x303F) || (code >= 0xFF00 && code <= 0xFFEF) || (code >= 0x2E80 && code <= 0x2EFF))
                return Existing(Path.Combine(fonts, bold ? "msyhbd.ttc" : "msyh.ttc"));
            return Existing(Path.Combine(fonts, bold ? "segoeuib.ttf" : "segoeui.ttf"));
        }

        private static string Existing(string path)
        {
            return File.Exists(path) ? path : null;
        }

        /// <summary>Libera la caché si supera el presupuesto indicado.</summary>
        public static void Trim(long maxBytes)
        {
            lock (CacheLock)
            {
                if (_cachedBytes <= maxBytes) return;
                Cache.Clear();
                _cachedBytes = 0;
            }
        }

        public static long CachedBytes { get { lock (CacheLock) return _cachedBytes; } }

        public static TrueTypeFace Load(string path, bool bold)
        {
            string key = path + "|" + bold;
            lock (CacheLock)
            {
                TrueTypeFace cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
                TrueTypeFace face = TrueTypeFace.Load(path, bold);
                if (face != null)
                {
                    Cache[key] = face;
                    _cachedBytes += face.Data == null ? 0 : face.Data.Length;
                }
                return face;
            }
        }
    }
}
