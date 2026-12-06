using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace OtpBridge
{
    public class HttpBridgeServer : IDisposable
    {
        private readonly AppConfig _config;
        private readonly Action<OtpResult> _onOtpReceived;
        private readonly Func<OtpResult> _getLatestOtp;
        private TcpListener _listener;
        private volatile bool _running;
        private Thread _acceptThread;

        public HttpBridgeServer(AppConfig config, Action<OtpResult> onOtpReceived, Func<OtpResult> getLatestOtp)
        {
            _config = config;
            _onOtpReceived = onOtpReceived;
            _getLatestOtp = getLatestOtp;
        }

        public void Start()
        {
            if (_running) return;
            _listener = new TcpListener(IPAddress.Any, _config.Port);
            _listener.Start();
            _running = true;
            _acceptThread = new Thread(AcceptLoop);
            _acceptThread.IsBackground = true;
            _acceptThread.Name = "OtpHttpAccept";
            _acceptThread.Start();
        }

        public void Stop()
        {
            _running = false;
            try
            {
                if (_listener != null) _listener.Stop();
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        private void HandleClient(object state)
        {
            TcpClient client = (TcpClient)state;
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;

                IPEndPoint remoteEp = client.Client.RemoteEndPoint as IPEndPoint;
                bool isLoopback = remoteEp != null && IPAddress.IsLoopback(remoteEp.Address);

                using (NetworkStream stream = client.GetStream())
                {
                    HttpRequestData req = ReadHttpRequest(stream);
                    if (req == null) return;

                    RouteRequest(stream, req, isLoopback);
                }
            }
            catch
            {
            }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        private void RouteRequest(NetworkStream stream, HttpRequestData req, bool isLoopback)
        {
            string path = req.Path.ToLowerInvariant();

            if (req.Method == "OPTIONS")
            {
                WriteResponse(stream, 204, "No Content", "", "text/plain", isLoopback);
                return;
            }

            if (req.Method == "GET" && (path == "/ping" || path == "/health" || path == "/"))
            {
                List<string> ips = GetPreferredLocalIps();
                StringBuilder ipArr = new StringBuilder("[");
                for (int i = 0; i < ips.Count; i++)
                {
                    if (i > 0) ipArr.Append(",");
                    ipArr.Append("\"" + ConfigManager.EscapeJson(ips[i]) + "\"");
                }
                ipArr.Append("]");

                string json = "{\"ok\":true,\"app\":\"IosOtpBridge\",\"host\":\"" +
                              ConfigManager.EscapeJson(Environment.MachineName) +
                              "\",\"port\":" + _config.Port +
                              ",\"ips\":" + ipArr.ToString() + "}";
                WriteResponse(stream, 200, "OK", json, "application/json; charset=utf-8", isLoopback);
                return;
            }

            if (req.Method == "GET" && path == "/latest")
            {
                if (!isLoopback)
                {
                    WriteResponse(stream, 403, "Forbidden", "{\"ok\":false,\"error\":\"loopback_only\"}", "application/json; charset=utf-8", false);
                    return;
                }

                OtpResult latest = _getLatestOtp != null ? _getLatestOtp() : null;
                if (latest == null)
                {
                    WriteResponse(stream, 200, "OK", "{\"ok\":true,\"active\":false}", "application/json; charset=utf-8", true);
                }
                else
                {
                    string json = "{\"ok\":true,\"active\":true,\"code\":\"" + ConfigManager.EscapeJson(latest.Code) +
                                  "\",\"displayCode\":\"" + ConfigManager.EscapeJson(latest.DisplayCode) +
                                  "\",\"source\":\"" + ConfigManager.EscapeJson(latest.SourceLabel) +
                                  "\",\"receivedAtUtc\":\"" + latest.ReceivedAtUtc.ToString("o") + "\"}";
                    WriteResponse(stream, 200, "OK", json, "application/json; charset=utf-8", true);
                }
                return;
            }

            if (req.Method == "POST" && path == "/test")
            {
                if (!isLoopback)
                {
                    WriteResponse(stream, 403, "Forbidden", "{\"ok\":false,\"error\":\"loopback_only\"}", "application/json; charset=utf-8", false);
                    return;
                }

                string text = "Your verification code is 482910";
                string sender = "Test SMS";
                string unusedToken;
                ParsePayload(req, ref text, ref sender, out unusedToken);

                OtpResult parsed = OtpParser.Extract(text, sender);
                if (parsed != null && _onOtpReceived != null)
                {
                    _onOtpReceived(parsed);
                    WriteResponse(stream, 200, "OK", "{\"ok\":true,\"matched\":true,\"code\":\"" + ConfigManager.EscapeJson(parsed.Code) + "\"}", "application/json; charset=utf-8", true);
                }
                else
                {
                    WriteResponse(stream, 200, "OK", "{\"ok\":true,\"matched\":false}", "application/json; charset=utf-8", true);
                }
                return;
            }

            if (req.Method == "POST" && path == "/otp")
            {
                string text = "";
                string sender = "";
                string bodyToken;
                ParsePayload(req, ref text, ref sender, out bodyToken);

                string suppliedToken = GetSuppliedToken(req, bodyToken);
                if (!FixedTimeEquals(suppliedToken, _config.Token))
                {
                    WriteResponse(stream, 401, "Unauthorized", "{\"ok\":false,\"error\":\"invalid_token\"}", "application/json; charset=utf-8", false);
                    return;
                }

                OtpResult parsed = OtpParser.Extract(text, sender);
                if (parsed == null)
                {
                    WriteResponse(stream, 200, "OK", "{\"ok\":true,\"matched\":false}", "application/json; charset=utf-8", false);
                    return;
                }

                if (_onOtpReceived != null)
                {
                    _onOtpReceived(parsed);
                }

                string json = "{\"ok\":true,\"matched\":true,\"code\":\"" + ConfigManager.EscapeJson(parsed.Code) +
                              "\",\"source\":\"" + ConfigManager.EscapeJson(parsed.SourceLabel) + "\"}";
                WriteResponse(stream, 200, "OK", json, "application/json; charset=utf-8", false);
                return;
            }

            WriteResponse(stream, 404, "Not Found", "{\"ok\":false,\"error\":\"not_found\"}", "application/json; charset=utf-8", isLoopback);
        }

        private static string GetSuppliedToken(HttpRequestData req, string bodyToken)
        {
            string val;
            if (req.Headers.TryGetValue("x-otp-token", out val) && !string.IsNullOrEmpty(val))
                return val.Trim();

            if (req.Headers.TryGetValue("authorization", out val) && !string.IsNullOrEmpty(val))
            {
                string trimmed = val.Trim();
                if (trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    return trimmed.Substring(7).Trim();
                return trimmed;
            }

            if (req.Query.TryGetValue("token", out val) && !string.IsNullOrEmpty(val))
                return val.Trim();

            if (!string.IsNullOrEmpty(bodyToken))
                return bodyToken.Trim();

            return "";
        }

        private static void ParsePayload(HttpRequestData req, ref string text, ref string sender, out string bodyToken)
        {
            bodyToken = "";
            if (string.IsNullOrWhiteSpace(req.Body)) return;

            string contentType = "";
            req.Headers.TryGetValue("content-type", out contentType);
            string trimmed = req.Body.Trim();

            // 1. JSON body (either explicit content-type or starts with '{')
            if ((!string.IsNullOrEmpty(contentType) && contentType.IndexOf("json", StringComparison.OrdinalIgnoreCase) >= 0) ||
                trimmed.StartsWith("{"))
            {
                try
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(trimmed);
                    if (obj != null)
                    {
                        string t = GetDictString(obj, "text") ?? GetDictString(obj, "message") ?? GetDictString(obj, "body") ?? GetDictString(obj, "sms");
                        string s = GetDictString(obj, "sender") ?? GetDictString(obj, "from") ?? GetDictString(obj, "source");
                        string tok = GetDictString(obj, "token");
                        if (t != null) text = t;
                        if (s != null) sender = s;
                        if (tok != null) bodyToken = tok;
                        return;
                    }
                }
                catch
                {
                }
            }

            // 2. application/x-www-form-urlencoded
            if (!string.IsNullOrEmpty(contentType) && contentType.IndexOf("x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Dictionary<string, string> form = ParseQueryString(req.Body);
                string v;
                if (form.TryGetValue("text", out v) || form.TryGetValue("message", out v) || form.TryGetValue("body", out v))
                    text = v;
                if (form.TryGetValue("sender", out v) || form.TryGetValue("from", out v))
                    sender = v;
                if (form.TryGetValue("token", out v))
                    bodyToken = v;
                return;
            }

            // 3. Fallback: raw text body
            text = req.Body;
            string headerSender;
            if (req.Headers.TryGetValue("x-otp-sender", out headerSender) && !string.IsNullOrEmpty(headerSender))
            {
                sender = headerSender;
            }
        }

        private static string GetDictString(Dictionary<string, object> dict, string key)
        {
            foreach (KeyValuePair<string, object> kv in dict)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase) && kv.Value != null)
                {
                    return kv.Value.ToString();
                }
            }
            return null;
        }

        private static HttpRequestData ReadHttpRequest(NetworkStream stream)
        {
            const int MaxHeaderBytes = 16384;
            const int MaxBodyBytes = 65536;

            MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[2048];
            int headerEnd = -1;

            while (buffer.Length < MaxHeaderBytes)
            {
                int read = stream.Read(chunk, 0, chunk.Length);
                if (read <= 0) break;
                buffer.Write(chunk, 0, read);

                byte[] arr = buffer.ToArray();
                headerEnd = FindHeaderTerminator(arr);
                if (headerEnd >= 0) break;
            }

            if (headerEnd < 0) return null;

            byte[] allBytes = buffer.ToArray();
            string headerText = Encoding.ASCII.GetString(allBytes, 0, headerEnd);
            string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0) return null;

            string[] reqLine = lines[0].Split(' ');
            if (reqLine.Length < 2) return null;

            HttpRequestData req = new HttpRequestData();
            req.Method = reqLine[0].Trim().ToUpperInvariant();

            string rawTarget = reqLine[1].Trim();
            int qIdx = rawTarget.IndexOf('?');
            if (qIdx >= 0)
            {
                req.Path = rawTarget.Substring(0, qIdx);
                req.Query = ParseQueryString(rawTarget.Substring(qIdx + 1));
            }
            else
            {
                req.Path = rawTarget;
                req.Query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            req.Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon > 0)
                {
                    string name = lines[i].Substring(0, colon).Trim().ToLowerInvariant();
                    string val = lines[i].Substring(colon + 1).Trim();
                    req.Headers[name] = val;
                }
            }

            int bodyOffset = headerEnd + 4;
            MemoryStream bodyStream = new MemoryStream();
            if (allBytes.Length > bodyOffset)
            {
                bodyStream.Write(allBytes, bodyOffset, allBytes.Length - bodyOffset);
            }

            string transferEnc;
            bool isChunked = req.Headers.TryGetValue("transfer-encoding", out transferEnc) &&
                             transferEnc.IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0;

            int contentLength = 0;
            string clStr;
            if (req.Headers.TryGetValue("content-length", out clStr))
            {
                int.TryParse(clStr, out contentLength);
            }

            if (contentLength > 0)
            {
                int targetLen = Math.Min(contentLength, MaxBodyBytes);
                while (bodyStream.Length < targetLen)
                {
                    int toRead = (int)Math.Min(chunk.Length, targetLen - bodyStream.Length);
                    int read = stream.Read(chunk, 0, toRead);
                    if (read <= 0) break;
                    bodyStream.Write(chunk, 0, read);
                }
                req.Body = Encoding.UTF8.GetString(bodyStream.ToArray());
            }
            else if (isChunked)
            {
                while (bodyStream.Length < MaxBodyBytes)
                {
                    byte[] cur = bodyStream.ToArray();
                    string s = Encoding.ASCII.GetString(cur);
                    if (s.IndexOf("0\r\n\r\n", StringComparison.Ordinal) >= 0) break;
                    int read = stream.Read(chunk, 0, chunk.Length);
                    if (read <= 0) break;
                    bodyStream.Write(chunk, 0, read);
                }
                req.Body = DecodeChunked(bodyStream.ToArray());
            }
            else
            {
                req.Body = bodyStream.Length > 0 ? Encoding.UTF8.GetString(bodyStream.ToArray()) : "";
            }

            return req;
        }

        private static string DecodeChunked(byte[] raw)
        {
            MemoryStream output = new MemoryStream();
            int pos = 0;
            while (pos < raw.Length)
            {
                int lineEnd = FindCrlf(raw, pos);
                if (lineEnd < 0) break;
                string sizeHex = Encoding.ASCII.GetString(raw, pos, lineEnd - pos).Trim();
                int semi = sizeHex.IndexOf(';');
                if (semi >= 0) sizeHex = sizeHex.Substring(0, semi);
                int chunkSize;
                if (!int.TryParse(sizeHex, System.Globalization.NumberStyles.HexNumber, null, out chunkSize) || chunkSize <= 0)
                {
                    break;
                }
                pos = lineEnd + 2;
                if (pos + chunkSize > raw.Length) chunkSize = raw.Length - pos;
                output.Write(raw, pos, chunkSize);
                pos += chunkSize + 2;
            }
            return Encoding.UTF8.GetString(output.ToArray());
        }

        private static int FindHeaderTerminator(byte[] data)
        {
            for (int i = 0; i <= data.Length - 4; i++)
            {
                if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10)
                    return i;
            }
            return -1;
        }

        private static int FindCrlf(byte[] data, int start)
        {
            for (int i = start; i <= data.Length - 2; i++)
            {
                if (data[i] == 13 && data[i + 1] == 10)
                    return i;
            }
            return -1;
        }

        private static Dictionary<string, string> ParseQueryString(string query)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return dict;
            string[] parts = query.Split('&');
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i])) continue;
                int eq = parts[i].IndexOf('=');
                if (eq >= 0)
                {
                    string k = Uri.UnescapeDataString(parts[i].Substring(0, eq).Replace('+', ' '));
                    string v = Uri.UnescapeDataString(parts[i].Substring(eq + 1).Replace('+', ' '));
                    dict[k] = v;
                }
            }
            return dict;
        }

        private static void WriteResponse(NetworkStream stream, int statusCode, string reason, string body, string contentType, bool addCors)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body ?? "");
            StringBuilder sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(statusCode).Append(' ').Append(reason).Append("\r\n");
            sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
            sb.Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n");
            sb.Append("Connection: close\r\n");
            if (addCors)
            {
                sb.Append("Access-Control-Allow-Origin: *\r\n");
                sb.Append("Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n");
                sb.Append("Access-Control-Allow-Headers: Content-Type, X-OTP-Token\r\n");
            }
            sb.Append("\r\n");
            byte[] headerBytes = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (bodyBytes.Length > 0)
            {
                stream.Write(bodyBytes, 0, bodyBytes.Length);
            }
            stream.Flush();
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            byte[] ba = Encoding.UTF8.GetBytes(a);
            byte[] bb = Encoding.UTF8.GetBytes(b);
            int diff = ba.Length ^ bb.Length;
            int min = Math.Min(ba.Length, bb.Length);
            for (int i = 0; i < min; i++)
            {
                diff |= ba[i] ^ bb[i];
            }
            return diff == 0;
        }

        public static List<string> GetPreferredLocalIps()
        {
            List<string> iphoneHotspot = new List<string>();
            List<string> lanIps = new List<string>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string name = (nic.Name + " " + nic.Description).ToLowerInvariant();
                    if (name.Contains("wsl") || name.Contains("vethernet") || name.Contains("virtualbox") || name.Contains("mullvad") || name.Contains("wireguard"))
                        continue;

                    IPInterfaceProperties props = nic.GetIPProperties();
                    for (int j = 0; j < props.UnicastAddresses.Count; j++)
                    {
                        IPAddress addr = props.UnicastAddresses[j].Address;
                        if (addr.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = addr.ToString();
                        if (ip.StartsWith("127.") || ip.StartsWith("169.254.")) continue;

                        if (ip.StartsWith("172.20.10."))
                            iphoneHotspot.Add(ip);
                        else
                            lanIps.Add(ip);
                    }
                }
            }
            catch
            {
            }
            iphoneHotspot.AddRange(lanIps);
            return iphoneHotspot;
        }

        private class HttpRequestData
        {
            public string Method;
            public string Path;
            public Dictionary<string, string> Query;
            public Dictionary<string, string> Headers;
            public string Body;
        }
    }
}
