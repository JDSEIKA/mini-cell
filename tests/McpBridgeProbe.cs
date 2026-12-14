using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using MiniCell;

public static class McpBridgeProbe
{
    private static int _ok, _bad;

    private static void Check(string name, string expected, string actual)
    {
        if (string.Equals(expected, actual, StringComparison.Ordinal))
        {
            _ok++;
            Console.WriteLine("OK  " + name);
        }
        else
        {
            _bad++;
            Console.WriteLine("BAD " + name + " esperado=[" + expected + "] real=[" + actual + "]");
        }
    }

    public static int Main()
    {
        TestCulture.Set();
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "mcp-e2e-" + Guid.NewGuid().ToString("N"));
        TcpListener listener = null;
        try
        {
            Directory.CreateDirectory(dir);
            byte[] raw = Encoding.UTF8.GetBytes("token-e2e");
            byte[] sealedToken = System.Security.Cryptography.ProtectedData.Protect(
                raw, ControlServer.TokenEntropy,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            string configPath = Path.Combine(dir, "control.json");
            File.WriteAllText(configPath,
                "{\"port\":" + port.ToString(CultureInfo.InvariantCulture) +
                ",\"tokenProtected\":\"" + Convert.ToBase64String(sealedToken) + "\"}",
                new UTF8Encoding(false));

            string receivedToken = null;
            Thread server = new Thread(delegate()
            {
                try
                {
                    using (TcpClient client = listener.AcceptTcpClient())
                    using (NetworkStream stream = client.GetStream())
                    using (StreamReader reader = new StreamReader(stream, new UTF8Encoding(false)))
                    using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true })
                    {
                        string line = reader.ReadLine();
                        Dictionary<string, object> request =
                            new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(line);
                        receivedToken = Convert.ToString(request["token"]);
                        writer.WriteLine("{\"result\":{\"ok\":true}}");
                    }
                }
                catch (Exception caught)
                {
                    Console.WriteLine("Servidor falso: " + caught.Message);
                }
            });
            server.IsBackground = true;
            server.Start();

            string result = McpBridge.Forward("state", new Dictionary<string, object>(), configPath);
            Check("mcp: puente E2E", "{\"ok\":true}", result);
            Check("mcp: token descifrado en el puente", "token-e2e", receivedToken ?? "");
        }
        catch (Exception ex)
        {
            _bad++;
            Console.WriteLine("BAD excepción: " + ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            if (listener != null) { try { listener.Stop(); } catch (Exception) { } }
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
        }
        Console.WriteLine("McpBridge: " + _ok + " correctas, " + _bad + " fallidas.");
        return _bad == 0 ? 0 : 1;
    }
}
