using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RosMessageTypes.InnokBackend;
using RosMessageTypes.Std;
using System.Threading.Tasks;
using System;

public class RosInnokService : RosConnector
{

    private void Start()
    {

    }

    private void Update()
    {

    }

    private void OnApplicationQuit()
    {

    }

    public void StartClient()
    {
        GetNodeHandle().RegisterRosService<StartMissionByNameRequest, StartMissionByNameResponse>("/start_mission_by_name");
        GetNodeHandle().RegisterRosService<ListRequest, ListResponse>("/list_missions");
        GetNodeHandle().RegisterRosService<SetPauseActionRequest, SetPauseActionResponse>("/set_pause_action");
        GetNodeHandle().RegisterRosService<EmptyRequest, EmptyResponse>("/continue_mission");
        GetNodeHandle().RegisterRosService<StopMissionRequest, StopMissionResponse>("/stop_mission");

        Debug.Log("Started Innok service");
    }


    public IEnumerator StartMission(string t_missionName, string t_priority = "0", System.Action<bool> callback = null)
    {
        bool t_done = false;
        string ros_service_name = "/start_mission_by_name";
        bool result = false;

        try
        {
            StartMissionByNameRequest req = new StartMissionByNameRequest();
            req.name = t_missionName;
            req.priority = t_priority;
            GetNodeHandle().SendServiceMessage<StartMissionByNameResponse>(ros_service_name, req, response =>
            {
                result = response.success;
                Debug.Log($"Called service {ros_service_name}. Success: {response.success} --- Message: {response.result}");
                t_done = true;
            });
        }
        catch (Exception e)
        {
            Debug.Log($"Can not run ros service {ros_service_name}, {e}");
            t_done = true;
        }

        while (!t_done)
        {
            yield return new WaitForSeconds(0.1f);
        }
        callback?.Invoke(result);
    }

    public IEnumerator GetListMissions(System.Action<string[]> callback = null)
    {
        Debug.Log("GetListMissions");
        bool t_done = false;
        string ros_service_name = "/list_missions";
        string[] result = new string[0];

        try
        {
            ListRequest req = new ListRequest();
            GetNodeHandle().SendServiceMessage<ListResponse>(ros_service_name, req, response =>
            {
                result = new string[response.ids.Length];
                Array.Copy(response.ids, result, response.ids.Length);

                Debug.Log($"Called service {ros_service_name}. Success: {response.success} --- Message: {string.Join(",", response.ids.Length)}");
                t_done = true;
            });
        }
        catch (Exception e)
        {
            Debug.Log($"Can not run ros service {ros_service_name}, {e}");
            t_done = true;
        }

        while (!t_done)
        {
            yield return new WaitForSeconds(0.1f);
        }
        callback?.Invoke(result);
    }

    public IEnumerator SetPauseAction(bool paused, System.Action<bool> callback = null)
    {
        bool t_done = false;
        string ros_service_name = "/set_pause_action";
        bool result = false;

        try
        {
            SetPauseActionRequest req = new SetPauseActionRequest();
            req.pause = paused;
            GetNodeHandle().SendServiceMessage<SetPauseActionResponse>(ros_service_name, req, response =>
            {
                result = response.success;
                Debug.Log($"Called service {ros_service_name}. Success: {response.success} --- Message: {response.result}");
                t_done = true;

            });
        }
        catch (Exception e)
        {
            Debug.Log($"Can not run ros service {ros_service_name}, {e}");
            t_done = true;
        }

        while (!t_done)
        {
            yield return new WaitForSeconds(0.1f);
        }
        callback?.Invoke(result);
    }

    /// <summary>
    /// Restarts currently running action, useful for resolving error states once error is resolved
    /// </summary>
    /// <returns></returns>
    public IEnumerator ContinueMission(System.Action<bool> callback = null)
    {
        bool t_done = false;
        string ros_service_name = "/continue_mission";
        bool result = false;

        try
        {
            EmptyRequest req = new EmptyRequest();
            GetNodeHandle().SendServiceMessage<EmptyResponse>(ros_service_name, req, response =>
            {
                result = true;
                Debug.Log($"Called service {ros_service_name}. Success: No info");
                t_done = true;

            });
        }
        catch (Exception e)
        {
            Debug.Log($"Can not run ros service {ros_service_name}, {e}");
            t_done = true;

        }
        while (!t_done)
        {
            yield return new WaitForSeconds(0.1f);
        }
        callback?.Invoke(result);
    }

    /// <summary>
    /// Soft stop allows robot to finish current action. Hard stopping should only be used as an emergency stop, as it can lead to difficult to resolve states in navigation.
    /// </summary>
    /// <param name="softStop"></param>
    /// <returns></returns>
    public IEnumerator StopMission(bool softStop, System.Action<bool> callback = null)
    {
        bool t_done = false;
        string ros_service_name = "/stop_mission";
        bool result = false;

        try
        {
            StopMissionRequest req = new StopMissionRequest();
            req.soft = softStop;
            req.mission_id = InnokManager.main.currentMissionRunning;
            GetNodeHandle().SendServiceMessage<StopMissionResponse>(ros_service_name, req, response =>
            {
                result = response.success;
                Debug.Log($"Called service {ros_service_name}. Success: {response.success} --- Message: {response.result}");
                t_done = true;

            });
        }
        catch (Exception e)
        {
            Debug.Log($"Can not run ros service {ros_service_name}, {e}");
            t_done = true;

        }

        while (!t_done)
        {
            yield return new WaitForSeconds(0.1f);
        }
        callback?.Invoke(result);
    }
    
    public override void StartPublisherROSTopic()
    {
        StartClient();
    }

    public override void StartSubscriberROSTopic()
    { }

    public override void StopRosTopic()
    { }


}
