using System.Collections.Generic;
using UnityEngine;

public class ICP2D {

    public static (Vector2 accumulatedTranslation, float accumulatedRotation) Align(
    List<Vector2> source, List<Vector2> target, int maxIterations = 50, float tolerance = 0.0001f) {
      
        Vector2 accumulatedTranslation = Vector2.zero;
        float accumulatedRotation = 0f;

        for (int i = 0; i < maxIterations; i++) {
            // Find closest points
            List<Vector2> closestPoints = FindClosestPoints(source, target);

            // Compute transformation
            (Vector2 deltaTranslation, float deltaRotation) = ComputeTransformation(source, closestPoints);

            // Apply transformation to source points
            ApplyTransformation(source, deltaTranslation, deltaRotation);

            // Update the accumulated transformations
            accumulatedRotation += deltaRotation;
            accumulatedTranslation = RotatePoint(accumulatedTranslation, deltaRotation) + deltaTranslation;

            // Check convergence
            if (deltaTranslation.magnitude < tolerance && Mathf.Abs(deltaRotation) < tolerance) {
                break;
            }
        }

        return (accumulatedTranslation, accumulatedRotation);
    }
   //// Main ICP function
   //public static (Vector2 translation, float rotation, Matrix4x4 mat) Align(List<Vector2> source, List<Vector2> target, int maxIterations = 50, float tolerance = 0.001f) {
   //    //if (source.Count != target.Count) {
   //    //    Debug.LogError("Source and Target point clouds must have the same number of points.");
   //    //    return (Vector2.zero, 0f);
   //    //}
   //    Matrix4x4 resultTrans = Matrix4x4.identity;
   //    Vector2 translation = Vector2.zero;
   //    float rotation = 0f;
   //
   //    for (int i = 0; i < maxIterations; i++) {
   //        // Find closest points
   //        List<Vector2> closestPoints = FindClosestPoints(source, target);
   //
   //        // Compute transformation
   //        (Vector2 deltaTranslation, float deltaRotation) = ComputeTransformation(source, closestPoints);
   //
   //        // Apply transformation
   //        ApplyTransformation(source, deltaTranslation, deltaRotation);
   //
   //        // Accumulate transformations
   //        translation += deltaTranslation;
   //        rotation += deltaRotation;
   //        resultTrans = Matrix4x4.TRS(deltaTranslation.AsVector3(), Quaternion.Euler(0, deltaRotation * Mathf.Rad2Deg, 0), Vector3.one) * resultTrans;
   //        // Check convergence
   //        if (deltaTranslation.magnitude < tolerance && Mathf.Abs(deltaRotation) < tolerance) {
   //            break;
   //        }
   //    }
   //
   //    return (translation, rotation, resultTrans);
   //}

    private static List<Vector2> FindClosestPoints(List<Vector2> source, List<Vector2> target) {
        List<Vector2> closestPoints = new List<Vector2>();

        foreach (var point in source) {
            float minDistance = float.MaxValue;
            Vector2 closestPoint = Vector2.zero;

            foreach (var targetPoint in target) {
                float distance = Vector2.Distance(point, targetPoint);
                if (distance < minDistance) {
                    minDistance = distance;
                    closestPoint = targetPoint;
                }
            }
            Debug.DrawLine(point.AsVector3(), closestPoint.AsVector3(), new Color(1,1,1,0.1f));
            closestPoints.Add(closestPoint);
        }

        return closestPoints;
    }

    private static (Vector2 translation, float rotation) ComputeTransformation(List<Vector2> source, List<Vector2> closestPoints) {
        Vector2 centroidSource = ComputeCentroid(source);
        Vector2 centroidTarget = ComputeCentroid(closestPoints);

        float angle = ComputeRotation(source, closestPoints, centroidSource, centroidTarget);


        Vector2 translation = centroidTarget - RotatePoint(centroidSource, angle);
        //translation = Vector2.zero;
        //Vector2 normal = Vector2.zero;
        //Vector2 prev = source[0];
        //for (int i = 0; i < source.Count; i++) {
        //    normal = (prev - source[i]).normalized;
        //    var dir = (closestPoints[i] - source[i]);
        //    translation +=  dir;//(1 - Mathf.Abs(Vector2.Dot(dir.normalized, normal))) *
        //}
        //translation /= source.Count;
        return (translation, angle);
    }

    private static Vector2 ComputeCentroid(List<Vector2> points) {
        Vector2 centroid = Vector2.zero;
        foreach (var point in points) {
            centroid += point;
        }
        return centroid / points.Count;
    }

    private static float ComputeRotation(List<Vector2> source, List<Vector2> closestPoints, Vector2 centroidSource, Vector2 centroidTarget) {
        float numerator = 0f, denominator = 0f;

        for (int i = 0; i < source.Count; i++) {
            Vector2 sourceVector = source[i] - centroidSource;
            Vector2 targetVector = closestPoints[i] - centroidTarget;

            numerator += sourceVector.x * targetVector.y - sourceVector.y * targetVector.x;
            denominator += sourceVector.x * targetVector.x + sourceVector.y * targetVector.y;
        }

        return Mathf.Atan2(numerator, denominator);
    }

    private static void ApplyTransformation(List<Vector2> source, Vector2 translation, float rotation) {
        //var s = Matrix4x4.TRS(translation.AsVector3(), Quaternion.Euler(0, -rotation * Mathf.Rad2Deg, 0), Vector3.one);
        for (int i = 0; i < source.Count; i++) {

            //source[i] = s.MultiplyPoint(source[i].AsVector3()).AsVector2();

            source[i] = RotatePoint(source[i], rotation) + translation;
        }
    }

    private static Vector2 RotatePoint(Vector2 point, float angle) {
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        return new Vector2(
            cos * point.x - sin * point.y,
            sin * point.x + cos * point.y
        );
    }
}
