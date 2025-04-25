using Python.Runtime;
using System.Collections;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.IO;

using UnityEngine;
using static Python.Runtime.Py;
using System;
using Unity.Collections;
using UnityEngine.Rendering;
namespace PYnvoke {
    public class PointCloud {
        public string varname = "pcd_" + System.Guid.NewGuid().ToString().Replace("-", "_");


        static PyModule scope;
        static GILState gil;
        static PointCloud() {

        }

        public static void Initialize() {
            Runtime.PythonDLL = "C:/Users/baeum/AppData/Local/Programs/Python/Python39/python39.dll";
            PythonEngine.Initialize();
            PythonEngine.BeginAllowThreads();

            gil = Py.GIL();
            scope = Py.CreateScope();
            scope.Exec(@"
import struct
import open3d as o3d
import numpy as np 
import mmap
import os

MEMORY_MAPPED_FILE_NAME = ""VectorData""
BUFFER_SIZE = 1024 * 1024 *  100 # Adjust the buffer size as needed

def send_vector_array_to_file(vectors):
    # Ensure the file exists and is empty (truncate if it exists)
    with open(MEMORY_MAPPED_FILE_NAME, ""wb"") as file:
        file.truncate(BUFFER_SIZE)  # Ensure sufficient space for the data

    # Now memory-map the file for writing
    with open(MEMORY_MAPPED_FILE_NAME, ""r+b"") as file:  # Open file in read-write mode
        with mmap.mmap(file.fileno(), BUFFER_SIZE, access=mmap.ACCESS_WRITE) as mm:
            mm.write(struct.pack(""i"", len(vectors)))  # Store the vector count
            mm[4:4 + vectors.nbytes] = vectors.tobytes()

def read_vector_array_from_file():
    vector_dtype = np.dtype([(""X"", np.float32), (""Y"", np.float32), (""Z"", np.float32)])
    with open(MEMORY_MAPPED_FILE_NAME, ""rb"") as file:
        with mmap.mmap(file.fileno(), BUFFER_SIZE, access=mmap.ACCESS_READ) as mm:
            length = struct.unpack(""i"", mm.read(4))[0]  # Read the number of vectors
            vectors = np.frombuffer(mm[4:], dtype=vector_dtype, count=length)
            return vectors
");
        }
        public PointCloud() {
            scope.Exec($"{varname} = o3d.t.geometry.PointCloud()");
        }

        public Vector3[] GetPoints() {
            //pcd.points = o3d.utility.Vector3dVector(points)
            scope.Exec($"send_vector_array_to_file(np.asarray({varname}.points,dtype=np.float32))");
            return MemoryMappedVectorTransfer.ReadVectorArrayFromFile();
        }
        public void GetPoints(Mesh m) {
            //pcd.points = o3d.utility.Vector3dVector(points)
            scope.Exec($"send_vector_array_to_file(np.asarray({varname}.points,dtype=np.float32))");
            MemoryMappedVectorTransfer.ReadVectorArrayFromFileAndSetToMesh(m);
        }

        public void LoadFromFile(string filename) {
            scope.Exec($"{varname} = o3d.io.read_point_cloud(\"{filename}\")");
        }

        public void SetPoints(Vector3[] points) {

        }
    }




    public class MemoryMappedVectorTransfer {
        private const string MemoryMappedFileName = "VectorData";
        private const int BufferSize = 1024 * 1024 * 100; // 10 MB

        public static void SendVectorArrayToFile(Vector3[] vectors) {
            using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
                MemoryMappedFileName, FileMode.Create, MemoryMappedFileName, BufferSize)) {
                using (var stream = memoryMappedFile.CreateViewStream())
                using (var binaryWriter = new BinaryWriter(stream)) {
                    binaryWriter.Write(vectors.Length);
                    foreach (var vector in vectors) {
                        binaryWriter.Write(vector.x);
                        binaryWriter.Write(vector.y);
                        binaryWriter.Write(vector.z);
                    }
                }
            }
        }

        //public static Vector3[] ReadVectorArrayFromFile() {
        //    using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
        //        MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
        //        using (var stream = memoryMappedFile.CreateViewStream())
        //        using (var binaryReader = new BinaryReader(stream)) {
        //            var length = binaryReader.ReadInt32();
        //            var vectors = new Vector3[length];
        //            for (int i = 0; i < length; i++) {
        //                vectors[i] = new Vector3(
        //                    binaryReader.ReadSingle(),
        //                    binaryReader.ReadSingle(),
        //                    binaryReader.ReadSingle());
        //            }
        //            return vectors;
        //        }
        //    }
        //}

        //public static Vector3[] ReadVectorArrayFromFile() {
        //    using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
        //        MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
        //        using (var stream = memoryMappedFile.CreateViewStream())
        //        using (var binaryReader = new BinaryReader(stream)) {
        //            int length = binaryReader.ReadInt32();
        //            // Directly read the float data in a flat array to minimize allocations.
        //            float[] rawData = new float[length * 3];  // 3 floats per Vector3
        //            for (int i = 0; i < rawData.Length; i++) {
        //                rawData[i] = binaryReader.ReadSingle();
        //            }
        //
        //            // Convert the flat float array into a Vector3 array.
        //            Vector3[] vectors = new Vector3[length];
        //            for (int i = 0; i < length; i++) {
        //                vectors[i] = new Vector3(rawData[i * 3], rawData[i * 3 + 1], rawData[i * 3 + 2]);
        //            }
        //
        //            return vectors;
        //        }
        //    }
        //}

        //public static Vector3[] ReadVectorArrayFromFile() {
        //    using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
        //        MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
        //        using (var stream = memoryMappedFile.CreateViewStream()) {
        //            // Read the length (number of vectors) from the beginning of the file
        //            byte[] lengthBytes = new byte[4];
        //            stream.Read(lengthBytes, 0, 4);
        //            int length = BitConverter.ToInt32(lengthBytes, 0);
        //
        //            // Create a byte buffer to hold the raw data for vectors (3 floats per vector)
        //            byte[] rawData = new byte[length * 3 * sizeof(float)];
        //            stream.Read(rawData, 0, rawData.Length);
        //
        //            // Create a span over the raw byte data for faster memory access
        //            Span<byte> span = new Span<byte>(rawData);
        //            Vector3[] vectors = new Vector3[length];
        //
        //            // Convert the raw byte data to Vector3 structures
        //            for (int i = 0; i < length; i++) {
        //                float x = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float), sizeof(float)));
        //                float y = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float) + sizeof(float), sizeof(float)));
        //                float z = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float) + 2 * sizeof(float), sizeof(float)));
        //                vectors[i] = new Vector3(x, y, z);
        //            }
        //
        //            return vectors;
        //        }
        //    }
        //}
        public static unsafe Vector3[] ReadVectorArrayFromFile() {
            using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
                MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
                using (var stream = memoryMappedFile.CreateViewStream()) {
                    // Read the length (number of vectors) from the beginning of the file
                    byte[] lengthBytes = new byte[4];
                    stream.Read(lengthBytes, 0, 4);
                    int length = BitConverter.ToInt32(lengthBytes, 0);

                    // Create a byte buffer to hold the raw data for vectors (3 floats per vector)
                    byte[] rawData = new byte[length * 3 * sizeof(float)];
                    stream.Read(rawData, 0, rawData.Length);

                    // Pin the rawData to prevent the garbage collector from moving it during unsafe operations
                    fixed (byte* rawPtr = rawData) {
                        // Create a Vector3 array to store the results
                        Vector3[] vectors = new Vector3[length];

                        // Use pointers to directly access the memory and convert it to Vector3
                        float* ptr = (float*)rawPtr;
                        for (int i = 0; i < length; i++) {
                            // Directly load 3 consecutive floats and assign to Vector3
                            vectors[i] = new Vector3(ptr[i * 3], ptr[i * 3 + 1], ptr[i * 3 + 2]);
                        }

                        return vectors;
                    }
                }
            }
        }
        public static void ReadVectorArrayFromFileAndSetToMesh(Mesh mesh) {
            using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
                MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
                using (var stream = memoryMappedFile.CreateViewStream()) {
                    // Read the length (number of vectors) from the beginning of the file
                    byte[] lengthBytes = new byte[4];
                    stream.Read(lengthBytes, 0, 4);
                    int length = BitConverter.ToInt32(lengthBytes, 0);

                    // Create a byte buffer to hold the raw data for vectors (3 floats per vector)
                    byte[] rawData = new byte[length * 3 * sizeof(float)];
                    stream.Read(rawData, 0, rawData.Length);

                    // Create a Span<byte> for fast memory access
                    Span<byte> span = new Span<byte>(rawData);

                    // Create a NativeArray to hold the Vector3 data (allocate enough space for all vectors)
                    NativeArray<Vector3> vectors = new NativeArray<Vector3>(length, Allocator.Temp, NativeArrayOptions.UninitializedMemory);

                    // Convert the raw byte data into Vector3 structs
                    for (int i = 0; i < length; i++) {
                        float x = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float), sizeof(float)));
                        float y = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float) + sizeof(float), sizeof(float)));
                        float z = BitConverter.ToSingle(span.Slice(i * 3 * sizeof(float) + 2 * sizeof(float), sizeof(float)));
                        vectors[i] = new Vector3(x, y, z);
                    }

                    var layout = new[] {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        };
                    var vertexCount = length;
                    mesh.SetVertexBufferParams(vertexCount, layout);
                    // Set the vertex data using SetVertexBufferData
                    mesh.SetVertexBufferData(vectors, 0, 0, length, 0);

                    // Dispose the NativeArray once it's no longer needed
                    vectors.Dispose();
                }
            }
        }


        //public static void ReadVectorArrayFromFileAndSetToMesh(Mesh mesh) {
        //    using (var memoryMappedFile = MemoryMappedFile.CreateFromFile(
        //        MemoryMappedFileName, FileMode.Open, MemoryMappedFileName, BufferSize)) {
        //        using (var stream = memoryMappedFile.CreateViewStream()) {
        //            // Read the length (number of vectors) from the beginning of the file
        //            byte[] lengthBytes = new byte[4];
        //            stream.Read(lengthBytes, 0, 4);
        //            int length = BitConverter.ToInt32(lengthBytes, 0);
        //
        //            // Calculate the total byte size for all vectors (3 floats per vector)
        //            int byteSize = length * 3 * sizeof(float);
        //
        //            // Create a NativeArray<byte> to hold the raw data
        //            NativeArray<byte> rawData = new NativeArray<byte>(byteSize, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
        //
        //            // Read the raw data into the NativeArray<byte>
        //            stream.Read(rawData.ToArray(), 0, byteSize);
        //
        //            var layout = new[]
        //{
        //        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        //    };
        //            var vertexCount = length;
        //            mesh.SetVertexBufferParams(vertexCount, layout);
        //
        //            // Set the vertex data using SetVertexBufferData (passing raw byte data)
        //            mesh.SetVertexBufferData(rawData, 0, 0, length, 0);
        //
        //            // Dispose the NativeArray once it's no longer needed
        //            rawData.Dispose();
        //        }
        //    }
        //}
    }


}