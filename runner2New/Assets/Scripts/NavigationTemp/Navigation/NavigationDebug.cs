using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Navigation {
    [ExecuteInEditMode]
    public class NavigationDebug : MonoBehaviour {
        

        public NavigationMap navMap;
        public NavigationAgent navAgent;
        public NavigationPath navPath;

        public bool generateMapFromImage;
        public Texture2D mapSrc;
        public Vector2 mapSrcOffet;
        public Vector2 mapSrcSize;

        public bool generateMap;
        public Transform mapRoot;

        public bool generatePath;
        public Transform target;

        public bool debugDraw;
        public static bool DebugDraw;


        private void Start() {
        }
        public void Update() {
#if UNITY_EDITOR
            DebugDraw = debugDraw;

            if (generateMapFromImage) {
                generateMapFromImage = false;
                navMap.GenerateNavigationMap(mapSrc, mapSrcOffet, mapSrcSize);
                navMap.SetAgent(navAgent);
            }

            if (generateMap) {
                generateMap = false;
                navMap.GenerateNavigationMap(mapRoot);
                navMap.SetAgent(navAgent);
            }

            if (generatePath) {
                generatePath = false;
                navAgent.GoTo(new Vector2(target.position.x, target.position.z), new Vector2(target.forward.x, target.forward.z));
                navPath = navAgent.state.path;
            }
            if (debugDraw) {
                navAgent.state.path?.DebugDraw();
                navAgent.DebugDraw();
            }
#endif
        }


        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void DrawCircle(Vector2 center, float radius, Color color, int segments = 7) {
            Vector2 lastPos = center + new Vector2(1, 0) * radius;
            for (int i = 0; i < segments; i++) {
                Vector2 currentPos = center + (Vector2)(Quaternion.Euler(0, 0, (i / (segments -1.0f)) * 360) * new Vector2(1, 0) * radius);
                DrawLine(lastPos, currentPos, color);
                lastPos = currentPos;
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void DrawLine(Vector2 a, Vector2 b, Color col) {
            Debug.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y), col);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void DrawRect(Vector2 center, Vector2 extendA, Vector2 extendB, Color col) {
            Vector2 corner0 = center + extendA + extendB;
            Vector2 corner1 = center + extendA - extendB;
            Vector2 corner2 = center + -extendA - extendB;
            Vector2 corner3 = center + -extendA + extendB;
            DrawLine(corner0, corner1, col);
            DrawLine(corner1, corner2, col);
            DrawLine(corner2, corner3, col);
            DrawLine(corner3, corner0, col);

        }
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void DrawRect(Vector2 min, Vector2 max, Color col) {
            Vector2 corner0 = max;
            Vector2 corner1 = new Vector2(min.x, max.y);
            Vector2 corner2 = min;
            Vector2 corner3 = new Vector2(max.x, min.y);
            DrawLine(corner0, corner1, col);
            DrawLine(corner1, corner2, col);
            DrawLine(corner2, corner3, col);
            DrawLine(corner3, corner0, col);

        }
    }
}