using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renders a local-space point cloud on the GPU using a structured-buffer material
/// (default shader: 'TruPhysics/FuturisticPointCloud').
///
/// The cloud is double-buffered so a background producer (e.g. <c>Ros3DCameraDriver</c>) can
/// fill points while the main thread renders the previously committed frame. The handoff is
/// zero-copy: call <see cref="AcquireBuffer"/> to borrow the scratch (back) buffer, write your
/// points into indices [0, count), then call <see cref="Commit"/>. Commit swaps the scratch
/// buffer in as the live cloud under a lock — an O(1) reference swap, no per-point copy.
/// <see cref="AcquireBuffer"/> and <see cref="Commit"/> are safe to call from a single
/// background producer thread; everything else assumes the main thread.
///
/// Points are interpreted in this component's local space, so place it on the GameObject whose
/// transform defines the cloud's frame. The ROS driver auto-adds it to its own GameObject, so
/// the two share a transform and behaviour matches the original single-component version.
/// </summary>
[DisallowMultipleComponent]
public class PointCloudRenderer : MonoBehaviour
{
    [Header("Rendering")]
    [Tooltip("Material using 'TruPhysics/FuturisticPointCloud'. Auto-created from that " +
             "shader if left empty.")]
    [SerializeField] private Material _pointMaterial;

    [Header("Scale & Projection")]
    [Tooltip("Scene units per metre. The cloud is in metres; 1 = real-world metres. The cloud " +
             "is drawn from this GameObject's position+rotation at this scale, IGNORING any " +
             "inherited (parent/mesh) scale — so a scaled mount can't shrink it. Use ~1000 for " +
             "a millimetre scene.")]
    [SerializeField] private float _cloudScale = 1f;

    [Tooltip("Billboard size of each point, in the same scene units as the cloud.")]
    [SerializeField] private float _pointSize = 0.035f;

    // --- Point storage (local space) ---------------------------------------------------
    // Double-buffered so the producer thread can fill while the main thread renders.
    // _readyBuffer/_readyCount hold the latest committed cloud; _backBuffer is scratch the
    // producer fills before an O(1) reference swap under _swapLock.
    private readonly object _swapLock = new();
    private Vector3[] _readyBuffer = Array.Empty<Vector3>();
    private Vector3[] _backBuffer = Array.Empty<Vector3>();
    private int _readyCount = 0;
    private volatile bool _dataDirty = true;

    // --- GPU resources -----------------------------------------------------------------
    private GraphicsBuffer _positionBuffer;
    private int _positionCapacity = 0;
    private int _renderCount = 0;
    private MaterialPropertyBlock _mpb;

    private static readonly int s_positionsId = Shader.PropertyToID("_Positions");
    private static readonly int s_objectToWorldId = Shader.PropertyToID("_ObjectToWorld");
    private static readonly int s_pointSizeId = Shader.PropertyToID("_PointSize");

    /// <summary>
    /// Maps the metre-space cloud into world space: this GameObject's world position + rotation,
    /// scaled by <see cref="_cloudScale"/> only. Deliberately drops the transform's lossy scale so
    /// a scaled parent/mesh can't shrink the cloud — the cloud renders at real metric scale,
    /// projected from this GameObject.
    /// </summary>
    private Matrix4x4 CloudToWorld()
    {
        float s = Mathf.Max(_cloudScale, 1e-6f);
        return Matrix4x4.TRS(transform.position, transform.rotation, new Vector3(s, s, s));
    }

    /// <summary>
    /// Public read of <see cref="CloudToWorld"/>: the metre-space-cloud → world-space mapping.
    /// Overlays project camera-frame geometry through this so they land exactly on the rendered
    /// cloud (and track it as this GameObject moves / rescales).
    /// </summary>
    public Matrix4x4 CloudToWorldMatrix => CloudToWorld();

    // Cached each frame for the render pass (transform reads are main-thread only).
    private Matrix4x4 _local2world;

    /// <summary>Number of points in the most recently committed cloud.</summary>
    public int PointCount { get { lock (_swapLock) return _readyCount; } }

    // ----- Producer handoff (thread-safe; single producer) ------------------------------

    /// <summary>
    /// Borrow the scratch buffer to write into, grown so it can hold at least
    /// <paramref name="minPoints"/>. Fill indices [0, count) then call <see cref="Commit"/>
    /// with that count. The renderer never reads the scratch buffer, so filling it off the
    /// main thread is safe — but only one producer may use it at a time.
    /// </summary>
    public Vector3[] AcquireBuffer(int minPoints)
    {
        if (_backBuffer.Length < minPoints)
            _backBuffer = new Vector3[Mathf.NextPowerOfTwo(Mathf.Max(minPoints, 1))];
        return _backBuffer;
    }

    /// <summary>
    /// Swap the freshly filled scratch buffer in as the live cloud (O(1)) and flag a redraw.
    /// </summary>
    public void Commit(int count)
    {
        lock (_swapLock)
        {
            (_backBuffer, _readyBuffer) = (_readyBuffer, _backBuffer);
            _readyCount = count;
        }
        _dataDirty = true;
    }

    // ----- Snapshots (copies; safe to call from the main thread) ------------------------

    /// <summary>A copy of the live cloud in local space.</summary>
    public List<Vector3> LocalPoints
    {
        get
        {
            lock (_swapLock)
            {
                var list = new List<Vector3>(_readyCount);
                for (int i = 0; i < _readyCount; i++) list.Add(_readyBuffer[i]);
                return list;
            }
        }
    }

    /// <summary>A copy of the live cloud transformed into world space.</summary>
    public List<Vector3> WorldPoints
    {
        get
        {
            Matrix4x4 l2w = CloudToWorld();
            lock (_swapLock)
            {
                var list = new List<Vector3>(_readyCount);
                for (int i = 0; i < _readyCount; i++) list.Add(l2w.MultiplyPoint3x4(_readyBuffer[i]));
                return list;
            }
        }
    }

    // ----- Rendering --------------------------------------------------------------------

    private void EnsureMaterial()
    {
        if (_pointMaterial != null) return;
        var shader = Shader.Find("TruPhysics/FuturisticPointCloud");
        if (shader != null)
        {
            _pointMaterial = new Material(shader) { name = "FuturisticPointCloud (runtime)" };
        }
        else
        {
            Debug.LogWarning("[PointCloudRenderer] 'TruPhysics/FuturisticPointCloud' shader not found. " +
                             "Assign a material in the inspector or add the shader to Always Included Shaders.");
        }
    }

    // Upload the latest cloud to the GPU buffer — only when new data has arrived.
    private void UploadIfDirty()
    {
        if (!_dataDirty) return;
        _dataDirty = false;

        lock (_swapLock)
        {
            int n = _readyCount;
            if (n == 0) { _renderCount = 0; return; }

            if (_positionBuffer == null || _positionCapacity < n)
            {
                _positionBuffer?.Release();
                _positionCapacity = Mathf.NextPowerOfTwo(n);
                _positionBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured,
                                                     _positionCapacity, 3 * sizeof(float));
            }

            _positionBuffer.SetData(_readyBuffer, 0, 0, n);
            _renderCount = n;
        }
    }

    private void Update()
    {
        _local2world = CloudToWorld();

        EnsureMaterial();
        UploadIfDirty();

        if (_renderCount > 0 && _pointMaterial != null && _positionBuffer != null)
        {
            _mpb ??= new MaterialPropertyBlock();
            _mpb.SetBuffer(s_positionsId, _positionBuffer);
            _mpb.SetMatrix(s_objectToWorldId, _local2world);
            _mpb.SetFloat(s_pointSizeId, Mathf.Max(_pointSize, 1e-4f));

            var rp = new RenderParams(_pointMaterial)
            {
                worldBounds = new Bounds(transform.position, Vector3.one * 1000f),
                matProps = _mpb,
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false
            };

            // 6 vertices per point (two triangles); the shader builds each quad from SV_VertexID.
            Graphics.RenderPrimitives(rp, MeshTopology.Triangles, _renderCount * 6);
        }
    }

    private void OnDisable()
    {
        ReleaseBuffer();
        // Force a re-upload (and buffer re-create) if/when this component is re-enabled.
        _dataDirty = true;
    }

    private void OnDestroy() => ReleaseBuffer();

    private void ReleaseBuffer()
    {
        _positionBuffer?.Release();
        _positionBuffer = null;
        _positionCapacity = 0;
        _renderCount = 0;
    }
}
