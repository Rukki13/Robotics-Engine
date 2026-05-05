using System;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class EpsonPositionCalculator : RobotController
{
    private static readonly List<Vector2> trayA = new() {
new(-0.359189f,-0.327964f), // in m
new(-0.360032f,-0.281589f), // in m
new(-0.360874f,-0.235214f), // in m
new(-0.319674f,-0.304515f), // in m
new(-0.319605f,-0.258905f), // in m
new(-0.319535f,-0.213296f), // in m
new(-0.280375f,-0.328514f), // in m
new(-0.281217f,-0.282139f), // in m
new(-0.282060f,-0.235764f), // in m
};
    private static readonly List<Vector2> trayB = new() {
new(-0.359848f,-0.067812f), // in m
new(-0.360691f,-0.021437f), // in m
new(-0.361533f,0.024938f), // in m
new(-0.320246f,-0.044804f), // in m
new(-0.320176f,0.000805f), // in m
new(-0.320107f,0.046415f), // in m
new(-0.281246f,-0.068154f), // in m
new(-0.282088f,-0.021779f), // in m
new(-0.282931f,0.024596f), // in m
};
    private static readonly List<Vector2> trayC = new() {
new(-0.360507f,0.192340f), // in m
new(-0.361350f,0.238715f), // in m
new(-0.362192f,0.285090f), // in m
new(-0.320817f,0.214906f), // in m
new(-0.320748f,0.260516f +0.002f), // in m
new(-0.320678f,0.306125f + 0.002f), // in m
new(-0.282117f + 0.002f,0.192205f), // in m
new(-0.282959f + 0.002f,0.238580f +0.002f), // in m
new(-0.283802f + 0.004f,0.284955f + 0.002f), // in m
};
    private static readonly List<Vector2> special = new() {
new(-0.230207f, 0.511066f), // in m -- conveyor pickup
new( -0.53371f, -0.319459f), // in m -- Button A (front)
new(-0.533711f, -0.195711f), // in m -- Button B
new(-0.533711f, -0.068443f), // in m -- Button C
new(-0.533711f,  0.063098f), // in m -- Button D (back)
};

    public static readonly float moveHeight = -0.05f;
    public static readonly float pickHeight = -0.1548f;
    public static readonly float pickHeightConveyor = -0.123712f;
    public static readonly float buttonHeight = -0.162171f;
    public static readonly float gripperAngle = -14.300f;

    public enum Tray { Vorne, Mitte, Hinten }


    [ExportFunction("GetPosition")]
    public Transformation GetPosition(int tray, int index, bool pickup)
    {
        if (tray < 0 || tray > 3)
        {
            throw new Exception("Invalid tray");
        }

        if (index < 0 || index > 8)
        {
            throw new Exception("Invalid index");
        }

        Vector2 pos = tray switch
        {
            0 => trayA[index],
            1 => trayB[index],
            2 => trayC[index],
            3 => special[index],
            _ => throw new Exception("Invalid tray"),
        };

        float height;

        if (pickup)
        {
            if (tray < 3)
            {
                height = pickHeight;
                if (tray == 1)
                {
                    height -= 0.0004f;
                }
            }
            else
            {
                if (index == 0)
                {
                    height = pickHeightConveyor;
                }
                else
                {
                    height = buttonHeight;
                }
            }
        }
        else
        {
            height = moveHeight;
        }

        return new Transformation(new(pos.x, pos.y, height), new(gripperAngle, 0, 0));
    }
//    5	asdfg	0.510986	-0.406691	0.547409	91.381	-0.359	179.664	0	0	0	0	1	1	1	0	0	0	0	0	0	
//6	sdfg	0.510986	-0.406691	0.513878	91.381	-0.359	179.664	0	0	0	0	1	1	1	0	0	0	0	0	0	

    [ExportFunction("ASDF")]
    public Transformation ASDF(int index)
    {
        return new Transformation[] {
        //new Transformation(new Vector3(387.787f, 506.423f, 688.856f) * 0.001f, new Vector3(90.49f,- 0.5f,    179.661f)),
        new Transformation(new Vector3(389.068f, 506.729f, 720f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.661f))  ,
        new Transformation(new Vector3(389.068f, 506.729f, 688.113f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.661f))  ,
        new Transformation(new Vector3(389.068f, 506.729f, 720f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.661f))  ,


        //new Transformation(new Vector3(648.923f, 502.103f, 688.856f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),
        //new Transformation(new Vector3(648.923f, 502.103f, 688.856f) * 0.001f, new Vector3(0, - 0.5f,    179.66f)) ,
        //new Transformation(new Vector3(648.923f, 502.103f, 688.856f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,
        //
        //
        //new Transformation(new Vector3(649.973f, 502.101f, 564.268f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.66f))   ,
        //new Transformation(new Vector3(609.937f, 502.101f, 564.268f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f))   ,
        //new Transformation(new Vector3(648.923f, 502.103f, 564.269f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,


        new Transformation(new Vector3(649.973f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),
        new Transformation(new Vector3(649.973f, 502.101f, 564.268f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.66f))   ,
        new Transformation(new Vector3(649.973f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),

        new Transformation(new Vector3(609.937f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),
        new Transformation(new Vector3(609.937f, 502.101f, 564.268f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f))   ,
        new Transformation(new Vector3(609.937f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),

        //new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),
        new Transformation(new Vector3(609.937f, 502.103f, 720f) * 0.001f, new Vector3(0, - 0.5f,    179.66f)) ,
        new Transformation(new Vector3(609.937f, 502.103f, 720f) * 0.001f, new Vector3(-89.078f, - 0.5f,    179.66f)) ,
        new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(-89.078f, - 0.5f,    179.66f)) ,
        //new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,
        
        new Transformation(new Vector3(648.923f, 502.103f, 564.269f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,

        new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(-89.078f, - 0.5f,    179.66f)) ,
        new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(0, - 0.5f,    179.66f)) ,
        //new Transformation(new Vector3(648.923f, 502.103f, 720f) * 0.001f, new Vector3(91.383f, - 0.5f,    179.66f)),



        new Transformation(new Vector3(389.068f, 506.729f, 720f) * 0.001f, new Vector3(91.384f, - 0.5f,    179.661f))  ,



        //new Transformation(new Vector3(648.923f, 502.103f, 564.269f) * 0.001f, new Vector3(- 89.078f, - 0.5f,    179.66f)) ,
        }[index];
    }
}
