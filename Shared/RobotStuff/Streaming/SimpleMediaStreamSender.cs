using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if !UNITY_WEBGL
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.UI;
using WebSocketSharp;

public class SimpleMediaStreamSender : MonoBehaviour {
    public List<Texture> textures = new List<Texture>();
    [SerializeField] RawImage sourceImage;
    public string serverIp;

    RTCPeerConnection connection;
    MediaStream videosStream;
    VideoStreamTrack videoStreamTrack;

    WebSocket ws;
    string clientId;

    bool hasReceivedAnswer = false;
    SessionDescription receivedAnswerSessionDescTemp;


    public void StartServer() {

#if !UNITY_EDITOR
    
#endif



        InitClient(serverIp, 8080);
    }


    void InitClient(string serverIp, int serverPort) {
        this.serverIp = serverIp;
        int port = serverPort == 0 ? 8080 : serverPort;
        clientId = gameObject.name;

        ws = new WebSocket($"ws://{serverIp}:{port}/{nameof(SimpleDataChannelService)}");
        ws.OnMessage += (sender, e) => {
            var signalingMessage = new SignalingMessage(e.Data);

            switch (signalingMessage.Type) {
                case SignalingMessageType.ANSWER:
                    Debug.Log(clientId + " - Got ANSWER from: " + signalingMessage.Message);
                    receivedAnswerSessionDescTemp = SessionDescription.FromJSON(signalingMessage.Message);
                    hasReceivedAnswer = true;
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
            if (state == RTCIceConnectionState.Disconnected) {
                Restart();
            }
        };
        connection.OnNegotiationNeeded = () => {
            StartCoroutine(CreateOffer());
        };
        for (int i = 0; i < textures.Count; i++) {
            videoStreamTrack = new VideoStreamTrack(textures[i]);
            sourceImage.texture = videoStreamTrack.Texture;
            connection.AddTrack(videoStreamTrack);
        }

        StartCoroutine(WebRTC.Update());
    }

    void Restart() {
        StopAllCoroutines();
        OnDestroy();
        InitClient(serverIp, 8080);
    }
    System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    private void Update() {
        //if (webcamTex.didUpdateThisFrame) {
        //    sw.Restart();
        //}
        //if(sw.ElapsedMilliseconds > 1000) {
        //    webcamTex.Stop();
        //    webcamTex.Play();
        //    sw.Restart();
        //}
        if (hasReceivedAnswer) {
            hasReceivedAnswer = false;
            StartCoroutine(SetRemoteDesc());
        }
    }

    private void OnDestroy() {
        videoStreamTrack?.Stop();
        connection?.Close();

        ws?.Close();
    }

    public IEnumerator CreateOffer() {
        var offer = connection.CreateOffer();
        yield return offer;

        var offerDesc = offer.Desc;
        var localDescOp = connection.SetLocalDescription(ref offerDesc);
        yield return localDescOp;

        // send desc to server for receiver connection
        var offerSessionDesc = new SessionDescription() {
            SessionType = offerDesc.type.ToString(),
            Sdp = offerDesc.sdp
        };
        while (true) {
            ws.Send("OFFER!" + offerSessionDesc.ConvertToJSON());
            yield return new WaitForSeconds(3);
        }
    }

    IEnumerator SetRemoteDesc() {
        RTCSessionDescription answerSessionDesc = new RTCSessionDescription();
        answerSessionDesc.type = RTCSdpType.Answer;
        answerSessionDesc.sdp = receivedAnswerSessionDescTemp.Sdp;

        var remoteDescOp = connection.SetRemoteDescription(ref answerSessionDesc);
        yield return remoteDescOp;
    }
}
#endif