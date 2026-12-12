using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace MiniCell
{
    /// <summary>
    /// Cifrado ECMA-376 Agile (AES-256/SHA-512) con contenedor OLE2/CFB.
    /// Formato compatible con Excel 2010+ y LibreOffice.
    /// </summary>
    internal static class XlsxEncryption
    {
        private static readonly byte[] Signature = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        private static readonly byte[] BlockVerifierInput = { 0xFE, 0xA7, 0xD2, 0x76, 0x3B, 0x4B, 0x9E, 0x79 };
        private static readonly byte[] BlockVerifierValue = { 0xD7, 0xAA, 0x0F, 0x6D, 0x30, 0x61, 0x34, 0x4E };
        private static readonly byte[] BlockKeyValue = { 0x14, 0x6E, 0x0B, 0xE7, 0xAB, 0xAC, 0xD0, 0xD6 };
        private static readonly byte[] BlockHmacKey = { 0x5F, 0xB2, 0xAD, 0x01, 0x0C, 0xB9, 0xE1, 0xF6 };
        private static readonly byte[] BlockHmacValue = { 0xA0, 0x67, 0x7F, 0x02, 0xB2, 0x2C, 0x84, 0x33 };
        private const long MaxContainerBytes = 256L * 1024 * 1024;
        private const long MaxDecryptedBytes = 128L * 1024 * 1024;

        public static bool IsEncrypted(string path)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length < 512 || info.Length > MaxContainerBytes) return false;
                Dictionary<string, byte[]> streams = CfbReader.Read(File.ReadAllBytes(path), "EncryptionInfo", "EncryptedPackage");
                return streams.ContainsKey("EncryptionInfo") && streams.ContainsKey("EncryptedPackage");
            }
            catch (Exception) { return false; }
        }

        /// <summary>Cifra un paquete .xlsx ya construido y escribe el contenedor.</summary>
        public static void EncryptFile(string plainPath, string targetPath, string password)
        {
            byte[] package = File.ReadAllBytes(plainPath);
            byte[] container = EncryptPackage(package, password);
            string temp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(container, 0, container.Length);
                    stream.Flush(true);
                }
                if (File.Exists(targetPath)) File.Replace(temp, targetPath, null);
                else File.Move(temp, targetPath);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        private sealed class StreamInput
        {
            public string Name;
            public byte[] Data;
        }

        public static byte[] EncryptPackage(byte[] zip, string password)
        {
            if (string.IsNullOrEmpty(password)) throw new ArgumentException("La contraseña está vacía.");
            const int spinCount = 100000;
            const int keyBytes = 32;
            const int blockSize = 16;
            const int hashSize = 64;

            byte[] keyDataSalt = RandomBytes(16);
            byte[] passwordSalt = RandomBytes(16);
            byte[] secretKey = RandomBytes(keyBytes);

            byte[] chain = PasswordChain(password, passwordSalt, spinCount);
            byte[] kVin = DeriveBlockKey(chain, BlockVerifierInput, keyBytes);
            byte[] kVval = DeriveBlockKey(chain, BlockVerifierValue, keyBytes);
            byte[] kVkey = DeriveBlockKey(chain, BlockKeyValue, keyBytes);

            byte[] verifierInput = RandomBytes(blockSize);
            byte[] verifierHash = SHA512(verifierInput);
            byte[] encVerifierInput = AesEncrypt(kVin, passwordSalt, verifierInput);
            byte[] encVerifierHash = AesEncrypt(kVval, passwordSalt, Pad(verifierHash, blockSize));
            byte[] encKeyValue = AesEncrypt(kVkey, passwordSalt, secretKey);

            byte[] encryptedPackage = EncryptPackageStream(zip, secretKey, keyDataSalt);
            byte[] hmacKey = RandomBytes(hashSize);
            byte[] encHmacKey = AesEncrypt(secretKey, DeriveIv(keyDataSalt, BlockHmacKey), Pad(hmacKey, blockSize));
            byte[] hmacValue;
            using (HMACSHA512 hmac = new HMACSHA512(hmacKey)) hmacValue = hmac.ComputeHash(encryptedPackage);
            byte[] encHmacValue = AesEncrypt(secretKey, DeriveIv(keyDataSalt, BlockHmacValue), Pad(hmacValue, blockSize));

            string xml = BuildEncryptionXml(keyDataSalt, passwordSalt, spinCount, encVerifierInput,
                encVerifierHash, encKeyValue, encHmacKey, encHmacValue);
            byte[] descriptor = Encoding.UTF8.GetBytes(xml);
            byte[] info = new byte[8 + descriptor.Length];
            info[0] = 4; info[1] = 0; info[2] = 4; info[3] = 0;
            info[4] = 0x40; info[5] = 0; info[6] = 0; info[7] = 0;
            Buffer.BlockCopy(descriptor, 0, info, 8, descriptor.Length);

            byte[] cfb = WriteCfb(new List<StreamInput>
            {
                new StreamInput { Name = "EncryptionInfo", Data = info },
                new StreamInput { Name = "EncryptedPackage", Data = encryptedPackage }
            });
            return cfb;
        }

        private static string BuildEncryptionXml(byte[] keyDataSalt, byte[] pwSalt, int spin,
            byte[] vInput, byte[] vHash, byte[] keyValue, byte[] hmacKey, byte[] hmacValue)
        {
            string b = "http://schemas.microsoft.com/office/2006/encryption";
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<encryption xmlns=\"" + b + "\" xmlns:p=\"http://schemas.microsoft.com/office/2006/keyEncryptor/password\">" +
                "<keyData saltSize=\"16\" blockSize=\"16\" keyBits=\"256\" hashSize=\"64\" cipherAlgorithm=\"AES\" " +
                "cipherChaining=\"ChainingModeCBC\" hashAlgorithm=\"SHA512\" saltValue=\"" + Convert.ToBase64String(keyDataSalt) + "\"/>" +
                "<dataIntegrity encryptedHmacKey=\"" + Convert.ToBase64String(hmacKey) +
                "\" encryptedHmacValue=\"" + Convert.ToBase64String(hmacValue) + "\"/>" +
                "<keyEncryptors><keyEncryptor uri=\"http://schemas.microsoft.com/office/2006/keyEncryptor/password\">" +
                "<p:encryptedKey spinCount=\"" + spin.ToString(CultureInfo.InvariantCulture) + "\" saltSize=\"16\" blockSize=\"16\" " +
                "keyBits=\"256\" hashSize=\"64\" cipherAlgorithm=\"AES\" cipherChaining=\"ChainingModeCBC\" hashAlgorithm=\"SHA512\" " +
                "saltValue=\"" + Convert.ToBase64String(pwSalt) + "\" " +
                "encryptedVerifierHashInput=\"" + Convert.ToBase64String(vInput) + "\" " +
                "encryptedVerifierHashValue=\"" + Convert.ToBase64String(vHash) + "\" " +
                "encryptedKeyValue=\"" + Convert.ToBase64String(keyValue) + "\"/>" +
                "</keyEncryptor></keyEncryptors></encryption>";
        }

        private static byte[] PasswordChain(string password, byte[] salt, int spinCount)
        {
            byte[] utf16 = Encoding.Unicode.GetBytes(password);
            byte[] input = new byte[salt.Length + utf16.Length];
            Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
            Buffer.BlockCopy(utf16, 0, input, salt.Length, utf16.Length);
            byte[] hash = SHA512(input);
            byte[] counter = new byte[4];
            for (int i = 0; i < spinCount; i++)
            {
                counter[0] = (byte)i; counter[1] = (byte)(i >> 8);
                counter[2] = (byte)(i >> 16); counter[3] = (byte)(i >> 24);
                byte[] block = new byte[4 + hash.Length];
                Buffer.BlockCopy(counter, 0, block, 0, 4);
                Buffer.BlockCopy(hash, 0, block, 4, hash.Length);
                hash = SHA512(block);
            }
            return hash;
        }

        private static byte[] DeriveBlockKey(byte[] chain, byte[] blockKey, int keyBytes)
        {
            byte[] input = new byte[chain.Length + blockKey.Length];
            Buffer.BlockCopy(chain, 0, input, 0, chain.Length);
            Buffer.BlockCopy(blockKey, 0, input, chain.Length, blockKey.Length);
            return Fit(SHA512(input), keyBytes);
        }

        private static byte[] DeriveIv(byte[] salt, byte[] blockKey)
        {
            byte[] input = new byte[salt.Length + blockKey.Length];
            Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
            Buffer.BlockCopy(blockKey, 0, input, salt.Length, blockKey.Length);
            return Fit(SHA512(input), 16);
        }

        private static byte[] Fit(byte[] hash, int length)
        {
            byte[] result = new byte[length];
            for (int i = 0; i < result.Length; i++) result[i] = 0x36;
            Buffer.BlockCopy(hash, 0, result, 0, Math.Min(length, hash.Length));
            return result;
        }

        private static byte[] Pad(byte[] data, int block)
        {
            int length = (data.Length + block - 1) / block * block;
            if (length == data.Length) return data;
            byte[] result = new byte[length];
            Buffer.BlockCopy(data, 0, result, 0, data.Length);
            return result;
        }

        private static byte[] EncryptPackageStream(byte[] zip, byte[] key, byte[] salt)
        {
            byte[] padded = Pad(zip, 4096);
            byte[] output = new byte[8 + padded.Length];
            long size = zip.Length;
            for (int i = 0; i < 8; i++) output[i] = (byte)(size >> (8 * i));
            byte[] counter = new byte[4];
            for (int offset = 0, segment = 0; offset < padded.Length; offset += 4096, segment++)
            {
                counter[0] = (byte)segment; counter[1] = (byte)(segment >> 8);
                counter[2] = (byte)(segment >> 16); counter[3] = (byte)(segment >> 24);
                byte[] ivInput = new byte[salt.Length + 4];
                Buffer.BlockCopy(salt, 0, ivInput, 0, salt.Length);
                Buffer.BlockCopy(counter, 0, ivInput, salt.Length, 4);
                byte[] iv = Fit(SHA512(ivInput), 16);
                byte[] block = new byte[4096];
                Buffer.BlockCopy(padded, offset, block, 0, 4096);
                byte[] encrypted = AesEncrypt(key, iv, block);
                Buffer.BlockCopy(encrypted, 0, output, 8 + offset, encrypted.Length);
            }
            return output;
        }

        private static byte[] AesEncrypt(byte[] key, byte[] iv, byte[] data)
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                using (ICryptoTransform transform = aes.CreateEncryptor())
                    return transform.TransformFinalBlock(data, 0, data.Length);
            }
        }

        private static byte[] SHA512(byte[] data)
        {
            using (SHA512 sha = System.Security.Cryptography.SHA512.Create()) return sha.ComputeHash(data);
        }

        private static byte[] RandomBytes(int count)
        {
            byte[] data = new byte[count];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(data);
            return data;
        }

        /// <summary>Descifra un contenedor Agile y devuelve el paquete .xlsx.</summary>
        public static bool TryDecrypt(string path, string password, out byte[] package, out string error)
        {
            package = null; error = null;
            try
            {
                FileInfo source = new FileInfo(path);
                if (!source.Exists || source.Length > MaxContainerBytes)
                    { error = "El contenedor cifrado es demasiado grande."; return false; }
                Dictionary<string, byte[]> streams = CfbReader.Read(File.ReadAllBytes(path), "EncryptionInfo", "EncryptedPackage");
                byte[] info, encrypted;
                if (!streams.TryGetValue("EncryptionInfo", out info) || !streams.TryGetValue("EncryptedPackage", out encrypted))
                    { error = "El contenedor cifrado no contiene EncryptionInfo/EncryptedPackage."; return false; }
                if (info.Length < 8 || info[0] != 4 || info[2] != 4)
                    { error = "Solo se admite cifrado Agile de Excel."; return false; }
                if (info.Length > 4 * 1024 * 1024)
                    { error = "El EncryptionInfo es demasiado grande."; return false; }
                string xml = Encoding.UTF8.GetString(info, 8, info.Length - 8);
                XDocument doc = XDocument.Parse(xml);
                XElement keyData = Find(doc, "keyData");
                XElement encryptedKey = Find(doc, "encryptedKey");
                if (keyData == null || encryptedKey == null) { error = "EncryptionInfo incompleto."; return false; }
                int spin; if (!int.TryParse(GetAttr(encryptedKey, "spinCount"), out spin) || spin < 0 || spin > 1000000)
                    { error = "spinCount no válido."; return false; }
                byte[] pwSalt = Convert.FromBase64String(GetAttr(encryptedKey, "saltValue"));
                byte[] chain = PasswordChain(password, pwSalt, spin);
                byte[] kVin = DeriveBlockKey(chain, BlockVerifierInput, 32);
                byte[] kVval = DeriveBlockKey(chain, BlockVerifierValue, 32);
                byte[] kVkey = DeriveBlockKey(chain, BlockKeyValue, 32);
                byte[] verifier = AesDecrypt(kVin, pwSalt, Convert.FromBase64String(GetAttr(encryptedKey, "encryptedVerifierHashInput")));
                byte[] expected = AesDecrypt(kVval, pwSalt, Convert.FromBase64String(GetAttr(encryptedKey, "encryptedVerifierHashValue")));
                byte[] actual = SHA512(verifier);
                if (expected.Length != actual.Length || !FixedTimeEquals(actual, expected, actual.Length))
                    { error = "Contraseña incorrecta."; return false; }
                byte[] key = AesDecrypt(kVkey, pwSalt, Convert.FromBase64String(GetAttr(encryptedKey, "encryptedKeyValue")));
                if (key.Length < 32) { error = "Clave cifrada no válida."; return false; }
                byte[] secret = new byte[32]; Buffer.BlockCopy(key, 0, secret, 0, 32);
                byte[] salt = Convert.FromBase64String(GetAttr(keyData, "saltValue"));
                XElement integrity = Find(doc, "dataIntegrity");
                if (integrity == null) { error = "El archivo cifrado no incluye integridad HMAC."; return false; }
                string hmacKeyText = GetAttr(integrity, "encryptedHmacKey");
                string hmacValueText = GetAttr(integrity, "encryptedHmacValue");
                if (hmacKeyText.Length == 0 || hmacValueText.Length == 0)
                    { error = "La integridad HMAC está incompleta."; return false; }
                byte[] hmacKey = AesDecrypt(secret, DeriveIv(salt, BlockHmacKey), Convert.FromBase64String(hmacKeyText));
                byte[] expectedHmac = AesDecrypt(secret, DeriveIv(salt, BlockHmacValue), Convert.FromBase64String(hmacValueText));
                byte[] actualHmac;
                using (HMACSHA512 hmac = new HMACSHA512(hmacKey)) actualHmac = hmac.ComputeHash(encrypted);
                if (!FixedTimeEquals(actualHmac, expectedHmac, actualHmac.Length))
                    { error = "El paquete cifrado fue alterado (HMAC no válido)."; return false; }
                package = DecryptPackageStream(encrypted, secret, salt);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        private static XElement Find(XDocument doc, string local)
        {
            foreach (XElement element in doc.Descendants())
                if (string.Equals(element.Name.LocalName, local, StringComparison.OrdinalIgnoreCase)) return element;
            return null;
        }

        private static string GetAttr(XElement element, string name)
        {
            XAttribute attribute = element.Attribute(name);
            return attribute == null ? "" : attribute.Value;
        }

        private static byte[] DecryptPackageStream(byte[] encrypted, byte[] key, byte[] salt)
        {
            if (encrypted.Length < 8) throw new FileFormatException("Paquete cifrado truncado.");
            if ((encrypted.Length - 8) % 16 != 0) throw new FileFormatException("Paquete cifrado con longitud no válida.");
            long size = 0;
            for (int i = 0; i < 8; i++) size |= (long)encrypted[i] << (8 * i);
            if (size <= 0 || size > MaxDecryptedBytes)
                throw new FileFormatException("El tamaño declarado del paquete cifrado no es válido.");
            if (size > encrypted.Length) throw new FileFormatException("El paquete cifrado está truncado.");
            int total = (int)size;
            byte[] output = new byte[total];
            byte[] counter = new byte[4];
            int written = 0;
            for (int offset = 8, segment = 0; offset < encrypted.Length && written < total; offset += 4096, segment++)
            {
                counter[0] = (byte)segment; counter[1] = (byte)(segment >> 8);
                counter[2] = (byte)(segment >> 16); counter[3] = (byte)(segment >> 24);
                byte[] ivInput = new byte[salt.Length + 4];
                Buffer.BlockCopy(salt, 0, ivInput, 0, salt.Length);
                Buffer.BlockCopy(counter, 0, ivInput, salt.Length, 4);
                byte[] iv = Fit(SHA512(ivInput), 16);
                int take = Math.Min(4096, encrypted.Length - offset);
                if (take % 16 != 0) throw new FileFormatException("Paquete cifrado con bloque incompleto.");
                byte[] block = new byte[take];
                Buffer.BlockCopy(encrypted, offset, block, 0, take);
                byte[] plain = AesDecrypt(key, iv, block);
                int copy = Math.Min(plain.Length, total - written);
                Buffer.BlockCopy(plain, 0, output, written, copy);
                written += copy;
            }
            if (written != total) throw new FileFormatException("El paquete cifrado está truncado.");
            return output;
        }
        private static bool FixedTimeEquals(byte[] a, byte[] b, int length)
        {
            if (a == null || b == null || length < 0 || a.Length < length || b.Length < length) return false;
            int diff = 0;
            for (int i = 0; i < length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static byte[] AesDecrypt(byte[] key, byte[] iv, byte[] data)
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256; aes.Key = key; aes.IV = iv;
                aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.None;
                using (ICryptoTransform transform = aes.CreateDecryptor())
                    return transform.TransformFinalBlock(data, 0, data.Length);
            }
        }

        // ── Contenedor CFB ─────────────────────────────────────────────
        private static byte[] WriteCfb(List<StreamInput> inputs)
        {
            const int sectorSize = 512;
            const int perSector = sectorSize / 4;
            const int miniSectorSize = 64;
            const int miniCutoff = 4096;
            const uint endOfChain = 0xFFFFFFFE, freeSect = 0xFFFFFFFF, fatSect = 0xFFFFFFFD, difSect = 0xFFFFFFFC;

            List<byte[]> miniChunks = new List<byte[]>();
            List<int> miniStart = new List<int>();
            List<StreamInput> regular = new List<StreamInput>();
            HashSet<string> miniSet = new HashSet<string>(StringComparer.Ordinal);
            int miniSectorCount = 0;
            foreach (StreamInput input in inputs)
            {
                if (input.Data.Length < miniCutoff)
                {
                    miniSet.Add(input.Name);
                    miniStart.Add(miniSectorCount);
                    byte[] padded = PadTo(input.Data, miniSectorSize);
                    miniChunks.Add(padded);
                    miniSectorCount += padded.Length / miniSectorSize;
                }
                else regular.Add(input);
            }
            byte[] miniStream = Concat(miniChunks);

            int cursor = 0;
            Func<int, int, int[]> alloc = delegate(int byteLength, int dummy)
            {
                return null;
            };
            List<int[]> regularRegions = new List<int[]>();
            foreach (StreamInput input in regular)
            {
                int count = Math.Max(1, (input.Data.Length + sectorSize - 1) / sectorSize);
                regularRegions.Add(new int[] { cursor, count });
                cursor += count;
            }
            int[] miniStreamRegion = null;
            if (miniStream.Length > 0)
            {
                int count = Math.Max(1, (miniStream.Length + sectorSize - 1) / sectorSize);
                miniStreamRegion = new int[] { cursor, count };
                cursor += count;
            }

            byte[] miniFat = new byte[((Math.Max(miniSectorCount, 1) + perSector - 1) / perSector) * sectorSize];
            for (int i = 0; i < miniFat.Length / 4; i++) WriteU32(miniFat, i * 4, freeSect);
            int mi = 0;
            foreach (StreamInput input in inputs)
            {
                if (input.Data.Length >= miniCutoff) continue;
                int sectors = PadTo(input.Data, miniSectorSize).Length / miniSectorSize;
                for (int k = 0; k < sectors; k++)
                {
                    int current = miniStart[mi] + k;
                    WriteU32(miniFat, current * 4, k == sectors - 1 ? endOfChain : (uint)(current + 1));
                }
                mi++;
            }
            int[] miniFatRegion = miniSectorCount > 0
                ? new int[] { cursor, Math.Max(1, (miniFat.Length + sectorSize - 1) / sectorSize) } : null;
            if (miniFatRegion != null) cursor += miniFatRegion[1];

            int dirEntryCount = 1 + inputs.Count;
            int dirBytesLen = ((dirEntryCount + 3) / 4) * sectorSize;
            int[] dirRegion = new int[] { cursor, dirBytesLen / sectorSize };
            cursor += dirRegion[1];

            int payloadSectors = cursor;
            int difatPerSector = perSector - 1;
            int numFatSectors = 1, numDifatSectors = 0;
            for (;;)
            {
                int totalForFat = payloadSectors + numFatSectors + numDifatSectors;
                int fatNeed = (totalForFat + perSector - 1) / perSector;
                int difatNeed = (Math.Max(0, fatNeed - 109) + difatPerSector - 1) / difatPerSector;
                if (fatNeed <= numFatSectors && difatNeed <= numDifatSectors) break;
                numFatSectors = Math.Max(numFatSectors, fatNeed);
                numDifatSectors = Math.Max(numDifatSectors, difatNeed);
            }
            int[] fatRegion = new int[] { cursor, numFatSectors };
            cursor += numFatSectors;
            int[] difatRegion = new int[] { cursor, numDifatSectors };
            cursor += numDifatSectors;
            int totalSectors = cursor;

            uint[] fat = new uint[numFatSectors * perSector];
            for (int i = 0; i < fat.Length; i++) fat[i] = freeSect;
            Action<int[]> chain = delegate(int[] region)
            {
                for (int i = 0; i < region[1]; i++)
                    fat[region[0] + i] = i == region[1] - 1 ? endOfChain : (uint)(region[0] + i + 1);
            };
            foreach (int[] region in regularRegions) chain(region);
            if (miniStreamRegion != null) chain(miniStreamRegion);
            if (miniFatRegion != null) chain(miniFatRegion);
            chain(dirRegion);
            for (int i = 0; i < numFatSectors; i++) fat[fatRegion[0] + i] = fatSect;
            for (int i = 0; i < numDifatSectors; i++) fat[difatRegion[0] + i] = difSect;

            byte[] dir = new byte[dirBytesLen];
            Action<int, string, byte, byte, uint, uint, uint, uint, uint> writeEntry =
                delegate(int index, string name, byte type, byte color, uint left, uint right, uint child, uint start, uint size)
            {
                int offset = index * 128;
                for (int i = 0; i < name.Length; i++) WriteU16(dir, offset + i * 2, name[i]);
                WriteU16(dir, offset + 64, (name.Length + 1) * 2);
                dir[offset + 66] = type;
                dir[offset + 67] = color;
                WriteU32(dir, offset + 68, left);
                WriteU32(dir, offset + 72, right);
                WriteU32(dir, offset + 76, child);
                WriteU32(dir, offset + 116, start);
                WriteU32(dir, offset + 120, size);
            };
            for (int i = 0; i < dirBytesLen / 128; i++)
            {
                WriteU32(dir, i * 128 + 68, freeSect);
                WriteU32(dir, i * 128 + 72, freeSect);
                WriteU32(dir, i * 128 + 76, freeSect);
            }
            writeEntry(0, "Root Entry", 5, 1, freeSect, freeSect,
                inputs.Count > 0 ? 1u : freeSect,
                miniStreamRegion != null ? (uint)miniStreamRegion[0] : endOfChain,
                (uint)miniStream.Length);
            for (int i = 0; i < inputs.Count; i++)
            {
                StreamInput input = inputs[i];
                int entryIdx = i + 1;
                uint right = i + 1 < inputs.Count ? (uint)(entryIdx + 1) : freeSect;
                uint start;
                if (miniSet.Contains(input.Name))
                {
                    int miniOffset = 0;
                    for (int j = 0; j < i; j++)
                        if (inputs[j].Data.Length < miniCutoff)
                            miniOffset += PadTo(inputs[j].Data, miniSectorSize).Length / miniSectorSize;
                    start = (uint)miniOffset;
                }
                else
                {
                    int regionIndex = 0;
                    for (int j = 0; j < regular.Count; j++) if (regular[j].Name == input.Name) { regionIndex = j; break; }
                    start = (uint)regularRegions[regionIndex][0];
                }
                writeEntry(entryIdx, input.Name, 2, 1, freeSect, right, freeSect, start, (uint)input.Data.Length);
            }

            byte[] file = new byte[(totalSectors + 1) * sectorSize];
            Buffer.BlockCopy(Signature, 0, file, 0, 8);
            WriteU16(file, 24, 0x003E); WriteU16(file, 26, 0x0003);
            WriteU16(file, 28, 0xFFFE); WriteU16(file, 30, 9); WriteU16(file, 32, 6);
            WriteU32(file, 44, (uint)numFatSectors);
            WriteU32(file, 48, (uint)dirRegion[0]);
            WriteU32(file, 56, miniCutoff);
            WriteU32(file, 60, miniFatRegion != null ? (uint)miniFatRegion[0] : endOfChain);
            WriteU32(file, 64, miniFatRegion != null ? (uint)miniFatRegion[1] : 0);
            WriteU32(file, 68, numDifatSectors > 0 ? (uint)difatRegion[0] : endOfChain);
            WriteU32(file, 72, (uint)numDifatSectors);
            for (int i = 0; i < 109; i++) WriteU32(file, 76 + i * 4, i < numFatSectors ? (uint)(fatRegion[0] + i) : freeSect);

            Action<int, byte[]> put = delegate(int sector, byte[] bytes)
            {
                Buffer.BlockCopy(bytes, 0, file, (sector + 1) * sectorSize, bytes.Length);
            };
            for (int i = 0; i < regular.Count; i++)
                Buffer.BlockCopy(regular[i].Data, 0, file, (regularRegions[i][0] + 1) * sectorSize, regular[i].Data.Length);
            if (miniStreamRegion != null) put(miniStreamRegion[0], miniStream);
            if (miniFatRegion != null) put(miniFatRegion[0], miniFat);
            put(dirRegion[0], dir);
            for (int i = 0; i < fat.Length; i++) WriteU32(file, (fatRegion[0] + 1) * sectorSize + i * 4, fat[i]);
            if (numDifatSectors > 0)
            {
                for (int k = 0; k < numDifatSectors; k++)
                {
                    for (int j = 0; j < difatPerSector; j++)
                    {
                        int n = 109 + k * difatPerSector + j;
                        WriteU32(file, (difatRegion[0] + 1 + k) * sectorSize + j * 4,
                            n < numFatSectors ? (uint)(fatRegion[0] + n) : freeSect);
                    }
                    WriteU32(file, (difatRegion[0] + 1 + k) * sectorSize + difatPerSector * 4,
                        k + 1 < numDifatSectors ? (uint)(difatRegion[0] + k + 1) : endOfChain);
                }
            }
            return file;
        }

        private static byte[] PadTo(byte[] data, int multiple)
        {
            if (data.Length % multiple == 0) return data;
            byte[] result = new byte[(data.Length + multiple - 1) / multiple * multiple];
            Buffer.BlockCopy(data, 0, result, 0, data.Length);
            return result;
        }

        private static byte[] Concat(List<byte[]> chunks)
        {
            int length = 0;
            foreach (byte[] chunk in chunks) length += chunk.Length;
            byte[] result = new byte[length];
            int offset = 0;
            foreach (byte[] chunk in chunks)
            {
                Buffer.BlockCopy(chunk, 0, result, offset, chunk.Length);
                offset += chunk.Length;
            }
            return result;
        }

        private static void WriteU16(byte[] data, int offset, int value)
        {
            data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8);
        }

        private static void WriteU32(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16); data[offset + 3] = (byte)(value >> 24);
        }
    }
}
