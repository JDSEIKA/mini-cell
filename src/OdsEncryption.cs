using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MiniCell
{
    /// <summary>Detecta paquetes ODS cifrados (ODF 1.4 con encrypted-package).</summary>
    internal static class OdsEncryption
    {
        public static bool IsEncrypted(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 120L * 1024 * 1024) return false;
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    if (zip.Entries.Count > 10000) return false;
                    ZipArchiveEntry manifest = zip.GetEntry("META-INF/manifest.xml");
                    if (manifest == null) return false;
                    using (StreamReader reader = new StreamReader(manifest.Open()))
                    {
                        // El manifiesto normal es pequeño; se limita la lectura para
                        // que un ZIP malicioso no agote la memoria al detectar ODS.
                        char[] buffer = new char[64 * 1024];
                        StringBuilder xml = new StringBuilder();
                        int read;
                        while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            xml.Append(buffer, 0, read);
                            if (xml.Length > 1024 * 1024) break;
                        }
                        return xml.ToString().IndexOf("encryption-data", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch (Exception) { return false; }
        }
    }
}
