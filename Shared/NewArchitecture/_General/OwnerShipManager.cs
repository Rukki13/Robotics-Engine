using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
public enum Ownership {
    Undefined,
    Untracked,
    Local,
    Remote
}
public class OwnerShipManager : MonoBehaviour
{
    private static OwnerShipManager _main;
    public static OwnerShipManager main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<OwnerShipManager>();
            }
            return _main;
        }
    }
    private static string _ownershipId;
    public static string OwnershipId { get { return _ownershipId; } }
    [SerializeField]
    private string ownershipId;

    public static readonly string emptyGuid = Guid.Empty.ToString();

    public static Ownership GetOwnership(RobotComponent component) {
        if (string.IsNullOrWhiteSpace(component.ownerId)) {
            return Ownership.Undefined;
        } else if (component.ownerId == emptyGuid) {
            return Ownership.Untracked;
        } else {
            return component.ownerId == _ownershipId ? Ownership.Local : Ownership.Remote;
        }
    }

    public IEnumerator Initialize() {
        ownershipId = _ownershipId;
        yield return null;
    }
    static OwnerShipManager() {
#if UI
        _ownershipId = Guid.NewGuid().ToString();
#else
        if (!File.Exists(Application.dataPath + "/OwnershipID.txt")) {
            File.WriteAllText(Application.dataPath + "/OwnershipID.txt", Guid.NewGuid().ToString());
        }
        _ownershipId = File.ReadAllText(Application.dataPath + "/OwnershipID.txt");
#endif
    }
}
