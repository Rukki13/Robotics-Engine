using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Navigation {
    [Serializable]
    public class NavigationPath {


        public NavigationStatus status = NavigationStatus.Planning;
        [Serializable]
        public struct PathPoint {
            public Vector2 pos;
            public Vector2 dir;
            public float anglesPerMeter;
            public float maxVelocity;
            public PathPoint(Vector2 pos, Vector2 dir, float anglesPerMeter, float maxVelocity) {
                this.pos = pos;
                this.dir = dir;
                this.anglesPerMeter = anglesPerMeter;
                this.maxVelocity = maxVelocity;
            }
        }

        public bool allowReplanning = true;
        public NavigationAgent agent;
        public Navigation.NavigationAgent.Settings settings = new NavigationAgent.Settings();
        public Vector2 targetPosition;
        public Vector2 targetDirection;

        public bool valid;

        public List<Vector2> positions = new List<Vector2>();
        public List<float> anglesPerMeter = new List<float>();
        public List<float> maxVelocities = new List<float>();
        public int currentIndex;

        public bool initialRotation;
        public bool targetReached;
        public bool done;
        public bool aborted;
        public bool backward;
       
        public NavigationPath() { }
        public NavigationPath(Vector2 targetPos, NavigationAgent agent, List<Vector2> positions, Vector2 finalDirection, bool allowReplaning = true) {//, List<float> edgeDistances
            initialRotation = false;
            targetReached = false;
            this.valid = positions != null;
            this.settings = agent.settings;
            this.positions = positions;
            this.targetDirection = finalDirection;
            this.allowReplanning = allowReplaning;
            replanStopwatch.Start();

            
            targetPosition = targetPos;

            if (!valid) {
                return;
            }
            currentIndex = 0;
            for (int i = 0; i < positions.Count; i++) {
                Vector2 p0 = positions[Mathf.Max(i - 1, 0)];
                Vector2 p1 = positions[i];
                Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (i + 1))];
                Vector2 p0p1 = (p1 - p0).normalized;
                Vector2 p1p2 = (p2 - p1).normalized;

                float apm = Vector2.SignedAngle(p0p1, p1p2) / (0.5f * ((p2 - p1).magnitude + (p1 - p0).magnitude));
                anglesPerMeter.Add(apm);
            }


            for (int i = 0; i < positions.Count; i++) {
                maxVelocities.Add(Mathf.Min(settings.anglesPerMeterToMaxSpeed.Evaluate(Mathf.Abs(anglesPerMeter[i])), settings.maxVelocity));
            }
            float currentMinVel = 0.1f;
            for (int i = positions.Count - 1; i >= 0; i--) {
                float distance = (positions[i] - positions[Mathf.Min(i + 1, positions.Count - 1)]).magnitude;
                currentMinVel = Mathf.Min(maxVelocities[i], currentMinVel + distance * settings.decelleraton);
                maxVelocities[i] = currentMinVel;
            }
        }

        public NavigationPath(Vector2 targetPos, NavigationAgent.Settings settings, List<Vector2> positions, Vector2 finalDirection, bool allowReplaning = true) {//, List<float> edgeDistances
            initialRotation = false;
            targetReached = false;
            this.valid = positions != null;
            this.settings = settings;
            this.positions = positions;
            this.targetDirection = finalDirection;
            this.allowReplanning = allowReplaning;
            replanStopwatch.Start();


            targetPosition = targetPos;

            if (!valid) {
                return;
            }
            currentIndex = 0;
            for (int i = 0; i < positions.Count; i++) {
                Vector2 p0 = positions[Mathf.Max(i - 1, 0)];
                Vector2 p1 = positions[i];
                Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (i + 1))];
                Vector2 p0p1 = (p1 - p0).normalized;
                Vector2 p1p2 = (p2 - p1).normalized;

                float apm = Vector2.SignedAngle(p0p1, p1p2) / (0.5f * ((p2 - p1).magnitude + (p1 - p0).magnitude));
                anglesPerMeter.Add(apm);
            }


            for (int i = 0; i < positions.Count; i++) {
                maxVelocities.Add(Mathf.Min(settings.anglesPerMeterToMaxSpeed.Evaluate(Mathf.Abs(anglesPerMeter[i])), settings.maxVelocity));
            }
            float currentMinVel = 0.1f;
            for (int i = positions.Count - 1; i >= 0; i--) {
                float distance = (positions[i] - positions[Mathf.Min(i + 1, positions.Count - 1)]).magnitude;
                currentMinVel = Mathf.Min(maxVelocities[i], currentMinVel + distance * settings.decelleraton);
                maxVelocities[i] = currentMinVel;
            }
        }


        System.Diagnostics.Stopwatch replanStopwatch = new System.Diagnostics.Stopwatch();

        
        public bool Replan() {
            if(replanStopwatch.ElapsedMilliseconds < 1000) {
                return false;
            }
            replanStopwatch.Restart();
            var newPath = NavigationMap.main.GetPath(agent, targetPosition, targetDirection, allowReplanning);
            valid = newPath.valid;
            currentIndex = 0;
            positions = newPath.positions;
            anglesPerMeter = newPath.anglesPerMeter;
            maxVelocities = newPath.maxVelocities;
            initialRotation = false;
            targetReached = false;
            return valid;
        }

        
        public float GetRemainingDistance(Vector2 agentPos) {
            if (done || targetReached) {
                return 0;
            }

            var pathPoint = GetCurrentPathPoint(agentPos);
            float remainingDistance = 0;
            Vector2 lastPoint = pathPoint.pos;
            for (int i = currentIndex + 1; i < positions.Count; i++) {
                remainingDistance += (positions[i] - lastPoint).magnitude;
                lastPoint = positions[i];
            }
            return remainingDistance;
        }

        public PathPoint GetCurrentPathPoint(Vector2 agentPos) {
            float t;

            if (!targetReached) {
                if(currentIndex >= positions.Count) {
                    currentIndex = positions.Count - 1;
                    targetReached = true;
                }
                while (true) {
                    Vector2 c1 = positions[currentIndex];
                    Vector2 c2 = positions[currentIndex + 1];

                    t = Vector2.Dot((c2 - c1).normalized, agentPos - c1) / (c2 - c1).magnitude;

                    if (t >= 1) {
                        currentIndex++;
                        if (currentIndex >= positions.Count - 1) {
                            targetReached = true;
                            break;
                        }
                    } else {
                        break;
                    }
                }
            } else {
                t = 1;
            }
            return EvaluateAtT(t, currentIndex);
        }
        public void GetIntentionSignals(out bool blinkRight, out bool blinkLeft) {
            float maxAngle = 0;
            for (int i = currentIndex; i < positions.Count && i < currentIndex + 4; i++) {
                var currentAngle = EvaluateAtT(0.5f, i).anglesPerMeter;
                if(Mathf.Abs(currentAngle) > Mathf.Abs(maxAngle)) {
                    maxAngle = currentAngle;
                }
            }
            if (maxAngle > 20f) {
                blinkRight = false;
                blinkLeft = true;
            } else if (maxAngle < -20f) {
                blinkRight = true;
                blinkLeft = false;
            } else {
                blinkRight = false;
                blinkLeft = false;
            }

        }



        public PathPoint EvaluateAtT(float t, int index) {
            Vector2 p0 = positions[Mathf.Max(index - 1, 0)];
            Vector2 p1 = positions[index];
            Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (index + 1))];
            Vector2 p3 = positions[Mathf.Min(positions.Count - 1, (index + 2))];

            float apm0 = anglesPerMeter[Mathf.Max(index - 1, 0)];
            float apm1 = anglesPerMeter[index];
            float apm2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (index + 1))];
            float apm3 = anglesPerMeter[Mathf.Min(positions.Count - 1, (index + 2))];

            float mv0 = maxVelocities[Mathf.Max(index - 1, 0)];
            float mv1 = maxVelocities[index];
            float mv2 = maxVelocities[Mathf.Min(positions.Count - 1, (index + 1))];
            float mv3 = maxVelocities[Mathf.Min(positions.Count - 1, (index + 2))];

            float catmullT = t;
            for (int i = 0; i < 10; i++) {
                Vector2 catmullPos = GetCatmullRomPosition(catmullT, p0, p1, p2, p3);
                float newCatmull = Vector2.Dot((p2 - p1).normalized, catmullPos - p1) / (p2 - p1).magnitude;
                catmullT = Mathf.Clamp01(catmullT + (t - newCatmull));
            }

            CatmullRom(catmullT, p0, p1, p2, p3, out Vector2 pos, out Vector2 deriv);


            float deriv2 = CatmullRom(catmullT, apm0, apm1, apm2, apm3);
            float maxVel = CatmullRom(catmullT, mv0, mv1, mv2, mv3);

            return new PathPoint(pos, deriv.normalized, deriv2, maxVel);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugDraw() {
            if (!valid) { return; }
            for (int i = 0; i < positions.Count; i++) {
                Vector2 p0 = positions[Mathf.Max(i - 1, 0)];
                Vector2 p1 = positions[i];
                Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (i + 1))];
                Vector2 p3 = positions[Mathf.Min(positions.Count - 1, (i + 2))];

                float v1 = maxVelocities[i];
                float v2 = maxVelocities[Mathf.Min(positions.Count - 1, (i + 1))];

                float apm1 = anglesPerMeter[i];
                float apm2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (i + 1))];
             

                Vector2 p0p1 = (p1 - p0).normalized;
                Vector2 p1p2 = (p2 - p1).normalized;
                Vector2 p2p3 = (p3 - p2).normalized;


                Vector2 tangent1 = new Vector2(-(p0p1 + p1p2).y / 2, (p0p1 + p1p2).x / 2);
                Vector2 tangent2 = new Vector2(-(p1p2 + p2p3).y / 2, (p1p2 + p2p3).x / 2);

                if (NavigationDebug.DebugDraw) {
                    NavigationDebug.DrawLine(p1 - tangent1 * apm1 * 0.02f, p2 - tangent2 * apm2 * 0.02f, Color.cyan);

                    NavigationDebug.DrawLine(p1 + tangent1 * v1, p2 + tangent2 * v2, Color.green);
                    NavigationDebug.DrawLine(p1 + tangent1 * 2, p2 + tangent2 * 2, Color.green);

                    NavigationDebug.DrawLine(p1, p2, Color.blue);

                    NavigationDebug.DrawCircle(p1, 0.1f, Color.red);
                }
            }
        }
        Vector2 GetCatmullRomPosition(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
            Vector2 a = 2f * p1;
            Vector2 b = p2 - p0;
            Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
            Vector2 pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
            return pos;
        }

        void CatmullRom(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, out Vector2 pos, out Vector2 deriv) {
            Vector2 a = 2f * p1;
            Vector2 b = p2 - p0;
            Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
            pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
            deriv = 0.5f * (b + t * (2 * c + 3 * d * t));
        }
        float CatmullRom(float t, float p0, float p1, float p2, float p3) {
            float a = 2f * p1;
            float b = p2 - p0;
            float c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            float d = -p0 + 3f * p1 - 3f * p2 + p3;
            return 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
        }
    }
}