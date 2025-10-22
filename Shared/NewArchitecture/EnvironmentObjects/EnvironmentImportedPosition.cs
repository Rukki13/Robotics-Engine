public class EnvironmentImportedPosition : EnvironmentPosition
{
    public EnvironmentImportedPosition()
    { }

    public override string ToString()
    {
        return $"Environment Imported Position {name}: {position.x:F3}, {position.y:F3} {rotation}°";
    }
}