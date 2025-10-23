
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnvironmentPath : EnvironmentObject2D
{
    [Configurable]
    public List<EnvironmentObject2D> pathNodes = new();

    private LineRenderer _renderer = null;
    private readonly object _pathLock = new();

    private void Awake()
    {
        _renderer = gameObject.AddComponent<LineRenderer>();

        //_renderer.material = Graphic.defaultGraphicMaterial;
        _renderer.material = new Material(Shader.Find("Sprites/Default"));

        Color orange = new(255/255f, 170/255f, 30/255f);
        Gradient colorGradient = new();
        colorGradient.SetKeys(new GradientColorKey[] {
            new() { color = orange, time = 0 },
            new() { color = orange, time = 1 }
        },
        new GradientAlphaKey[] {
            new() {alpha = 1, time = 0},
            new() {alpha = 1, time = 1}
        });

        _renderer.colorGradient = colorGradient;

        _renderer.widthMultiplier = 0.12f;
        _renderer.numCapVertices = 12;
        _renderer.numCornerVertices = 12;
    }

    public override void Initialize()
    {
        base.Initialize();
        transform.localScale = new(0.2f, 0.2f, 0.2f);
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

    public void AddPathNode(EnvironmentObject2D node)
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

    public void RemovePathNode(EnvironmentObject2D node)
    {
        lock (_pathLock)
        {
            pathNodes.Remove(node);
            Debug.Log($"Removed {node.name} from path {name}");
        }
        UpdatePosition();
        SetDirty();
    }

    public override string ToString()
    {
        return $"Environment Path {name}: {position.x:F3}, {position.y:F3} {rotation}°";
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
}
