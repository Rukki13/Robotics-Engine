using UnityEngine;
using UnityEngine.UI;

public class CustomMapEditor : CustomRobotEditor<EnvironmentMap>
{
    public float radius = 1;
    public RenderTexture editingTexture;
    public Material drawShader;
    public DrawMode drawMode;
    public enum DrawMode
    {
        None = -1,
        Erase = 0,
        Draw = 1,
    }

    public Toggle drawToggle;
    public Toggle eraseToggle;
    public Button saveButton;

    Vector2 lastTexturePoint;

    public Slider radiusSlider;

    public bool changes;

    public void ClickSave()
    {
        RenderTexture.active = editingTexture;
        target.mapTexture.ReadPixels(new Rect(0, 0, target.mapTexture.width, target.mapTexture.height), 0, 0);
        target.mapTexture.Apply();
        RenderTexture.active = null;
        target.SetDirty();
        changes = false;
    }

    public void ClickExit()
    {
        EnvironmentView.main.ForceHideEditor();
    }

    public void ToggleDraw(bool value)
    {
        if (value)
        {
            eraseToggle.isOn = false;
            drawMode = DrawMode.Draw;
            radiusSlider.gameObject.SetActive(true);
        }
        else
        {
            radiusSlider.gameObject.SetActive(false);
            drawMode = DrawMode.None;
        }
    }

    public void ToggleErase(bool value)
    {
        if (value)
        {
            drawToggle.isOn = false;
            drawMode = DrawMode.Erase;
            radiusSlider.gameObject.SetActive(true);
        }
        else
        {
            radiusSlider.gameObject.SetActive(false);
            drawMode = DrawMode.None;
        }
    }

    public override void OnShow()
    {
        base.OnShow();
        editingTexture = new RenderTexture(target.mapTexture.width, target.mapTexture.height, 0);
        editingTexture.filterMode = FilterMode.Point;
        editingTexture.useMipMap = true;
        editingTexture.autoGenerateMips = false;
        editingTexture.Create();
        Graphics.Blit(target.mapTexture, editingTexture);

        target.meshRenderer.material.mainTexture = editingTexture;
    }

    public override void OnHide()
    {
        target.meshRenderer.material.mainTexture = target.mapTexture;
        Destroy(editingTexture);
    }

    public override bool OnInput(EnvironmentView.UIInput input)
    {
        var map = target;
        Vector3 worldPoint = GeometryUtility.RayPlaneIntersection(map.robotTransform.position, Vector3.up, input.mouseRay);

        Vector2 localPoint = WorldToMap(worldPoint);
        Vector2 texturePoint = localPoint + map.mapOrigin;
        Vector2 pointA = texturePoint;
        Vector2 pointB = lastTexturePoint;
        lastTexturePoint = texturePoint;
        target.meshRenderer.material.mainTexture = editingTexture;

        saveButton.interactable = changes;
        radius = radiusSlider.value;

        if (input.primaryDrag && drawMode != DrawMode.None)
        {
            changes = true;
            float pixelSize = (map.size.x / editingTexture.width);

            drawShader.SetInt("_DrawChannel", 0);
            drawShader.SetFloat("_Value", (int)drawMode);

            drawShader.SetVector("_Pos", pointA / pixelSize);
            drawShader.SetVector("_Pos2", pointB / pixelSize);
            drawShader.SetFloat("_Radius", radius / pixelSize);
            drawShader.SetTexture("_MainTex", editingTexture);
            drawShader.SetVector("_Dim", new Vector2(editingTexture.width, editingTexture.height));

            var tempTex = RenderTexture.GetTemporary(editingTexture.width, editingTexture.height, 0);
            Graphics.Blit(editingTexture, tempTex, drawShader);
            Graphics.Blit(tempTex, editingTexture);
            editingTexture.GenerateMips();

            return true;
        }

        return false;
    }

    Vector2 WorldToMap(Vector3 worldPosition)
    {
        return target.robotTransform.worldToLocalMatrix.MultiplyPoint(worldPosition).AsVector2();
    }

    public override bool RequestHide()
    {
        return !changes;
    }
}
