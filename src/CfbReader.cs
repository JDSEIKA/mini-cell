using System;
using System.Collections.Generic;

namespace MiniCell
{
    /// <summary>Lector mínimo de CFB/OLE2 para extraer EncryptionInfo y EncryptedPackage.</summary>
    internal static class CfbReader
    {
        private const uint EndOfChain = 0xFFFFFFFE;
        private const uint FreeSector = 0xFFFFFFFF;
        private const long MaxStreamBytes = 160L * 1024 * 1024;
        private const long MaxDirectoryBytes = 16L * 1024 * 1024;
        private const long MaxFatEntries = 8L * 1024 * 1024;
        private const int MaxDifatSteps = 100000;
        private const int MaxStreams = 64;
        private const long MaxTotalStreamBytes = 192L * 1024 * 1024;
        private const int MaxDirectoryEntries = 4096;

        public static Dictionary<string, byte[]> Read(byte[] data, params string[] wantedStreams)
        {
            Dictionary<string, byte[]> streams = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            HashSet<string> wanted = wantedStreams == null || wantedStreams.Length == 0
                ? null : new HashSet<string>(wantedStreams, StringComparer.Ordinal);
            if (data == null || data.Length < 512) throw new FileFormatException("Contenedor cifrado no válido.");
            byte[] signature = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
            for (int i = 0; i < signature.Length; i++)
                if (data[i] != signature[i]) throw new FileFormatException("El archivo no es un contenedor OLE2 válido.");

            int sectorShift = U16(data, 30);
            int miniSectorShift = U16(data, 32);
            if ((sectorShift != 9 && sectorShift != 12) || miniSectorShift != 6)
                throw new FileFormatException("Contenedor OLE2 no válido.");
            int sectorSize = 1 << sectorShift;
            int miniSectorSize = 1 << miniSectorShift;
            long lastSector = (long)data.Length / sectorSize - 2;
            if (lastSector < 0) throw new FileFormatException("Contenedor OLE2 no válido.");
            long maxSectors = lastSector + 1;
            uint numFat = U32(data, 44);
            uint dirStart = U32(data, 48);
            uint miniCutoff = U32(data, 56);
            uint firstMiniFat = U32(data, 60);
            uint numMiniFat = U32(data, 64);
            uint firstDifat = U32(data, 68);
            uint numDifat = U32(data, 72);
            if (numFat == 0 || numFat > maxSectors || numDifat > maxSectors || numMiniFat > maxSectors)
                throw new FileFormatException("Contenedor OLE2 con tablas fuera de rango.");

            List<uint> fatSectors = new List<uint>();
            HashSet<uint> seenFat = new HashSet<uint>();
            Action<uint> addFatSector = delegate(uint sector)
            {
                if (sector > lastSector) throw new FileFormatException("Sector FAT fuera de rango.");
                if (!seenFat.Add(sector)) throw new FileFormatException("Sector FAT repetido.");
                fatSectors.Add(sector);
            };
            for (int i = 0; i < 109 && fatSectors.Count < numFat; i++)
            {
                uint sector = U32(data, 76 + i * 4);
                if (sector < 0xFFFFFFFA) addFatSector(sector);
            }

            uint difat = firstDifat;
            int guard = 0;
            HashSet<uint> seenDifat = new HashSet<uint>();
            while (difat < 0xFFFFFFFA && fatSectors.Count < numFat)
            {
                if (guard >= numDifat || guard >= MaxDifatSteps)
                    throw new FileFormatException("Cadena DIFAT inválida o cíclica.");
                if (difat > lastSector || !seenDifat.Add(difat))
                    throw new FileFormatException("Cadena DIFAT inválida o cíclica.");
                byte[] sector = Sector(data, difat, sectorSize);
                int per = sectorSize / 4 - 1;
                for (int i = 0; i < per && fatSectors.Count < numFat; i++)
                {
                    uint value = U32(sector, i * 4);
                    if (value < 0xFFFFFFFA) addFatSector(value);
                }
                difat = U32(sector, per * 4);
                guard++;
            }
            if (fatSectors.Count != numFat)
                throw new FileFormatException("La tabla FAT está incompleta.");

            long fatEntryCount = (long)numFat * (sectorSize / 4);
            if (fatEntryCount <= 0 || fatEntryCount > MaxFatEntries)
                throw new FileFormatException("La tabla FAT es demasiado grande.");
            List<uint> fat = new List<uint>((int)fatEntryCount);
            foreach (uint sector in fatSectors)
            {
                byte[] bytes = Sector(data, sector, sectorSize);
                for (int i = 0; i < sectorSize / 4; i++) fat.Add(U32(bytes, i * 4));
            }

            Func<uint, uint, long, byte[]> readChain = delegate(uint start, uint size, long limit)
            {
                if (size != uint.MaxValue && size > limit)
                    throw new FileFormatException("Flujo OLE2 demasiado grande.");
                List<uint> chain = new List<uint>();
                HashSet<uint> seen = new HashSet<uint>();
                uint current = start;
                long wantedSectors = size == uint.MaxValue ? long.MaxValue : ((long)size + sectorSize - 1) / sectorSize;
                while (current < 0xFFFFFFFA && chain.Count < wantedSectors)
                {
                    if (current > lastSector || !seen.Add(current))
                        throw new FileFormatException("Cadena de sectores OLE2 inválida o cíclica.");
                    if ((long)chain.Count * sectorSize > limit)
                        throw new FileFormatException("Cadena de sectores OLE2 demasiado grande.");
                    chain.Add(current);
                    current = current < fat.Count ? fat[(int)current] : EndOfChain;
                    if (current < 0xFFFFFFFA && current >= fat.Count)
                        throw new FileFormatException("Cadena de sectores OLE2 fuera de la FAT.");
                }
                long bufferLength = (long)chain.Count * sectorSize;
                if (bufferLength > limit || bufferLength > int.MaxValue)
                    throw new FileFormatException("Flujo OLE2 demasiado grande.");
                byte[] buffer = new byte[(int)bufferLength];
                int offset = 0;
                foreach (uint sector in chain)
                {
                    byte[] bytes = Sector(data, sector, sectorSize);
                    Buffer.BlockCopy(bytes, 0, buffer, offset, Math.Min(sectorSize, buffer.Length - offset));
                    offset += sectorSize;
                }
                int length = size == uint.MaxValue ? buffer.Length : (int)Math.Min(size, buffer.Length);
                byte[] result = new byte[length];
                Buffer.BlockCopy(buffer, 0, result, 0, length);
                return result;
            };

            byte[] dirBytes = readChain(dirStart, uint.MaxValue, MaxDirectoryBytes);
            List<DirEntry> entries = new List<DirEntry>();
            for (int off = 0; off + 128 <= dirBytes.Length; off += 128)
            {
                byte type = dirBytes[off + 66];
                if (type == 0) continue;
                int nameLen = Math.Min((int)U16(dirBytes, off + 64), 64);
                string name = "";
                for (int i = 0; i + 1 < nameLen && off + i + 1 < dirBytes.Length; i += 2)
                {
                    int code = U16(dirBytes, off + i);
                    if (code == 0) break;
                    name += (char)code;
                }
                entries.Add(new DirEntry
                {
                    Name = name,
                    Type = type,
                    Start = U32(dirBytes, off + 116),
                    Size = U32(dirBytes, off + 120)
                });
            }

            if (entries.Count > MaxDirectoryEntries)
                throw new FileFormatException("El directorio OLE2 tiene demasiadas entradas.");
            DirEntry root = entries.Find(delegate(DirEntry e) { return e.Type == 5; });
            if (root == null) throw new FileFormatException("Contenedor OLE2 sin entrada raíz.");
            if (root.Size > MaxTotalStreamBytes)
                throw new FileFormatException("El mini flujo OLE2 es demasiado grande.");
            byte[] miniStream = readChain(root.Start, root.Size, MaxStreamBytes);
            List<uint> miniFat = new List<uint>();
            if (numMiniFat > 0 && firstMiniFat < 0xFFFFFFFA)
            {
                long miniFatBytes = (long)numMiniFat * sectorSize;
                if (miniFatBytes > MaxStreamBytes) throw new FileFormatException("MiniFAT demasiado grande.");
                byte[] bytes = readChain(firstMiniFat, (uint)miniFatBytes, MaxStreamBytes);
                for (int i = 0; i < bytes.Length / 4; i++) miniFat.Add(U32(bytes, i * 4));
            }

            long totalStreamBytes = root.Size;
            if (totalStreamBytes > MaxTotalStreamBytes)
                throw new FileFormatException("El mini flujo OLE2 es demasiado grande.");
            int streamCount = 0;
            foreach (DirEntry entry in entries)
            {
                if (entry.Type != 2) continue;
                streamCount++;
                if (streamCount > MaxStreams)
                    throw new FileFormatException("Hay demasiados flujos OLE2.");
                if (wanted != null && !wanted.Contains(entry.Name)) continue;
                if (entry.Size > MaxTotalStreamBytes || totalStreamBytes + entry.Size > MaxTotalStreamBytes)
                    throw new FileFormatException("Los flujos OLE2 superan el límite total.");
                totalStreamBytes += entry.Size;
                byte[] stream;
                if (entry.Size < miniCutoff)
                {
                    if (entry.Size > miniStream.Length || entry.Size > int.MaxValue)
                        throw new FileFormatException("Flujo OLE2 no válido.");
                    stream = new byte[(int)entry.Size];
                    uint current = entry.Start;
                    int offset = 0, steps = 0;
                    HashSet<uint> seen = new HashSet<uint>();
                    while (current < 0xFFFFFFFA && offset < stream.Length && steps++ < miniFat.Count + 1)
                    {
                        if (!seen.Add(current)) throw new FileFormatException("Cadena mini OLE2 cíclica.");
                        int from = (int)current * miniSectorSize;
                        int take = Math.Min(miniSectorSize, stream.Length - offset);
                        if (from < 0 || from + take > miniStream.Length)
                            throw new FileFormatException("Flujo OLE2 no válido.");
                        Buffer.BlockCopy(miniStream, from, stream, offset, take);
                        offset += take;
                        current = current < miniFat.Count ? miniFat[(int)current] : EndOfChain;
                    }
                }
                else stream = readChain(entry.Start, entry.Size, MaxStreamBytes);
                streams[entry.Name] = stream;
            }
            return streams;
        }

        private sealed class DirEntry
        {
            public string Name;
            public byte Type;
            public uint Start;
            public uint Size;
        }

        private static byte[] Sector(byte[] data, uint sector, int sectorSize)
        {
            long offset = ((long)sector + 1) * sectorSize;
            if (offset < 0 || offset + sectorSize > data.Length)
                throw new FileFormatException("Sector OLE2 fuera de rango.");
            byte[] result = new byte[sectorSize];
            Buffer.BlockCopy(data, (int)offset, result, 0, sectorSize);
            return result;
        }

        private static int U16(byte[] data, int offset)
        {
            return data[offset] | (data[offset + 1] << 8);
        }

        private static uint U32(byte[] data, int offset)
        {
            return (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
        }
    }
}
