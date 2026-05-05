using TruOS.Shared;

public class EnvironmentImportedPosition : EnvironmentPosition
{
    [Configurable]
    public string importSource = string.Empty;

    [Configurable]
    public string remoteName = string.Empty;

    public override string ToString()
    {
        return $"Environment Imported Position {name}: {position.x:F3}, {position.y:F3} {rotation}� (remote name: {remoteName}, from: {importSource})";
    }
}