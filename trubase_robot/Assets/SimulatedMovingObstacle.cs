using UnityEngine;

public class SimulatedMovingObstacle : MonoBehaviour
{
    [Header("Movement Settings")]
    public float minSpeed = 1f;
    public float maxSpeed = 3f;

    public float directionChangeSpeed = 0.2f;
    public float speedChangeSpeed = 0.1f;

    [Header("Local Bounding Box (Relative to Parent)")]
    public Vector2 localBottomLeft = new Vector2(-5f, -5f);
    public Vector2 localTopRight = new Vector2(5f, 5f);

    private float noiseTimeX;
    private float noiseTimeZ;
    private Vector3 velocity;

    void Start() {
        noiseTimeX = Random.Range(0f, 100f);
        noiseTimeZ = Random.Range(0f, 100f);
    }

    void Update() {
        // Generate smooth direction using Perlin noise
        noiseTimeX += Time.deltaTime * directionChangeSpeed;
        noiseTimeZ += Time.deltaTime * directionChangeSpeed;

        float angle = Mathf.Atan2(
            Mathf.PerlinNoise(noiseTimeZ, 0f) - 0.5f,
            Mathf.PerlinNoise(noiseTimeX, 0f) - 0.5f
        );

        Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
        float speed = Mathf.Lerp(minSpeed, maxSpeed, Mathf.PerlinNoise(Time.time * speedChangeSpeed, 0f));
        velocity = direction * speed;

        // Move using localPosition
        Vector3 localPos = transform.localPosition;
        localPos += velocity * Time.deltaTime;

        // Clamp local XZ position to bounding box
        localPos.x = Mathf.Clamp(localPos.x, Mathf.Min(localBottomLeft.x, localTopRight.x), Mathf.Max(localBottomLeft.x, localTopRight.x));
        localPos.z = Mathf.Clamp(localPos.z, Mathf.Min(localBottomLeft.y, localTopRight.y), Mathf.Max(localBottomLeft.y, localTopRight.y));

        transform.localPosition = localPos;
        transform.rotation = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.z));
    }

    void OnDrawGizmosSelected() {
        if (transform.parent == null) return;

        // Draw bounding box in local space, transformed to world space
        Vector3 localCenter = new Vector3(
            (localBottomLeft.x + localTopRight.x) / 2f,
            0f,
            (localBottomLeft.y + localTopRight.y) / 2f
        );
        Vector3 size = new Vector3(
            Mathf.Abs(localTopRight.x - localBottomLeft.x),
            0.1f,
            Mathf.Abs(localTopRight.y - localBottomLeft.y)
        );

        Gizmos.color = Color.magenta;
        Gizmos.matrix = transform.parent.localToWorldMatrix;
        Gizmos.DrawWireCube(localCenter, size);
    }

}
