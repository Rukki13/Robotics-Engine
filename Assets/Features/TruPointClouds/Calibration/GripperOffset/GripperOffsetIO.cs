using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.GripperOffset
{
    /// <summary>
    /// Reads/writes the Phase B gripper offset as JSON — its own file, separate from the Phase A
    /// hand-eye calibration (they're independent calibrations). I/O failures throw; invalid content
    /// returns null from <see cref="Load"/>.
    /// </summary>
    public static class GripperOffsetIO
    {
        public const string FilePattern = "*gripper_offset*.json";

        public static void Save(GripperOffsetResult r, string path)
        {
            var payload = new
            {
                offset_m = Arr(r.OffsetM),
                reference_point_base_m = Arr(r.ReferencePointBaseM),
                look_axis_flange = Arr(r.LookAxisFlange),     // zeros until the look-axis aim is taught
                right_axis_flange = Arr(r.RightAxisFlange),   // zeros until the right-axis aim is taught
                residual_mm = r.ResidualMm,
                n_touches = r.TouchCount,
            };
            File.WriteAllText(path, JsonConvert.SerializeObject(payload, Formatting.Indented));
        }

        public static GripperOffsetResult Load(string path)
        {
            var dto = JsonConvert.DeserializeObject<Dto>(File.ReadAllText(path));
            if (dto?.offset_m == null || dto.offset_m.Length < 3) return null;

            return new GripperOffsetResult
            {
                Ok = true,
                OffsetM = ToVec(dto.offset_m),
                ReferencePointBaseM = ToVec(dto.reference_point_base_m),
                LookAxisFlange = ToVec(dto.look_axis_flange),
                HasLookAxis = dto.look_axis_flange is { Length: >= 3 } &&
                              ToVec(dto.look_axis_flange).sqrMagnitude > 1e-6f,
                RightAxisFlange = ToVec(dto.right_axis_flange),
                HasRightAxis = dto.right_axis_flange is { Length: >= 3 } &&
                               ToVec(dto.right_axis_flange).sqrMagnitude > 1e-6f,
                ResidualMm = dto.residual_mm,
                TouchCount = dto.n_touches,
            };
        }

        public static string FindLatest(string directory)
        {
            string newest = null;
            DateTime newestTime = DateTime.MinValue;
            foreach (string f in Directory.GetFiles(directory, FilePattern))
            {
                DateTime t = File.GetLastWriteTime(f);
                if (t > newestTime) { newestTime = t; newest = f; }
            }
            return newest;
        }

        private static float[] Arr(Vector3 v) => new[] { v.x, v.y, v.z };
        private static Vector3 ToVec(float[] a) => a is { Length: >= 3 } ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        private sealed class Dto
        {
            public float[] offset_m, reference_point_base_m, look_axis_flange, right_axis_flange;
            public float residual_mm;
            public int n_touches;
        }
    }
}
