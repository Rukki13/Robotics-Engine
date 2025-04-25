using Navigation;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.AI;
using static MotionPlanning;

public class NavigationMap2 : MonoBehaviour
{
    public Map map;
    public int obstacleDfMaxDistance = 40;
    public bool[,] obstacles;
    public float[,] obstacleDistanceField;
    public bool[][,] obstacleMips;



    public float pixelSize;
    public Vector2 offset;
    public Vector2 size;
    public Vector2Int resolution;

    public List<Vector2> dynamicObstacles = new List<Vector2>();
    public Transform mapVisualization;

    public void SetMap(Map map) {
        this.map = map;
        var mapImg = map.GetMapTexture(false);
        Vector2Int dimensions = new Vector2Int(mapImg.width, mapImg.height);
        offset = (Vector2)Vector2Int.RoundToInt(map.info.offset / pixelSize) * pixelSize;
        size = (Vector2)dimensions * pixelSize;
        resolution = new Vector2Int(mapImg.width, mapImg.height);



        List<Vector2Int> obstacleList = new List<Vector2Int>();
        obstacles = new bool[dimensions.x, dimensions.y];
        for (int x = 0; x < dimensions.x; x++) {
            for (int y = 0; y < dimensions.y; y++) {
                bool occupied = mapImg.GetPixel(x, y).r > 0.5f;
                obstacles[x, y] = occupied;
                if (occupied) {
                    obstacleList.Add(new Vector2Int(x, y));
                }
            }
        }
        obstacleMips = new bool[5][,];
        obstacleMips[0] = obstacles;

        for (int i = 1; i < 5; i++) {
            Vector2Int mipResPrev = new Vector2Int(Mathf.CeilToInt(resolution.x / Mathf.Pow(2, i - 1)), Mathf.CeilToInt(resolution.y / Mathf.Pow(2, i - 1)));
            Vector2Int mipRes = new Vector2Int(Mathf.CeilToInt(resolution.x / Mathf.Pow(2, i)), Mathf.CeilToInt(resolution.y / Mathf.Pow(2, i)));
            var mipPrev = obstacleMips[i-1];
            var mip = new bool[mipRes.x, mipRes.y];
            for (int x = 0; x < mipRes.x; x++) {

                for (int y = 0; y < mipRes.y; y++) {
                    bool obstacle = false;
                    for (int x1 = 0; x1 < 2 && !obstacle; x1++) {

                        for (int y1 = 0; y1 < 2 && !obstacle; y1++) {
                            Vector2Int sp = new Vector2Int(x * 2 + x1, y * 2 + y1);
                            if(sp.x < mipResPrev.x &&  sp.y < mipResPrev.y) {
                                if (mipPrev[sp.x, sp.y]) {
                                    obstacle = true;
                                }
                            }
                        }
                    }

                    mip[x, y] = obstacle;
                }
            }
            obstacleMips[i] = mip;
        }
        obstacleDistanceField = NavigationHelper.GenerateDistanceField(dimensions, obstacleDfMaxDistance, obstacleList, false);

        mapVisualization.GetComponent<MeshRenderer>().material.mainTexture = mapImg;
        mapVisualization.position = new Vector3((size.x) / 2, 0, (size.y) / 2);
        mapVisualization.localScale = new Vector3((size.x) / 10, 1, (size.y) / 10);
    }

    public bool debugDraw;
    public bool CheckObstacle(Vector2 position, Vector2 direction, NavigationAgent agent) {
        position -= offset;
        Vector2Int gridIndex = Vector2Int.RoundToInt((position - offset) / pixelSize);
        float maxSize = Mathf.Sqrt(agent.state.footprintRect.width * agent.state.footprintRect.width + agent.state.footprintRect.height * agent.state.footprintRect.height) / 2;
        int startMipIndex = Mathf.CeilToInt(Mathf.Log(maxSize / pixelSize, 2));
        gridIndex = Vector2Int.FloorToInt((Vector2)gridIndex / Mathf.Pow(2, startMipIndex));

        Vector2 halfSize = agent.state.footprintRect.size * 0.5f;
        float outerRadius = halfSize.magnitude;
        for (int x = -1; x < 2; x++) {
            for (int y = -1; y < 2; y++) {
                if(CheckObstacle(gridIndex + new Vector2Int(x, y), startMipIndex, position, direction, halfSize, outerRadius)) {
                    return true;
                }
            }
        }
        

        return false;
    }

    bool CheckObstacle(Vector2Int gridIndex, int mip, Vector2 position, Vector2 direction, Vector2 halfSize, float outerRadius) {
        if (debugDraw) {
            NavigationSystemDebug.DrawRectSized(((Vector2)gridIndex + new Vector2(0.5f,0.5f))  * Mathf.Pow(2, mip) * pixelSize, Vector2.up, Vector2.one * 0.5f * Mathf.Pow(2, mip) * pixelSize, Color.yellow);
        }
        if (obstacleMips[mip][gridIndex.x, gridIndex.y]) {
            if(mip == 0) {
                Vector2 nodeFwd = direction;
                Vector2 nodeRgt = new Vector2(-direction.y, direction.x);
                Vector2 p = new Vector2(gridIndex.x + 0.5f, gridIndex.y + 0.5f) * pixelSize;
                if (Mathf.Abs(Vector2.Dot(p - position, nodeFwd)) < halfSize.y &&
                   Mathf.Abs(Vector2.Dot(p - position, nodeRgt)) <  halfSize.x) {
                    return true;
                } else {
                    return false;
                }
            } else {
                if(((new Vector2(gridIndex.x + 0.5f, gridIndex.y + 0.5f) * Mathf.Pow(2, mip) * pixelSize) - position).magnitude > outerRadius + Mathf.Pow(2, mip) * pixelSize) {
                    return false;
                }

                for (int x = 0; x < 2; x++) {
                    for (int y = 0; y < 2; y++) {
                        if(CheckObstacle(gridIndex * 2 + new Vector2Int(x, y), mip -1, position, direction, halfSize, outerRadius)) {
                            return true;
                        }
                    }
                }
                return false;
            }
        }
        return false;
    }


    public bool CheckObstacle(Vector2 position, float radius) {
        position -= offset;
        Vector2Int gridIndex = Vector2Int.RoundToInt((position - offset) / pixelSize);
        return obstacleDistanceField[gridIndex.x, gridIndex.y] <= (radius / pixelSize);
    }
    public MapAreaType[,] areasGrid;
    public MapAreaType SampleZones(Vector2 position) {
        position -= offset;
        Vector2Int gridIndex = Vector2Int.RoundToInt((position - offset) / pixelSize);
        return areasGrid[gridIndex.x, gridIndex.y];
    }




}
