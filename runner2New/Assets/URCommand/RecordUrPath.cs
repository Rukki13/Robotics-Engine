using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum CoordinateSpace {
    Global,
    Local
}
[System.Serializable]
public class UrPathPoint {
    public Vector3 pos;
    public Quaternion rot;

   

    public UrPathPoint(Transform t) {
        pos = t.localPosition;
        rot = t.localRotation;
    }

    public UrPathPoint(Vector3 pos, Quaternion rot) {
        this.pos = pos;
        this.rot = rot;
    }

    public string Stringfy(CoordinateSpace coordinateSpace = CoordinateSpace.Global) {
        if (coordinateSpace == CoordinateSpace.Global) {
            Vector3 unityPos = UrController.main.robotCoordinateSystem.InverseTransformPoint(pos);
            Vector3 robotPos = new Vector3(-unityPos.x, unityPos.y, unityPos.z);

            Quaternion rotUnity = Quaternion.Inverse(UrController.main.robotCoordinateSystem.rotation) * rot;
            Vector3 rotRobot = QuaternionToURRotation(new Quaternion(rotUnity.x, -rotUnity.y, -rotUnity.z, rotUnity.w));

            return $"p[{robotPos.x}, {robotPos.y}, {robotPos.z}, {rotRobot.x}, {rotRobot.y}, {rotRobot.z}]";
        }else if (coordinateSpace == CoordinateSpace.Local) {
            Vector3 robotPos = new Vector3(-pos.x, pos.y, pos.z);

            Vector3 rotRobot = QuaternionToURRotation(new Quaternion(rot.x, -rot.y, -rot.z, rot.w));
            return $"p[{robotPos.x}, {robotPos.y}, {robotPos.z}, {rotRobot.x}, {rotRobot.y}, {rotRobot.z}]";

        }
        throw new System.Exception();
    }



    private Quaternion URRotationToQuaternion(float rx, float ry, float rz) {
        var axis = new Vector3(rx, ry, rz);
        var angle = axis.magnitude;
        var axisNormal = axis.normalized;
        Quaternion q = Quaternion.identity;
        q.x = axisNormal.x * Mathf.Sin(angle / 2);
        q.y = axisNormal.y * Mathf.Sin(angle / 2);
        q.z = axisNormal.z * Mathf.Sin(angle / 2);
        q.w = Mathf.Cos(angle / 2);

        return q;

    }

    private Vector3 QuaternionToURRotation(Quaternion q) {
        Vector3 axisNormal = new Vector3();
        float angle = Mathf.Acos(q.w) * 2;
        axisNormal.x = q.x / Mathf.Sin(angle / 2);
        axisNormal.y = q.y / Mathf.Sin(angle / 2);
        axisNormal.z = q.z / Mathf.Sin(angle / 2);

        Vector3 axis = axisNormal * angle;
        return axis;

    }

}
public class RecordUrPath : MonoBehaviour
{
    public bool addPoint;
    public bool playPoints;
    public bool playPaointsReverse;
    public bool playPointsLoop;
    public List<UrPathPoint> points = new List<UrPathPoint>();

    public string json;
    // Start is called before the first frame update
    void Start()
    {
        points = new UrPathPoint[] {

            new UrPathPoint(new Vector3(0.6541253f,0.03229062f,0.8f), new Quaternion(-0.6785353f,-0.7345678f,3.455211E-05f,2.773205E-05f)),
new UrPathPoint(new Vector3(0.7957918f,0.08576445f,0.8143238f), new Quaternion(0.2609859f,0.8154523f,0.1057695f,0.5057042f)),
new UrPathPoint(new Vector3(0.857143f,0.2910791f,0.8251684f), new Quaternion(0.01177653f,0.8186425f,-0.009225721f,0.5741085f)),
new UrPathPoint(new Vector3(0.853323f,0.2923225f,0.8139673f), new Quaternion(0.007808954f,0.806451f,-0.006970364f,0.5912082f)),
new UrPathPoint(new Vector3(0.803f,0.2926649f,0.814646f), new Quaternion(0.002606037f,0.7034927f,-0.0001394264f,0.7106977f)),
new UrPathPoint(new Vector3(0.802f,0.1342979f,0.8145433f), new Quaternion(0.002560245f,0.7035302f,-0.0001164723f,0.7106608f)),
new UrPathPoint(new Vector3(0.7942899f,0.04181665f,0.8124629f), new Quaternion(0.1346051f,0.7118742f,0.01457378f,0.6891329f)),
new UrPathPoint(new Vector3(0.606236f,0.06093298f,0.6857762f), new Quaternion(0.4079092f,0.8245277f,-0.04285523f,0.3897789f)),
new UrPathPoint(new Vector3(0.517786f,0.02006003f,0.617953f), new Quaternion(-0.9992157f,-0.03959784f,8.066254E-05f,1.581113E-05f)),


//            new UrPathPoint(new Vector3(0.6541253f,0.03229062f,0.8f), new Quaternion(-0.6785353f,-0.7345678f,3.455211E-05f,2.773205E-05f)),
//            new UrPathPoint(new Vector3(0.7957918f,0.08576445f,0.8143238f), new Quaternion(0.2609859f,0.8154523f,0.1057695f,0.5057042f)),
//
//            new UrPathPoint(new Vector3(0.8484746f,0.291532f,0.8216478f), new Quaternion(0.01204231f,0.803786f,-0.008943912f,0.5947294f)),
//
//new UrPathPoint(new Vector3(0.853323f,0.2923225f,0.8139673f), new Quaternion(0.007808954f,0.806451f,-0.006970364f,0.5912082f)),
//new UrPathPoint(new Vector3(0.803f,0.2926649f,0.814646f), new Quaternion(0.002606037f,0.7034927f,-0.0001394264f,0.7106977f)),
//
////new UrPathPoint(new Vector3(0.8041638f,0.2895471f,0.8146223f), new Quaternion(0.00262134f,0.7035025f,-0.0001195407f,0.7106881f)),
//new UrPathPoint(new Vector3(0.802f,0.1342979f,0.8145433f), new Quaternion(0.002560245f,0.7035302f,-0.0001164723f,0.7106608f)),

  /*          new UrPathPoint(new Vector3(0.7533152f,0.1051085f,0.7564865f), new Quaternion(0.5310666f,0.5674402f,0.4371744f,0.4526129f)),
new UrPathPoint(new Vector3(0.8017012f,0.1062077f,0.6466287f), new Quaternion(0.5928427f,0.5929749f,0.3735519f,0.3967082f)),
new UrPathPoint(new Vector3(0.8089192f,0.1049959f,0.6302901f), new Quaternion(0.4953863f,0.4852877f,0.5022369f,0.5165717f)),
new UrPathPoint(new Vector3(0.8127252f,0.1047742f,0.6321712f), new Quaternion(0.4972872f,0.492995f,0.500312f,0.5092635f)),
new UrPathPoint(new Vector3(0.8127514f,0.02072579f,0.6320925f), new Quaternion(0.4972489f,0.4931007f,0.5002942f,0.5092161f)),


new UrPathPoint(new Vector3(0.6400127f,-0.05204513f,0.5528234f), new Quaternion(-0.9999185f,-0.01093955f,-0.002980437f,0.00586502f)),
new UrPathPoint(new Vector3(0.7721906f,0.1043201f,0.749393f), new Quaternion(0.5755046f,0.5761455f,0.3945328f,0.4256698f)),
//new UrPathPoint(new Vector3(0.7641746f,0.1043427f,0.7494422f), new Quaternion(0.5754855f,0.5761319f,0.3945614f,0.4256874f)),

//new UrPathPoint(new Vector3(0.7743887f,0.1043904f,0.749387f), new Quaternion(0.575473f,0.5761783f,0.3945423f,0.4256592f)),
//new UrPathPoint(new Vector3(0.750236f,0.104382f,0.7494026f), new Quaternion(0.5754563f,0.5761877f,0.394541f,0.4256704f)),
//new UrPathPoint(new Vector3(0.7502255f,0.10439f,0.7008032f), new Quaternion(0.5754446f,0.5762053f,0.394536f,0.4256669f)),

            //new UrPathPoint(new Vector3(0.7818f,0.09756728f,0.6784913f), new Quaternion(0.5847815f,0.5739107f,0.4004336f,0.4102561f)),
new UrPathPoint(new Vector3(0.7999752f,0.1051663f,0.6458467f), new Quaternion(0.5892313f,0.5851856f,0.3843014f,0.4033321f)),
//new UrPathPoint(new Vector3(0.8000032f,0.1045472f,0.6393777f), new Quaternion(0.5689198f,0.5527623f,0.4224709f,0.438523f)),
//new UrPathPoint(new Vector3(0.8050444f,0.1045448f,0.6304111f), new Quaternion(0.512204f,0.4923636f,0.4919683f,0.5031823f)),

new UrPathPoint(new Vector3(0.8071343f,0.104978f,0.6315715f), new Quaternion(0.5105529f,0.4970324f,0.4922338f,0.5000005f)),
new UrPathPoint(new Vector3(0.8073621f,0.1054534f,0.6350105f), new Quaternion(0.5099003f,0.5009096f,0.4876516f,0.5012854f)),
new UrPathPoint(new Vector3(0.801123f,-0.04587837f,0.633705f), new Quaternion(0.5092593f,0.4961274f,0.4900181f,0.5043757f)),

new UrPathPoint(new Vector3(0.6400127f,-0.05204513f,0.5528234f), new Quaternion(-0.9999185f,-0.01093955f,-0.002980437f,0.00586502f)),
*/

 //       new UrPathPoint(new Vector3(0.5703164f,-0.04321226f,0.6433007f), new Quaternion(0.9999216f,0.01026395f,0.007132514f,0.0008334676f)),
 //      new UrPathPoint(new Vector3(0.6802148f,-0.002054757f,0.7129149f), new Quaternion(0.4991099f,0.5251836f,0.4792235f,0.4953951f)),
 //      new UrPathPoint(new Vector3(0.7611077f,0.1149961f,0.7037085f), new Quaternion(0.5203772f,0.5126688f,0.4823497f,0.483443f)),
 //      new UrPathPoint(new Vector3(0.7912366f,0.1083946f,0.661041f), new Quaternion(0.5882689f,0.581126f,0.3862907f,0.4086708f)),
 //      new UrPathPoint(new Vector3(0.7992861f,0.1120769f,0.6465841f), new Quaternion(0.589628f,0.5864991f,0.3799742f,0.4049412f)),
 //      new UrPathPoint(new Vector3(0.8024526f,0.1120277f,0.6434813f), new Quaternion(0.5657113f,0.5646129f,0.4131705f,0.4364325f)),
 //      new UrPathPoint(new Vector3(0.8051111f,0.1124973f,0.638051f), new Quaternion(0.5407089f,0.5361561f,0.4492365f,0.4672871f)),
 //      new UrPathPoint(new Vector3(0.80347f,0.112069f,0.6361982f), new Quaternion(0.5160065f,0.5060323f,0.4753388f,0.5017188f)),
 //      new UrPathPoint(new Vector3(0.8088694f,0.1123049f,0.6305673f), new Quaternion(0.5048513f,0.4934463f,0.4971246f,0.504483f)),
 //      new UrPathPoint(new Vector3(0.8064565f,0.0214296f,0.6321307f), new Quaternion(0.5029271f,0.4954348f,0.4931847f,0.5083085f)),
 //      new UrPathPoint(new Vector3(0.8032247f,-0.01200867f,0.6341695f), new Quaternion(0.5038431f,0.4957486f,0.4913373f,0.5088841f)),
 //      new UrPathPoint(new Vector3(0.7920914f,-0.1228054f,0.636705f), new Quaternion(0.504388f,0.4890588f,0.4913776f,0.5147449f)),
 //      new UrPathPoint(new Vector3(0.5703164f,-0.04321226f,0.6433007f), new Quaternion(0.9999216f,0.01026395f,0.007132514f,0.0008334676f)),

            
//new UrPathPoint(new Vector3(0.5632951f,-0.1409691f,0.6019725f), new Quaternion(0.9996633f,0.01138823f,0.02236867f,0.006580023f)),
//
////new UrPathPoint(new Vector3(0.6982805f,0.01323934f,0.6800103f), new Quaternion(0.5031857f,0.4974712f,0.5182272f,0.4803824f)),
//        new UrPathPoint(new Vector3(0.7602957f,0.1955562f,0.7109774f), new Quaternion(0.5791107f,0.5496644f,0.4250744f,0.4263938f)),
//new UrPathPoint(new Vector3(0.7893527f,0.2457585f,0.7203248f), new Quaternion(0.5689018f,0.5457331f,0.4259428f,0.4439583f)),
////new UrPathPoint(new Vector3(0.7944068f,0.244849f,0.7297699f), new Quaternion(0.6000049f,0.5758109f,0.3785123f,0.4064043f)),
//new UrPathPoint(new Vector3(0.7939876f,0.245547f,0.7166539f), new Quaternion(0.6076669f,0.5699984f,0.3836057f,0.3983586f)),
//new UrPathPoint(new Vector3(0.7936499f,0.2457748f,0.7137148f), new Quaternion(0.6057344f,0.5734317f,0.376878f,0.4027714f)),
//new UrPathPoint(new Vector3(0.7987666f,0.2467184f,0.709384f), new Quaternion(0.5838876f,0.561582f,0.4039091f,0.4249217f)),
//new UrPathPoint(new Vector3(0.8017062f,0.2460433f,0.7042723f), new Quaternion(0.553988f,0.5301204f,0.4455182f,0.4621508f)),
//new UrPathPoint(new Vector3(0.8076569f,0.2463614f,0.6998137f), new Quaternion(0.504241f,0.4854859f,0.4952682f,0.5145424f)),
////new UrPathPoint(new Vector3(0.8056439f,0.2466937f,0.7263914f), new Quaternion(0.506905f,0.4864643f,0.4901549f,0.5158954f)),
////new UrPathPoint(new Vector3(0.8029694f,0.2462659f,0.7820956f), new Quaternion(0.5072672f,0.4878265f,0.4849863f,0.5191277f)),
////new UrPathPoint(new Vector3(0.8004712f,0.2466718f,0.8537223f), new Quaternion(0.4876292f,0.4767883f,0.4997569f,0.5339792f)),
//
//new UrPathPoint(new Vector3(0.802568f,0.2468804f,0.8755315f), new Quaternion(0.5082399f,0.4829721f,0.4940919f,0.5141045f)),
//new UrPathPoint(new Vector3(0.8025674f,-0.0007003209f,0.8755362f), new Quaternion(0.5082486f,0.482972f,0.4940957f,0.5140924f)),
//
//new UrPathPoint(new Vector3(0.5632951f,-0.1409691f,0.6019725f), new Quaternion(0.9996633f,0.01138823f,0.02236867f,0.006580023f)),

        }
        //.Reverse()
        .ToList();
    }

    // Update is called once per frame
    void Update()
    {
        if (addPoint) {
            addPoint = false;
            var point = new UrPathPoint(URRobotManager.main.tcpPositionCoordinateSystem);
            points.Add(point);
            Debug.Log(point.pos + " " + point.rot.eulerAngles);
            string s = "";
            for (int i = 0; i < points.Count; i++) {
                point = points[i];
                var pos = point.pos;
                var rot = point.rot;
                s += $"new UrPathPoint(new Vector3({pos.x}f,{pos.y}f,{pos.z}f), new Quaternion({rot.x}f,{rot.y}f,{rot.z}f,{rot.w}f)),\n";
            }
            Debug.Log(s);
        }

        if (playPoints || playPaointsReverse) {
            bool rev = playPaointsReverse;
            playPoints = false;
            playPaointsReverse = false;
            StartCoroutine(PlayPoints(rev));
        }

        if (playPointsLoop) {
            playPointsLoop = false;
            StartCoroutine(PlayPointsLoop());
        }
    }

    IEnumerator PlayPoints(bool reverse) {
        var pl = reverse ? points.ToArray().Reverse().ToList() : points;
        for (int i = 0; i < pl.Count; i++) {
            var point = pl[i];

            yield return UrController.main.MoveTcpToPoint(point, CoordinateSpace.Local);
            yield return new WaitForSecondsRealtime(1);
        }
    }


    IEnumerator PlayPointsLoop() {
        var revPoints = points.ToArray().Reverse().ToList();
        while (true) {

            for (int i = 0; i < points.Count; i++) {
                var point = points[i];

                yield return UrController.main.MoveTcpToPoint(point, CoordinateSpace.Local);
                yield return new WaitForSecondsRealtime(1);
            }
            for (int i = 0; i < revPoints.Count; i++) {
                var point = revPoints[i];

                yield return UrController.main.MoveTcpToPoint(point, CoordinateSpace.Local);
                yield return new WaitForSecondsRealtime(1);
            }
        }
    }
}


