using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using WebSocketSharp.Server;

public class SimpleDataChannelServer : MonoBehaviour
{
    private WebSocketServer wssv;
    public string serverIp4Address;
    private int serverPort = 8080;

    private void Awake() {
        if (string.IsNullOrEmpty(serverIp4Address)) {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList) {
                if (ip.AddressFamily == AddressFamily.InterNetwork) {
                    serverIp4Address = ip.ToString();
                    break;
                }
            }
        }
       
        Debug.Log($"Starting WebSocketServer on {serverIp4Address}:{serverPort}");
        wssv = new WebSocketServer($"ws://{serverIp4Address}:{serverPort}");
        wssv.AddWebSocketService<SimpleDataChannelService>($"/{nameof(SimpleDataChannelService)}");
        wssv.Start();
    }

    private void OnDestroy() {
        wssv.Stop();
    }
}
