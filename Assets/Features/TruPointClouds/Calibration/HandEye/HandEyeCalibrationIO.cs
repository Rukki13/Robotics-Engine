using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>
    /// Reads/writes Phase A calibration results as JSON (camera->flange transform + the recovered
    /// marker + quality summary). Pure serialization — no scene/Unity state. I/O failures throw;
    /// invalid file content returns null from <see cref="Load"/>.
    /// </summary>
    public static class HandEyeCalibrationIO
    {
        /// <summary>Glob used by <see cref="FindLatest"/> to spot saved calibration files.</summary>
        public const string FilePattern = "*handeye_phaseA*.json";

        /// <summary>Serialize a solved result to a JSON file. Throws on I/O failure.</summary>
        public static void Save(HandEyeResult r, string path)
        {
            var payload = new
            {
                camera_to_flange = new { translation_m = Arr(r.TranslationM), rpy_deg = Arr(r.RpyDeg) },
                marker = new { point_base_m = Arr(r.MarkerPointBaseM), direction_base = Arr(r.MarkerDirectionBase) },
                quality = new { score = r.Score, band = r.Band.ToString(), pos_rms_mm = r.PosRmsMm, dir_rms_deg = r.DirRmsDeg },
                n_samples = r.SampleCount,
            };
            File.WriteAllText(path, JsonConvert.SerializeObject(payload, Formatting.Indented));
        }

        /// <summary>
        /// Load a saved calibration into a result. Returns null if the file isn't a valid result;
        /// throws on I/O failure. The camera->flange rotation is decoded with the same Rz·Ry·Rx
        /// convention it was stored with.
        /// </summary>
        public static HandEyeResult Load(string path)
        {
            var dto = JsonConvert.DeserializeObject<SavedCalibrationDto>(File.ReadAllText(path));
            if (dto?.camera_to_flange?.translation_m == null || dto.camera_to_flange.rpy_deg == null) return null;

            Vector3 t = ToVec(dto.camera_to_flange.translation_m);
            Vector3 rpy = ToVec(dto.camera_to_flange.rpy_deg);
            Matrix4x4 m = HandEyeMath.FairinoRpyToMatrix(rpy);
            m.m03 = t.x; m.m13 = t.y; m.m23 = t.z;

            return new HandEyeResult
            {
                Ok = true,
                Reason = "loaded",
                SampleCount = dto.n_samples,
                CameraToFlange = m,
                TranslationM = t,
                RpyDeg = rpy,
                MarkerPointBaseM = ToVec(dto.marker?.point_base_m),
                MarkerDirectionBase = ToVec(dto.marker?.direction_base),
                PosRmsMm = dto.quality?.pos_rms_mm ?? 0f,
                DirRmsDeg = dto.quality?.dir_rms_deg ?? 0f,
                Score = dto.quality?.score ?? 0f,
                Band = HandEyeMath.ParseBand(dto.quality?.band),
            };
        }

        /// <summary>Newest matching calibration file in a directory, or null if there are none.</summary>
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

        // ── saved-JSON shape ──────────────────────────────────────────────
        private sealed class SavedCalibrationDto
        {
            public SavedC2F camera_to_flange;
            public SavedMarker marker;
            public SavedQuality quality;
            public int n_samples;
        }

        private sealed class SavedC2F { public float[] translation_m, rpy_deg; }
        private sealed class SavedMarker { public float[] point_base_m, direction_base; }
        private sealed class SavedQuality { public float score; public string band; public float pos_rms_mm, dir_rms_deg; }
    }
}
