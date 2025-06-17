using System;
using System.Collections.Generic;
using UnityEngine;

public class EpsonPositionCalculator : RobotController
{
    private static List<Vector2> trayA = new() {
new(-0.359189f,-0.327964f), // in m
new(-0.360032f,-0.281589f), // in m
new(-0.360874f,-0.235214f), // in m
new(-0.319674f,-0.304515f), // in m
new(-0.321174f,-0.256816f), // in m
new(-0.322674f,-0.209117f), // in m
new(-0.280375f,-0.328514f), // in m
new(-0.281217f,-0.282139f), // in m
new(-0.282060f,-0.235764f), // in m
};
    private static List<Vector2> trayB = new() {
new(-0.359848f,-0.067812f), // in m
new(-0.360691f,-0.021437f), // in m
new(-0.361533f,0.024938f), // in m
new(-0.320246f,-0.044804f), // in m
new(-0.321746f,0.002895f), // in m
new(-0.323246f,0.050594f), // in m
new(-0.281246f,-0.068154f), // in m
new(-0.282088f,-0.021779f), // in m
new(-0.282931f,0.024596f), // in m
};
    private static List<Vector2> trayC = new() {
new(-0.360507f,0.192340f), // in m
new(-0.361350f,0.238715f), // in m
new(-0.362192f,0.285090f), // in m
new(-0.320817f,0.214906f), // in m
new(-0.322317f,0.262605f), // in m
new(-0.323817f,0.310304f), // in m
new(-0.282117f,0.192205f), // in m
new(-0.282959f,0.238580f), // in m
new(-0.283802f,0.284955f), // in m
};
    public static readonly float moveHeight = -0.085187f;
    public static readonly float pickHeight = -0.1545f;
    public static readonly float gripperAngle = -14.300f;

    public enum Tray { Vorne, Mitte, Hinten }


    [ExportFunction("GetPosition")]
    public Transformation GetPosition(int tray, int index, bool pickup)
    {
        if (index < 0 || index > 8)
        {
            throw new Exception("Invalid index");
        }

        Vector2 pos = tray switch
        {
            0 => trayA[index],
            1 => trayB[index],
            2 => trayC[index],
            _ => throw new Exception("Invalid tray"),
        };

        if (pickup)
        {
            return new Transformation(new(pos.x, pos.y, pickHeight), new(gripperAngle, 0, 0));
        }
        else
        {
            return new Transformation(new(pos.x, pos.y, moveHeight), new(gripperAngle, 0, 0));
        }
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
