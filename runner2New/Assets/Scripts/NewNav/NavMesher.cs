using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[ExecuteInEditMode]
public class NavMesher : MonoBehaviour
{
    public string mapPath;
    public Map map;
    public Texture2D mapImg;
    public Texture2D mapImg2;
    public Texture2D mapImgDistanceField;
    public Texture2D mapImgDistanceField2;
    public Transform mapImgVis;
    public Transform distancFieldVis;
    public Transform distancFieldVis2;
    public bool generateDistanceField;

    public int DEBUG_ContourCount;
    public int DEBUG_PointCount;
    public bool contract;
    // Start is called before the first frame update
    void Start()
    {
        
    }
    public bool load;

    public bool generate;


    public int expandPixels = 0;
    
    public class NavCell {
        public Vector2Int origin;
        public bool[,] occupied;
        public List<List<Vector2>> contours = new List<List<Vector2>>();


    }
    public NavCell[,] cells;
    public int cellSize = 64;
    Vector2Int cellDim;

    public Vector2Int inspectCell;
    public bool indexedColors = false;
    private Color[] randCols;

    public bool draw;
    public bool drawAutoGenerate;
    public bool drawValue;
    public Transform drawTrans;
    public float signedAngleTest;
    public float agentRadius;

    public bool DEBUGTestDistanceField;

    public bool useFastDistanceField;
    // Update is called once per frame

    public bool DEBUG_SetImgNavMap;
    void Update()
    {
        if (DEBUG_SetImgNavMap) { DEBUG_SetImgNavMap = false;
            FindObjectOfType<NavigationDebug>().mapSrc = mapImg2;
        }

        if (DEBUGTestDistanceField) {
            DEBUGTestDistanceField = false;
            bool[,] occupied = new bool[mapImg.width, mapImg.height];

            List<Vector2Int> occupiedList = new List<Vector2Int>();
            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    if(mapImg2.GetPixel(x, y).r > 0.5f) {
                        occupiedList.Add(new Vector2Int(x, y));
                    }
                }
            }
            float[,] distanceField = new float[mapImg.width, mapImg.height];
            var sw = System.Diagnostics.Stopwatch.StartNew();
            NavigationHelper.GenerateDistanceField(distanceField, new Vector2Int(mapImg.width, mapImg.height), expandPixels, occupiedList, true);
            Debug.Log(sw.ElapsedMilliseconds);

            mapImgDistanceField2 = new Texture2D(mapImg.width, mapImg.height, TextureFormat.RGBA32, false);
            mapImgDistanceField2.filterMode = FilterMode.Point;
            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    mapImgDistanceField2.SetPixel(x,y,new Color(distanceField[x, y], 0,0,1));
                }
            }
            mapImgDistanceField2.Apply();
            distancFieldVis.GetComponent<MeshRenderer>().material.mainTexture = mapImgDistanceField;
            distancFieldVis2.GetComponent<MeshRenderer>().material.mainTexture = mapImgDistanceField2;
        }



        signedAngleTest = Vector2.SignedAngle((new Vector2(drawTrans.position.x, drawTrans.position.z)).normalized, new Vector2(-1, -1).normalized);
        if (draw) {
            if(mapImg2.GetPixel(Mathf.FloorToInt(drawTrans.position.x / 0.05f), Mathf.FloorToInt(drawTrans.position.z / 0.05f)) != (drawValue ? Color.red : Color.black)){
                mapImg2.SetPixel(Mathf.FloorToInt(drawTrans.position.x / 0.05f), Mathf.FloorToInt(drawTrans.position.z / 0.05f), drawValue ? Color.red : Color.black);
                mapImg2.Apply();

                generate = drawAutoGenerate;
            }
           
            
        }

        if(randCols == null || randCols.Length == 0) {
            randCols = new Color[1000].Select(val => UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1, 1, 1)).ToArray();
        }

        if (load) {
            load = false;   
            map = JsonUtility.FromJson<Map>(File.ReadAllText(mapPath));
            mapImg = map.GetMapTexture();
            mapImg2 = new Texture2D(mapImg.width, mapImg.height, TextureFormat.RGBA32, false);
            mapImg2.filterMode = FilterMode.Point;
            mapImg2.SetPixels(mapImg.GetPixels());
            mapImg2.Apply();
            mapImgVis.GetComponent<MeshRenderer>().material.mainTexture = mapImg2;
            mapImgVis.position = new Vector3((mapImg2.width * 0.05f) / 2, 0,  (mapImg2.height * 0.05f) / 2);
            mapImgVis.localScale = new Vector3((mapImg2.width * 0.05f) / 10, 1, (mapImg2.height * 0.05f) / 10);
        }

        if (generateDistanceField) {
            generateDistanceField = false;
            bool[,] occupied = new bool[mapImg.width, mapImg.height];
            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    occupied[x, y] = mapImg2.GetPixel(x, y).r > 0.5f;
                }
            }
            float[,] distanceField = new float[mapImg.width, mapImg.height];

            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    float match = float.MaxValue;
                    for (int x1 = -expandPixels; x1 <= expandPixels ; x1++) {
                        if (x + x1 >= 0 && x + x1 < mapImg.width) {

                            for (int y1 = -expandPixels; y1 <= expandPixels ; y1++) {
                                if (y + y1 >= 0 && y + y1 < mapImg.height) {
                                    if(occupied[x + x1, y + y1]) {
                                        match = Mathf.Min(new Vector2(x1, y1).magnitude, match);
                                    }
                                }
                            }
                        }
                    }
                    distanceField[x, y] = match;
                }
            }
            mapImgDistanceField =new Texture2D(mapImg.width, mapImg.height, TextureFormat.RGBA32, false);
            mapImgDistanceField.filterMode = FilterMode.Point;
            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    mapImgDistanceField.SetPixel(x, y, new Color(Mathf.Min(1,  (distanceField[x, y] / expandPixels)), 0, 0, 1));
                }
            }
            mapImgDistanceField.Apply();

        }

        if (generate) {
            generate = false;




            //bool[,] occupied = new bool[mapImg.width, mapImg.height];
            //for (int x = 0; x < mapImg.width; x++) {
            //    for (int y = 0; y < mapImg.height; y++) {
            //        occupied[x, y] = mapImg2.GetPixel(x, y).r > 0.5f;
            //    }
            //}
            //var sw = System.Diagnostics.Stopwatch.StartNew();
            //
            //bool[,] occupied2 = new bool[mapImg.width, mapImg.height];
            ////Vector2Int[,] closest = new Vector2Int[mapImg.width, mapImg.height];
            //
            //for (int x = 0; x < mapImg.width; x++) {
            //    for (int y = 0; y < mapImg.height; y++) {
            //        bool match = false;
            //        for (int x1 = -expandPixels; x1 <= expandPixels && !match; x1++) {
            //            if (x + x1 >= 0 && x + x1 < mapImg.width) {
            //
            //                for (int y1 = -expandPixels; y1 <= expandPixels && !match; y1++) {
            //                    if (y + y1 >= 0 && y + y1 < mapImg.height) {
            //
            //                        if (new Vector2(x1, y1).magnitude <= expandPixels) {
            //                            match = occupied[x + x1, y + y1];
            //                        }
            //                    }
            //                }
            //            }
            //        }
            //        occupied2[x, y] = match;
            //    }
            //}

            float[,] occupied = new float[mapImg.width, mapImg.height];
            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    occupied[x, y] = useFastDistanceField ? mapImgDistanceField2.GetPixel(x, y).r : mapImgDistanceField.GetPixel(x, y).r;
                }
            }
            var sw = System.Diagnostics.Stopwatch.StartNew();

            bool[,] occupied2 = new bool[mapImg.width, mapImg.height];
            //Vector2Int[,] closest = new Vector2Int[mapImg.width, mapImg.height];

            for (int x = 0; x < mapImg.width; x++) {
                for (int y = 0; y < mapImg.height; y++) {
                    
                    occupied2[x, y] = occupied[x , y] * expandPixels * 0.05f -0.025f <= agentRadius;
                }
            }

            Debug.Log("Expand took " + sw.ElapsedMilliseconds);
            sw.Restart();



            cellDim = new Vector2Int(Mathf.CeilToInt(mapImg.width / (float)cellSize), Mathf.CeilToInt(mapImg.height / (float)cellSize));
            cells = new NavCell[cellDim.x, cellDim.y];

            for (int x = 0; x < cellDim.x; x++) {
                for (int y = 0; y < cellDim.y; y++) {
                    var cell = new NavCell();

                    cells[x, y] = cell;
                    cell.origin = new Vector2Int(x, y) * cellSize ;
                    for (int i = 0; i < 3; i++) {
                        float r = new float[] { 0, 0.33f, 0.95f }[i];
                        cell.occupied = new bool[cellSize + 1, cellSize + 1];
                        Vector2Int c = new Vector2Int(x, y) * cellSize;
                        for (int x1 = 0; x1 < cellSize + 1; x1++) {
                            if (x1 + c.x < mapImg2.width) {
                                for (int y1 = 0; y1 < cellSize + 1; y1++) {
                                    if (y1 + c.y >= 0 && y1 + c.y < mapImg2.height && x1 + c.x >= 0 && x1 + c.x < mapImg2.width) {
                                        cell.occupied[x1, y1] = occupied[x1 + c.x, y1 + c.y] * expandPixels * 0.05f - 0.025f <= agentRadius * r;// occupied2[x1 + c.x, y1 + c.y];// mapImg2.GetPixel(x1 + c.x, y1 + c.y).r > 0.5f;
                                    } else {
                                        cell.occupied[x1, y1] = true;
                                    }
                                }
                            }
                        }

                        cell.contours.AddRange (GenerateContours(cell.occupied, new Vector2Int(cellSize + 1, cellSize + 1)));
                    }
                }


            }

            Debug.Log("Took"  + sw.ElapsedMilliseconds);
            //GenerateContours(occupied2, new Vector2Int(mapImg.width, mapImg.height));
        }


        //for (int i = 0; i < debugcontours.Count; i++) {
        //    var contour = debugcontours[i];
        //    for (int j = 0; j < contour.Count; j++) {
        //        Debug.DrawLine(((contour[j] + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), ((contour[(j + 1) % contour.Count] + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.3f));
        //    }
        //}
        //for (int i = 0; i < debugcontours2.Count; i++) {
        //    var contour = debugcontours2[i];
        //    for (int j = 0; j < contour.Count; j++) {
        //        Debug.DrawLine(((contour[j] + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), ((contour[(j + 1) % contour.Count] + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), Color.green);
        //    }
        //}

        for (int x = 0; x < cellDim.x; x++) {
            for (int y = 0; y < cellDim.y; y++) {
                var cell = cells[x, y];
                for (int i = 0; i < cell.contours.Count; i++) {
                    var contour = cell.contours[i];
                    for (int j = 0; j < contour.Count -1; j++) {
                        Debug.DrawLine(((contour[j] + cell.origin  + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), ((contour[(j + 1) % contour.Count] + cell.origin + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), Color.white);
                    }
                }
            }


        }

        var cellInspection = cells[inspectCell.x, inspectCell.y];
        for (int i = 0; i < cellInspection.contours.Count; i++) {
            var contour = cellInspection.contours[i];
            for (int j = 0; j < contour.Count - 1; j++) {
                Debug.DrawLine(((contour[j] + cellInspection.origin  + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), ((contour[(j + 1) % contour.Count] + cellInspection.origin  + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), indexedColors ? randCols[i] : Color.green);
            }

            Vector2 n = (contour[1] - contour[0]).normalized * 0.5f;
            Vector2 t = new Vector2(n.y,-n.x);
            Vector2 p = contour[0] + cellInspection.origin + new Vector2(0.5f, 0.5f);
            Debug.DrawLine(((p+t *0.5f ) * 0.05f).AsVector3(), ((p-t * 0.5f) * 0.05f).AsVector3(), indexedColors ? randCols[i] : Color.green);
            Debug.DrawLine(((p+t *0.5f ) * 0.05f).AsVector3(), ((p+n) * 0.05f).AsVector3(), indexedColors ? randCols[i] : Color.green);
            Debug.DrawLine(((p-t * 0.5f) * 0.05f).AsVector3(), ((p + n) * 0.05f).AsVector3(), indexedColors ? randCols[i] : Color.green);

            for (int j = 0; j < contour.Count; j++) {
                Debug.DrawLine(((contour[j] + cellInspection.origin + new Vector2(0.5f, 0.5f) + new Vector2(0.1f, 0.1f)) * 0.05f).AsVector3(),
                               ((contour[j] + cellInspection.origin + new Vector2(0.5f, 0.5f) + new Vector2(-0.1f, -0.1f)) * 0.05f).AsVector3(), Color.blue);
                Debug.DrawLine(((contour[j] + cellInspection.origin + new Vector2(0.5f, 0.5f) + new Vector2(0.1f, -0.1f)) * 0.05f).AsVector3(),
                               ((contour[j] + cellInspection.origin + new Vector2(0.5f, 0.5f) + new Vector2(-0.1f, 0.1f)) * 0.05f).AsVector3(), Color.blue);

            }
           



        }
        DEBUG_ContourCount = cellInspection.contours.Count;
        DEBUG_PointCount = cellInspection.contours.Sum(val => val.Count);
        //Debug.DrawLine(((cellInspection.origin + new Vector2(0, 0)) * 0.05f).AsVector3(), ((new Vector2(cellSize, 0) + cellInspection.origin) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.3f));
        //Debug.DrawLine(((cellInspection.origin + new Vector2(cellSize, 0)) * 0.05f).AsVector3(), ((new Vector2(cellSize, cellSize) + cellInspection.origin) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.3f));
        //Debug.DrawLine(((cellInspection.origin + new Vector2(cellSize, cellSize)) * 0.05f).AsVector3(), ((new Vector2(0, cellSize) + cellInspection.origin) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.3f));
        //Debug.DrawLine(((cellInspection.origin + new Vector2(0, cellSize)) * 0.05f).AsVector3(), ((new Vector2(0, 0) + cellInspection.origin) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.3f));


        for (int i = 0; i <  cellSize +1; i++) {
            Debug.DrawLine(((cellInspection.origin  + new Vector2(0.5f, 0.5f) + new Vector2(i, 0)) * 0.05f).AsVector3(), ((new Vector2(i, cellSize) + cellInspection.origin  + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.1f));
            Debug.DrawLine(((cellInspection.origin  + new Vector2(0.5f, 0.5f) + new Vector2(0, i)) * 0.05f).AsVector3(), ((new Vector2(cellSize, i) + cellInspection.origin  + new Vector2(0.5f, 0.5f)) * 0.05f).AsVector3(), new Color(1, 1, 1, 0.1f));
        }
    }



    List<List<Vector2>> GenerateContours(bool[,] occupied, Vector2Int dim) {
        int[,] startIndices = new int[cellSize + 2, cellSize + 2];

        //for (int i = 0; i < dim.x; i++) {
        //    occupied[i, 0] = true;
        //    occupied[i, dim.y - 1] = true;
        //}
        //for (int i = 0; i < dim.y; i++) {
        //    occupied[0, i] = true;
        //    occupied[dim.x - 1, i] = true;
        //}

        byte[,] cellCases = new byte[dim.x - 1, dim.y - 1];

        for (int x = 0; x < dim.x - 1; x++) {
            for (int y = 0; y < dim.y - 1; y++) {

                cellCases[x, y] = (byte)((occupied[x, y] ? 1 : 0) +
                                        (occupied[x + 1, y] ? 2 : 0) +
                                        (occupied[x + 1, y + 1] ? 4 : 0) +
                                        (occupied[x, y + 1] ? 8 : 0));
            }
        }

        List<List<Vector2>> contours = new List<List<Vector2>>();

        for (int x = 0; x < dim.x - 1; x++) {
            for (int y = 0; y < dim.y - 1; y++) {
                List<Vector2> contour = new List<Vector2>();
                var coord = new Vector2Int(x, y);
                Direction prevDir = Direction.None;
                byte startCase = cellCases[coord.x, coord.y];
                while (true) {
                    //if (prevDir == Direction.None) {
                    //    if (coord.x < 0 || coord.x >= dim.x - 2 || coord.y < 0 || coord.y >= dim.y - 2) {
                    //        break;
                    //    }
                    //} else {
                    //    if (coord.x < 1 || coord.x >= dim.x - 1 || coord.y < 1 || coord.y >= dim.y - 1) {
                    //        break;
                    //    }
                    //}
                    if (coord.x < 0 || coord.x >= dim.x - 1 || coord.y < 0 || coord.y >= dim.y - 1) {
                        break;
                    }
                    byte currentCase = cellCases[coord.x, coord.y];
                    Direction dir = Direction.None;
                    if (currentCase == 0 || currentCase == 15) {//0
                        break;
                    } else if (currentCase != 5 && currentCase != 10) {//1
                                                                       //todo use array instead of switchcases

                        switch (currentCase) {
                            case 1:
                                dir = Direction.Bottom;
                                break;
                            case 2:
                                dir = Direction.Right;
                                break;
                            case 3:
                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
                                dir = Direction.Right;
                                break;
                            case 4:
                                dir = Direction.Top;
                                break;
                            case 6:
                                dir = Direction.Top;
                                break;
                            case 7:
                                dir = Direction.Top;
                                break;
                            case 8:
                                dir = Direction.Left;
                                break;
                            case 9:
                                //if (coord.x == 0) { dir = Direction.None; break; }
                                dir = Direction.Bottom;
                                break;
                            case 11:
                                dir = Direction.Right;
                                break;
                            case 12:
                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
                                dir = Direction.Left;
                                break;
                            case 13:
                                dir = Direction.Bottom;
                                break;
                            case 14:
                                dir = Direction.Left;
                                break;
                            default:
                                throw new InvalidOperationException();
                        }
                        cellCases[coord.x, coord.y] = 0;

                    } else {//2
                        switch (currentCase) {
                            case 5:
                                switch (prevDir) {
                                    case Direction.None:
                                    case Direction.Left:
                                        dir = Direction.Bottom;
                                        cellCases[coord.x, coord.y] = 7;
                                        break;
                                    case Direction.Right:
                                        dir = Direction.Top;
                                        cellCases[coord.x, coord.y] = 13;
                                        break;
                                    default:
                                        throw new InvalidOperationException();
                                }

                                break;
                            case 10:
                                switch (prevDir) {
                                    case Direction.None:
                                    case Direction.Top:
                                        dir = Direction.Left;
                                        cellCases[coord.x, coord.y] = 11;
                                        break;
                                    case Direction.Bottom:
                                        dir = Direction.Right;
                                        cellCases[coord.x, coord.y] = 14;
                                        break;
                                    default:
                                        throw new InvalidOperationException();
                                }
                                break;
                        }
                    }
                    switch (dir) {
                        case Direction.Top:
                            contour.Add(coord + new Vector2(0.5f, 1.0f));

                            coord += new Vector2Int(0, 1);
                            break;
                        case Direction.Bottom:
                            contour.Add(coord + new Vector2(0.5f, 0.0f));

                            coord += new Vector2Int(0, -1);
                            break;
                        case Direction.Left:
                            contour.Add(coord + new Vector2(0.0f, 0.5f));

                            coord += new Vector2Int(-1, 0);
                            break;
                        case Direction.Right:
                            contour.Add(coord + new Vector2(1.0f, 0.5f));

                            coord += new Vector2Int(1, 0);
                            break;
                        default:
                            throw new InvalidOperationException();
                    }
                    prevDir = dir;

                }

                contour.Reverse();
                Vector2 startpoint = contour.Count > 0 ? contour[0] : Vector2.negativeInfinity;
                coord = new Vector2Int(x, y);
                prevDir = Direction.None;
                while (true) {
                    //if (prevDir == Direction.None) {
                    //    if (coord.x < 0 || coord.x >= dim.x - 2 || coord.y < 0 || coord.y >= dim.y - 2) {
                    //        break;
                    //    }
                    //} else {
                    //    if (coord.x < 1 || coord.x >= dim.x - 1 || coord.y < 1 || coord.y >= dim.y - 1) {
                    //        break;
                    //    }
                    //}
                    if (coord.x < 0 || coord.x >= dim.x - 1 || coord.y < 0 || coord.y >= dim.y - 1) {
                        break;
                    }
                    //Convering edgecase
                    if (contour.Count > 1 && contour[contour.Count-1] == startpoint) {
                        break;
                    }

                    byte currentCase = cellCases[coord.x, coord.y];
                    if (prevDir == Direction.None) {
                        currentCase = startCase;
                    }
                    Direction dir = Direction.None;
                    if (currentCase == 0 || currentCase == 15) {//0
                        break;
                    } else if (currentCase != 5 && currentCase != 10) {//1
                                                                       //todo use array instead of switchcases

                        switch (currentCase) {
                            case 1:
                                dir = Direction.Left;
                                break;
                            case 2:
                                dir = Direction.Bottom;
                                break;
                            case 3:
                                //if(coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
                                dir = Direction.Left;
                                break;
                            case 4:
                                dir = Direction.Right;
                                break;
                            case 6:
                                dir = Direction.Bottom;
                                break;
                            case 7:
                                dir = Direction.Left;
                                break;
                            case 8:
                                dir = Direction.Top;
                                break;
                            case 9:
                                //if (coord.x == 0) { dir = Direction.None; break; }
                                dir = Direction.Top;
                                break;
                            case 11:
                                dir = Direction.Top;
                                break;
                            case 12:
                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
                                dir = Direction.Right;
                                break;
                            case 13:
                                dir = Direction.Right;
                                break;
                            case 14:
                                dir = Direction.Bottom;
                                break;
                            default:
                                throw new InvalidOperationException();
                        }
                        cellCases[coord.x, coord.y] = 0;

                    } else {//2
                        switch (currentCase) {
                            case 5:

                                switch (prevDir) {
                                    case Direction.None://because fwd search could change it dont write (is already done)
                                        dir = Direction.Right;
                                        break;
                                    case Direction.Top:
                                        dir = Direction.Right;
                                        cellCases[coord.x, coord.y] = 7;
                                        break;
                                    case Direction.Bottom:
                                        dir = Direction.Left;
                                        cellCases[coord.x, coord.y] = 13;
                                        break;
                                    default:
                                        throw new InvalidOperationException();
                                }

                                break;
                            case 10:
                                switch (prevDir) {
                                    case Direction.None://because fwd search could change it dont write (is already done)
                                        dir = Direction.Bottom;
                                        break;
                                    case Direction.Right:
                                        dir = Direction.Bottom;
                                        cellCases[coord.x, coord.y] = 11;
                                        break;
                                    case Direction.Left:
                                        dir = Direction.Top;
                                        cellCases[coord.x, coord.y] = 14;
                                        break;
                                    default:
                                        throw new InvalidOperationException();
                                }
                                break;
                        }
                    }
                    switch (dir) {
                        case Direction.Top:
                            contour.Add(coord + new Vector2(0.5f, 1.0f));

                            coord += new Vector2Int(0, 1);
                            break;
                        case Direction.Bottom:
                            contour.Add(coord + new Vector2(0.5f, 0.0f));

                            coord += new Vector2Int(0, -1);
                            break;
                        case Direction.Left:
                            contour.Add(coord + new Vector2(0.0f, 0.5f));

                            coord += new Vector2Int(-1, 0);
                            break;
                        case Direction.Right:
                            contour.Add(coord + new Vector2(1.0f, 0.5f));

                            coord += new Vector2Int(1, 0);
                            break;
                        default:
                            throw new InvalidOperationException();
                    }
                    prevDir = dir;
                }



                if (contour.Count > 0) {
                    if (contract) {
                        List<Vector2> contracted = new List<Vector2>();

                        for (int i = 0; i < contour.Count; i++) {
                            var n = ((contour[i] - contour[(i - 1 + contour.Count) % contour.Count]).normalized + (contour[(i + 1) % contour.Count] - contour[i]).normalized).normalized;
                            contracted.Add(contour[i] - new Vector2(n.y,-n.x)*4);
                        }
                        contours.Add(contracted);

                    } else {
                        contours.Add(contour);
                    }
                   
                    //if (coord.x >= 0 && coord.x < dim.x - 1 && coord.y >= 0 && coord.y < dim.y - 1 && startIndices[coord.x, coord.y] != 0) {
                    //    contour.AddRange(contours[startIndices[coord.x, coord.y] - 1]);
                    //    contours[startIndices[coord.x, coord.y] -1] = contour;
                    //    startIndices[x, y] = startIndices[coord.x, coord.y];
                    //} else {
                    //    contours.Add(contour);
                    //    startIndices[x, y] = contours.Count;
                    //}


                }
            }

        }


        //for (int i = 0; i < contours.Count; i++) {
        //    var contour = contours[i];
        //    if (contour[0].x < 0.5f || contour[0].x > cellSize || contour[0].y < 0.5f || contour[0].y > cellSize) {
        //        contour.RemoveAt(0);
        //    }
        //    if (contour[contour.Count - 1].x < 0.5f || contour[contour.Count - 1].x > cellSize || contour[contour.Count - 1].y < 0.5f || contour[contour.Count-1].y > cellSize) {
        //        contour.RemoveAt(contour.Count - 1);
        //    }
        //    if(contour.Count == 0) {
        //        contours.RemoveAt(i);
        //        i--;
        //    }
        //}




        //Debug.Log("pointCount default " + contours.Sum(val => val.Count));
        if (lineReductionTolerance > 0) {
            for (int i = 0; i < contours.Count; i++) {
                contours[i] = DouglasPeuckerReduction(contours[i], lineReductionTolerance);
            }
        }

        List<List<Vector2>> loopContours = new List<List<Vector2>>();
        List<List<Vector2>> openContours = new List<List<Vector2>>();
        for (int i = 0; i < contours.Count; i++) {
            var contour = contours[i];
            if (contour[0] == contour[contour.Count - 1]) {
                loopContours.Add(contour);
            } else {
                openContours.Add(contour);
            }
        }


        openContours = openContours.OrderBy(val => Vector2.SignedAngle(val[0] - (new Vector2(cellSize, cellSize) * 0.5f), new Vector2(1, 1))).ToList();

        List<List<Vector2>> edgeContours = new List<List<Vector2>>();
        edgeContours.AddRange(openContours);
        while (openContours.Count > 0) {
            
            var currentContour = openContours[0].ToList();
            openContours.RemoveAt(0);

            Vector2 startPoint = currentContour[0];

            Vector2 endpoint = currentContour[currentContour.Count -1];
            float endAngle = Vector2.SignedAngle(endpoint - (new Vector2(cellSize, cellSize) * 0.5f), new Vector2(1, 1));
            float startAngle = Vector2.SignedAngle(startPoint - (new Vector2(cellSize, cellSize) * 0.5f), new Vector2(1, 1));
            
            for (int j = 0; j < openContours.Count && startPoint != endpoint; j++) {
                var currentAngle = Vector2.SignedAngle(openContours[j][0] - (new Vector2(cellSize, cellSize) * 0.5f), new Vector2(1, 1));
                if(startAngle > endAngle && currentAngle > startAngle) {
                    break;
                }
                if (currentAngle > endAngle) {
                    int edgeIndex0 = Mathf.FloorToInt((endAngle +180) / 90);
                    int edgeIndex1 = Mathf.FloorToInt((currentAngle + 180) / 90);

                    //for (int i = edgeIndex0; i < edgeIndex1; i++) {
                    //    if(i == 0) {
                    //        currentContour.Add(new Vector2(0, cellSize));
                    //    }else if(i == 1) {
                    //        currentContour.Add(new Vector2(cellSize, cellSize));
                    //    } else if (i == 2) {
                    //        currentContour.Add(new Vector2(cellSize, 0));
                    //    } else if (i == 3) {
                    //        currentContour.Add(new Vector2(0, 0));
                    //    }
                    //}
                    currentContour.AddRange(openContours[j]);
                    openContours.RemoveAt(j);
                    endpoint = currentContour[currentContour.Count - 1];
                    endAngle = Vector2.SignedAngle(endpoint - (new Vector2(cellSize, cellSize) * 0.5f), new Vector2(1, 1));
                    j = 0;
                }
                
            }

            if (startPoint != endpoint) {
                //currentContour.Add(startPoint);
            }
            edgeContours.Add(currentContour);

        }

        //contours = edgeContours;

        //Debug.Log("pointCount reduced " + contours.Sum(val => val.Count));
        return contours;
        //debugcontours = contours;
        //Debug.Log("pointCount default " + debugcontours.Sum(val => val.Count));
        //
        //debugcontours2.Clear();
        //for (int i = 0; i < contours.Count; i++) {
        //    debugcontours2.Add(DouglasPeuckerReduction(contours[i], lineReductionTolerance));
        //}
        //Debug.Log("pointCount reduced " + debugcontours2.Sum(val => val.Count));


    }
    public float lineReductionTolerance = 0.05f;

    List<List<Vector2>> debugcontours = new List<List<Vector2>>();
    List<List<Vector2>> debugcontours2 = new List<List<Vector2>>();

    enum Direction {
        None,
        Top,
        Bottom,
        Left,
        Right
    }




    /// <summary>
    /// Uses the Douglas Peucker algorithm to reduce the number of points.
    /// </summary>
    /// <param name="Points">The points.</param>
    /// <param name="Tolerance">The tolerance.</param>
    /// <returns></returns>
    public static List<Vector2> DouglasPeuckerReduction
        (List<Vector2> Points, Double Tolerance) {
        if (Points == null || Points.Count < 3)
            return Points;

        Int32 firstPoint = 0;
        Int32 lastPoint = Points.Count - 1;
        List<Int32> pointIndexsToKeep = new List<Int32>();

        //Add the first and last index to the keepers
        pointIndexsToKeep.Add(firstPoint);
        pointIndexsToKeep.Add(lastPoint);

        //The first and the last point cannot be the same
        //while (Points[firstPoint].Equals(Points[lastPoint])) {
        //    lastPoint--;
        //}

        DouglasPeuckerReduction(Points, firstPoint, lastPoint,
        Tolerance, ref pointIndexsToKeep);

        List<Vector2> returnPoints = new List<Vector2>();
        pointIndexsToKeep.Sort();
        foreach (Int32 index in pointIndexsToKeep) {
            returnPoints.Add(Points[index]);
        }

        return returnPoints;
    }

    /// <summary>
    /// Douglases the peucker reduction.
    /// </summary>
    /// <param name="points">The points.</param>
    /// <param name="firstPoint">The first point.</param>
    /// <param name="lastPoint">The last point.</param>
    /// <param name="tolerance">The tolerance.</param>
    /// <param name="pointIndexsToKeep">The point index to keep.</param>
    private static void DouglasPeuckerReduction(List<Vector2>
        points, Int32 firstPoint, Int32 lastPoint, Double tolerance,
        ref List<Int32> pointIndexsToKeep) {
        Double maxDistance = 0;
        Int32 indexFarthest = 0;

        for (Int32 index = firstPoint; index < lastPoint; index++) {
            Double distance = PerpendicularDistance
                (points[firstPoint], points[lastPoint], points[index]);
            if (distance > maxDistance) {
                maxDistance = distance;
                indexFarthest = index;
            }
        }

        if (maxDistance > tolerance && indexFarthest != 0) {
            //Add the largest point that exceeds the tolerance
            pointIndexsToKeep.Add(indexFarthest);

            DouglasPeuckerReduction(points, firstPoint,
            indexFarthest, tolerance, ref pointIndexsToKeep);
            DouglasPeuckerReduction(points, indexFarthest,
            lastPoint, tolerance, ref pointIndexsToKeep);
        }
    }

    /// <summary>
    /// The distance of a point from a line made from point1 and point2.
    /// </summary>
    /// <param name="pt1">The PT1.</param>
    /// <param name="pt2">The PT2.</param>
    /// <param name="p">The p.</param>
    /// <returns></returns>
    public static Double PerpendicularDistance
        (Vector2 Point1, Vector2 Point2, Vector2 Point) {
        //Area = |(1/2)(x1y2 + x2y3 + x3y1 - x2y1 - x3y2 - x1y3)|   *Area of triangle
        //Base = v((x1-x2)²+(x1-x2)²)                               *Base of Triangle*
        //Area = .5*Base*H                                          *Solve for height
        //Height = Area/.5/Base
        if (Point1 == Point2) {
            return (Point1 - Point).magnitude;
        }
        Double area = Math.Abs(.5 * (Point1.x * Point2.y + Point2.x *
        Point.y + Point.x * Point1.y - Point2.x * Point1.y - Point.x *
        Point2.y - Point1.x * Point.y));
        Double bottom = Math.Sqrt(Math.Pow(Point1.x - Point2.x, 2) +
        Math.Pow(Point1.y - Point2.y, 2));
        Double height = area / bottom * 2;

        return height;

    }





    //    List<List<Vector2>> GenerateContours(bool[,] occupied, Vector2Int dim) {
    //        int[,] startIndices = new int[cellSize + 2, cellSize + 2];
    //
    //        //for (int i = 0; i < dim.x; i++) {
    //        //    occupied[i, 0] = true;
    //        //    occupied[i, dim.y - 1] = true;
    //        //}
    //        //for (int i = 0; i < dim.y; i++) {
    //        //    occupied[0, i] = true;
    //        //    occupied[dim.x - 1, i] = true;
    //        //}
    //
    //        byte[,] cellCases = new byte[dim.x-1, dim.y-1];
    //
    //        for (int x = 0; x < dim.x - 1; x++) {
    //            for (int y = 0; y < dim.y - 1; y++) {
    //
    //                cellCases[x,y] = (byte)((occupied[x  , y  ] ? 1 : 0) +
    //                                        (occupied[x+1, y  ] ? 2 : 0) +
    //                                        (occupied[x+1, y+1] ? 4 : 0) +
    //                                        (occupied[x  , y+1] ? 8 : 0));
    //            }
    //        }
    //
    //        List<List<Vector2>> contours = new List<List<Vector2>>();
    //
    //        for (int x = 0; x < dim.x - 1; x++) {
    //            for (int y = 0; y < dim.y - 1; y++) {
    //                List<Vector2> contour = new List<Vector2>();
    //                var coord = new Vector2Int(x, y);
    //                Direction prevDir = Direction.None;
    //                byte startCase = cellCases[coord.x, coord.y];
    //                while (true) {
    //                    //if (prevDir == Direction.None) {
    //                    //    if (coord.x < 0 || coord.x >= dim.x - 2 || coord.y < 0 || coord.y >= dim.y - 2) {
    //                    //        break;
    //                    //    }
    //                    //} else {
    //                    //    if (coord.x < 1 || coord.x >= dim.x - 1 || coord.y < 1 || coord.y >= dim.y - 1) {
    //                    //        break;
    //                    //    }
    //                    //}
    //                    if (coord.x < 0 || coord.x >= dim.x - 1 || coord.y < 0 || coord.y >= dim.y - 1) {
    //                        break;
    //                    }
    //                    byte currentCase = cellCases[coord.x, coord.y];
    //                    Direction dir = Direction.None;
    //                    if (currentCase == 0 || currentCase == 15) {//0
    //                        break;
    //                    } else if (currentCase != 5 && currentCase != 10) {//1
    //                                                                       //todo use array instead of switchcases
    //                        
    //                        switch (currentCase) {
    //                            case 1:
    //                                dir = Direction.Bottom;
    //                                break;
    //                            case 2:
    //                                dir = Direction.Right;
    //                                break;
    //                            case 3:
    //                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
    //                                dir = Direction.Right;
    //                                break;
    //                            case 4:
    //                                dir = Direction.Top;
    //                                break;
    //                            case 6:
    //                                dir = Direction.Top;
    //                                break;
    //                            case 7:
    //                                dir = Direction.Top;
    //                                break;
    //                            case 8:
    //                                dir = Direction.Left;
    //                                break;
    //                            case 9:
    //                                //if (coord.x == 0) { dir = Direction.None; break; }
    //                                dir = Direction.Bottom;
    //                                break;
    //                            case 11:
    //                                dir = Direction.Right;
    //                                break;
    //                            case 12:
    //                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
    //                                dir = Direction.Left;
    //                                break;
    //                            case 13:
    //                                dir = Direction.Bottom;
    //                                break;
    //                            case 14:
    //                                dir = Direction.Left;
    //                                break;
    //                            default:
    //                                throw new InvalidOperationException();
    //                        }
    //                        cellCases[coord.x, coord.y] = 0;
    //
    //                    } else {//2
    //                        switch (currentCase) {
    //                            case 5:
    //                                switch (prevDir) {
    //                                    case Direction.None:
    //                                    case Direction.Left:
    //                                        dir = Direction.Bottom;
    //                                        cellCases[coord.x, coord.y] = 7;
    //                                        break;
    //                                    case Direction.Right:
    //                                        dir = Direction.Top;
    //                                        cellCases[coord.x, coord.y] = 13;
    //                                        break;
    //                                    default:
    //                                        throw new InvalidOperationException();
    //                                }
    //
    //                                break;
    //                            case 10:
    //                                switch (prevDir) {
    //                                    case Direction.None:
    //                                    case Direction.Top:
    //                                        dir = Direction.Left;
    //                                        cellCases[coord.x, coord.y] = 11;
    //                                        break;
    //                                    case Direction.Bottom:
    //                                        dir = Direction.Right;
    //                                        cellCases[coord.x, coord.y] = 14;
    //                                        break;
    //                                    default:
    //                                        throw new InvalidOperationException();
    //                                }
    //                                break;
    //                        }
    //                    }
    //                    switch (dir) {
    //                        case Direction.Top:
    //                            if (coord.y == dim.y -2) {
    //                                if (currentCase == 6) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.5f, 1.0f));
    //                            }
    //                            coord += new Vector2Int(0, 1);
    //                            break;
    //                        case Direction.Bottom:
    //                            if (coord.y == 0) {
    //                                if (currentCase == 9) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.5f, 0.0f));
    //                            }
    //                            coord += new Vector2Int(0, -1);
    //                            break;
    //                        case Direction.Left:
    //                            if (coord.x == 0) {
    //                                if (currentCase == 12) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.0f, 0.5f));
    //                            }
    //                            coord += new Vector2Int(-1, 0);
    //                            break;
    //                        case Direction.Right:
    //                            if (coord.x == dim.x - 2) {
    //                                if (currentCase == 3) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(1.0f, 0.5f));
    //                            }
    //                            coord += new Vector2Int(1, 0);
    //                            break;
    //                        default:
    //                            throw new InvalidOperationException();
    //                    }
    //                    prevDir = dir;
    //
    //                }
    //               
    //                contour.Reverse();
    //                coord = new Vector2Int(x, y);
    //                prevDir = Direction.None;
    //                while (true) {
    //                    //if (prevDir == Direction.None) {
    //                    //    if (coord.x < 0 || coord.x >= dim.x - 2 || coord.y < 0 || coord.y >= dim.y - 2) {
    //                    //        break;
    //                    //    }
    //                    //} else {
    //                    //    if (coord.x < 1 || coord.x >= dim.x - 1 || coord.y < 1 || coord.y >= dim.y - 1) {
    //                    //        break;
    //                    //    }
    //                    //}
    //                    if (coord.x < 0 || coord.x >= dim.x - 1 || coord.y < 0 || coord.y >= dim.y - 1) {
    //                        break;
    //                    }
    //                    
    //                    byte currentCase = cellCases[coord.x, coord.y];
    //                    if (prevDir == Direction.None) {
    //                        currentCase = startCase;
    //                    }
    //                    Direction dir = Direction.None;
    //                    if (currentCase == 0 || currentCase == 15) {//0
    //                        break;
    //                    } else if (currentCase != 5 && currentCase != 10) {//1
    //                                                                       //todo use array instead of switchcases
    //
    //                        switch (currentCase) {
    //                            case 1:
    //                                dir = Direction.Left;
    //                                break;
    //                            case 2:
    //                                dir = Direction.Bottom;
    //                                break;
    //                            case 3:
    //                                //if(coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
    //                                dir = Direction.Left;
    //                                break;
    //                            case 4:
    //                                dir = Direction.Right;
    //                                break;
    //                            case 6:
    //                                dir = Direction.Bottom;
    //                                break;
    //                            case 7:
    //                                dir = Direction.Left;
    //                                break;
    //                            case 8:
    //                                dir = Direction.Top;
    //                                break;
    //                            case 9:
    //                                //if (coord.x == 0) { dir = Direction.None; break; }
    //                                dir = Direction.Top;
    //                                break;
    //                            case 11:
    //                                dir = Direction.Top;
    //                                break;
    //                            case 12:
    //                                //if (coord.x == 0 || coord.x == dim.x - 2) { dir = Direction.None; break; }
    //                                dir = Direction.Right;
    //                                break;
    //                            case 13:
    //                                dir = Direction.Right;
    //                                break;
    //                            case 14:
    //                                dir = Direction.Bottom;
    //                                break;
    //                            default:
    //                                throw new InvalidOperationException();
    //                        }
    //                        cellCases[coord.x, coord.y] = 0;
    //
    //                    } else {//2
    //                        switch (currentCase) {
    //                            case 5:
    //                               
    //                                switch (prevDir) {
    //                                    case Direction.None://because fwd search could change it dont write (is already done)
    //                                        dir = Direction.Right;
    //                                        break;
    //                                    case Direction.Top:
    //                                        dir = Direction.Right;
    //                                        cellCases[coord.x, coord.y] = 7;
    //                                        break;
    //                                    case Direction.Bottom:
    //                                        dir = Direction.Left;
    //                                        cellCases[coord.x, coord.y] = 13;
    //                                        break;
    //                                    default:
    //                                        throw new InvalidOperationException();
    //                                }
    //
    //                                break;
    //                            case 10:
    //                                switch (prevDir) {
    //                                    case Direction.None://because fwd search could change it dont write (is already done)
    //                                        dir = Direction.Bottom;
    //                                        break;
    //                                    case Direction.Right:
    //                                        dir = Direction.Bottom;
    //                                        cellCases[coord.x, coord.y] = 11;
    //                                        break;
    //                                    case Direction.Left:
    //                                        dir = Direction.Top;
    //                                        cellCases[coord.x, coord.y] = 14;
    //                                        break;
    //                                    default:
    //                                        throw new InvalidOperationException();
    //                                }
    //                                break;
    //                        }
    //                    }
    //                    switch (dir) {
    //                        case Direction.Top:
    //                            if (coord.y == dim.y - 2) {
    //                                if (currentCase == 9) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.5f, 1.0f));
    //                            }
    //                            coord += new Vector2Int(0, 1);
    //                            break;
    //                        case Direction.Bottom:
    //                            if (coord.y == 0) {
    //                                if (currentCase == 6) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.5f, 0.0f));
    //                            }
    //                            coord += new Vector2Int(0, -1);
    //                            break;
    //                        case Direction.Left:
    //                            if(coord.x == 0) {
    //                                if(currentCase == 3) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(0.0f, 0.5f));
    //                            }
    //                            coord += new Vector2Int(-1, 0);
    //                            break;
    //                        case Direction.Right:
    //                            if (coord.x == dim.x - 2) {
    //                                if (currentCase == 12) {
    //                                    contour.Add(coord + new Vector2(0.5f, 0.5f));
    //                                }
    //                            } else {
    //                                contour.Add(coord + new Vector2(1.0f, 0.5f));
    //                            }
    //                            coord += new Vector2Int(1, 0);
    //                            break;
    //                        default:
    //                            throw new InvalidOperationException();
    //                    }
    //                    prevDir = dir;
    //                }
    //
    //
    //
    //                if (contour.Count > 0) {
    //
    //                    //if (coord.x >= 0 && coord.x < dim.x - 1 && coord.y >= 0 && coord.y < dim.y - 1 && startIndices[coord.x, coord.y] != 0) {
    //                    //    contour.AddRange(contours[startIndices[coord.x, coord.y] - 1]);
    //                    //    contours[startIndices[coord.x, coord.y] -1] = contour;
    //                    //    startIndices[x, y] = startIndices[coord.x, coord.y];
    //                    //} else {
    //                    //    contours.Add(contour);
    //                    //    startIndices[x, y] = contours.Count;
    //                    //}
    //                    contours.Add(contour);
    //
    //
    //                }
    //            }
    //
    //        }
    //
    //
    //        //for (int i = 0; i < contours.Count; i++) {
    //        //    var contour = contours[i];
    //        //    if (contour[0].x < 0.5f || contour[0].x > cellSize || contour[0].y < 0.5f || contour[0].y > cellSize) {
    //        //        contour.RemoveAt(0);
    //        //    }
    //        //    if (contour[contour.Count - 1].x < 0.5f || contour[contour.Count - 1].x > cellSize || contour[contour.Count - 1].y < 0.5f || contour[contour.Count-1].y > cellSize) {
    //        //        contour.RemoveAt(contour.Count - 1);
    //        //    }
    //        //    if(contour.Count == 0) {
    //        //        contours.RemoveAt(i);
    //        //        i--;
    //        //    }
    //        //}
    //
    //
    //
    //
    //        Debug.Log("pointCount default " + contours.Sum(val => val.Count));
    //        if(lineReductionTolerance > 0) {
    //            for (int i = 0; i < contours.Count; i++) {
    //                contours[i] = DouglasPeuckerReduction(contours[i], lineReductionTolerance);
    //            }
    //        }
    //        
    //        Debug.Log("pointCount reduced " + contours.Sum(val => val.Count));
    //        return contours;
    //        //debugcontours = contours;
    //        //Debug.Log("pointCount default " + debugcontours.Sum(val => val.Count));
    //        //
    //        //debugcontours2.Clear();
    //        //for (int i = 0; i < contours.Count; i++) {
    //        //    debugcontours2.Add(DouglasPeuckerReduction(contours[i], lineReductionTolerance));
    //        //}
    //        //Debug.Log("pointCount reduced " + debugcontours2.Sum(val => val.Count));
    //
    //
    //    }
    //    public float lineReductionTolerance = 0.05f;
    //
    //    List<List<Vector2>> debugcontours = new List<List<Vector2>>();
    //    List<List<Vector2>> debugcontours2 = new List<List<Vector2>>();
    //
    //    enum Direction {
    //        None,
    //        Top,
    //        Bottom,
    //        Left,
    //        Right
    //    }
    //
    //
    //
    //
    //    /// <summary>
    //    /// Uses the Douglas Peucker algorithm to reduce the number of points.
    //    /// </summary>
    //    /// <param name="Points">The points.</param>
    //    /// <param name="Tolerance">The tolerance.</param>
    //    /// <returns></returns>
    //    public static List<Vector2> DouglasPeuckerReduction
    //        (List<Vector2> Points, Double Tolerance) {
    //        if (Points == null || Points.Count < 3)
    //            return Points;
    //
    //        Int32 firstPoint = 0;
    //        Int32 lastPoint = Points.Count - 1;
    //        List<Int32> pointIndexsToKeep = new List<Int32>();
    //
    //        //Add the first and last index to the keepers
    //        pointIndexsToKeep.Add(firstPoint);
    //        pointIndexsToKeep.Add(lastPoint);
    //
    //        //The first and the last point cannot be the same
    //        //while (Points[firstPoint].Equals(Points[lastPoint])) {
    //        //    lastPoint--;
    //        //}
    //
    //        DouglasPeuckerReduction(Points, firstPoint, lastPoint,
    //        Tolerance, ref pointIndexsToKeep);
    //
    //        List<Vector2> returnPoints = new List<Vector2>();
    //        pointIndexsToKeep.Sort();
    //        foreach (Int32 index in pointIndexsToKeep) {
    //            returnPoints.Add(Points[index]);
    //        }
    //
    //        return returnPoints;
    //    }
    //
    //    /// <summary>
    //    /// Douglases the peucker reduction.
    //    /// </summary>
    //    /// <param name="points">The points.</param>
    //    /// <param name="firstPoint">The first point.</param>
    //    /// <param name="lastPoint">The last point.</param>
    //    /// <param name="tolerance">The tolerance.</param>
    //    /// <param name="pointIndexsToKeep">The point index to keep.</param>
    //    private static void DouglasPeuckerReduction(List<Vector2>
    //        points, Int32 firstPoint, Int32 lastPoint, Double tolerance,
    //        ref List<Int32> pointIndexsToKeep) {
    //        Double maxDistance = 0;
    //        Int32 indexFarthest = 0;
    //
    //        for (Int32 index = firstPoint; index < lastPoint; index++) {
    //            Double distance = PerpendicularDistance
    //                (points[firstPoint], points[lastPoint], points[index]);
    //            if (distance > maxDistance) {
    //                maxDistance = distance;
    //                indexFarthest = index;
    //            }
    //        }
    //
    //        if (maxDistance > tolerance && indexFarthest != 0) {
    //            //Add the largest point that exceeds the tolerance
    //            pointIndexsToKeep.Add(indexFarthest);
    //
    //            DouglasPeuckerReduction(points, firstPoint,
    //            indexFarthest, tolerance, ref pointIndexsToKeep);
    //            DouglasPeuckerReduction(points, indexFarthest,
    //            lastPoint, tolerance, ref pointIndexsToKeep);
    //        }
    //    }
    //
    //    /// <summary>
    //    /// The distance of a point from a line made from point1 and point2.
    //    /// </summary>
    //    /// <param name="pt1">The PT1.</param>
    //    /// <param name="pt2">The PT2.</param>
    //    /// <param name="p">The p.</param>
    //    /// <returns></returns>
    //    public static Double PerpendicularDistance
    //        (Vector2 Point1, Vector2 Point2, Vector2 Point) {
    //        //Area = |(1/2)(x1y2 + x2y3 + x3y1 - x2y1 - x3y2 - x1y3)|   *Area of triangle
    //        //Base = v((x1-x2)²+(x1-x2)²)                               *Base of Triangle*
    //        //Area = .5*Base*H                                          *Solve for height
    //        //Height = Area/.5/Base
    //        if(Point1 == Point2) {
    //            return (Point1 - Point).magnitude;
    //        }
    //        Double area = Math.Abs(.5 * (Point1.x * Point2.y + Point2.x *
    //        Point.y + Point.x * Point1.y - Point2.x * Point1.y - Point.x *
    //        Point2.y - Point1.x * Point.y));
    //        Double bottom = Math.Sqrt(Math.Pow(Point1.x - Point2.x, 2) +
    //        Math.Pow(Point1.y - Point2.y, 2));
    //        Double height = area / bottom * 2;
    //
    //        return height;
    //
    //    }


}

//Heap from https://www.youtube.com/watch?v=3Dw5d7PlcTM
//T in this case will be Node
//T : IHeapItem<T> means that the Node has to implement the interface
public class Heap<T> where T : IHeapItem<T> {
    //The array that will hold the heap
    private T[] items;
    //How many nodes we have stored in the heap
    private int currentItemCount;



    //How many items can we have in the heap?
    public Heap(int maxHeapSize) {
        items = new T[maxHeapSize];
    }



    //Add new item to the heap
    public void Add(T item) {
        //Do we have room to add it?
        if (currentItemCount + 1 > items.Length) {
            //Debug.Log("Cant add item to heap becuse it's full");

            return;
        }

        item.HeapIndex = currentItemCount;

        //Add the item to the end of the array
        items[currentItemCount] = item;

        //But it may belong to another position in the heap
        SortUp(item);

        currentItemCount += 1;
    }



    //Remove the first item from the heap, which is the node with the lowest f cost
    public T RemoveFirst() {
        T firstItem = items[0];

        currentItemCount -= 1;

        //To resort the heap, we add the last item in the array to the first position in the array
        items[0] = items[currentItemCount];
        items[0].HeapIndex = 0;

        //And then move the first item to where it belongs in the array
        SortDown(items[0]);

        return firstItem;
    }



    //How many items do we have in the heap?
    public int Count {
        get {
            return currentItemCount;
        }
    }



    //Does the heap contain this item?
    public bool Contains(T item) {
        return Equals(items[item.HeapIndex], item);
    }



    //Update an item already in the heap, but we need to change its priority in the heap
    public void UpdateItem(T item) {
        //This is for pathfinding so we only need to add better nodes and thus only need to sort up
        SortUp(item);
    }



    //Clear the array
    public void Clear() {
        Array.Clear(items, 0, items.Length);

        currentItemCount = 0;
    }



    //
    // Heap mechanics
    //

    //Sorts and item down in the array to the position where it belongs
    private void SortDown(T item) {
        while (true) {
            //From heap index to array index
            int childIndexLeft = item.HeapIndex * 2 + 1;
            int childIndexRight = item.HeapIndex * 2 + 2;

            int swapIndex = 0;

            //Do we have a children to the left
            if (childIndexLeft < currentItemCount) {
                swapIndex = childIndexLeft;

                //But we also need to check if we have a children to the right
                if (childIndexRight < currentItemCount) {
                    //Compare the left and the right node, to find if we should swap with the left or the right node
                    if (items[childIndexLeft].CompareTo(items[childIndexRight]) < 0) {
                        swapIndex = childIndexRight;
                    }
                }

                if (item.CompareTo(items[swapIndex]) < 0) {
                    Swap(item, items[swapIndex]);
                } else {
                    return;
                }
            } else {
                return;
            }
        }
    }



    //Sorts an item up in the array to the position where it belongs
    private void SortUp(T item) {
        //From heap index to array index
        int parentIndex = (item.HeapIndex - 1) / 2;

        while (true) {
            T parentItem = items[parentIndex];

            //If item has a lower f cost than the parent
            if (item.CompareTo(parentItem) > 0) {
                Swap(item, parentItem);
            } else {
                break;
            }

            parentIndex = (item.HeapIndex - 1) / 2;
        }
    }



    //Swap 2 items in the heap, which is the same as moving one item up (or down) and the other item down (or up)
    private void Swap(T itemA, T itemB) {
        items[itemA.HeapIndex] = itemB;
        items[itemB.HeapIndex] = itemA;

        //We also need to swap the heap indexes
        int itemAIndex = itemA.HeapIndex;

        itemA.HeapIndex = itemB.HeapIndex;
        itemB.HeapIndex = itemAIndex;
    }
}



//Each node has to implement this, so both HeapIndex and CompareTo
public interface IHeapItem<T> : IComparable<T> {
    int HeapIndex {
        get;
        set;
    }
}

