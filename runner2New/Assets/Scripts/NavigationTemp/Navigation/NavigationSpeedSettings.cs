using Newtonsoft.Json.Linq;
using RosMessageTypes.Std;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(fileName = "Data", menuName = "ScriptableObjects/NavigationSpeedSettings", order = 1)]
public class NavigationSpeedSettings : ScriptableObject
{
    [Header("Path Follow Parameters")]
    public AnimationCurve speedToAngleCorrectionGain = new AnimationCurve(new Keyframe(0.002315577f, 3.008713f, -1.256722f, -1.256722f, 0, 0.3333333f), new Keyframe(2.002509f, 0.4950253f, -1.256722f, -1.256722f, 0.3333333f, 0));
    public AnimationCurve speedToAngleCorrectionStiffness = new AnimationCurve(new Keyframe(0.002657475f, 0.02987529f, -0.01428408f, -0.01428408f, 0f, 0.3333333f), new Keyframe(0.9985f, 0.0156506f, -0.01428408f, -0.01428408f, 0.3333333f, 0f));

    [Header("Velocity Constraints")]
    public AnimationCurve edgeDistanceToMaxSpeed = new AnimationCurve(new Keyframe(0.006285672f, 0.3071854f, 0.5188608f, 0.3585037f, 0f, 0.5902777f) { weightedMode = WeightedMode.Out }, new Keyframe(1.998413f, 2.016876f, 0.1602803f, 0.1602803f, 0.5442473f, 0f) { weightedMode = WeightedMode.In });
    public AnimationCurve anglesPerMeterToMaxSpeed = new AnimationCurve(new Keyframe(0.09517819f, 2.014746f, -0.06265815f, -0.06265815f, 0f, 0.04085953f) { weightedMode = WeightedMode.None }, new Keyframe(87.38536f, 0.2096971f, -0.008922285f, -0.008922285f, 0.08384782f, 0f) { weightedMode = WeightedMode.None });
    public float maxVelocity = 2;
    public float velocityMultiplyer = 1;

    [Range(0.001f, 1)]
    public float linearAcceleration = 0.1f;

    [Range(0.001f, 1)]
    public float decelleraton = 0.1f;

    public bool log;

    private void OnValidate() {
        if (log) {
            Debug.Log($"speedToAngleCorrectionGain = new AnimationCurve({string.Join(", ", speedToAngleCorrectionGain.keys.Select(frame => $"new Keyframe({frame.time}f, {frame.value}f, {frame.inTangent}f, {frame.outTangent}f, {frame.inWeight}f, {frame.outWeight}f){{weightedMode = WeightedMode.{frame.weightedMode}}}"))});");
            Debug.Log($"speedToAngleCorrectionStiffness = new AnimationCurve({string.Join(", ", speedToAngleCorrectionStiffness.keys.Select(frame => $"new Keyframe({frame.time}f, {frame.value}f, {frame.inTangent}f, {frame.outTangent}f, {frame.inWeight}f, {frame.outWeight}f){{weightedMode = WeightedMode.{frame.weightedMode}}}"))});");
            Debug.Log($"edgeDistanceToMaxSpeed = new AnimationCurve({string.Join(", ", edgeDistanceToMaxSpeed.keys.Select(frame => $"new Keyframe({frame.time}f, {frame.value}f, {frame.inTangent}f, {frame.outTangent}f, {frame.inWeight}f, {frame.outWeight}f){{weightedMode = WeightedMode.{frame.weightedMode}}}"))});");
            Debug.Log($"anglesPerMeterToMaxSpeed = new AnimationCurve({string.Join(", ", anglesPerMeterToMaxSpeed.keys.Select(frame => $"new Keyframe({frame.time}f, {frame.value}f, {frame.inTangent}f, {frame.outTangent}f, {frame.inWeight}f, {frame.outWeight}f){{weightedMode = WeightedMode.{frame.weightedMode}}}"))});");
        }
    }
}
