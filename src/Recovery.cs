using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace MiniCell
{
    internal sealed class RecoveryInfo
    {
        public string SnapshotPath;
        public string MetadataPath;
        public string OriginalPath;
        public string DisplayName;
        public DateTime SavedAt;
    }

    internal static class RecoveryManager
    {
        private static string _directory;
        private static readonly string SessionId = Guid.NewGuid().ToString("N");
        public static string LastError { get; internal set; }

        private static string DirectoryPath
        {
            get
            {
                if (_directory != null) return _directory;
                string[] candidates = new string[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "MiniCell", "Recovery"),
                    Path.Combine(Application.StartupPath, ".mini-cell-recovery")
                };
                foreach (string candidate in candidates)
                {
                    try
                    {
                        Directory.CreateDirectory(candidate);
                        string probe = Path.Combine(candidate, ".write-test");
                        File.WriteAllText(probe, "ok");
                        File.Delete(probe);
                        _directory = candidate;
                        return _directory;
                    }
                    catch (Exception caught) { Diagnostics.NoteOnce("probar carpeta de recuperación", caught); }
                }
                _directory = candidates[candidates.Length - 1];
                return _directory;
            }
        }

        public static string SnapshotPath
        {
            get { return Path.Combine(DirectoryPath, "session-" + SessionId + ".recovery.xlsx"); }
        }

        public static string MetadataPath
        {
            get { return Path.Combine(DirectoryPath, "session-" + SessionId + ".recovery.txt"); }
        }


        private static void Prune()
        {
            try
            {
                string[] metas = Directory.GetFiles(DirectoryPath, "session-*.recovery.txt");
                Array.Sort(metas, delegate(string a, string b)
                {
                    return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
                });
                DateTime cutoff = DateTime.UtcNow.AddDays(-30);
                for (int i = 0; i < metas.Length; i++)
                {
                    bool tooOld = File.GetLastWriteTimeUtc(metas[i]) < cutoff;
                    if (i < 10 && !tooOld) continue;
                    string meta = metas[i];
                    try
                    {
                        string text = File.ReadAllBytes(meta).Length.ToString();
                        File.Delete(meta);
                        string stem = meta.Substring(0, meta.Length - ".recovery.txt".Length);
                        string snapshot = stem + ".recovery.xlsx";
                        if (File.Exists(snapshot)) File.Delete(snapshot);
                    }
                    catch (Exception caught) { Diagnostics.NoteOnce("podar recuperación", caught); }
                }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("podar recuperación", caught); }
        }
        public static bool TryRead(out RecoveryInfo info)
        {
            info = null;
            try
            {
                Prune();
                string[] metas = Directory.GetFiles(DirectoryPath, "session-*.recovery.txt");
                Array.Sort(metas, delegate(string a, string b)
                {
                    return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
                });
                foreach (string meta in metas)
                {
                    byte[] rawMeta = File.ReadAllBytes(meta);
                    string metaText;
                    try
                    {
                        metaText = Encoding.UTF8.GetString(ProtectedData.Unprotect(rawMeta, null,
                            DataProtectionScope.CurrentUser));
                    }
                    catch
                    {
                        continue; // No se aceptan metadatos de recuperación en texto plano.
                    }
                    Dictionary<string, string> values = new Dictionary<string, string>();
                    foreach (string line in metaText.Split(new string[] { "\r\n", "\n" },
                        StringSplitOptions.RemoveEmptyEntries))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        values[line.Substring(0, eq)] = line.Substring(eq + 1);
                    }
                    string pidText;
                    int pid;
                    if (values.TryGetValue("pid", out pidText) && int.TryParse(pidText, out pid) &&
                        pid != Process.GetCurrentProcess().Id && IsProcessActive(pid))
                        continue; // otra instancia sigue viva
                    string snapshotName;
                    if (!values.TryGetValue("snapshot", out snapshotName) ||
                        string.IsNullOrEmpty(snapshotName)) continue;
                    string snapshot = Path.Combine(DirectoryPath, Path.GetFileName(snapshotName));
                    if (!File.Exists(snapshot)) continue;
                    string encodedPath, encodedName, encodedTime;
                    values.TryGetValue("path", out encodedPath);
                    values.TryGetValue("name", out encodedName);
                    values.TryGetValue("time", out encodedTime);
                    info = new RecoveryInfo
                    {
                        SnapshotPath = snapshot,
                        MetadataPath = meta,
                        OriginalPath = Decode(encodedPath),
                        DisplayName = Decode(encodedName),
                        SavedAt = ParseTime(encodedTime)
                    };
                    if (string.IsNullOrEmpty(info.DisplayName))
                        info.DisplayName = "Libro recuperado";
                    return true;
                }
                return false;
            }
            catch
            {
                info = null;
                return false;
            }
        }

        private static readonly object Gate = new object();
        private static int _generation;
        public static int Generation { get { lock (Gate) return _generation; } }

        public static void Save(Workbook workbook, string originalPath, string displayName)
        {
            lock (Gate) SaveCore(workbook, originalPath, displayName);
        }

        public static void Save(Workbook workbook, string originalPath, string displayName, int expectedGeneration)
        {
            lock (Gate)
            {
                if (expectedGeneration != _generation) return;
                SaveCore(workbook, originalPath, displayName);
            }
        }

        private static void SaveCore(Workbook workbook, string originalPath, string displayName)
        {
            LastError = null;
            if (workbook == null) return;
            string directory = DirectoryPath;
            if (!Directory.Exists(directory)) return;
            // En libros nuevos el paquete se genera en memoria: no hay un .xlsx
            // en claro en disco. Solo un libro abierto desde .xlsx necesita
            // conservar su paquete original y usa un temporal breve.
            byte[] inMemory = XlsxIO.SaveToBytes(workbook);
            if (inMemory != null)
            {
                byte[] sealedMemory = ProtectedData.Protect(inMemory, null, DataProtectionScope.CurrentUser);
                AtomicIO.Save(SnapshotPath, delegate(string temp) { File.WriteAllBytes(temp, sealedMemory); });
            }
            else
            {
                string plain = Path.Combine(directory, "~recovery_" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    bool oldEncrypt = XlsxIO.EncryptTemporaryFiles;
                    XlsxIO.EncryptTemporaryFiles = true;
                    try { XlsxIO.Save(workbook, plain); }
                    finally { XlsxIO.EncryptTemporaryFiles = oldEncrypt; }
                    if ((File.GetAttributes(plain) & FileAttributes.Encrypted) == 0)
                    {
                        try { File.Delete(plain); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de recuperación", caught); }
                        Diagnostics.NoteOnce("recuperación sin cifrar",
                            new IOException("No se pudo cifrar el temporal de recuperación; no se guarda el snapshot."));
                        return;
                    }
                    byte[] snapshot = File.ReadAllBytes(plain);
                    byte[] sealedSnapshot = ProtectedData.Protect(snapshot, null,
                        DataProtectionScope.CurrentUser);
                    AtomicIO.Save(SnapshotPath, delegate(string temp)
                    {
                        File.WriteAllBytes(temp, sealedSnapshot);
                    });
                }
                finally
                {
                    try { if (File.Exists(plain)) File.Delete(plain); } catch (Exception caught) { Diagnostics.NoteOnce("borrar recuperación antigua", caught); }
                }
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("version=2");
            sb.AppendLine("snapshot=" + Path.GetFileName(SnapshotPath));
            sb.AppendLine("pid=" + Process.GetCurrentProcess().Id);
            sb.AppendLine("path=" + Encode(originalPath));
            sb.AppendLine("name=" + Encode(displayName));
            sb.AppendLine("time=" + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            byte[] meta = ProtectedData.Protect(Encoding.UTF8.GetBytes(sb.ToString()), null,
                DataProtectionScope.CurrentUser);
            AtomicIO.Save(MetadataPath, delegate(string temp)
            {
                File.WriteAllBytes(temp, meta);
            });
        }

        public static Workbook LoadSnapshot(RecoveryInfo info)
        {
            if (info == null || !File.Exists(info.SnapshotPath))
                throw new FileNotFoundException("No existe el snapshot de recuperación.");
            byte[] raw = File.ReadAllBytes(info.SnapshotPath);
            byte[] plain = ProtectedData.Unprotect(raw, null, DataProtectionScope.CurrentUser);
            string temp = Path.Combine(DirectoryPath,
                "~restore_" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                try
                {
                    using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write,
                        FileShare.None, 4096, FileOptions.Encrypted))
                        stream.Write(plain, 0, plain.Length);
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de recuperación", caught); }
                    throw new IOException("No se pudo cifrar el temporal de recuperación.", ex);
                }
                Workbook wb = XlsxIO.Load(temp);
                wb.Recalculate();
                return wb;
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("borrar temporal de recuperación", caught); }
            }
        }

        private static bool IsProcessActive(int pid)
        {
            try
            {
                using (Process p = Process.GetProcessById(pid))
                    return !p.HasExited;
            }
            catch { return false; }
        }

        public static void Clear(RecoveryInfo info)
        {
            if (info == null) return;
            lock (Gate)
            {
                _generation++;
                try { if (File.Exists(info.SnapshotPath)) File.Delete(info.SnapshotPath); } catch (Exception ex) { Diagnostics.Note("borrar instantanea de recuperacion", ex); }
                try { if (File.Exists(info.MetadataPath)) File.Delete(info.MetadataPath); } catch (Exception caught) { Diagnostics.NoteOnce("borrar metadatos de recuperación", caught); }
            }
        }

        public static void Clear()
        {
            lock (Gate)
            {
                _generation++;
                try { if (File.Exists(SnapshotPath)) File.Delete(SnapshotPath); } catch (Exception ex) { Diagnostics.Note("limpiar recuperacion", ex); }
                try { if (File.Exists(MetadataPath)) File.Delete(MetadataPath); } catch (Exception caught) { Diagnostics.NoteOnce("borrar metadatos de recuperación", caught); }
            }
        }

        private static string Encode(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
        }

        private static string Decode(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
            catch { return ""; }
        }

        private static DateTime ParseTime(string value)
        {
            DateTime parsed;
            if (DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out parsed)) return parsed.ToLocalTime();
            return DateTime.Now;
        }
    }
}
