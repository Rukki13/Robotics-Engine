using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web;
using UnityEngine;

public class AgvServer : MonoBehaviour
{
    public static AgvServer main;

    public string dataPath;
    public string persistentDataPath;

    public string fleetIp;
    public string agvGuid;

    public List<string> modules = new List<string>();
    public delegate void Callback<T>(T result);

    private List<Action> playerLoopRequests = new List<Action>();

    private void Awake()
    {
        main = this;
        dataPath = Application.persistentDataPath + "/Data/";
        persistentDataPath = Application.persistentDataPath + "/";
    }

    public IEnumerator Initialize()
    {
        Awake();
        yield return null;
    }

    private void Update()
    {
        List<Action> _playerLoopRequests;
        lock (playerLoopRequests)
        {
            _playerLoopRequests = playerLoopRequests.ToList();
            playerLoopRequests.Clear();
        }
        for (int i = 0; i < _playerLoopRequests.Count; i++)
        {
            _playerLoopRequests[i].Invoke();
        }
    }

    private void AddPlayerLoopRequest(Action action)
    {
        lock (playerLoopRequests) { playerLoopRequests.Add(action); }
    }

   // public HttpResponse<long> GetClock()
   // {
   //     return new HttpResponse<long>() { result = DateTime.Now.Ticks };
   // }

    public HttpResponse<bool> RealtimeCommand(string postdata)
    {
        RealtimeControllManager.main.HandleRealtimeCommand(RealtimeControllCommand.Deserialize(postdata));
        return new HttpResponse<bool>() { result = false };
    }

    public HttpResponse<List<DiscoveredNodeInfo>> GetClusterNodes()
    {
        return new HttpResponse<List<DiscoveredNodeInfo>>() { result = Cluster.main.discoveredNodesList.Prepend(Cluster.main.node.nodeDiscoveryInfo).ToList() };
    }

    public HttpResponse<bool> CheckPassword(string password)
    {
        try
        {
            var passwordPath = persistentDataPath + "/password.txt";
            if (File.Exists(passwordPath))
            {
                password = HttpUtility.UrlDecode(password);
                return new HttpResponse<bool>() { result = File.ReadAllText(passwordPath).Replace("\n", "") == password };
            }
            return new HttpResponse<bool>() { result = true };

        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }

    public HttpResponse<string> GetConfiguration()
    {
        try
        {
            string configuration = "";
            bool done = false;
            AddPlayerLoopRequest(delegate ()
            {
                try
                {
                    configuration = ConfigurationUtillity.SerializeConfiguration(ConfigurationManager.main.configuration, typeof(Configurable), out _);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done)
            {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = configuration };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }

    public HttpResponse<string> GetEnvironment()
    {
        try
        {
            string configuration = "";
            bool done = false;
            AddPlayerLoopRequest(delegate ()
            {
                try
                {
                    configuration = ConfigurationUtillity.SerializeConfiguration(EnvironmentManager.main.activeEnvironment.transform, typeof(Configurable), out _);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done)
            {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = configuration };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }

    public HttpResponse<string> GetEnvironmentChanges(long lastStateTime)
    {
        try
        {
            string changes = "";
            bool done = false;
            AddPlayerLoopRequest(delegate ()
            {
                try
                {
                    changes = EnvironmentManager.main.GetEnvironmentChanges(lastStateTime).Serialize();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done)
            {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = changes };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }

    public HttpResponse<List<string>> GetBackupsList()
    {
        try
        {
            return new HttpResponse<List<string>>() { result = BackupManager.main.GetBackupsList() };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return new HttpResponse<List<string>>() { result = new List<string>() };
        }
    }

    public HttpResponse<bool> CreateBackup(string backupname)
    {
        return new HttpResponse<bool>() { result = BackupManager.main.CreateBackup(backupname) };
    }

    public HttpResponse<bool> RestoreBackup(string backupname)
    {
        return new HttpResponse<bool>() { result = BackupManager.main.RestoreBackup(backupname) };
    }
}
