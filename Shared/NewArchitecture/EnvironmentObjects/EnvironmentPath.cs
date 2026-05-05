
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TruOS.Shared;
using UnityEngine;

public class EnvironmentPath : EnvironmentObject2D
{
    [Configurable]
    public List<EnvironmentPosition> pathNodes = new();

    private LineRenderer _renderer = null;
    private readonly object _pathLock = new();

    private int lineColorR = 255;
    private int lineColorG = 170;
    private int lineColorB = 30;

    [Configurable]
    public int LineColorR
    {
        get => lineColorR;
        set
        {
            lineColorR = value;
            SetColor();
        }
    }

    [Configurable]
    public int LineColorG
    {
        get => lineColorG;
        set
        {
            lineColorG = value;
            SetColor();
        }
    }

    [Configurable]
    public int LineColorB
    {
        get => lineColorB;
        set
        {
            lineColorB = value;
            SetColor();
        }
    }


    private void Awake()
    {
        _renderer = gameObject.AddComponent<LineRenderer>();

        //_renderer.material = Graphic.defaultGraphicMaterial;
        _renderer.material = new Material(Shader.Find("Sprites/Default"));

        SetColor();

        _renderer.widthMultiplier = 0.1f;
        _renderer.numCapVertices = 12;
        _renderer.numCornerVertices = 12;
    }

    protected override void Update()
    {
        base.Update();
        if (_renderer != null)
        {
            lock (_pathLock)
            {
                _renderer.positionCount = pathNodes.Count;
                for (int i = 0; i < pathNodes.Count; i++)
                {
                    _renderer.SetPosition(i, new(pathNodes[i].position.x, 0.1f, pathNodes[i].position.y));
                }
            }
            UpdatePosition();
        }
    }

    public override void Initialize()
    {
        base.Initialize();
        transform.localScale = new(0.2f, 0.2f, 0.2f);
    }

    public void AddPathNode(EnvironmentPosition node)
    {
        lock (_pathLock)
        {
            if (pathNodes.Count == 0 || pathNodes.Last() != node)
            {
                pathNodes.Add(node);
                Debug.Log($"Added {node.name} to path {name}");
            }
        }
        UpdatePosition();
        SetDirty();
    }

    public void RemovePathNode(EnvironmentPosition node)
    {
        lock (_pathLock)
        {
            pathNodes.Remove(node);
            Debug.Log($"Removed {node.name} from path {name}");
        }
        UpdatePosition();
        SetDirty();
    }

    public void SetColor()
    {
        Color color = new(LineColorR / 255f, LineColorG / 255f, LineColorB / 255f);

        Gradient colorGradient = new();
        colorGradient.SetKeys(new GradientColorKey[] {
            new() { color = color, time = 0 },
            new() { color = color, time = 1 }
        },
        new GradientAlphaKey[] {
            new() {alpha = 1, time = 0},
            new() {alpha = 1, time = 1}
        });

        _renderer.colorGradient = colorGradient;
    }

    private void UpdatePosition()
    {
        lock (_pathLock)
        {
            if (pathNodes.Count == 0)
            {
                position = Vector2.zero;
            }
            else
            {
                float xs = 0;
                float ys = 0;

                foreach (EnvironmentObject2D node in pathNodes)
                {
                    xs += node.position.x;
                    ys += node.position.y;
                }

                position = new Vector2(xs / pathNodes.Count, ys / pathNodes.Count);
            }
        }
    }

    public override string ToString()
    {
        StringBuilder sb = new();

        sb.Append($"Environment Path {name}: ");
        EnvironmentObject2D envObj2d;
        for (int i = 0; i < pathNodes.Count - 1; i++)
        {
            envObj2d = pathNodes[i];
            sb.Append($"{envObj2d.name} -> ");
        }
        envObj2d = pathNodes[^1];
        sb.Append($"{envObj2d.name}");

        return sb.ToString();
    }
}
