using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace TruMirManager
{

    public class MIRMainController : MonoBehaviour
    {

        public static MIRMainController main;

        private void Awake()
        {
            main = this;
        }

        // Start is called before the first frame update
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {

        }

        public string GetAddressMIRAPI(string t_ipMIR)
        {
            return "http://" + t_ipMIR + "/api/v2.0.0/";
        }

        public static string GetAddressAPI(string t_ipMIR)
        {
            return "http://" + t_ipMIR + "/api/v2.0.0/";
        }

        public MirStatus PingMir(string t_url)
        {
            var webreq = CreateWebRequest(t_url, "status");
            webreq.Timeout = 1000;
            try
            {
                string responseText = GetWebResponse(webreq);
                MirStatus mirData = JsonUtility.FromJson<MirStatus>(responseText);
                mirStatusData = mirData;
                return mirData;
            }
            catch
            {
                return null;
            }
        }

        public void GetMIRStatus(string t_url, System.Action<MirStatus> callback = null)
        {
            var webreq = CreateWebRequest(t_url, "status");
            try
            {
                string responseText = GetWebResponse(webreq);
                MirStatus mirData = JsonUtility.FromJson<MirStatus>(responseText);
                mirStatusData = mirData;

                callback?.Invoke(mirData);
            }
            catch
            {
                callback?.Invoke(null);
            }
        }

        // Todo: it should be updated to callback
        public MirStatus mirStatusData;

        public void StartWebRequest(string t_url)
        {
            HttpWebRequest webRequest = CreateWebRequest(t_url, "status");
            webRequest.BeginGetResponse(new AsyncCallback(FinishWebRequest), webRequest);

        }

        public ListTruPositionData GetPoseInformtation(string t_url, string t_mapID)
        {
            List<string> t_names = new List<string>();
            List<string> t_guids = new List<string>();
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            //Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);
            ListTruPositionData truPositionData = new ListTruPositionData();
            foreach (var mp in mapPositions.positions)
            {
                var res = GetGeneralPositionWithGuid(t_url, mp.guid);
                truPositionData.truPositionData.Add(new TruPositionData()
                {
                    guid = mp.guid,
                    name = mp.name,
                    pose = new Vector2(res.x, res.y),
                    orientation = res.z,
                });
            }
            return truPositionData;
        }

        public Vector3 GetGeneralPositionWithGuid(string t_url, string t_guid)
        {
            var webreqmarker = CreateWebRequest(t_url, "positions/" + t_guid);
            string responsemarker = GetWebResponse(webreqmarker);
            //Debug.Log("responsemarker = " + responsemarker);
            var marker = JsonUtility.FromJson<MIRPositionsData>(responsemarker);

            Vector3 res = new Vector3(marker.pos_x, marker.pos_y, marker.orientation);

            return res;
        }

        public List<string> GetMissionInfo(string t_url, string t_mission_id)
        {
            var webreqmissions = CreateWebRequest(t_url, "missions/" + t_mission_id + "/actions");
            string responseTextmissions = GetWebResponse(webreqmissions);
            responseTextmissions = "{\"missions\":" + responseTextmissions + "}";
            Debug.Log("MakeTruMissionOnMiR responseTextmissions: " + responseTextmissions);
            ListActionData actionData = JsonUtility.FromJson<ListActionData>(responseTextmissions);
            List<string> guidsMissions = new List<string>();

            foreach (var b in actionData.missions)
            {
                foreach (var p in b.parameters)
                {
                    if (p.id == "position")
                    {
                        guidsMissions.Add(p.value);
                    }
                    else if (p.id == "time")
                    {
                        Debug.Log("value: " + p.value);
                    }
                    else if (p.id == "marker")
                    {
                        guidsMissions.Add(p.value);
                    }
                }
            }
            return guidsMissions;
        }

        public ResultGetMissions GetMissionData(string t_url, string mission_id)
        {
            var webreq = CreateWebRequest(t_url, "missions/" + mission_id);
            string responseText = GetWebResponse(webreq);
            ResultGetMissions resultGetMissions = JsonUtility.FromJson<ResultGetMissions>(responseText);
            return resultGetMissions;
        }

        public void FinishWebRequest(IAsyncResult result)
        {
            HttpWebResponse response = (result.AsyncState as HttpWebRequest).EndGetResponse(result) as HttpWebResponse;

            var encoding = ASCIIEncoding.ASCII;
            using (Stream stream = response.GetResponseStream())
            {
                using (var reader = new System.IO.StreamReader(stream, encoding))
                {
                    string responseText = reader.ReadToEnd();
                    mirStatusData = JsonUtility.FromJson<MirStatus>(responseText);
                }
            }
        }

        public byte[] GetMapImage(string t_url, string t_MIRmapID)
        {

            var webreq = CreateWebRequest(t_url, "maps/" + t_MIRmapID);
            Debug.Log("t_url: " + t_url + " ; t_MIRmapID: " + t_MIRmapID);
            string responseText = GetWebResponse(webreq);
            try
            {
                MirMapData mirData = JsonUtility.FromJson<MirMapData>(responseText);
                byte[] decodedBytes = Convert.FromBase64String(mirData.map);
                byte[] data = Convert.FromBase64String(mirData.metadata);
                string decodedString = System.Text.Encoding.UTF8.GetString(data);

                string layers = "";
                if (decodedString.Contains("\"layers\":{"))
                {
                    int index = decodedString.IndexOf("\"layers\":{");

                    layers = decodedString.Substring(index, decodedString.Length - 1 - index);
                }
                mirData.meta_data = JsonUtility.FromJson<MirMetaData>(decodedString);
                mirData.meta_data.SetLayers(layers);

                byte[] imagewall = Convert.FromBase64String(mirData.meta_data.base_map_walls);
                return decodedBytes;
            }
            catch
            {
                return null;
            }
        }

        public MirMapData GetMapData(string t_url, string t_MIRmapID)
        {

            var webreq = CreateWebRequest(t_url, "maps/" + t_MIRmapID);
            Debug.Log("t_url: " + t_url + " ; t_MIRmapID: " + t_MIRmapID);
            string responseText = GetWebResponse(webreq);
            try
            {
                MirMapData mirData = JsonUtility.FromJson<MirMapData>(responseText);
                mirData.map_bytes = Convert.FromBase64String(mirData.map);
                byte[] data = Convert.FromBase64String(mirData.metadata);
                string decodedString = System.Text.Encoding.UTF8.GetString(data);

                string layers = "";
                if (decodedString.Contains("\"layers\":{"))
                {
                    int index = decodedString.IndexOf("\"layers\":{");

                    layers = decodedString.Substring(index, decodedString.Length - 1 - index);
                }
                mirData.meta_data = JsonUtility.FromJson<MirMetaData>(decodedString);
                Debug.Log(JsonUtility.ToJson(mirData.meta_data));

                byte[] imagewall = Convert.FromBase64String(mirData.meta_data.base_map_walls);
                return mirData;
            }
            catch
            {
                return null;
            }
        }


        public void ChangeMetaDataMap(string t_url, string t_guid, MIRMainController.MirMapData t_oldData, Vector2 origin, byte[] base_map_walls, byte[] base_map_floor, byte[] map,
            int width, int height)
        {
            MIRMainController.MirMapDataPut mirmap = new MirMapDataPut();
            mirmap.origin_x = origin.x;
            mirmap.origin_y = origin.y;
            mirmap.map = Convert.ToBase64String(map);

            MirMetaData mirMetaData = new MirMetaData();
            mirMetaData.base_map_floor = Convert.ToBase64String(base_map_floor);
            mirMetaData.base_map_walls = Convert.ToBase64String(base_map_walls);

            mirMetaData.width = width;
            mirMetaData.height = height;
            mirMetaData.new_mappicture = true;
            mirMetaData.render_nav_maps = true;
            mirMetaData.layers = t_oldData.meta_data.layers;

            string t_meta_data = JsonUtility.ToJson(mirMetaData);

            Debug.Log(t_meta_data);
            //Debug.Log(t_oldData.meta_data.GetLayers());
            //
            //t_meta_data = t_meta_data.Substring(0, t_meta_data.Length - 1) + "," + t_oldData.meta_data.GetLayers() + "}";
            //
            //Debug.Log(t_meta_data);
            byte[] t_data = System.Text.Encoding.UTF8.GetBytes(t_meta_data);
            mirmap.metadata = Convert.ToBase64String(t_data);


            string json = JsonUtility.ToJson(mirmap);
            Debug.Log("update map json = " + json);

            var webreqoffsetmarker = CreateWebRequest(t_url, "maps/" + t_guid);
            webreqoffsetmarker.Method = "PUT";
            
            
            using (var streamWriter = new StreamWriter(webreqoffsetmarker.GetRequestStream()))
            {
                streamWriter.Write(json);
            }
            string responseoffsetmarker = GetWebResponse(webreqoffsetmarker);

        }

        public Vector3[] GetPosMarker(string t_url, string t_markerName, string t_mapID)
        {
            Vector3[] posMarker = new Vector3[] { Vector3.zero, Vector3.zero };
            string guidMarker = FindGuidMarker(t_url, t_mapID, t_markerName);
            if (guidMarker != "")
            {
                posMarker[0] = GetPositionWithGuid(t_url, guidMarker)[0];
            }
            var webreqduckin = CreateWebRequest(t_url, "docking_offsets/" + GetGuidDockingOffset(t_url, guidMarker));
            string responsedocking = GetWebResponse(webreqduckin);
            var docking = JsonUtility.FromJson<DockingOffsetsData>(responsedocking);
            posMarker[1] = new Vector3(docking.x_offset, docking.y_offset, docking.orientation_offset);
            return posMarker;
        }


        public string GetGuidMission(string t_url, string t_missionName)
        {
            var webreqmission = CreateWebRequest(t_url, "missions/");
            string responsemission = GetWebResponse(webreqmission);

            responsemission = responsemission.Replace("[", "");
            responsemission = responsemission.Replace("]", "");
            responsemission = responsemission.Replace("},", "};");

            var rms = responsemission.Split(';');
            string t_guid = "";
            foreach (var r in rms)
            {
                var missionName = JsonUtility.FromJson<MIRMissionData>(r);
                if (missionName.name == t_missionName)
                {
                    t_guid = missionName.guid;
                    break;
                }
            }
            return t_guid;
        }

        public string CreateNewMission(string t_url, string t_missionName, string t_markerguid, string t_poseguid)
        {
            var webreqmission = CreateWebRequest(t_url, "missions/");

            webreqmission.Method = "POST";
            MIRNewMissionData missionData = new MIRNewMissionData(t_missionName, "");
            string jsonupdate = JsonUtility.ToJson(missionData);
            Debug.Log("CreateNewMission json = " + jsonupdate);
            using (var streamWriter = new StreamWriter(webreqmission.GetRequestStream()))
            {
                streamWriter.Write(jsonupdate);
            }
            string responseoffsetmarker = GetWebResponse(webreqmission);


            string[] json = new string[3] { "{\"guid\":" + GenerateGUId() + ", \"action_type\": \"docking\"," +
            "\"mission_id\": " + missionData.guid + "\"priority\": 1"  +
           " \"parameters\": [{\"id\": \"marker\", \"value\": \"" + t_markerguid + "\"}]}",

        "{\"guid\":" + GenerateGUId() + ", \"action_type\": \"pause\"," +
            "\"mission_id\": " + missionData.guid + "\"priority\": 2" +
            " \"parameters\": []}",

        "{\"guid\":" + GenerateGUId() + ", \"action_type\": \"move\"," +
            "\"mission_id\": " + missionData.guid + "\"priority\": 3" +
            " \"parameters\": [{\"id\": \"position\", \"value\": \"" + t_poseguid + "\"}," +
            "\"id\": \"retries\", \"value\": 10}, { \"id\": \"distance_threshold\", \"value\": 0.1}]}"
        };


            var webreq = CreateWebRequest(t_url, "missions/" + missionData.guid + "/actions");
            webreq.Method = "POST";

            for (int i = 0; i < json.Length; i++)
            {
                using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
                {
                    streamWriter.Write(json[i]);
                }
                string responseText = GetWebResponse(webreq);
            }

            return missionData.guid;

        }

        public void UpdateMission(string t_url, string t_missionguid, string t_markerguid, string t_poseguid)
        {
            var webreq = CreateWebRequest(t_url, "missions/" + t_missionguid + "/actions");
            string responsemission = GetWebResponse(webreq);

            responsemission = responsemission.Replace("[", "");
            responsemission = responsemission.Replace("]", "");
            responsemission = responsemission.Replace(",{\"action_type\"", (";{\"action_type\""));

            var rms = responsemission.Split(';');
            string[] t_guids = new string[3] { "", "", "" };
            foreach (var r in rms)
            {
                var mad = JsonUtility.FromJson<MIRMissionActionData>(r);
                if (mad.action_type == "docking")
                {
                    t_guids[0] = mad.guid;
                }
                if (mad.action_type == "pause")
                {
                    t_guids[1] = mad.guid;
                }
                if (mad.action_type == "move")
                {
                    t_guids[2] = mad.guid;
                }
                // ToDo: if not, delete action 
            }

            string[] json = new string[3] { "{\"guid\":" + t_guids[0] + "\"priority\": 1"  +
           " \"parameters\": [{\"id\": \"marker\", \"value\": \"" + t_markerguid + "\"}]}",

        "{\"guid\":" + t_guids[1] + "\"priority\": 2" +
            " \"parameters\": []}",

        "{\"guid\":" + t_guids[2] +
            " \"parameters\": [{\"id\": \"position\", \"value\": \"" + t_poseguid + "\"}," +
            "\"id\": \"retries\", \"value\": 10}, { \"id\": \"distance_threshold\", \"value\": 0.1}]}"

        };

            var webrequpdate = CreateWebRequest(t_url, "missions/" + t_missionguid + "/actions");
            webreq.Method = "PUT";

            for (int i = 0; i < json.Length; i++)
            {
                using (var streamWriter = new StreamWriter(webrequpdate.GetRequestStream()))
                {
                    streamWriter.Write(json[i]);
                }
                string responseText = GetWebResponse(webrequpdate);
            }

        }




        public Vector3 GetOffsetMarker(string t_url, string t_docking_offsets)
        {
            //string guidOffset = t_docking_offsets.Replace("/v2.0.0/positions/", "");
            //guidOffset = guidOffset.Replace("/docking_offsets", "");
            //Debug.Log("guidOffset:" + t_url + "docking_offsets/" + t_docking_offsets);
            var webreqduckin = CreateWebRequest(t_url, "docking_offsets/" + t_docking_offsets);
            string responsedocking = GetWebResponse(webreqduckin);
            var docking = JsonUtility.FromJson<DockingOffsetsData>(responsedocking);
            Vector3 posMarker = new Vector3(docking.x_offset, docking.y_offset, docking.orientation_offset);
            return posMarker;
        }

        public string FindGuidMarker(string t_url, string t_mapID, string t_markerName)
        {
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);
            int index = mapPositions.positions.FindIndex(x => (x.type_id == 11 && x.name == t_markerName));
            string guidMarker = mapPositions.positions[index].guid;
            return guidMarker;
        }

        public string FindGuidMarkerByGuid(string t_url, string t_mapID, string t_markerguid)
        {
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);
            int index = mapPositions.positions.FindIndex(x => (x.type_id == 11 && x.guid == t_markerguid));
            string guidMarker = mapPositions.positions[index].guid;
            return guidMarker;
        }
        public void GetMarkerNames(string t_url, string t_mapID, System.Action<string[], string[]> callback)
        {
            List<string> t_names = new List<string>();
            List<string> t_guids = new List<string>();
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);

            foreach (var mp in mapPositions.positions)
            {
                if (mp.type_id == 11)
                {
                    t_names.Add(mp.name);
                    t_guids.Add(mp.guid);
                }
            }

            callback?.Invoke(t_names.ToArray(), t_guids.ToArray());
            //return t_names;
        }
        public void GetMarkers(string t_url, string t_mapID, System.Action<List<MirMapPositionData>> callback) {
            List<string> t_names = new List<string>();
            List<string> t_guids = new List<string>();
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);

            callback?.Invoke(mapPositions.positions);
            //return t_names;
        }

        public void GetPoseNames(string t_url, string t_mapID, System.Action<string[], string[]> callback)
        {
            List<string> t_names = new List<string>();
            List<string> t_guids = new List<string>();
            var webreqpostions = CreateWebRequest(t_url, "maps/" + t_mapID + "/positions");
            string responseTextpositions = GetWebResponse(webreqpostions);
            responseTextpositions = "{\"positions\": " + responseTextpositions + "}";
            Debug.Log("responseTextpositions = " + responseTextpositions);
            MirMapPositions mapPositions = JsonUtility.FromJson<MirMapPositions>(responseTextpositions);

            foreach (var mp in mapPositions.positions)
            {
                if (mp.type_id == 0)
                {
                    t_names.Add(mp.name);
                    t_guids.Add(mp.guid);
                }
            }

            callback?.Invoke(t_names.ToArray(), t_guids.ToArray());
            //return t_names;
        }


        private string GetGuidDockingOffset(string t_url, string t_guidMarker)
        {
            var webreqoffsetmarker = CreateWebRequest(t_url, "positions/" + t_guidMarker + "/docking_offsets/");
            string responseoffsetmarker = GetWebResponse(webreqoffsetmarker);
            // I can not it convert to array (maybe becuase it has not any title)
            responseoffsetmarker = responseoffsetmarker.Replace("[", "");
            responseoffsetmarker = responseoffsetmarker.Replace("]", "");
            var Offsetmarker = JsonUtility.FromJson<MIRGeneralData>(responseoffsetmarker);
            return Offsetmarker.guid;
        }
        public Vector3 GetPosition(string t_url, string t_guid) {
            var webreqmarker = CreateWebRequest(t_url, "positions/" + t_guid);
            string responsemarker = GetWebResponse(webreqmarker);
            Debug.Log("responsemarker = " + responsemarker);
            var marker = JsonUtility.FromJson<MIRPositionsData>(responsemarker);
            return new Vector3(marker.pos_x, marker.pos_y, marker.orientation);
        }

        public Vector3[] GetPositionWithGuid(string t_url, string t_guid)
        {
            var webreqmarker = CreateWebRequest(t_url, "positions/" + t_guid);
            string responsemarker = GetWebResponse(webreqmarker);
            Debug.Log("responsemarker = " + responsemarker);
            var marker = JsonUtility.FromJson<MIRPositionsData>(responsemarker);

            var webreqmarkerDocking = CreateWebRequest(t_url, "positions/" + t_guid + "/docking_offsets");
            string responsemarkerDocking = GetWebResponse(webreqmarkerDocking);
            //Debug.Log("responsemarkerDocking:" + responsemarkerDocking);
            responsemarkerDocking = responsemarkerDocking.Replace("[", "");
            responsemarkerDocking = responsemarkerDocking.Replace("]", "");
            var guidMarker = JsonUtility.FromJson<MIRGeneralData>(responsemarkerDocking);
            var offset = GetOffsetMarker(t_url, guidMarker.guid);

            Vector3[] res = new Vector3[2] { new Vector3(marker.pos_x, marker.pos_y, marker.orientation), offset };

            return res;
        }

        public void UpdatePosMarker(string t_url, string t_guid, Vector3 t_pos, bool isOffsetPos)
        {
            if (isOffsetPos)
            {
                var webreqoffsetmarker = CreateWebRequest(t_url, "docking_offsets/" + GetGuidDockingOffset(t_url, t_guid));
                webreqoffsetmarker.Method = "PUT";
                DockingOffsetsData dockingOffsetsData = new DockingOffsetsData(t_pos.x, t_pos.y, t_pos.z);
                string jsonupdate = JsonUtility.ToJson(dockingOffsetsData);
                Debug.Log("UpdatePosMarker json = " + jsonupdate);
                using (var streamWriter = new StreamWriter(webreqoffsetmarker.GetRequestStream()))
                {
                    streamWriter.Write(jsonupdate);
                }
                string responseoffsetmarker = GetWebResponse(webreqoffsetmarker);
            }
            else
            {
                var webreqmarker = CreateWebRequest(t_url, "positions/" + t_guid);
                string responsemarker = GetWebResponse(webreqmarker);
                var marker = JsonUtility.FromJson<MIRPositionsData>(responsemarker);

                var webreqUpdatemarker = CreateWebRequest(t_url, "positions/" + t_guid);
                webreqUpdatemarker.Method = "PUT";
                marker.pos_x = t_pos[0];
                marker.pos_y = t_pos[1];
                marker.orientation = t_pos[2];
                string jsonupdate = JsonUtility.ToJson(marker);
                Debug.Log("UpdatePosMarker = json = " + jsonupdate);
                using (var streamWriter = new StreamWriter(webreqUpdatemarker.GetRequestStream()))
                {
                    streamWriter.Write(jsonupdate);
                }
                string responseText = GetWebResponse(webreqUpdatemarker);
            }
        }

        public int MoveToTarget(string t_url, Vector2 target, float angle)
        {
            MIRMissionQueues mIRMission = new MIRMissionQueues();

            mIRMission.parameters.Add(new MIRMovePositionParameters("X", target.x));
            mIRMission.parameters.Add(new MIRMovePositionParameters("Y", target.y));
            mIRMission.parameters.Add(new MIRMovePositionParameters("Orientation", angle));

            string jsonParameters = JsonUtility.ToJson(mIRMission);
            Debug.Log("jsonParameters = " + jsonParameters);

            var webreq = CreateWebRequest(t_url, "mission_queue");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            ResultMIRMissionQueues resultMIRMissionQueues = JsonUtility.FromJson<ResultMIRMissionQueues>(responseText);
            Debug.Log("MoveToTarget Response = " + responseText);
            return resultMIRMissionQueues.id;
        }


        public void UpdateDockingMission(string t_url, string t_missionid, string t_markerguid)
        {

            string json1 = "{\"priority\": 1, \"parameters\": [{\"id\": \"marker\", \"value\": \"" + t_markerguid + "\"}]}";

            var webreq = CreateWebRequest(t_url, "missions/" + t_missionid + "/actions/7dea74eb-f284-11ee-9883-94c691159d44");
            Debug.Log("req: " + "missions/" + t_missionid + "/actions/7dea74eb-f284-11ee-9883-94c691159d44");
            webreq.Method = "PUT";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(json1);
            }
            Debug.Log("json 1 = " + json1);

            string responseText = GetWebResponse(webreq);
            Debug.Log("RunMission Response = " + responseText);
        }


        //private string missionid = "69118fc3-83fb-11ea-af47-94c691159d44";
        /// <summary>
        /// it is a exmaple to how we can change position a mission in MIR
        /// </summary>
        private string firstActionId = "90d3f687-a72c-11ea-89f7-94c691159d44";
        private string secondActionId = "bfd3aac4-a72c-11ea-89f7-94c691159d44";
        public void UpdateMovePathMission(string t_url, string t_missionid, string t_firstguid, string t_secondguid)
        {

            string json1 = "{\"priority\": 1, \"parameters\": [{\"id\": \"position\", \"value\": \"" + t_firstguid + "\"}]}";
            string json2 = "{\"priority\": 2, \"parameters\": [{\"id\": \"position\", \"value\": \"" + t_secondguid + "\"}]}";

            var webreq = CreateWebRequest(t_url, "missions/" + t_missionid + "/actions/" + firstActionId);
            webreq.Method = "PUT";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(json1);
            }
            Debug.Log("json 1 = " + json1);

            string responseText = GetWebResponse(webreq);
            Debug.Log("RunMission Response = " + responseText);

            var webreqSecond = CreateWebRequest(t_url, "missions/" + t_missionid + "/actions/" + secondActionId);
            webreqSecond.Method = "PUT";
            using (var streamWriterSecond = new StreamWriter(webreqSecond.GetRequestStream()))
            {
                streamWriterSecond.Write(json2);
            }
            string responseSecondText = GetWebResponse(webreqSecond);
            Debug.Log("RunMission Second Response = " + responseSecondText);
        }

        public int RunMission(string t_url, string t_missionid)
        {
            MIRPositionMissionQueues mIRMission = new MIRPositionMissionQueues();
            mIRMission.mission_id = t_missionid;
            mIRMission.fleet_schedule_guid = Guid.NewGuid().ToString();
            string jsonParameters = JsonUtility.ToJson(mIRMission);
            Debug.Log("jsonParameters = " + jsonParameters);

            var webreq = CreateWebRequest(t_url, "mission_queue");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            ResultMIRMissionQueues resultMIRMissionQueues = JsonUtility.FromJson<ResultMIRMissionQueues>(responseText);
            Debug.Log("RunMission Response = " + responseText);
            return resultMIRMissionQueues.id;
        }

        public string GetStatusMissionQueue(string t_url, int id)
        {
            var webreq = CreateWebRequest(t_url, "mission_queue/" + id);
            string responseText = GetWebResponse(webreq);
            ResultMIRMissionQueues resultMIRMissionQueues = JsonUtility.FromJson<ResultMIRMissionQueues>(responseText);
            return resultMIRMissionQueues.state;
        }

        public ResultMIRMissionQueues GetMissionQueue(string t_url, int id)
        {
            var webreq = CreateWebRequest(t_url, "mission_queue/" + id);
            string responseText = GetWebResponse(webreq);
            ResultMIRMissionQueues resultMIRMissionQueues = JsonUtility.FromJson<ResultMIRMissionQueues>(responseText);
            return resultMIRMissionQueues;
        }

        public void GoToSavedPosition(string t_url, string guidMarker, float t_threshold = 0.3f)
        {

            MIRPositionMissionQueues mIRMission = new MIRPositionMissionQueues();
            mIRMission.parameters.Add(new MIRMovePositionNameParameters("Position", guidMarker));

            string jsonParameters = JsonUtility.ToJson(mIRMission);
            jsonParameters = jsonParameters.Replace("\"value\":\"1\"", "\"value\":" + t_threshold);

            Debug.Log("jsonParameters = " + jsonParameters);



            var webreq = CreateWebRequest(t_url, "mission_queue");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("MoveToTarget Response = " + responseText);
        }

        public void ClearErrors(string t_url)
        {
            string json = "{\"clear_error\": true}";
            var webreq = CreateWebRequest(t_url, "status");
            webreq.Method = "PUT";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(json);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("RunRobot Response clear error = " + responseText);
        }

        public void ClearMissions(string t_url)
        {
            var webreq = CreateWebRequest(t_url, "mission_queue");
            webreq.Method = "DELETE";

            string responseText = GetWebResponse(webreq);
            Debug.Log("Response ClearMissions = " + responseText);
        }

        public IEnumerator IERunRobot(string t_url)
        {
            ClearErrors(t_url);
            yield return new WaitForSeconds(1);
            RunRobot(t_url);
        }

        public void RunRobot(string t_url)
        {
            string jsonID = "{\"state_id\": 3}";
            var webreqRun = CreateWebRequest(t_url, "status");
            webreqRun.Method = "PUT";
            using (var streamWriter = new StreamWriter(webreqRun.GetRequestStream()))
            {
                streamWriter.Write(jsonID);
            }
            string responseTextRun = GetWebResponse(webreqRun);
            Debug.Log("RunRobot run = " + responseTextRun);
        }

        public void StopRobot(string t_url)
        {
            string jsonID = "{\"state_id\": 4}";
            var webreqRun = CreateWebRequest(t_url, "status");
            webreqRun.Method = "PUT";
            using (var streamWriter = new StreamWriter(webreqRun.GetRequestStream()))
            {
                streamWriter.Write(jsonID);
            }
            string responseTextRun = GetWebResponse(webreqRun);
            Debug.Log("RunRobot run = " + responseTextRun);
        }

        public string CreateNewPathGuid(string t_url, string t_map_id, string t_name)
        {
            NewPathGuid newPathGuid = new NewPathGuid(t_name, t_map_id);
            string jsonParameters = JsonUtility.ToJson(newPathGuid);
            Debug.Log("jsonParameters = " + jsonParameters);

            var webreq = CreateWebRequest(t_url, "path_guides");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("SavePositionOnMir Response = " + responseText);
            if (responseText != null)
            {
                return newPathGuid.guid;
            }
            else
            {
                return null;
            }
        }

        public string SavePositionOnMir(string t_map_id, string t_url, string t_guidPath, string t_posType, int t_priority,
            string t_name, Vector2 t_pos, float t_orientation)
        {
            MIRPositionsData mIRPosition = new MIRPositionsData(t_name, t_orientation, t_pos.x, t_pos.y, t_map_id);
            string jsonParameters = JsonUtility.ToJson(mIRPosition);
            Debug.Log("jsonParameters = " + jsonParameters);

            var webreq = CreateWebRequest(t_url, "positions");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("SavePositionOnMir Response = " + responseText);
            if (responseText != null)
            {
                bool done = UpdatePathGuid(t_url, t_guidPath, mIRPosition.guid, t_posType, t_priority);
                if (done)
                    return mIRPosition.guid;
                else
                    return null;
            }
            return null;
        }


        public string SaveDockerOnMir(string t_map_id, string t_url, string t_name, Vector2 t_pos, float t_orientation, Vector2 t_offsetPos, float t_offsetorientation)
        {
            MIRDockingPositionData mIRPosition = new MIRDockingPositionData(t_name, t_orientation, t_pos.x, t_pos.y, t_map_id,
                t_offsetPos.x, t_offsetPos.y, t_offsetorientation);
            string jsonParameters = JsonUtility.ToJson(mIRPosition);
            Debug.Log("jsonParameters = " + jsonParameters);


            var webreq = CreateWebRequest(t_url, "positions");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("SavePositionOnMir Response = " + responseText);

            /*
            MIRPositionsData mIRPositionEntry = new MIRPositionsData(t_name, t_orientation, t_pos.x, t_pos.y, t_map_id, 11);
            mIRPositionEntry.parent_id = mIRPosition.guid;
            string jsonParametersEntry = JsonUtility.ToJson(mIRPositionEntry);
            Debug.Log("jsonParametersEntry = " + jsonParametersEntry);

            var webreqEntry = CreateWebRequest(t_url, "positions");
            webreqEntry.Method = "POST";
            using (var streamWriterEntry = new StreamWriter(webreqEntry.GetRequestStream()))
            {
                streamWriterEntry.Write(jsonParametersEntry);
            }
            string responseTextEntry = GetWebResponse(webreqEntry);
            Debug.Log("SavePositionOnMir responseTextEntry Response = " + responseTextEntry);



            SetDockingOffsetsData mIRPositionDocking = new SetDockingOffsetsData(mIRPosition.guid, t_offsetPos.x , t_offsetPos.y, t_offsetorientation);
            string jsonParametersDocking = JsonUtility.ToJson(mIRPositionDocking);
            Debug.Log("jsonParametersDocking = " + jsonParametersDocking);

            var webreqDocking = CreateWebRequest(t_url, "positions");
            webreqDocking.Method = "POST";
            using (var streamWriterDocking = new StreamWriter(webreqDocking.GetRequestStream()))
            {
                streamWriterDocking.Write(jsonParametersDocking);
            }
            string responseTextDocking = GetWebResponse(webreqDocking);
            Debug.Log("SavePositionOnMir  responseTextDocking Response = " + responseTextDocking);

            */

            return null;
        }


        public bool UpdatePathGuid(string t_url, string t_guidPath, string t_posguid, string t_posType, int t_priority = 0)
        {
            PathGuidPosition pathGuidPosition = new PathGuidPosition(t_guidPath, t_posguid, t_posType, t_priority);
            string jsonParameters = JsonUtility.ToJson(pathGuidPosition);
            Debug.Log("jsonParameters = " + jsonParameters);

            var webreq = CreateWebRequest(t_url, "path_guides/" + t_guidPath + "/positions");
            webreq.Method = "POST";
            using (var streamWriter = new StreamWriter(webreq.GetRequestStream()))
            {
                streamWriter.Write(jsonParameters);
            }
            string responseText = GetWebResponse(webreq);
            Debug.Log("SavePositionOnMir Response = " + responseText);
            return responseText != null ? true : false;
        }

        public void DeletePositionOnMir(string t_url, string t_guid)
        {
            var webreq = CreateWebRequest(t_url, "positions/" + t_guid);
            webreq.Method = "DELETE";
            string responseText = GetWebResponse(webreq);
            Debug.Log("DeletePositionOnMir Response = " + responseText);
        }

        public void DeletePathGuideOnMir(string t_url, string t_guid)
        {
            var webreq = CreateWebRequest(t_url, "path_guides/" + t_guid);
            webreq.Method = "DELETE";
            string responseText = GetWebResponse(webreq);
            Debug.Log("DeletePathGuideOnMir Response = " + responseText);
        }

        private string GetWebResponse(HttpWebRequest t_webreq)
        {
            HttpWebResponse response = (HttpWebResponse)t_webreq.GetResponse();
            var encoding = ASCIIEncoding.ASCII;
            if ((t_webreq.Method == "GET" && response.StatusCode == HttpStatusCode.OK)
                || (t_webreq.Method == "POST" && response.StatusCode == HttpStatusCode.Created)
                || (t_webreq.Method == "PUT" && response.StatusCode == HttpStatusCode.OK)
                || (t_webreq.Method == "DELETE" && response.StatusCode == HttpStatusCode.NoContent))
            {
                using (var reader = new System.IO.StreamReader(response.GetResponseStream(), encoding))
                {
                    string responseText = reader.ReadToEnd();
                    return responseText;
                }
            }
            else
                return null;
        }

        private HttpWebRequest CreateWebRequest(string t_url, string t_command)
        {
            var webreq = (HttpWebRequest)WebRequest.Create(t_url + t_command);
            webreq.Timeout = 2000;
            webreq.Method = "GET";
            webreq.ContentType = "application/json";
            WebHeaderCollection myWebHeaderCollection = webreq.Headers;
            myWebHeaderCollection.Add("Accept-Language", "en_US");
            myWebHeaderCollection.Add("Authorization", "Basic ZGlzdHJpYnV0b3I6NjJmMmYwZjFlZmYxMGQzMTUyYzk1ZjZmMDU5NjU3NmU0ODJiYjhlNDQ4MDY0MzNmNGNmOTI5NzkyODM0YjAxNA==");
            return webreq;
        }

        public static HttpWebRequest CreateWebRequest_static(string t_url, string t_command)
        {
            var webreq = (HttpWebRequest)WebRequest.Create(t_url + t_command);
            webreq.Timeout = 2000;
            webreq.Method = "GET";
            webreq.ContentType = "application/json";
            WebHeaderCollection myWebHeaderCollection = webreq.Headers;
            myWebHeaderCollection.Add("Accept-Language", "en_US");
            myWebHeaderCollection.Add("Authorization", "Basic ZGlzdHJpYnV0b3I6NjJmMmYwZjFlZmYxMGQzMTUyYzk1ZjZmMDU5NjU3NmU0ODJiYjhlNDQ4MDY0MzNmNGNmOTI5NzkyODM0YjAxNA==");
            return webreq;
        }

        public string GenerateGUId()
        {
            return Guid.NewGuid().ToString();
        }

        [System.Serializable]
        public class MirMapData
        {
            public string name;
            public string metadata;
            public string map;
            public string one_way_map;
            public float resolution;
            public float origin_x;
            public float origin_y;
            public float origin_theta;
            public string session_id;

            [System.NonSerialized]
            public MirMetaData meta_data;

            [System.NonSerialized]
            public byte[] map_bytes;

        }

        [System.Serializable]
        public class MirMapDataPut
        {
            public string metadata;
            public string map;
            public float origin_x;
            public float origin_y;
        }

        [System.Serializable]
        public class MirMetaData
        {
            public string base_map_floor;
            public string base_map_walls;
            public int width;
            public int height;
            public bool new_mappicture;
            public bool render_nav_maps;

            public MirLayer layers;

            private string _layers;

            public void SetLayers(string t_l)
            {
                _layers = t_l;
            }

            public string GetLayers()
            {
                return _layers;
            }
        }

        [System.Serializable]
        public class MirMapPositions
        {
            public List<MirMapPositionData> positions;
        }

        [System.Serializable]
        public class MirLayers
        {
            public MirLayer layers;
        }
     
        [System.Serializable]
        public class MirLayer
        {
            public MirShapes oneway;
            public MirShapes areaprefs_preferred;
            public MirShapes areaprefs_unpreferred;
            public MirShapes areaprefs_forbidden;
            public MirShapes areaprefs_critical;
            public MirShapes areaevents_speed;
            public MirShapes areaevents_blink;
            public MirShapes areaevents_sound;
            public MirShapes areaevents_door;
            public MirShapes areaevents_disable_localization;
            public MirShapes areaevents_look_ahead_distance;
            public MirShapes bluetooth;
            public MirShapes emergency_zone;
            public MirShapes walls;
            public MirShapes positions;
            public MirShapes floor;
            public MirShapes areaevents_sound_and_light_zone;
            public MirShapes areaevents_planner_zone;
            public MirShapes areaevents_io;
            public MirShapes areaevents_fleet_and_emergency;
            public MirShapes areaevents_evacuation;


        }

        [System.Serializable]
        public class MirShapes
        {
            public MirShape[] shapes = new MirShape[0];

            public void UpdatePose(Vector2 new_offset, float scaleValue, int height_old, int height_new)
            {
                for (int i = 0; i < shapes.Length; i++)
                {
                    for (int j = 0; j < shapes[i].polygon.Length; j++)
                    {
                        int x = shapes[i].polygon[j].x;
                        int y = height_old - shapes[i].polygon[j].y;
                        var indexNew = MIRManager.main.CalculateNewPose(x, y, new_offset, scaleValue);
                        shapes[i].polygon[j].x = (int)indexNew.x;
                        shapes[i].polygon[j].y = height_new - (int)indexNew.y;
                    }
                }
            }
        }

        [System.Serializable]
        public class MirShape
        {
            public string name;
            public string type;
            public string color;
            public int brushsize;
            public MirPolygon[] polygon = new MirPolygon[0];
        }

        [System.Serializable]
        public class MirPolygon
        {
            public int x;
            public int y;

        }

        [System.Serializable]
        public class MirMapPositionData
        {
            public string guid;
            public string name;
            public int type_id;
        }

        [System.Serializable]
        public class MirStatus
        {
            public string robot_name;
            public string serial_number;
            public string map_id;
            public MirVelocityData velocity;
            public MirPositionData position;
            public string state_text;
            public int state_id;
            public string errors;
            public float battery_percentage;
            public string mission_text;
            public int mission_queue_id = 0;
        }

        [System.Serializable]
        public class MirVelocityData
        {
            public float angular;
            public float linear;
        }

        [System.Serializable]
        public class MirPositionData
        {
            public float orientation = 0;
            public float x = 0;
            public float y = 0;
        }


        [System.Serializable]
        public class MIRMissionQueues
        {
            public string mission_id = "mirconst-guid-0000-0003-actionlist00";
            public string message = "it created by Unity";
            public List<MIRMovePositionParameters> parameters = new List<MIRMovePositionParameters>();
            public int priority = 0;
            public string fleet_schedule_guid = "";

        }

        [System.Serializable]
        public class MIRPositionMissionQueues
        {
            public string mission_id = "mirconst-guid-0000-0001-actionlist00";
            public string message = "it created by Unity";
            //public List<MIRMovePositionNameParameters> parameters = new List<MIRMovePositionNameParameters>();
            public List<MIRMovePositionNameParameters> parameters = new List<MIRMovePositionNameParameters>();
            public int priority = 0;
            public string fleet_schedule_guid = "";

        }

        [System.Serializable]
        public class MIRMovePositionParameters
        {
            public string id;
            public float value;

            public MIRMovePositionParameters()
            {
                id = "";
                value = 0;
            }

            public MIRMovePositionParameters(string t_id, float t_value)
            {
                id = t_id;
                value = t_value;
            }
        }

        [System.Serializable]
        public class MIRMovePositionNameParameters
        {
            public string id;
            public string value;
            public MIRMovePositionNameParameters()
            {
                id = "";
                value = "";
            }

            public MIRMovePositionNameParameters(string t_id, string t_value)
            {
                id = t_id;
                value = t_value;
            }
        }

        [System.Serializable]
        public class DockingOffsetsData
        {
            public float x_offset = 0;
            public float y_offset = 0;
            public float orientation_offset = 0;

            public DockingOffsetsData(float t_x_offset, float t_y_offset, float t_orientation_offset)
            {
                x_offset = t_x_offset;
                y_offset = t_y_offset;
                orientation_offset = t_orientation_offset;
            }
        }

        [System.Serializable]
        public class MIRDockingPositionData
        {
            public string guid;
            public string name;
            public float orientation;
            public float pos_x;
            public float pos_y;
            public int type_id;
            public string map_id;
            //public string parent_id;
            public string created_by_id;
            public float offset_orientation;
            public float offset_x;
            public float offset_y;

            public MIRDockingPositionData(string t_name, float t_orientation, float t_pos_x, float t_pos_y, string t_map_id, float t_offset_x, float t_offset_y, float t_offset_orientation)
            {
                guid = main.GenerateGUId();
                name = t_name;
                orientation = t_orientation;
                pos_x = t_pos_x;
                pos_y = t_pos_y;
                type_id = 11;
                map_id = t_map_id;
                //parent_id = null;
                created_by_id = "mirconst-guid-0000-0004-users0000000";
                offset_orientation = t_offset_orientation;
                offset_x = t_offset_x;
                offset_y = t_offset_y;
            }
        }

        [System.Serializable]
        public class MIRPositionsData
        {
            public string guid;
            public string name;
            public float orientation;
            public float pos_x;
            public float pos_y;
            public int type_id;
            public string map_id;
            //public string parent_id;
            public string created_by_id;
            public string docking_offsets;

            public MIRPositionsData()
            {
                guid = "";
                name = "";
                orientation = 0;
                pos_x = 0;
                pos_y = 0;
                type_id = 0;
                map_id = "";
                //parent_id = null;
                created_by_id = "";
            }

            public MIRPositionsData(string t_name, float t_orientation, float t_pos_x, float t_pos_y, string t_map_id, int t_type_id = 0)
            {
                guid = main.GenerateGUId();
                name = t_name;
                orientation = t_orientation;
                pos_x = t_pos_x;
                pos_y = t_pos_y;
                type_id = t_type_id;
                map_id = t_map_id;
                //parent_id = null;
                created_by_id = "mirconst-guid-0000-0004-users0000000";
            }
        }

        [System.Serializable]
        public class NewPathGuid
        {
            public string guid;
            public string name;
            public string map_id;
            public string created_by_id;

            public NewPathGuid(string t_name, string t_map_id)
            {
                guid = main.GenerateGUId();
                map_id = t_map_id;
                created_by_id = "mirconst-guid-0000-0004-users0000000";
                name = t_name;
            }
        }

        [System.Serializable]
        public class PathGuidPosition
        {
            public string guid;
            public string path_guide_guid;
            public string pos_guid;
            public string pos_type;
            public int priority;

            public PathGuidPosition(string t_path_guide_guid, string t_pos_guid, string t_pos_type, int t_priority)
            {
                guid = main.GenerateGUId();
                path_guide_guid = t_path_guide_guid;
                pos_guid = t_pos_guid;
                pos_type = t_pos_type;
                priority = t_priority;
            }
        }

        [System.Serializable]
        public class ResultMIRMissionQueues
        {
            // CAREFUL! Do not use the started, finished and ordered timestamps for influx queries.
            // They are only valid in the MiR's time.
            public string actions;
            public string control_posid;
            public int control_state;
            public string created_by;
            public string created_by_id;
            public string description;
            public string finished; // (date-time)
            public int id = 0;
            public string message;
            public string mission;
            public string mission_id;
            public string ordered; // (date-time)
            public string parameters;
            public int priority;
            public string started; // (date-time)
            public string state = "";

            public override string ToString()
            {
                return $"" +
                    $"actions: {actions}\n" +
                    $"control_posid: {control_posid}\n" +
                    $"control_state: {control_state}\n" +
                    $"created_by: {created_by}\n" +
                    $"created_by_id: {created_by_id}\n" +
                    $"description: {description}\n" +
                    $"finished: {finished}\n" +
                    $"id: {id}\n" +
                    $"message: {message}\n" +
                    $"mission: {mission}\n" +
                    $"mission_id: {mission_id}\n" +
                    $"ordered: {ordered}\n" +
                    $"parameters: {parameters}\n" +
                    $"priority: {priority}\n" +
                    $"started: {started}\n" +
                    $"state: {state}\n" +
                    $"";
            }
        }


        [System.Serializable]
        public class ListMIRGeneralData
        {
            public List<MIRGeneralData> data = new List<MIRGeneralData>();
        }

        [System.Serializable]
        public class MIRGeneralData
        {
            public string guid = "";
        }

        [System.Serializable]
        public class MIRMissionData
        {
            public string guid = "";
            public string name = "";
        }

        [System.Serializable]
        public class MIRNewMissionData
        {
            public string guid = "";
            public string name = "";
            public string description = "";
            public bool hidden = true;
            public string group_id = "4cb6ca1f-83fb-11ea-af47-94c691159d44";
            public string session_id = "";
            public string created_by_id = "mirconst-guid-0000-0004-users0000000";

            public MIRNewMissionData(string t_name, string t_session_id)
            {
                guid = main.GenerateGUId();
                name = t_name;
                description = "TruOS Generates this mission";
                hidden = true;
                group_id = "4cb6ca1f-83fb-11ea-af47-94c691159d44";
                session_id = t_session_id;
                created_by_id = "mirconst-guid-0000-0004-users0000000";

            }
        }

        [System.Serializable]
        public class MIRMissionActionData
        {
            public string action_type = "";
            public string guid = "";
        }



        /*
         * 
    group id : a09c5689-db3c-11eb-9625-94c691159d44


    {
      "guid": "2cf0c3d9-5d62-11ea-a198-94c691159d45",
      "name": "testmission",
      "description": "hello",
      "hidden": false,
      "group_id": "4cb6ca1f-83fb-11ea-af47-94c691159d44",
      "session_id": "2cf0c3d9-5d62-11ea-a198-94c691159d44", from map
      "created_by_id": "mirconst-guid-0000-0004-users0000000"
    }


    {
      "guid": "05b6d84c-0d47-11eb-b228-tru691159d45",
      "action_type": "docking",
      "mission_id": "2cf0c3d9-5d62-11ea-a198-94c691159d45",
      "priority": 1,
      "parameters": [
        {"id": "marker","value": "d6bef7bf-d82b-11eb-ab8b-94c691159d44"}
      ]
    }

    {
      "guid": "05b6d84c-0d47-11eb-b228-tru191159d45",
      "action_type": "pause",
      "mission_id": "2cf0c3d9-5d62-11ea-a198-94c691159d45",
      "priority": 3,
      "parameters": []
    }


    {
      "guid": "05b6d84c-0d47-11eb-b228-tru291159d45",
      "action_type": "move",
      "mission_id": "2cf0c3d9-5d62-11ea-a198-94c691159d45",
      "priority": 4,
      "parameters": [{"id": "position","value": "4bc15ecf-db25-11eb-9625-94c691159d44"}, {"id": "retries", "value": 10}, {"id": "distance_threshold", "value": 0.1}]
    }
        */
        [System.Serializable]
        public class ListActionData
        {
            public List<ActionData> missions;
        }


        [System.Serializable]
        public class ActionData
        {
            public string guid = "";
            public string action_type = "";
            public string mission_id = "";
            public int priority = 0;
            public ParametersAction[] parameters;
        }

        [System.Serializable]
        public class ParametersAction
        {
            public string guid;
            public string id;
            public string value;
        }


    }

    [System.Serializable]
    public class ResultGetMissions
    {
        public string description;
        public string actions;
        public string session_id;
        public bool has_user_parameters;
        public string guid;
        public string definition;
        public string name;
        public string created_by;
        public bool valid;
        public string created_by_id;
        public bool hidden;
        public string group_id;

        public override string ToString()
        {
            return $"" +
                $"description: {description}\n" +
                $"actions: {actions}\n" +
                $"session_id: {session_id}\n" +
                $"has_user_parameters: {has_user_parameters}\n" +
                $"guid: {guid}\n" +
                $"definition: {definition}\n" +
                $"name: {name}\n" +
                $"created_by: {created_by}\n" +
                $"valid: {valid}\n" +
                $"created_by_id: {created_by_id}\n" +
                $"hidden: {hidden}\n" +
                $"group_id: {group_id}" +
                $"";
        }
    }

    [System.Serializable]
    public class ListTruPositionData
    {
        public List<TruPositionData> truPositionData = new List<TruPositionData>();
    }


    [System.Serializable]
    public class TruPositionData
    {
        public string guid;
        public string name;
        public Vector2 pose;
        public float orientation;
    }



}