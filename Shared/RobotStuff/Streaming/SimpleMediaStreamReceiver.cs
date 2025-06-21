using System.Collections;
using System.Collections.Generic;
using System.IO;
#if !UNITY_WEBGL
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.UI;
using WebSocketSharp;

public class SimpleMediaStreamReceiver : MonoBehaviour
{
    [SerializeField] RawImage[] receiveImages;

    RTCPeerConnection connection;

    WebSocket ws;
    public string serverIp;
    public string clientId;
    bool hasReceivedOffer = false;
    SessionDescription receivedOfferSessionDescTemp;



    
    private void Awake() {
        //serverIp = AgvClient.main.
    }

    public void InitClient(string serverIp, int serverPort) {


        this.serverIp = serverIp;
        int port = serverPort == 0 ? 8080 : serverPort;
        clientId = gameObject.name;
        var wsURL = $"ws://{serverIp}:{port}/{nameof(SimpleDataChannelService)}";
        Debug.Log("webrtc url " + wsURL);
        ws = new WebSocket(wsURL);
        ws.OnMessage += (sender, e) => {
            var signalingMessage = new SignalingMessage(e.Data);


            switch (signalingMessage.Type) {
                case SignalingMessageType.OFFER:
                    Debug.Log(clientId + " - Got OFFER from: " + signalingMessage.Message);
                    receivedOfferSessionDescTemp = SessionDescription.FromJSON(signalingMessage.Message);
                    hasReceivedOffer = true;
                    break;
                case SignalingMessageType.CANDIDATE:
                    Debug.Log(clientId + " - Got CANDIDATE from: " + signalingMessage.Message);

                    //generate candidate data
                    var candidateInit = CandidateInit.FromJSON(signalingMessage.Message);
                    RTCIceCandidateInit init = new RTCIceCandidateInit();
                    init.sdpMid = candidateInit.SdpMid;
                    init.sdpMLineIndex = candidateInit.SdpMLineIndex;
                    init.candidate = candidateInit.Candidate;
                    RTCIceCandidate candidate = new RTCIceCandidate(init);

                    //add candidate to this connection
                    connection.AddIceCandidate(candidate);
                    break;
                default:
                    Debug.Log(clientId + " - says: " + e.Data);
                    break;
            }
        };
        ws.Connect();

        connection = new RTCPeerConnection();
        connection.OnIceCandidate = candidate => {
            Debug.Log("ICE candidate generated: " + candidate.Candidate);

            var candidateInit = new CandidateInit() {
                SdpMid = candidate.SdpMid,
                SdpMLineIndex = candidate.SdpMLineIndex ?? 0,
                Candidate = candidate.Candidate,
            };
            ws.Send("CANDIDATE!" + candidateInit.ConvertToJSON());
        };
        connection.OnIceConnectionChange = state => {
            Debug.Log(state);
        };
        connection.OnTrack = e => {
            Debug.Log("--- Add Track");
            if (e.Track is VideoStreamTrack video) {
                
                video.OnVideoReceived += tex => {
                    Debug.Log("--- Receive Track");

                    receiveImages[trackIndex].texture = tex;
                    trackIndex++;
                };
            }
        };


        StartCoroutine(WebRTC.Update());
    }
    public int trackIndex = 0;

    public bool initialized = false;
    private void Update() {
        if (receiveImages[0].gameObject.activeInHierarchy && !initialized) {
            initialized = true;
            Debug.Log("Init Receiver");
#if UNITY_STANDALONE_WIN
            if(File.Exists(Application.dataPath + "/ip.txt")) {
                serverIp = File.ReadAllText(Application.dataPath + "/ip.txt");
            } else {
                File.WriteAllText(Application.dataPath + "/ip.txt", "0.0.0.0");
            }
#endif

            InitClient(serverIp, 8080);
        }

        if (hasReceivedOffer) {
            hasReceivedOffer = false;
            StartCoroutine(CreateAnswer());
        }
    }

    private void OnDestroy() {
        connection?.Close();
        ws?.Close();
    }


    IEnumerator CreateAnswer() {
        RTCSessionDescription offerSessionDesc = new RTCSessionDescription();
        offerSessionDesc.type = RTCSdpType.Offer;
        offerSessionDesc.sdp = receivedOfferSessionDescTemp.Sdp;

        var remoteDescOp = connection.SetRemoteDescription(ref offerSessionDesc);
        yield return remoteDescOp;

        var answer = connection.CreateAnswer();
        yield return answer;

        var answerDesc = answer.Desc;
        var localDescOp = connection.SetLocalDescription(ref answerDesc);
        yield return localDescOp;


        //send desc to server for sender connection
        var answerSessionDesc = new SessionDescription() {
            SessionType = answerDesc.type.ToString(),
            Sdp = answerDesc.sdp
        };
        ws.Send("ANSWER!" + answerSessionDesc.ConvertToJSON());
    }
}
#endif