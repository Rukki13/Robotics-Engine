using UnityEngine;

public class EpsonPositionCalculator : RobotController
{


    [ExportFunction("GetPosition")]
    public Transformation GetPosition(int mayor, int minor) {
        return new Transformation();
    }
}
