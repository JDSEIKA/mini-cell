using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiniCell
{
    /// <summary>
    /// Servidor local opt-in para que un cliente MCP controle la instancia
    /// abierta. Escucha solo en 127.0.0.1 y exige un token aleatorio por
    /// ejecución. No se inicia salvo que se pase --control.
    /// </summary>
    internal sealed class ControlServer : IDisposable
    {
        private readonly MainForm _form;
        private readonly TcpListener _listener;
        private readonly string _token;
        private readonly Thread _thread;
        private volatile bool _stopping;
        private int _pendingCommands;
        private const int MaxPendingCommands = 32;
        private static int _userPromptDepth;

        internal static bool IsUserPromptOpen
        {
            get { return System.Threading.Volatile.Read(ref _userPromptDepth) > 0; }
        }

        internal static IDisposable UserPrompt()
        {
            System.Threading.Interlocked.Increment(ref _userPromptDepth);
            return new UserPromptScope();
        }

        private sealed class UserPromptScope : IDisposable
        {
            private bool _disposed;
            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                System.Threading.Interlocked.Decrement(ref _userPromptDepth);
            }
        }
        private int _activeClients;
        private const int MaxConnections = 16;
        internal static readonly byte[] TokenEntropy = Encoding.UTF8.GetBytes("MiniCell.ControlServer.v1");

        public static string ConfigDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MiniCell");
            }
        }

        public static string ConfigPath { get { return Path.Combine(ConfigDirectory, "control.json"); } }
        public static string EnabledPath { get { return Path.Combine(ConfigDirectory, "mcp-enabled"); } }
        public static bool IsEnabledByUser() { try { return File.Exists(EnabledPath); } catch (Exception) { return false; } }
        public static void SetEnabledByUser(bool enabled)
        {
            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                if (enabled) File.WriteAllText(EnabledPath, "1");
                else if (File.Exists(EnabledPath)) File.Delete(EnabledPath);
            }
            catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
        }

        private ControlServer(MainForm form, TcpListener listener, string token)
        {
            _form = form;
            _listener = listener;
            _token = token;
            _thread = new Thread(AcceptLoop);
            _thread.IsBackground = true;
            _thread.Name = "MiniCell control";
        }

        public static ControlServer Start(MainForm form)
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            byte[] random = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(random);
            string token = Convert.ToBase64String(random).Replace("+", "-").Replace("/", "_").TrimEnd('=');
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            ControlServer server = new ControlServer(form, listener, token);
            Directory.CreateDirectory(ConfigDirectory);
            JavaScriptSerializer json = new JavaScriptSerializer();
            string text = json.Serialize(new Dictionary<string, object>
            {
                { "port", port },
                { "tokenProtected", ProtectToken(token) },
                { "pid", System.Diagnostics.Process.GetCurrentProcess().Id },
                { "startedUtc", DateTime.UtcNow.ToString("o") }
            });
            WriteConfig(text);
            server._thread.Start();
            return server;
        }

        private static void WriteConfig(string text)
        {
            Directory.CreateDirectory(ConfigDirectory);
            CleanupStaleTemps();
            Exception last = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    AtomicIO.Save(ConfigPath, delegate(string temp) { File.WriteAllText(temp, text, new UTF8Encoding(false)); });
                ProtectConfigFile(ConfigPath);
                    return;
                }
                catch (Exception ex) { last = ex; Thread.Sleep(150); }
            }
            try
            {
                File.WriteAllText(ConfigPath, text, new UTF8Encoding(false));
                return;
            }
            catch (Exception ex) { last = ex; }
            throw new IOException("No se pudo escribir la configuración del control MCP.", last);
        }

        private static void CleanupStaleTemps()
        {
            try
            {
                foreach (string file in Directory.GetFiles(ConfigDirectory, ".control.*.json"))
                    try { File.Delete(file); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
        }

        private void AcceptLoop()
        {
            while (!_stopping)
            {
                TcpClient client = null;
                try
                {
                    client = _listener.AcceptTcpClient();
                    if (Interlocked.Increment(ref _activeClients) > MaxConnections)
                    {
                        Interlocked.Decrement(ref _activeClients);
                        try { client.Close(); } catch (Exception caught) { Diagnostics.NoteOnce("conexión MCP rechazada", caught); }
                        continue;
                    }
                    try
                    {
                        ThreadPool.QueueUserWorkItem(delegate(object state) { Serve((TcpClient)state); }, client);
                    }
                    catch (Exception)
                    {
                        Interlocked.Decrement(ref _activeClients);
                        try { client.Close(); } catch (Exception caught) { Diagnostics.NoteOnce("conexión MCP rechazada", caught); }
                    }
                }
                catch (Exception)
                {
                    if (!_stopping) Thread.Sleep(50);
                }
            }
        }

        private const int MaxRequestChars = 4 * 1024 * 1024;
        private const int RequestTimeoutMs = 30000;

        private void Serve(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader = new StreamReader(stream, new UTF8Encoding(false)))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true })
                {
                    stream.ReadTimeout = RequestTimeoutMs;
                    stream.WriteTimeout = RequestTimeoutMs;
                    JavaScriptSerializer json = new JavaScriptSerializer();
                    json.MaxJsonLength = MaxRequestChars;
                    string line;
                    while ((line = ReadBoundedLine(reader)) != null)
                    {
                        Dictionary<string, object> response = new Dictionary<string, object>();
                        object requestId = null;
                        try
                        {
                            Dictionary<string, object> request =
                                json.Deserialize<Dictionary<string, object>>(line);
                            if (request == null) throw new InvalidOperationException("Petición vacía.");
                            object id = request.ContainsKey("id") ? request["id"] : null;
                            requestId = id;
                            response["id"] = id;
                            string token = request.ContainsKey("token") ? Convert.ToString(request["token"]) : "";
                            if (!ConstantEquals(token, _token))
                            {
                                response["error"] = "Token no válido.";
                            }
                            else
                            {
                                string command = request.ContainsKey("command") ? Convert.ToString(request["command"]) : "";
                                Dictionary<string, object> args = null;
                                if (request.ContainsKey("args")) args = request["args"] as Dictionary<string, object>;
                                if (System.Threading.Interlocked.Increment(ref _pendingCommands) > MaxPendingCommands)
                                {
                                    System.Threading.Interlocked.Decrement(ref _pendingCommands);
                                    throw new InvalidOperationException("El servidor MCP tiene demasiadas órdenes pendientes.");
                                }
                                bool abandoned = false;
                                try
                                {
                                IAsyncResult pending = _form.BeginInvoke(new Func<object>(delegate
                                {
                                    if (abandoned) return null;
                                    return _form.ControlCommand(command, args);
                                }));
                                if (!pending.AsyncWaitHandle.WaitOne(100))
                                {
                                    long deadline = 15000;
                                    long promptStarted = 0;
                                    System.Diagnostics.Stopwatch waitClock = System.Diagnostics.Stopwatch.StartNew();
                                    while (!pending.AsyncWaitHandle.WaitOne(100))
                                    {
                                        long elapsed = waitClock.ElapsedMilliseconds;
                                        if (IsUserPromptOpen)
                                        {
                                            if (promptStarted == 0) promptStarted = elapsed;
                                            continue;
                                        }
                                        if (promptStarted != 0)
                                        {
                                            deadline += elapsed - promptStarted;
                                            promptStarted = 0;
                                        }
                                        if (elapsed > deadline)
                                        {
                                            abandoned = true;
                                            throw new TimeoutException("La interfaz no respondió a la orden MCP en 15 segundos.");
                                        }
                                    }
                                }
                                object result = _form.EndInvoke(pending);
                                response["result"] = result;
                                }
                                finally { System.Threading.Interlocked.Decrement(ref _pendingCommands); }
                            }
                            writer.WriteLine(json.Serialize(response));
                        }
                        catch (Exception ex)
                        {
                            Exception actual = ex is System.Reflection.TargetInvocationException &&
                                ex.InnerException != null ? ex.InnerException : ex;
                            try
                            {
                                Dictionary<string, object> errorResponse = new Dictionary<string, object>();
                                errorResponse["id"] = requestId;
                                errorResponse["error"] = actual.Message;
                                writer.WriteLine(json.Serialize(errorResponse));
                            }
                            catch (Exception sendError)
                            {
                                Diagnostics.NoteOnce("respuesta MCP", sendError);
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("conexión MCP", caught); }
            finally { Interlocked.Decrement(ref _activeClients); }
        }

        private static string ReadBoundedLine(StreamReader reader)
        {
            StringBuilder line = new StringBuilder();
            Stopwatch clock = Stopwatch.StartNew();
            while (true)
            {
                if (clock.ElapsedMilliseconds > RequestTimeoutMs)
                    throw new IOException("Tiempo de espera agotado leyendo la petición MCP.");
                int ch = reader.Read();
                if (ch < 0) return line.Length == 0 ? null : line.ToString();
                if (ch == '\n') return line.ToString().TrimEnd('\r');
                if (line.Length >= MaxRequestChars)
                    throw new InvalidDataException("La petición MCP supera el límite de 4 MB.");
                line.Append((char)ch);
            }
        }

        private static string ProtectToken(string token)
        {
            byte[] raw = Encoding.UTF8.GetBytes(token ?? "");
            byte[] sealedToken = ProtectedData.Protect(raw, TokenEntropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(sealedToken);
        }

        private static bool ConstantEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static void ProtectConfigFile(string path)
        {
            try
            {
                FileSecurity security = File.GetAccessControl(path);
                security.SetAccessRuleProtection(true, false);
                security.AddAccessRule(new FileSystemAccessRule(
                    WindowsIdentity.GetCurrent().User, FileSystemRights.FullControl, AccessControlType.Allow));
                File.SetAccessControl(path, security);
            }
            catch (Exception caught) { Diagnostics.NoteOnce("permisos control MCP", caught); }
        }

        private static bool OwnsConfig()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return false;
                JavaScriptSerializer json = new JavaScriptSerializer();
                Dictionary<string, object> data =
                    json.Deserialize<Dictionary<string, object>>(File.ReadAllText(ConfigPath));
                object pid;
                return data != null && data.TryGetValue("pid", out pid) &&
                    Convert.ToInt32(pid, System.Globalization.CultureInfo.InvariantCulture) ==
                    Process.GetCurrentProcess().Id;
            }
            catch (Exception) { return false; }
        }

        public void Dispose()
        {
            _stopping = true;
            try { _listener.Stop(); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            try { if (OwnsConfig()) File.Delete(ConfigPath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
        }
    }
}
