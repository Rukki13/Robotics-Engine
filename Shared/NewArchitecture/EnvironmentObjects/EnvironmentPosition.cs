[EnvironmentObjectCreateMenuAttr("General/Position")]
public class EnvironmentPosition : EnvironmentObject2D
{
    public EnvironmentPosition()
    {
    }
    //public void Update()
    //{
    //    //transform.position = position;
    //    //transform.rotation = Quaternion.Euler(rotation);
    //}

    public override void SetDirty()
    {
        base.SetDirty();
        robotTransform.SetDirty();
    }

    public override string ToString()
    {
        return $"Environment Position {name}: {position.x:F3}, {position.y:F3} {rotation}°";
    }
}