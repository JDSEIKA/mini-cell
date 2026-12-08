using System;
using System.IO;
using System.IO.Compression;

namespace MiniCell
{
    /// <summary>Detecta paquetes ODS cifrados (ODF 1.4 con encrypted-package).</summary>
    internal static class OdsEncryption
    {
        public static bool IsEncrypted(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 256L * 1024 * 1024) return false;
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry manifest = zip.GetEntry("META-INF/manifest.xml");
                    if (manifest == null) return false;
                    using (StreamReader reader = new StreamReader(manifest.Open()))
                    {
                        string xml = reader.ReadToEnd();
                        return xml.IndexOf("encryption-data", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch (Exception) { return false; }
        }
    }
}
