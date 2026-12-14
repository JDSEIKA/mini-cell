using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace MiniCell
{
    /// <summary>
    /// Puente MCP por stdio. Se inicia con "MiniCell.exe --mcp" y reenvía las
    /// llamadas a la instancia abierta con --control usando el token local.
    /// </summary>
    internal static class McpBridge
    {
        private const string ProtocolVersion = "2024-11-05";

        internal static int Run()
        {
            JavaScriptSerializer json = new JavaScriptSerializer();
            json.MaxJsonLength = 4 * 1024 * 1024;
            string line;
            while ((line = Console.In.ReadLine()) != null)
            {
                if (line.Trim().Length == 0) continue;
                Dictionary<string, object> request;
                try { request = json.Deserialize<Dictionary<string, object>>(line); }
                catch (Exception ex) { Write(json, Error(null, -32700, "JSON inválido: " + ex.Message)); continue; }
                if (request == null) continue;
                object id = request.ContainsKey("id") ? request["id"] : null;
                string method = request.ContainsKey("method") ? Convert.ToString(request["method"]) : "";
                Dictionary<string, object> parameters = null;
                if (request.ContainsKey("params")) parameters = request["params"] as Dictionary<string, object>;

                if (method == "initialize")
                {
                    Dictionary<string, object> result = new Dictionary<string, object>();
                    result["protocolVersion"] = ProtocolVersion;
                    result["capabilities"] = new Dictionary<string, object>
                    {
                        { "tools", new Dictionary<string, object>() }
                    };
                    result["serverInfo"] = new Dictionary<string, object>
                    {
                        { "name", "mini-cell" },
                        { "version", UpdateService.CurrentDisplayVersion }
                    };
                    Write(json, Success(id, result));
                }
                else if (method == "notifications/initialized" || method.StartsWith("notifications/", StringComparison.Ordinal))
                {
                    // Notificación: no se responde.
                }
                else if (method == "ping")
                {
                    Write(json, Success(id, new Dictionary<string, object>()));
                }
                else if (method == "tools/list")
                {
                    Write(json, Success(id, Tools()));
                }
                else if (method == "tools/call")
                {
                    Write(json, CallTool(json, id, parameters));
                }
                else
                {
                    Write(json, Error(id, -32601, "Método no soportado: " + method));
                }
            }
            return 0;
        }

        private static Dictionary<string, object> Tools()
        {
            List<object> tools = new List<object>();
            tools.Add(Tool("minicell_state", "Estado del libro abierto (archivo, hojas, selección, cambios sin guardar).", new Dictionary<string, object>()));
            tools.Add(Tool("minicell_list_sheets", "Lista las hojas del libro.", new Dictionary<string, object>()));
            tools.Add(Tool("minicell_get_range", "Lee un rango, por ejemplo Hoja1!A1:C10 o A1:C10 de la hoja activa.",
                Props(new[] { "sheet", "range" }), new[] { "range" }));
            tools.Add(Tool("minicell_set_cell", "Escribe un valor en una celda. Pide confirmación al usuario y permite deshacer.",
                Props(new[] { "sheet", "cell", "value" }), new[] { "cell", "value" }));
            tools.Add(Tool("minicell_set_formula", "Escribe una fórmula en una celda. Pide confirmación al usuario y permite deshacer.",
                Props(new[] { "sheet", "cell", "formula" }), new[] { "cell", "formula" }));
            tools.Add(Tool("minicell_recalculate", "Recalcula el libro.", new Dictionary<string, object>()));
            tools.Add(Tool("minicell_new", "Crea un libro nuevo; pide guardar si hay cambios.", new Dictionary<string, object>()));
            tools.Add(Tool("minicell_open", "Abre un libro local con extensión soportada; no permite rutas UNC.",
                Props(new[] { "path" }), new[] { "path" }));
            tools.Add(Tool("minicell_get_format", "Consulta el formato de una celda.",
                Props(new[] { "sheet", "cell" }), new[] { "cell" }));
            tools.Add(Tool("minicell_export_pdf", "Exporta a un PDF nuevo en una ruta local; no sobrescribe archivos.",
                Props(new[] { "path", "sheet" }), new[] { "path" }));
            tools.Add(Tool("minicell_save", "Guarda el libro. La interfaz pide confirmación al usuario.", new Dictionary<string, object>()));
            Dictionary<string, object> result = new Dictionary<string, object> { { "tools", tools } };
            return result;
        }

        private static Dictionary<string, object> Tool(string name, string description, Dictionary<string, object> properties, string[] required = null)
        {
            Dictionary<string, object> schema = new Dictionary<string, object>
            {
                { "type", "object" },
                { "properties", properties },
                { "additionalProperties", false }
            };
            if (required != null && required.Length > 0) schema["required"] = required;
            return new Dictionary<string, object>
            {
                { "name", name },
                { "description", description },
                { "inputSchema", schema }
            };
        }

        private static Dictionary<string, object> Props(string[] names)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            foreach (string name in names)
                properties[name] = new Dictionary<string, object> { { "type", "string" } };
            return properties;
        }

        private static Dictionary<string, object> CallTool(JavaScriptSerializer json, object id, Dictionary<string, object> parameters)
        {
            if (parameters == null) return Error(id, -32602, "Faltan parámetros.");
            string name = parameters.ContainsKey("name") ? Convert.ToString(parameters["name"]) : "";
            Dictionary<string, object> args = null;
            if (parameters.ContainsKey("arguments")) args = parameters["arguments"] as Dictionary<string, object>;
            string command;
            switch (name)
            {
                case "minicell_state": command = "state"; break;
                case "minicell_list_sheets": command = "list_sheets"; break;
                case "minicell_get_range": command = "get_range"; break;
                case "minicell_set_cell": command = "set_cell"; break;
                case "minicell_set_formula": command = "set_formula"; break;
                case "minicell_recalculate": command = "recalculate"; break;
                case "minicell_new": command = "new"; break;
                case "minicell_open": command = "open"; break;
                case "minicell_get_format": command = "get_format"; break;
                case "minicell_export_pdf": command = "export_pdf"; break;
                case "minicell_save": command = "save"; break;
                default: return Error(id, -32601, "Herramienta desconocida: " + name);
            }
            try
            {
                string result = Forward(command, args);
                return Success(id, new Dictionary<string, object>
                {
                    { "content", new object[] { new Dictionary<string, object> { { "type", "text" }, { "text", result } } } },
                    { "isError", false }
                });
            }
            catch (Exception ex)
            {
                return Success(id, new Dictionary<string, object>
                {
                    { "content", new object[] { new Dictionary<string, object> { { "type", "text" }, { "text", ex.Message } } } },
                    { "isError", true }
                });
            }
        }

        internal static string ReadConfigToken(Dictionary<string, object> config)
        {
            if (config == null) throw new InvalidOperationException("La configuración MCP está vacía.");
            object value;
            if (config.TryGetValue("tokenProtected", out value) && value != null)
            {
                try
                {
                    byte[] sealedToken = Convert.FromBase64String(Convert.ToString(value));
                    byte[] raw = ProtectedData.Unprotect(sealedToken,
                        ControlServer.TokenEntropy, DataProtectionScope.CurrentUser);
                    return Encoding.UTF8.GetString(raw);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        "No se pudo descifrar el token MCP; vuelve a activar el control desde Mini Cell.", ex);
                }
            }
            // Compatibilidad con control.json de versiones anteriores.
            if (config.TryGetValue("token", out value) && value != null)
                return Convert.ToString(value);
            throw new InvalidOperationException(
                "La configuración MCP no contiene un token; vuelve a activar el control desde Mini Cell.");
        }

        private static string Forward(string command, Dictionary<string, object> args)
        {
            return Forward(command, args, ControlServer.ConfigPath);
        }

        internal static string Forward(string command, Dictionary<string, object> args, string configPath)
        {
            if (!File.Exists(configPath))
                throw new InvalidOperationException("Mini Cell no está abierto con --control. Ábrelo con: MiniCell.exe --control");
            JavaScriptSerializer json = new JavaScriptSerializer();
            json.MaxJsonLength = 4 * 1024 * 1024;
            Dictionary<string, object> config =
                json.Deserialize<Dictionary<string, object>>(File.ReadAllText(configPath));
            int port = Convert.ToInt32(config["port"]);
            string token = ReadConfigToken(config);
            Dictionary<string, object> request = new Dictionary<string, object>
            {
                { "token", token },
                { "command", command },
                { "args", args ?? new Dictionary<string, object>() }
            };
            using (TcpClient client = new TcpClient())
            {
                client.ReceiveTimeout = 30000;
                client.SendTimeout = 30000;
                IAsyncResult connecting = client.BeginConnect(IPAddress.Loopback, port, null, null);
                if (!connecting.AsyncWaitHandle.WaitOne(5000))
                    throw new IOException("El control de Mini Cell no aceptó la conexión en 5 segundos.");
                client.EndConnect(connecting);
                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader = new StreamReader(stream, new UTF8Encoding(false)))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true })
                {
                    writer.WriteLine(json.Serialize(request));
                    string response = reader.ReadLine();
                    if (response == null) throw new IOException("El control de Mini Cell no respondió.");
                    Dictionary<string, object> reply = json.Deserialize<Dictionary<string, object>>(response);
                    if (reply.ContainsKey("error")) throw new InvalidOperationException(Convert.ToString(reply["error"]));
                    return json.Serialize(reply.ContainsKey("result") ? reply["result"] : null);
                }
            }
        }

        private static Dictionary<string, object> Success(object id, object result)
        {
            return new Dictionary<string, object> { { "jsonrpc", "2.0" }, { "id", id }, { "result", result } };
        }

        private static Dictionary<string, object> Error(object id, int code, string message)
        {
            return new Dictionary<string, object>
            {
                { "jsonrpc", "2.0" }, { "id", id },
                { "error", new Dictionary<string, object> { { "code", code }, { "message", message } } }
            };
        }

        private static void Write(JavaScriptSerializer json, Dictionary<string, object> response)
        {
            Console.Out.WriteLine(json.Serialize(response));
            Console.Out.Flush();
        }
    }
}
