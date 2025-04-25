using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static TruMirManager.MIRMainController;

namespace TruMirManager
{
    public class MIRManager : MonoBehaviour
    {

        public string robotIP = "192.168.12.20";
        public string robotID;

        // 3: run, 4: pause, 5: moving, 11: manual control
        // -1 not connected
        public int MIRStateId = -1;
        public string MIRstatus  = "";
        public string MIRmapID  = "";
        public string url  = "";
        public float linearVelocity  = 0;
        public float angularVelocity  = 0;
        public float battery_percentage  = 0;
        public string mission_text /*{ get; private set; } = ""*/;

        public int currentMissionQueueID /*{ get; private set; }*/ = 0;

        public string currentOrder  = "";

        public string MiRName  = "";
        public string robotName = "";

        public int lastMissionQueueID = -1;
        public bool connectionEstablished = false;


        public static MIRManager main;
        private void Awake()
        {
            main = this;
        }

        // Start is called before the first frame update
        void Start()
        {
            ConnectToMIR();
        }

        // Update is called once per frame
        void Update()
        {
            if (testSaveDocking)
            {
                testSaveDocking = false;


            }
            if (Input.GetKeyDown(KeyCode.P))
                RunAgainRobot();
        }

        public bool testSaveDocking = false;

        public void RunRobot()
        {
            if (MIRStateId != 3 && MIRStateId != 5)
            {
                StartCoroutine(MIRMainController.main.IERunRobot(url));
            }
        }

        public void PauseRobot()
        {
            MIRMainController.main.StopRobot(url);
        }

        public void RunAgainRobot()
        {
            MIRMainController.main.RunRobot(url);
        }

        public void ClearMissions()
        {
            MIRMainController.main.ClearMissions(url);
        }

        public void RunMission(string t_missionID = "1fa03a55-f283-11ee-9883-94c691159d44")
        {
            RunAgainRobot();
            lastMissionQueueID = MIRMainController.main.RunMission(url, t_missionID);
            StartCoroutine(CheckMission());
        }
        public IEnumerator RunMissionAsync(string t_missionID = "1fa03a55-f283-11ee-9883-94c691159d44") {
            RunAgainRobot();
            lastMissionQueueID = MIRMainController.main.RunMission(url, t_missionID);
            yield return CheckMission();
        }
        public void ContinueMission()
        {
            RunAgainRobot();
            StartCoroutine(CheckMission());
        }

        public void UpdateDockingMission(string t_guidMarker, string t_missionID = "1fa03a55-f283-11ee-9883-94c691159d44")
        {
            MIRMainController.main.UpdateDockingMission(url, t_missionID, t_guidMarker);
        }

        public void SaveMarkers(Vector3 t_PoseMarker, List<string> t_markerNames, List<Vector3> t_OffsetPoses)
        {
            for (int i = 0; i < t_markerNames.Count; i++)
            {
                MIRMainController.main.SaveDockerOnMir(MIRmapID, url, t_markerNames[i], new Vector2(t_PoseMarker.x, t_PoseMarker.y), t_PoseMarker.z,
                    new Vector2(t_OffsetPoses[i].x, t_OffsetPoses[i].y), t_OffsetPoses[i].z);
            }
        }


        public void GoToTarget(Vector2 pose, float orientation)
        {
            lastMissionQueueID = MIRMainController.main.MoveToTarget(url, pose, orientation);
            RunAgainRobot();
            StartCoroutine(CheckMission());
        }

        private IEnumerator CheckMission()
        {
            var wait = new WaitForSeconds(2);
            while (true)
            {
                if (MIRMainController.main.GetStatusMissionQueue(url, lastMissionQueueID) == "Done")
                {
                    Debug.Log("Mission Done");
                    lastMissionQueueID = -1;
                    break;
                }
                yield return wait;
            }
        }


        public void InitMIR(string t_ip, string t_robotID)
        {
            if (!connectionEstablished)
            {
                robotIP = t_ip;
                robotID = t_robotID;
                url = MIRMainController.main.GetAddressMIRAPI(robotIP);

                //StartCoroutine(MIRMainController.main.GetMIRStatus2(url));


                StartCoroutine(SetMIRPosition(callback =>
                {
                    if (callback)
                    {

                        // Mir Connected
                    }
                }));
            }

        }

        public void PingMiR(string t_ip, System.Action<bool, string> callback)
        {
            url = MIRMainController.main.GetAddressMIRAPI(t_ip);
            Debug.Log("url:" + url);
            var t_r = MIRMainController.main.PingMir(url);
            if (t_r == null)
            {
                callback?.Invoke(false, "");
            }
            else
            {
                callback?.Invoke(true, t_r.robot_name + " " + t_r.serial_number);

            }
        }

        public void ConnectToMIR()
        {
            url = MIRMainController.main.GetAddressMIRAPI(robotIP);
           // robotGameObject.SetActive(true);

            //StartCoroutine(MIRMainController.main.GetMIRStatus2(url));
            StartCoroutine(SetMIRPosition());
        }

        public void GetMarker()
        {
            var pos = MIRMainController.main.GetPosMarker(url, "Elabo marker 6", MIRmapID);
            
            Debug.Log("Pos Marker = " + pos[0]);
            Debug.Log("Pos Marker = " + pos[1]);
        }
        public Vector3 GetMarkerPos(string guidMarker) {
            return MIRMainController.main.GetPosition(url, guidMarker);
        }

        public string FindGuidMarker(string t_markerName)
        {
            return MIRMainController.main.FindGuidMarker(url, MIRmapID, t_markerName);
        }

        public void GetPoseNames(System.Action<string[], string[]> callback)
        {
            MIRMainController.main.GetPoseNames(url, MIRmapID, (n, g) =>
            {
                callback(n, g);
            });
        }

        public Vector3[] GetPositionWithGuid(string t_guid)
        {
            return MIRMainController.main.GetPositionWithGuid(url, t_guid);
        }



        public void GetMarkerNames(System.Action<string[], string[]> callback)
        {
            MIRMainController.main.GetMarkerNames(url, MIRmapID, (n, g) =>
            {
                callback(n, g);
            });
        }
        public void GetMarkers(System.Action<List<MirMapPositionData>> callback) {
            MIRMainController.main.GetMarkers(url, MIRmapID, (n) => {
                callback(n);
            });
        }

        public void UpdateMarkerOffset(string guid, Vector3 offset)
        {
            MIRMainController.main.UpdatePosMarker(url, guid, offset, true);
        }

        public void TestUpdateMarker()
        {
            MIRMainController.main.UpdatePosMarker(url, "Elabo marker 6", new Vector3(10.4f, 10.4f, -15), false);
        }

        public MIRMainController.MirMapData currentMetaDataMiR { private set; get; }
        public void GetMirMapData(System.Action<MIRMainController.MirMapData> callback)
        {
            if (connectionEstablished)
            {
                var t_mapdata = MIRMainController.main.GetMapData(url, MIRmapID);
                currentMetaDataMiR = t_mapdata;
                callback?.Invoke(t_mapdata);
            }
            else
                callback?.Invoke(null);
        }


        public void UpdateMapShapes(Vector2 new_offset, float scaleValue, int height_newmap)
        {

            currentMetaDataMiR.meta_data.layers.oneway.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaprefs_preferred.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaprefs_unpreferred.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaprefs_forbidden.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaprefs_critical.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_speed.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_blink.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_sound.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_door.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_disable_localization.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_look_ahead_distance.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.bluetooth.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.emergency_zone.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.walls.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.positions.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.floor.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_sound_and_light_zone.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_planner_zone.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_io.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_fleet_and_emergency.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
            currentMetaDataMiR.meta_data.layers.areaevents_evacuation.UpdatePose(new_offset, scaleValue, currentMetaDataMiR.meta_data.height, height_newmap);
        }


        public Vector2 CalculateNewPose(int x, int y, Vector2 new_offset, float scaleValue)
        {

            Vector2 realposOld = new Vector2((float)x * currentMetaDataMiR.resolution + currentMetaDataMiR.origin_x, (float)y * currentMetaDataMiR.resolution + currentMetaDataMiR.origin_y);

            Vector2 indexNew = (realposOld - new_offset) * scaleValue;
            return indexNew;
        }


        public void ChangeMap( Vector2 origin, byte[] base_map_walls, byte[] base_map_floor, byte[] map,
            int width, int height)
        {
            MIRMainController.main.ChangeMetaDataMap(url, MIRmapID, currentMetaDataMiR, origin, base_map_walls, base_map_floor, map, width, height);
        }






        public void SaveMirImageOnFolder(System.Action<string> callback, string t_fileName = "map.png")
        {
            if (connectionEstablished)
            {
                var t_imgdata = MIRMainController.main.GetMapImage(url, MIRmapID);
                var pathImage = Application.persistentDataPath + "/" + t_fileName;
                File.WriteAllBytes(pathImage, t_imgdata);
                callback?.Invoke(pathImage);
            }
            else
                callback?.Invoke("");
        }

        public void GetImageData(System.Action<byte[]> callback, string t_fileName = "map.png")
        {
            var t_path = Application.persistentDataPath + "/" + t_fileName;
            if (File.Exists(t_path))
            {

                byte[] img = File.ReadAllBytes(t_path);
                callback?.Invoke(img);
            }
            else
            {
                if (connectionEstablished)
                {
                    var t_imgdata = MIRMainController.main.GetMapImage(url, MIRmapID);
                    callback?.Invoke(t_imgdata);
                }
                else
                    callback?.Invoke(null);
            }



        }


        private void OnEnable()
        {
            if (connectionEstablished)
            {
                StartCoroutine(SetMIRPosition());
            }
        }

        private IEnumerator SetMIRPosition(System.Action<bool> connected = null)
        {
            bool checkConnectivity = false;
            bool callbackresponse = false;
            //MIRMainController.main.StartWebRequest(url);
            yield return new WaitForSeconds(1f);
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                callbackresponse = false;
                MIRMainController.main.GetMIRStatus(url, callback =>
                {
                    var t_mirstatus = callback;
                    if (t_mirstatus != null)
                    {
                    //if (MIRmapID != "" && MIRmapID != t_mirstatus.map_id)
                    //{
                    //    SaveMirImageOnFolder(s => { });
                    //}
                    //if (robotGameObject.activeSelf)
                    //    robotGameObject.SetActive(true);
                    //robotGameObject.transform.position = new Vector3(t_mirstatus.position.x, robotGameObject.transform.position.y, t_mirstatus.position.y);
                    //    robotGameObject.transform.eulerAngles = new Vector3(0, -t_mirstatus.position.orientation, 0);

                        MIRstatus = t_mirstatus.state_text;
                        MIRStateId = t_mirstatus.state_id;
                        MIRmapID = t_mirstatus.map_id;
                        linearVelocity = t_mirstatus.velocity.linear;
                        angularVelocity = t_mirstatus.velocity.angular;
                        battery_percentage = t_mirstatus.battery_percentage;
                        mission_text = t_mirstatus.mission_text;
                        MiRName = t_mirstatus.robot_name + " " + t_mirstatus.serial_number;
                        robotName = t_mirstatus.robot_name;
                        connectionEstablished = true;
                        if (!checkConnectivity)
                        {

                            connected?.Invoke(true);
                            checkConnectivity = true;
                        }

                        if (currentMissionQueueID != t_mirstatus.mission_queue_id)
                        {
                            if (t_mirstatus.mission_queue_id == 0)
                            {
                                currentOrder = "None";
                            }
                            else
                            {
                                // new order
                                // get mission id
                                var q_m = MIRMainController.main.GetMissionQueue(url, t_mirstatus.mission_queue_id);
                                var g_m = MIRMainController.main.GetMissionData(url, q_m.mission_id);
                                //var g_m = MIRMainController.main.GetMissionInfo(url, q_m.mission_id);
                                currentOrder = g_m.name;
                                //var listTruPositionData = MIRMainController.main.GetPoseInformtation(url, MIRmapID);
                                //string del_order = "->";
                                //for (int i = 0; i < g_m.Count; i++)
                                //{
                                //    if (i == g_m.Count - 1)
                                //        del_order = "";
                                //    int index = listTruPositionData.truPositionData.FindIndex(x => x.guid == g_m[i]);
                                //    if (index >= 0)
                                //    {
                                //        currentOrder += listTruPositionData.truPositionData[index].name + del_order;
                                //    }
                                //}
                            }

                        }
                        currentMissionQueueID = t_mirstatus.mission_queue_id;
                    }
                    else
                    {
                        //robotGameObject.SetActive(false);
                        MIRstatus = "No Connection";
                        if (!checkConnectivity)
                        {
                            connected?.Invoke(false);
                            checkConnectivity = true;
                        }
                        connectionEstablished = false;
                    }
                    callbackresponse = true;
                });

                while (true)
                {
                    if (callbackresponse)
                        break;
                    yield return new WaitForSeconds(0.1f);
                }

                if (!connectionEstablished)
                    yield return new WaitForSeconds(3f);
            }

        }


        public string GetDetailMiR()
        {
            string det = string.Format("MiR Status: {0}\n" +
                "Battery Percentage: {1}%\n" +
                "Mission Text: {2}\n"
                , MIRstatus, battery_percentage.ToString("F0"), mission_text);
            return det;
        }

        public void CallbackMiRcommnad()
        {

        }


        public IEnumerator ShowMap(SpriteRenderer spriteRenderer)
        {
            bool savedImage = false;
            string t_path = "";
            SaveMirImageOnFolder(callback =>
            {
                t_path = callback;
                savedImage = true;
            }, MiRName + ".png");
            while (true)
            {
                if (savedImage)
                    break;
                yield return new WaitForSeconds(0.1f);
            }
            bool reciveddata = false;
            byte[] t_imagedata = new byte[0];

            GetImageData(callback =>
            {
                t_imagedata = new byte[callback.Length];
                callback.CopyTo(t_imagedata, 0);
                reciveddata = true;

            }, MiRName + ".png");

            while (true)
            {
                if (reciveddata)
                    break;
                yield return new WaitForSeconds(0.1f);
            }
            Debug.Log("reciveddata:" + reciveddata);

            Texture2D txt = new Texture2D(1, 1);
            txt.LoadImage(t_imagedata);

            Vector2 t_size = new Vector2(txt.width / 20, txt.height / 20);
            Vector2 offsetMap = new Vector2();
            //plane.localScale = new Vector3(t_size.x / 10, 1, t_size.y / 10) * 1.3f;
            Vector3 planeposition = new Vector3(t_size.x / 2 + offsetMap.x, 0, t_size.y / 2 + offsetMap.y);

           

            spriteRenderer.transform.localScale = new Vector3(1, 1, 1);
            var mapImage = Sprite.Create(txt, new Rect(0, 0, txt.width, txt.height), new Vector2(0, 0));
            spriteRenderer.sprite = mapImage;
            Vector3 t_scaleImage = spriteRenderer.bounds.extents * 2;
            spriteRenderer.transform.localScale = new Vector3(t_size.x / t_scaleImage.x,
                t_size.y / t_scaleImage.z, 1);
            spriteRenderer.transform.position = new Vector3(planeposition.x - spriteRenderer.bounds.extents.x, -1,
                planeposition.z - spriteRenderer.bounds.extents.z);
        }

        private void OnMouseDown()
        {
            //ServerManagerTruMiR.main.SelectDropDown(int.Parse(robotID));
        }
    }
}