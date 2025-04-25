using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SafetyFieldIoPins : SafetyField
{
    public IOPinInterface ioPins;
    public int ioPinIndexState;
    public int ioPinIndexTriggered;
    public int ioPinIndexWarning;
}
