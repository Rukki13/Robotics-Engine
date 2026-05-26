using System;
using System.Collections.Generic;
using TruOS.Shared;

[EnvironmentObjectCreateMenuAttr("General/Position")]
public class EnvironmentPosition : EnvironmentObject2D
{
    // When an EnvironmentPosition is exported to some non-TruOS device, a string that
    // identifies it is saved here, together with the name it has on the remote device.
    [Configurable]
    public Dictionary<string, string> exportData = new();

    public bool Exported => exportData.Count > 0;

    public override void SetDirty()
    {
        base.SetDirty();
        robotTransform.SetDirty();
    }

    public void SetExportData(string exportId, string remoteName)
    {
        if (!exportData.TryAdd(exportId, remoteName))
        {
            exportData[exportId] = remoteName;
        }
        SetDirty();
    }

    public void RemoveExportData(string exportId)
    {
        if(exportData.Remove(exportId))
        {
            SetDirty();
        }
    }

    public bool WasExportedTo(string exportId)
    {
        return exportData.ContainsKey(exportId);
    }

    public override string ToString()
    {
        return $"Environment Position {Name}: {position.x:F3}, {position.y:F3} {rotation}�";
    }
}
