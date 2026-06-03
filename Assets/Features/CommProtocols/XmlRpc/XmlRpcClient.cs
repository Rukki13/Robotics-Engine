using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Xml;

namespace TruOS.Features.CommProtocols.XmlRpc
{
    /// <summary>
    /// Lightweight XML-RPC client. IL2CPP-safe — no Reflection.Emit or dynamic proxy generation.
    /// Sends standard XML-RPC method calls over HTTP POST and parses responses.
    /// </summary>
    public class XmlRpcClient
    {
        public string Url { get; set; }
        public int Timeout { get; set; } = 30000;

        public XmlRpcClient(string url)
        {
            Url = url;
        }

        #region Public API

        /// <summary>
        /// Call a remote method and return the result cast to T.
        /// Supported T: int, double, string, bool, object[], Dictionary&lt;string,object&gt;
        /// </summary>
        public T Call<T>(string methodName, params object[] args)
        {
            object result = CallRaw(methodName, args);
            return (T)ConvertResult(result, typeof(T));
        }

        /// <summary>
        /// Call a remote method returning int (most common Fairino pattern).
        /// </summary>
        public int CallInt(string methodName, params object[] args)
        {
            return Call<int>(methodName, args);
        }

        /// <summary>
        /// Call a remote method returning object[] (Fairino getter pattern).
        /// </summary>
        public object[] CallArray(string methodName, params object[] args)
        {
            return Call<object[]>(methodName, args);
        }

        #endregion

        #region HTTP Transport

        /// <summary>
        /// Enable to log raw XML requests/responses to Unity console.
        /// </summary>
        public bool DebugLog { get; set; } = false;

        private object CallRaw(string methodName, object[] args)
        {
            string requestXml = BuildRequest(methodName, args);
            byte[] requestBytes = Encoding.UTF8.GetBytes(requestXml);

            if (DebugLog)
                UnityEngine.Debug.Log($"[XmlRpc] >>> {methodName}\n{requestXml}");

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);
            request.Method = "POST";
            request.ContentType = "text/xml";
            request.ContentLength = requestBytes.Length;
            request.Timeout = Timeout;
            request.ReadWriteTimeout = Timeout;

            using (Stream reqStream = request.GetRequestStream())
            {
                reqStream.Write(requestBytes, 0, requestBytes.Length);
            }

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream respStream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(respStream))
            {
                string responseXml = reader.ReadToEnd();
                if (DebugLog)
                    UnityEngine.Debug.Log($"[XmlRpc] <<< {methodName}\n{responseXml}");

                // Parse from string
                using (StringReader sr = new StringReader(responseXml))
                using (Stream ms = new MemoryStream(Encoding.UTF8.GetBytes(responseXml)))
                {
                    return ParseResponse(ms);
                }
            }
        }

        #endregion

        #region XML-RPC Request Building

        private string BuildRequest(string methodName, object[] args)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\"?>");
            sb.Append("<methodCall>");
            sb.Append("<methodName>").Append(EscapeXml(methodName)).Append("</methodName>");
            sb.Append("<params>");

            if (args != null)
            {
                foreach (object arg in args)
                {
                    sb.Append("<param>");
                    SerializeValue(sb, arg);
                    sb.Append("</param>");
                }
            }

            sb.Append("</params>");
            sb.Append("</methodCall>");
            return sb.ToString();
        }

        private void SerializeValue(StringBuilder sb, object value)
        {
            sb.Append("<value>");

            switch (value)
            {
                case null:
                    sb.Append("<string></string>");
                    break;
                case int i:
                    sb.Append("<i4>").Append(i).Append("</i4>");
                    break;
                case long l:
                    sb.Append("<i4>").Append(l).Append("</i4>");
                    break;
                case byte b:
                    sb.Append("<i4>").Append(b).Append("</i4>");
                    break;
                case float f:
                    sb.Append("<double>").Append(f.ToString("R", CultureInfo.InvariantCulture)).Append("</double>");
                    break;
                case double d:
                    sb.Append("<double>").Append(d.ToString("R", CultureInfo.InvariantCulture)).Append("</double>");
                    break;
                case bool bv:
                    sb.Append("<boolean>").Append(bv ? "1" : "0").Append("</boolean>");
                    break;
                case string s:
                    sb.Append("<string>").Append(EscapeXml(s)).Append("</string>");
                    break;
                case byte[] ba:
                    sb.Append("<base64>").Append(Convert.ToBase64String(ba)).Append("</base64>");
                    break;
                case DateTime dt:
                    sb.Append("<dateTime.iso8601>").Append(dt.ToString("yyyyMMddTHH:mm:ss", CultureInfo.InvariantCulture)).Append("</dateTime.iso8601>");
                    break;
                case object[] arr:
                    {
                        sb.Append("<array><data>");
                        foreach (object item in arr)
                        {
                            SerializeValue(sb, item);
                        }
                        sb.Append("</data></array>");
                        break;
                    }

                case double[] darr:
                    {
                        sb.Append("<array><data>");
                        foreach (double item in darr)
                        {
                            SerializeValue(sb, item);
                        }
                        sb.Append("</data></array>");
                        break;
                    }

                case int[] iarr:
                    {
                        sb.Append("<array><data>");
                        foreach (int item in iarr)
                        {
                            SerializeValue(sb, item);
                        }
                        sb.Append("</data></array>");
                        break;
                    }

                case IDictionary<string, object> dict:
                    {
                        sb.Append("<struct>");
                        foreach (var kv in dict)
                        {
                            sb.Append("<member>");
                            sb.Append("<name>").Append(EscapeXml(kv.Key)).Append("</name>");
                            SerializeValue(sb, kv.Value);
                            sb.Append("</member>");
                        }
                        sb.Append("</struct>");
                        break;
                    }

                default:
                    // Fallback: treat as string
                    sb.Append("<string>").Append(EscapeXml(value.ToString())).Append("</string>");
                    break;

            }

            sb.Append("</value>");
        }

        #endregion

        #region XML-RPC Response Parsing

        private object ParseResponse(Stream stream)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(stream);

            // Check for fault
            XmlNode faultNode = doc.SelectSingleNode("//fault");
            if (faultNode != null)
            {
                XmlNode faultValue = faultNode.SelectSingleNode("value");
                object faultObj = DeserializeValue(faultValue);
                if (faultObj is Dictionary<string, object> faultDict)
                {
                    int faultCode = faultDict.ContainsKey("faultCode") ? Convert.ToInt32(faultDict["faultCode"]) : -1;
                    string faultString = faultDict.ContainsKey("faultString") ? faultDict["faultString"].ToString() : "Unknown fault";
                    throw new XmlRpcFaultException(faultCode, faultString);
                }
                throw new XmlRpcFaultException(-1, "Unknown XML-RPC fault");
            }

            // Parse normal response
            XmlNodeList paramNodes = doc.SelectNodes("//params/param/value");
            if (paramNodes == null || paramNodes.Count == 0)
                return null;

            // XML-RPC responses have exactly one return value
            return DeserializeValue(paramNodes[0]);
        }

        private object DeserializeValue(XmlNode valueNode)
        {
            if (valueNode == null) return null;

            // If the value node directly contains text with no type element, it's a string
            XmlNode typeNode = valueNode.FirstChild;

            // <value>text</value> — implicit string
            if (typeNode == null) return valueNode.InnerText;
            if (typeNode.NodeType == XmlNodeType.Text) return valueNode.InnerText;

            // Skip whitespace nodes
            while (typeNode != null && typeNode.NodeType == XmlNodeType.Whitespace)
                typeNode = typeNode.NextSibling;

            if (typeNode == null) return valueNode.InnerText;

            string typeName = typeNode.Name;
            string text = typeNode.InnerText;

            switch (typeName)
            {
                case "i4":
                case "int":
                    return int.Parse(text, CultureInfo.InvariantCulture);

                case "i8":
                    return long.Parse(text, CultureInfo.InvariantCulture);

                case "double":
                    return double.Parse(text, CultureInfo.InvariantCulture);

                case "boolean":
                    return text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);

                case "string":
                    return text;

                case "base64":
                    return Convert.FromBase64String(text);

                case "dateTime.iso8601":
                    return DateTime.ParseExact(text, "yyyyMMddTHH:mm:ss", CultureInfo.InvariantCulture);

                case "array":
                    XmlNode dataNode = typeNode.SelectSingleNode("data");
                    if (dataNode == null) return new object[0];
                    XmlNodeList items = dataNode.SelectNodes("value");
                    object[] arr = new object[items.Count];
                    for (int i = 0; i < items.Count; i++)
                    {
                        arr[i] = DeserializeValue(items[i]);
                    }
                    return arr;

                case "struct":
                    Dictionary<string, object> dict = new Dictionary<string, object>();
                    XmlNodeList members = typeNode.SelectNodes("member");
                    foreach (XmlNode member in members)
                    {
                        string name = member.SelectSingleNode("name")?.InnerText ?? "";
                        XmlNode val = member.SelectSingleNode("value");
                        dict[name] = DeserializeValue(val);
                    }
                    return dict;

                case "value":
                    // Nested value — recurse
                    return DeserializeValue(typeNode);

                default:
                    // Unknown type — return as string
                    return text;
            }
        }

        #endregion

        #region Helpers

        private static object ConvertResult(object result, Type targetType)
        {
            if (result == null) return null;

            if (targetType == typeof(int))
            {
                return Convert.ToInt32(result);
            }
            if (targetType == typeof(double))
            {
                return Convert.ToDouble(result);
            }
            if (targetType == typeof(string))
            {
                return result.ToString();
            }
            if (targetType == typeof(bool))
            {
                return Convert.ToBoolean(result);
            }
            if (targetType == typeof(object[]))
            {
                if (result is object[] arr) return arr;
                return new object[] { result };
            }

            return result;
        }

        private static string EscapeXml(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&apos;");
        }

        #endregion
    }

    /// <summary>
    /// Represents an XML-RPC fault returned by the server.
    /// </summary>
    public class XmlRpcFaultException : Exception
    {
        public int FaultCode { get; }
        public string FaultString { get; }

        public XmlRpcFaultException(int faultCode, string faultString)
            : base($"XML-RPC Fault [{faultCode}]: {faultString}")
        {
            FaultCode = faultCode;
            FaultString = faultString;
        }
    }
}
