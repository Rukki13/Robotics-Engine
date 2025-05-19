using UnityEngine;

public static class GeometryUtility 
{
    public static Vector3 ClosestPointOnRayToRay(Ray ray1, Ray ray2) {
        Vector3 p1 = ray1.origin;
        Vector3 d1 = ray1.direction.normalized;

        Vector3 p2 = ray2.origin;
        Vector3 d2 = ray2.direction.normalized;

        Vector3 r = p1 - p2;
        float a = Vector3.Dot(d1, d1); // = 1, since normalized
        float e = Vector3.Dot(d2, d2); // = 1, since normalized
        float f = Vector3.Dot(d2, r);

        float b = Vector3.Dot(d1, d2);
        float c = Vector3.Dot(d1, r);

        float denominator = a * e - b * b;

        float s;

        if (Mathf.Abs(denominator) < 1e-6f) {
            // The rays are almost parallel
            s = 0f; // Closest point is the origin of ray1
        } else {
            s = (b * f - c * e) / denominator;

           
        }

        return p1 + d1 * s;
    }

    public static Vector3 RayPlaneIntersection(Vector3 planeOrigin, Vector3 planeNormal,  Ray ray) {
        var intersection = Vector3.zero;
        float denom = Vector3.Dot(planeNormal, ray.direction);

        if (Mathf.Abs(denom) > 1e-6f) // Avoid divide by zero
        {
            Vector3 diff = planeOrigin - ray.origin;
            float t = Vector3.Dot(diff, planeNormal) / denom;

            if (t >= 0f) {
                intersection = ray.origin + t * ray.direction;
            }
        }
        return intersection;
    }


    public static float LinePointDistance(Vector2 origin, Vector2 end, Vector2 point) {
        //Get heading
        Vector2 heading = (end - origin);
        float magnitudeMax = heading.magnitude;
        heading.Normalize();
        //Do projection from the point but clamp it
        Vector2 lhs = point - origin;
        float dotP = Vector2.Dot(lhs, heading);
        dotP = Mathf.Clamp(dotP, 0f, magnitudeMax);
        return (origin + heading * dotP - point).magnitude;
    }
}
