using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Single;
using MathNet.Numerics.Statistics;
using static UnityEngine.Networking.UnityWebRequest;
using System.Net.Sockets;
using System.Drawing;
using System.IO;
using UnityEditor;
using Navigation;


public static class ItterativeClosestPoint {
    [Serializable]
    public class QueryStructure {
        [NonSerialized]
        public Vector2Int[] ranges;
        [NonSerialized]
        public Vector3[] points;
        public int[] _ranges;
        public float[] _points;

        public Vector3 offset;
        public Vector3 dimensions;
        public Vector3Int gridSize;
        public float voxelSize;
        public Vector3 centroid;
        public ComputeBuffer pointsBuffer;
        public ComputeBuffer rangesBuffer;
        public void GenerateBuffers() {
            pointsBuffer = new ComputeBuffer(points.Length, sizeof(float) * 3);
            pointsBuffer.SetData(points);
            rangesBuffer = new ComputeBuffer(ranges.Length, sizeof(int) * 2);
            rangesBuffer.SetData(ranges);
        }
        public void DisposeBuffers() {
            pointsBuffer.Dispose();
            pointsBuffer = null;
            rangesBuffer.Dispose();
            rangesBuffer = null;
        }

        public  QueryStructure (Vector3[] points, Bounds bounds, float voxelSize) {

            this.voxelSize = voxelSize;
            offset = bounds.min;
            offset -= Vector3.one * voxelSize;
            gridSize = new Vector3Int(Mathf.CeilToInt((bounds.max.x - bounds.min.x) / voxelSize),
                                             Mathf.CeilToInt((bounds.max.y - bounds.min.y) / voxelSize),
                                             Mathf.CeilToInt((bounds.max.z - bounds.min.z) / voxelSize));
            gridSize = new Vector3Int(Mathf.Max(1, gridSize.x), Mathf.Max(1, gridSize.y), Mathf.Max(1, gridSize.z));
            gridSize += Vector3Int.one * 2;

            dimensions = voxelSize * (Vector3)gridSize;
            //Debug.Log("gridSize " + gridSize);
            //Debug.Log("Count " + (gridSize.x * gridSize.y * gridSize.z));

            ranges = new Vector2Int[gridSize.x * gridSize.y * gridSize.z];
            List<Vector3>[] grid = Enumerable.Repeat(0, gridSize.x * gridSize.y * gridSize.z).Select(val => new List<Vector3>()).ToArray();
            for (int i = 0; i < points.Length; i++) {
                Vector3Int bucket = Vector3Int.FloorToInt((points[i] - offset) / voxelSize);
                grid[bucket.x + bucket.y * gridSize.x + bucket.z * gridSize.x * gridSize.y].Add(points[i]);
            }
            int maxBucketSize = 0;
            List<Vector3> pointsSorted = new List<Vector3>();
            for (int x = 0; x < gridSize.x; x++) {
                for (int y = 0; y < gridSize.y; y++) {
                    for (int z = 0; z < gridSize.z; z++) {
                        int start = pointsSorted.Count;
                        var bucketPoints = grid[x + y * gridSize.x + z * gridSize.x * gridSize.y];
                        maxBucketSize = Mathf.Max(bucketPoints.Count, maxBucketSize);
                        pointsSorted.AddRange(bucketPoints);
                        int end = pointsSorted.Count - 1;

                        ranges[x + y * gridSize.x + z * gridSize.x * gridSize.y] = new Vector2Int(start, end);
                    }
                }
            }
            //Debug.Log("Max Bucket size " + maxBucketSize);
            this.points = pointsSorted.ToArray();

            bool hasEmptyVoxels = true;
            for (int i = 0; i < 100 && hasEmptyVoxels; i++) {
                hasEmptyVoxels = false;
                List<Vector3Int> newRanges = new List<Vector3Int>();
                for (int x = 0; x < gridSize.x; x++) {
                    for (int y = 0; y < gridSize.y; y++) {
                        for (int z = 0; z < gridSize.z; z++) {
                            int gridIndex = x + y * gridSize.x + z * gridSize.x * gridSize.y;
                            Vector2Int range = ranges[gridIndex];
                            if (range.y - range.x <= 0) {
                                Vector3 refPoint = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * voxelSize + offset;
                                hasEmptyVoxels = true;
                                float minDist = float.MaxValue;
                                Vector2Int rangeMin = new Vector2Int();
                                for (int x1 = -1; x1 < 2; x1++) {
                                    int xc = Mathf.Clamp(x + x1, 0, gridSize.x - 1);
                                    for (int y1 = -1; y1 < 2; y1++) {
                                        int yc = Mathf.Clamp(y + y1, 0, gridSize.y - 1);
                                        for (int z1 = -1; z1 < 2; z1++) {
                                            int zc = Mathf.Clamp(z + z1, 0, gridSize.z - 1);
                                            int gridIndexc = xc + yc * gridSize.x + zc * gridSize.x * gridSize.y;
                                            Vector2Int rangeC = ranges[gridIndexc];
                                            if (rangeC.y - rangeC.x > 0) {
                                                float currDist = (points.Skip(rangeC.x).Take(rangeC.y - rangeC.x).Select(val => (val - refPoint).magnitude).Min());
                                                if (currDist < minDist) {
                                                    minDist = currDist;
                                                    rangeMin = rangeC;
                                                }
                                            }
                                        }
                                    }
                                }

                                if (minDist != float.MaxValue) {
                                    newRanges.Add(new Vector3Int(rangeMin.x, rangeMin.y, gridIndex));
                                }
                            }
                        }
                    }
                }
                for (int j = 0; j < newRanges.Count; j++) {
                    ranges[(int)newRanges[j].z] = (Vector2Int)newRanges[j];
                }
            }

            centroid = ComputeCentroid(points);
        }


        public List<Vector3> Query(Vector3 point) {


            Vector3Int bucket = Vector3Int.FloorToInt(((point - offset) / voxelSize) - new Vector3(0.5f, 0.5f, 0.5f));
            List<Vector3> resultPoints = new List<Vector3>();

            for (int x = 0; x < 2; x++) {
                for (int y = 0; y < 2; y++) {
                    for (int z = 0; z < 2; z++) {

                        Vector3Int currentBucket = bucket + new Vector3Int(x, y, z);

                        if (currentBucket.x > gridSize.x - 2) { currentBucket.x = gridSize.x - 2; }
                        if (currentBucket.y > gridSize.y - 2) { currentBucket.y = gridSize.y - 2; }
                        if (currentBucket.z > gridSize.z - 2) { currentBucket.z = gridSize.z - 2; }
                        if (currentBucket.x < 0) { currentBucket.x = 0; }
                        if (currentBucket.y < 0) { currentBucket.y = 0; }
                        if (currentBucket.z < 0) { currentBucket.z = 0; }

                        int gridIndex = currentBucket.x + currentBucket.y * gridSize.x + currentBucket.z * gridSize.x * gridSize.y;



                        Vector2Int range = ranges[gridIndex];

                        for (int i = range.x; i <= range.y; i++) {
                            resultPoints.Add(points[i]);
                        }
                    }
                }
            }
            return resultPoints;
        }

        public Vector3 QueryClosest(Vector3 point, out float minDistance) {


            Vector3Int bucket = Vector3Int.FloorToInt(((point - offset) / voxelSize) - new Vector3(0.5f, 0.5f, 0.5f));
            Vector3 resultPoint = new Vector3();
             minDistance = float.MaxValue;

            for (int x = 0; x < 2; x++) {
                for (int y = 0; y < 2; y++) {
                    for (int z = 0; z < 2; z++) {

                        Vector3Int currentBucket = bucket + new Vector3Int(x, y, z);

                        if (currentBucket.x > gridSize.x - 2) { currentBucket.x = gridSize.x - 2; }
                        if (currentBucket.y > gridSize.y - 2) { currentBucket.y = gridSize.y - 2; }
                        if (currentBucket.z > gridSize.z - 2) { currentBucket.z = gridSize.z - 2; }
                        if (currentBucket.x < 0) { currentBucket.x = 0; }
                        if (currentBucket.y < 0) { currentBucket.y = 0; }
                        if (currentBucket.z < 0) { currentBucket.z = 0; }

                        int gridIndex = currentBucket.x + currentBucket.y * gridSize.x + currentBucket.z * gridSize.x * gridSize.y;


                        Vector2Int range = ranges[gridIndex];

                        for (int i = range.x; i <= range.y; i++) {
                            Vector3 currentPoint = points[i];

                            float distance = (currentPoint - point).magnitude;

                            if (distance < minDistance) {
                                minDistance = distance;
                                resultPoint = currentPoint;
                            }
                        }
                    }
                }
            }
            return resultPoint;
        }

        public void Save(string path) {
            _ranges = ranges.SelectMany(val => new int[] { val.x, val.y }).ToArray();
            _points = points.SelectMany(val => new float[] { val.x, val.y, val.z }).ToArray();
            using (Stream stream = File.Open(path, FileMode.Create)) {
                var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
                binaryFormatter.Serialize(stream, this);
                stream.Close();
            }
        }

        public static QueryStructure Load(string path) {
            using (Stream stream = File.Open(path, FileMode.Open)) {
                var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();

                var result = (QueryStructure)binaryFormatter.Deserialize(stream);
                result.ranges = new Vector2Int[result._ranges.Length / 2];
                result.points = new Vector3[result._points.Length / 3];

                for (int i = 0; i < result.ranges.Length; i++) {
                    result.ranges[i] = new Vector2Int(result._ranges[i * 2], result._ranges[i * 2 + 1]);
                }

                for (int i = 0; i < result.points.Length; i++) {
                    result.points[i] = new Vector3(result._points[i * 3], result._points[i * 3 + 1], result._points[i * 3 + 2]);
                }

                return result;
            }
        }
    }
    //public static QueryStructure GenerateQueryStructure(Vector3[] points, Bounds bounds, float voxelSize) {
    //    QueryStructure result = new QueryStructure();
    //
    //    result.offset = bounds.min;
    //    result.gridSize = new Vector3Int(Mathf.CeilToInt((bounds.max.x - bounds.min.x) / voxelSize),
    //                                     Mathf.CeilToInt((bounds.max.y - bounds.min.y) / voxelSize),
    //                                     Mathf.CeilToInt((bounds.max.z - bounds.min.z) / voxelSize));
    //    result.voxelSize = voxelSize;
    //    result.dimensions = voxelSize * (Vector3)result.gridSize;
    //    Debug.Log("gridSize " + result.gridSize);
    //    Debug.Log("Count " + (result.gridSize.x * result.gridSize.y * result.gridSize.z));
    //
    //    result.ranges = new Vector2Int[result.gridSize.x * result.gridSize.y * result.gridSize.z];
    //    List<Vector3>[] grid = Enumerable.Repeat(0, result.gridSize.x * result.gridSize.y * result.gridSize.z).Select(val => new List<Vector3>()).ToArray();
    //    for (int i = 0; i < points.Length; i++) {
    //        Vector3Int bucket = Vector3Int.FloorToInt((points[i] - result.offset) / voxelSize);
    //        grid[bucket.x + bucket.y * result.gridSize.x + bucket.z * result.gridSize.x * result.gridSize.y].Add(points[i]);
    //    }
    //    int maxBucketSize = 0;
    //    List<Vector3> pointsSorted = new List<Vector3>();
    //    for (int x = 0; x < result.gridSize.x; x++) {
    //        for (int y = 0; y < result.gridSize.y; y++) {
    //            for (int z = 0; z < result.gridSize.z; z++) {
    //                int start = pointsSorted.Count;
    //                var bucketPoints = grid[x + y * result.gridSize.x + z * result.gridSize.x * result.gridSize.y];
    //                maxBucketSize = Mathf.Max(bucketPoints.Count, maxBucketSize);
    //                pointsSorted.AddRange(bucketPoints);
    //                int end = pointsSorted.Count - 1;
    //
    //                result.ranges[x + y * result.gridSize.x + z * result.gridSize.x * result.gridSize.y] = new Vector2Int(start, end);
    //            }
    //        }
    //    }
    //    Debug.Log("Max Bucket size " + maxBucketSize);
    //    result.points = pointsSorted.ToArray();
    //
    //    bool hasEmptyVoxels = true;
    //    for (int i = 0; i < 100 && hasEmptyVoxels; i++) {
    //        hasEmptyVoxels = false;
    //        List<Vector3Int> newRanges = new List<Vector3Int>();
    //        for (int x = 0; x < result.gridSize.x; x++) {
    //            for (int y = 0; y < result.gridSize.y; y++) {
    //                for (int z = 0; z < result.gridSize.z; z++) {
    //                    int gridIndex = x + y * result.gridSize.x + z * result.gridSize.x * result.gridSize.y;
    //                    Vector2Int range = result.ranges[gridIndex];
    //                    if (range.y - range.x <= 0) {
    //                        Vector3 refPoint = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * result.voxelSize + result.offset;
    //                        hasEmptyVoxels = true;
    //                        float minDist = float.MaxValue;
    //                        Vector2Int rangeMin = new Vector2Int();
    //                        for (int x1 = -1; x1 < 2; x1++) {
    //                            int xc = Mathf.Clamp(x + x1, 0, result.gridSize.x - 1);
    //                            for (int y1 = -1; y1 < 2; y1++) {
    //                                int yc = Mathf.Clamp(y + y1, 0, result.gridSize.y - 1);
    //                                for (int z1 = -1; z1 < 2; z1++) {
    //                                    int zc = Mathf.Clamp(z + z1, 0, result.gridSize.z - 1);
    //                                    int gridIndexc = xc + yc * result.gridSize.x + zc * result.gridSize.x * result.gridSize.y;
    //                                    Vector2Int rangeC = result.ranges[gridIndexc];
    //                                    if (rangeC.y - rangeC.x > 0) {
    //                                        float currDist = (points.Skip(rangeC.x).Take(rangeC.y - rangeC.x).Select(val => (val - refPoint).magnitude).Min());
    //                                        if (currDist < minDist) {
    //                                            minDist = currDist;
    //                                            rangeMin = rangeC;
    //                                        }
    //                                    }
    //                                }
    //                            }
    //                        }
    //
    //                        if (minDist != float.MaxValue) {
    //                            newRanges.Add(new Vector3Int(rangeMin.x, rangeMin.y, gridIndex));
    //                        }
    //                    }
    //                }
    //            }
    //            EditorUtility.DisplayProgressBar("Simple Progress Bar ", "Doing some work..." + i + "/100", (x / (float)result.gridSize.x) * 100);
    //        }
    //        for (int j = 0; j < newRanges.Count; j++) {
    //            result.ranges[(int)newRanges[j].z] = (Vector2Int)newRanges[j];
    //        }
    //    }
    //    EditorUtility.ClearProgressBar();
    //
    //    result.centroid = ComputeCentroid(result.points);
    //
    //    return result;
    //}


    public static System.Numerics.Matrix4x4 ToNumericsMatrix4x4(UnityEngine.Matrix4x4 unityMatrix) {
        // Unity (column-major) to System.Numerics (row-major)
        return new System.Numerics.Matrix4x4(
            unityMatrix.m00, unityMatrix.m10, unityMatrix.m20, unityMatrix.m30,
            unityMatrix.m01, unityMatrix.m11, unityMatrix.m21, unityMatrix.m31,
            unityMatrix.m02, unityMatrix.m12, unityMatrix.m22, unityMatrix.m32,
            unityMatrix.m03, unityMatrix.m13, unityMatrix.m23, unityMatrix.m33
        );
    }

    public static UnityEngine.Matrix4x4 ToUnityMatrix4x4(System.Numerics.Matrix4x4 numericsMatrix) {
        // System.Numerics (row-major) to Unity (column-major)
        return new UnityEngine.Matrix4x4 {
            m00 = numericsMatrix.M11, m10 = numericsMatrix.M12, m20 = numericsMatrix.M13, m30 = numericsMatrix.M14,
            m01 = numericsMatrix.M21, m11 = numericsMatrix.M22, m21 = numericsMatrix.M23, m31 = numericsMatrix.M24,
            m02 = numericsMatrix.M31, m12 = numericsMatrix.M32, m22 = numericsMatrix.M33, m32 = numericsMatrix.M34,
            m03 = numericsMatrix.M41, m13 = numericsMatrix.M42, m23 = numericsMatrix.M43, m33 = numericsMatrix.M44
        };
    }



    public static Matrix4x4 Align(Vector3[] source, QueryStructure target, Matrix4x4 initialTransform, out float fitness, int maxIterations = 50, float maxCorrespondance = float.MaxValue, float tolerance = 1e-6f) {


        Matrix4x4 cumulativeTransform = initialTransform;
        fitness = float.MaxValue;
        for (int iter = 0; iter < maxIterations; iter++) {
            // Step 0: Transform points
            Vector3[] currentSource = new Vector3[source.Length];
            // Step 7: Apply transformation
            for (int i = 0; i < currentSource.Length; i++) {
                //currentSource[i] = System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
                currentSource[i] = cumulativeTransform.MultiplyPoint(source[i]);// System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
            }


          

            // Step 1: Find closest points
            Vector3[] closestPoints = FindClosestPoints(currentSource, target, out fitness);


            // Step 2: Compute centroids
            Vector3 sourceCentroid = ComputeCentroid(currentSource);
            Vector3 targetCentroid = target.centroid;// ComputeCentroid(closestPoints);

            // Step 3: Compute cross-covariance matrix
            Matrix4x4 covariance = ComputeCovariance(currentSource, closestPoints, sourceCentroid, targetCentroid);

            // Step 4: Compute rotation using SVD
            Matrix4x4 rotation = ToUnityMatrix4x4(ComputeOptimalRotation(ToNumericsMatrix4x4(covariance)));

            // Step 5: Compute translation
            //System.Numerics.Vector3 translation = targetCentroid.ToSystemGeneric() - System.Numerics.Vector3.Transform(sourceCentroid.ToSystemGeneric(), rotation);
            //Vector3 translation =  rotation.MultiplyPoint(sourceCentroid);// System.Numerics.Vector3.Transform(sourceCentroid.ToSystemGeneric(), rotation);

            Vector3 translation = ComputeTranslation(currentSource, closestPoints);
            // Step 6: Create transformation matrix
            //System.Numerics.Matrix4x4 transform = rotation;
            //transform.Translation = translation;
            Matrix4x4 transform = Matrix4x4.TRS(translation, rotation.rotation, Vector3.one);

            

            // Accumulate transformation
            cumulativeTransform = transform * cumulativeTransform;



            // Check for convergence
            if (transform.GetPosition().magnitude < tolerance)
                break;
        }

#if UNITY_EDITOR
        {
            Vector3[] currentSource = new Vector3[source.Length];
            // Step 7: Apply transformation
            for (int i = 0; i < currentSource.Length; i++) {
                //currentSource[i] = System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
                currentSource[i] = cumulativeTransform.MultiplyPoint(source[i]);// System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
            }
            Vector3[] closestPoints = FindClosestPoints(currentSource, target, out fitness);

            for (int i = 0; i < currentSource.Length; i++) {
                Debug.DrawLine(currentSource[i], closestPoints[i], UnityEngine.Color.white);
            }
        }
#endif


        return cumulativeTransform;
    }

    //public Vector3 MultiplyPoint(double[,] matrix, Vector3 point) {
    //    Vector3 result = default(Vector3);
    //    result.x = m00 * point.x + m01 * point.y + m02 * point.z + m03;
    //    result.y = m10 * point.x + m11 * point.y + m12 * point.z + m13;
    //    result.z = m20 * point.x + m21 * point.y + m22 * point.z + m23;
    //    float num = m30 * point.x + m31 * point.y + m32 * point.z + m33;
    //    num = 1f / num;
    //    result.x *= num;
    //    result.y *= num;
    //    result.z *= num;
    //    return result;
    //}
    public static Vector3[] FindClosestPoints(Vector3[] source, QueryStructure target, out float fitness, float maxCorrespondance = float.MaxValue) {
        Vector3[] closestPoints = new Vector3[source.Length].Select(val => new Vector3(float.NaN, float.NaN, float.NaN)).ToArray();
        fitness = 0;
        for (int i = 0; i < source.Length; i++) {

            closestPoints[i] = target.QueryClosest(source[i], out float currentDist);
            fitness += currentDist;

        }
        
        fitness /= source.Length;
        return closestPoints;
    }
    public static Vector3 ComputeTranslation(Vector3[] source, Vector3[] target) {
        Vector3 sum = Vector3.zero;
        int c = 0;
        for (int i = 0; i < source.Length; i++) {
            Vector3 sourceVec = source[i];
            Vector3 targetVec = target[i];
            if (float.IsNaN(targetVec.x)) {
                continue;
            }
            c++;
            sum += (targetVec - sourceVec);


        }
        return sum / c;
    }
    private static Vector3 ComputeCentroid(Vector3[] points) {
        Vector3 sum = Vector3.zero;
        foreach (var point in points) {
            sum += point;
        }
        return sum / points.Length;
    }
    private static UnityEngine.Matrix4x4 ComputeCovariance(Vector3[] source, Vector3[] target, Vector3 sourceCentroid, Vector3 targetCentroid) {
        UnityEngine.Matrix4x4 covariance = new UnityEngine.Matrix4x4();

        double[,] matrix = new double[4, 4];
        for (int i = 0; i < source.Length; i++) {
            Vector3 sourceVec = source[i] - sourceCentroid;
            Vector3 targetVec = target[i] - targetCentroid;
            if (float.IsNaN(target[i].x)) {
                continue;
            }
            // Unity uses m[column][row] format, so we need to swap the indices
            covariance.m00 += sourceVec.x * targetVec.x;  // [0,0]
            covariance.m01 += sourceVec.y * targetVec.x;  // [0,1]
            covariance.m02 += sourceVec.z * targetVec.x;  // [0,2]

            covariance.m10 += sourceVec.x * targetVec.y;  // [1,0]
            covariance.m11 += sourceVec.y * targetVec.y;  // [1,1]
            covariance.m12 += sourceVec.z * targetVec.y;  // [1,2]

            covariance.m20 += sourceVec.x * targetVec.z;  // [2,0]
            covariance.m21 += sourceVec.y * targetVec.z;  // [2,1]
            covariance.m22 += sourceVec.z * targetVec.z;  // [2,2]

            //matrix[0,0] += sourceVec.x * targetVec.x;  // [0,0]
            //matrix[0,1] += sourceVec.y * targetVec.x;  // [0,1]
            //matrix[0,2] += sourceVec.z * targetVec.x;  // [0,2]
            //matrix[1,0] += sourceVec.x * targetVec.y;  // [1,0]
            //matrix[1,1] += sourceVec.y * targetVec.y;  // [1,1]
            //matrix[1,2] += sourceVec.z * targetVec.y;  // [1,2]
            //matrix[2,0] += sourceVec.x * targetVec.z;  // [2,0]
            //matrix[2,1] += sourceVec.y * targetVec.z;  // [2,1]
            //matrix[2,2] += sourceVec.z * targetVec.z;  // [2,2]
        }

        //covariance.m00 = (float)matrix[0,0];
        //covariance.m01 = (float)matrix[0,1];
        //covariance.m02 = (float)matrix[0,2];
        //covariance.m10 = (float)matrix[1,0];
        //covariance.m11 = (float)matrix[1,1];
        //covariance.m12 = (float)matrix[1,2];
        //covariance.m20 = (float)matrix[2,0];
        //covariance.m21 = (float)matrix[2,1];
        //covariance.m22 = (float)matrix[2, 2];

        // Set the remaining elements to their identity values
        covariance.m03 = 0f;
        covariance.m13 = 0f;
        covariance.m23 = 0f;
        covariance.m30 = 0f;
        covariance.m31 = 0f;
        covariance.m32 = 0f;
        covariance.m33 = 1f;

        Debug.Log(covariance);
        return covariance;
    }
    //private static System.Numerics.Matrix4x4 ComputeCovariance(Vector3[] source, Vector3[] target, Vector3 sourceCentroid, Vector3 targetCentroid) {
    //    System.Numerics.Matrix4x4 covariance = new System.Numerics.Matrix4x4();
    //    for (int i = 0; i < source.Length; i++) {
    //        Vector3 sourceVec = source[i] - sourceCentroid;
    //        Vector3 targetVec = target[i] - targetCentroid;
    //
    //        covariance.M11 += sourceVec.x * targetVec.x;
    //        covariance.M12 += sourceVec.x * targetVec.y;
    //        covariance.M13 += sourceVec.x * targetVec.z;
    //
    //        covariance.M21 += sourceVec.y * targetVec.x;
    //        covariance.M22 += sourceVec.y * targetVec.y;
    //        covariance.M23 += sourceVec.y * targetVec.z;
    //
    //        covariance.M31 += sourceVec.z * targetVec.x;
    //        covariance.M32 += sourceVec.z * targetVec.y;
    //        covariance.M33 += sourceVec.z * targetVec.z;
    //    }
    //    return covariance;
    //}
    //private static UnityEngine.Matrix4x4 ComputeCovariance(Vector3[] source, Vector3[] target, Vector3 sourceCentroid, Vector3 targetCentroid) {
    //    UnityEngine.Matrix4x4 covariance = new UnityEngine.Matrix4x4();
    //    for (int i = 0; i < source.Length; i++) {
    //        Vector3 sourceVec = source[i] - sourceCentroid;
    //        Vector3 targetVec = target[i] - targetCentroid;
    //
    //        covariance.m00 += sourceVec.x * targetVec.x;
    //        covariance.m01 += sourceVec.x * targetVec.y;
    //        covariance.m02 += sourceVec.x * targetVec.z;
    //
    //        covariance.m10 += sourceVec.y * targetVec.x;
    //        covariance.m11 += sourceVec.y * targetVec.y;
    //        covariance.m12 += sourceVec.y * targetVec.z;
    //
    //        covariance.m20 += sourceVec.z * targetVec.x;
    //        covariance.m21 += sourceVec.z * targetVec.y;
    //        covariance.m22 += sourceVec.z * targetVec.z;
    //    }
    //    return covariance;
    //}

    public static System.Numerics.Matrix4x4 ComputeOptimalRotation(System.Numerics.Matrix4x4 covariance) {
        // Convert the covariance matrix to Math.NET Numerics' Matrix format
        var covMatrix = DenseMatrix.OfArray(new float[,]
        {
        { covariance.M11, covariance.M12, covariance.M13 },
        { covariance.M21, covariance.M22, covariance.M23 },
        { covariance.M31, covariance.M32, covariance.M33 }
        });

        // Perform Singular Value Decomposition (SVD)
        var svd = covMatrix.Svd();

        // U: Left singular vectors
        var U = svd.U;

        // Vt: Right singular vectors (transpose of V)
        var Vt = svd.VT;

        // Compute the optimal rotation matrix: R = U * Vt
        var R = U * Vt;

        // Ensure that the determinant of R is positive (to avoid reflections)
        if (R.Determinant() < 0) {
            // If determinant is negative, flip the last column of U
            U.SetColumn(U.ColumnCount - 1, U.Column(U.ColumnCount - 1) * -1);
            R = U * Vt;
        }

        // Convert back to Matrix4x4 format
        return new System.Numerics.Matrix4x4(
            R[0, 0], R[0, 1], R[0, 2], 0,
            R[1, 0], R[1, 1], R[1, 2], 0,
            R[2, 0], R[2, 1], R[2, 2], 0,
            0, 0, 0, 1
        );
    }

}
