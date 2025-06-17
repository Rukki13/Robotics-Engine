using UnityEngine;

public class EpsonPositionCalculator : RobotController
{


    [ExportFunction("GetPosition")]
    public Transformation GetPosition(int mayor, int minor) {
        return new Transformation();
    }


    [ExportFunction("ASDF")]
    public Transformation ASDF(int index) {
        return new Transformation[] {
        new Transformation(new Vector3(387.787f, 506.423f, 688.856f) * 0.001f, new Vector3(90.49f,- 0.5f,    179.661f)),
        new Transformation(new Vector3(389.068f, 506.729f, 688.113f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.661f))  ,


        new Transformation(new Vector3(649.973f, 502.101f, 564.268f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.66f))   ,
        new Transformation(new Vector3(609.937f, 502.101f, 564.268f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f))   ,
        new Transformation(new Vector3(648.923f, 502.103f, 564.269f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,
        }[index];
    }
}
