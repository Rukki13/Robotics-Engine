using System;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class DeltaCharger : Driver {

    public int temp;

    [Configurable]
    public int nodeID = 27;
    [Configurable]
    public CanMasterDevice canBus;

    SDO<short, short> TemperatureMeasurementsT = new SDO<short, short>(0x3F01, 0);


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public override void Initialize ()
    {
        StartAsyncRoutine(100, UpdateValues);

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void UpdateValues() {
        try {
            while (canBus.operationState != OperationState.Ready) {
                operationState = OperationState.Connecting;
                Thread.Sleep(10);
            }
            temp = (int)canBus.ReadSdo((ushort)nodeID, TemperatureMeasurementsT);
           
        } catch (Exception e) {
            operationState = OperationState.Fault;
            Debug.LogException(e);
        }
    }
}
