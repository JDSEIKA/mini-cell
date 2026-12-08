using System;
using System.Collections.Generic;

namespace MiniCell
{
    /// <summary>Lector mínimo de CFB/OLE2 para extraer EncryptionInfo y EncryptedPackage.</summary>
    internal static class CfbReader
    {
        private const uint EndOfChain = 0xFFFFFFFE;
        private const uint FreeSector = 0xFFFFFFFF;

        public static Dictionary<string, byte[]> Read(byte[] data)
        {
            Dictionary<string, byte[]> streams = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            if (data == null || data.Length < 512) throw new FileFormatException("Contenedor cifrado no válido.");
            byte[] signature = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
            for (int i = 0; i < signature.Length; i++)
                if (data[i] != signature[i]) throw new FileFormatException("El archivo no es un contenedor OLE2 válido.");

            int sectorSize = 1 << U16(data, 30);
            int miniSectorSize = 1 << U16(data, 32);
            uint numFat = U32(data, 44);
            uint dirStart = U32(data, 48);
            uint miniCutoff = U32(data, 56);
            uint firstMiniFat = U32(data, 60);
            uint numMiniFat = U32(data, 64);
            uint firstDifat = U32(data, 68);
            uint numDifat = U32(data, 72);
            if (sectorSize < 512 || sectorSize > 65536 || miniSectorSize != 64)
                throw new FileFormatException("Contenedor OLE2 no válido.");

            List<uint> fatSectors = new List<uint>();
            for (int i = 0; i < 109 && fatSectors.Count < numFat; i++)
            {
                uint sector = U32(data, 76 + i * 4);
                if (sector < 0xFFFFFFFA) fatSectors.Add(sector);
            }
            uint difat = firstDifat;
            int guard = 0;
            while (difat < 0xFFFFFFFA && guard++ < numDifat && guard < 100000)
            {
                byte[] sector = Sector(data, difat, sectorSize);
                int per = sectorSize / 4 - 1;
                for (int i = 0; i < per && fatSectors.Count < numFat; i++)
                {
                    uint value = U32(sector, i * 4);
                    if (value < 0xFFFFFFFA) fatSectors.Add(value);
                }
                difat = U32(sector, per * 4);
            }

            List<uint> fat = new List<uint>();
            foreach (uint sector in fatSectors)
            {
                byte[] bytes = Sector(data, sector, sectorSize);
                for (int i = 0; i < sectorSize / 4; i++) fat.Add(U32(bytes, i * 4));
            }

            Func<uint, uint, byte[]> readChain = delegate(uint start, uint size)
            {
                List<uint> chain = new List<uint>();
                uint current = start;
                int steps = 0;
                while (current < 0xFFFFFFFA && steps++ < fat.Count + 1)
                {
                    chain.Add(current);
                    current = current < fat.Count ? fat[(int)current] : EndOfChain;
                }
                byte[] buffer = new byte[chain.Count * sectorSize];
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

            byte[] dirBytes = readChain(dirStart, uint.MaxValue);
            List<DirEntry> entries = new List<DirEntry>();
            for (int off = 0; off + 128 <= dirBytes.Length; off += 128)
            {
                byte type = dirBytes[off + 66];
                if (type == 0) continue;
                int nameLen = U16(dirBytes, off + 64);
                string name = "";
                for (int i = 0; i + 1 < nameLen; i += 2)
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

            DirEntry root = entries.Find(delegate(DirEntry e) { return e.Type == 5; });
            if (root == null) throw new FileFormatException("Contenedor OLE2 sin entrada raíz.");
            byte[] miniStream = readChain(root.Start, root.Size);
            List<uint> miniFat = new List<uint>();
            if (numMiniFat > 0 && firstMiniFat < 0xFFFFFFFA)
            {
                byte[] bytes = readChain(firstMiniFat, numMiniFat * (uint)sectorSize);
                for (int i = 0; i < bytes.Length / 4; i++) miniFat.Add(U32(bytes, i * 4));
            }

            foreach (DirEntry entry in entries)
            {
                if (entry.Type != 2) continue;
                byte[] stream;
                if (entry.Size < miniCutoff)
                {
                    if (entry.Size > miniStream.Length) throw new FileFormatException("Flujo OLE2 no válido.");
                    stream = new byte[entry.Size];
                    uint current = entry.Start;
                    int offset = 0, steps = 0;
                    while (current < 0xFFFFFFFA && offset < stream.Length && steps++ < miniFat.Count + 1)
                    {
                        int from = (int)current * miniSectorSize;
                        int take = Math.Min(miniSectorSize, stream.Length - offset);
                        if (from < 0 || from + take > miniStream.Length) throw new FileFormatException("Flujo OLE2 no válido.");
                        Buffer.BlockCopy(miniStream, from, stream, offset, take);
                        offset += take;
                        current = current < miniFat.Count ? miniFat[(int)current] : EndOfChain;
                    }
                }
                else stream = readChain(entry.Start, entry.Size);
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
