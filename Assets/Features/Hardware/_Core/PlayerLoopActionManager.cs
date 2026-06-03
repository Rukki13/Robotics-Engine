using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
[ExecuteInEditMode]
public class PlayerLoopActionManager : MonoBehaviour
{
    private static PlayerLoopActionManager _instance;
    public static PlayerLoopActionManager Instance
    {
        get
        {
            if (!_instance)
                _instance = FindFirstObjectByType<PlayerLoopActionManager>();
            return _instance;
        }
    }
    
    private void Awake()
    {
        isPaused = false;
#if UNITY_EDITOR
        isPaused = UnityEditor.EditorApplication.isPaused;
        UnityEditor.EditorApplication.pauseStateChanged += delegate (UnityEditor.PauseState pauseState)
        {
            isPaused = pauseState == UnityEditor.PauseState.Paused;
        };
#endif
    }

    int mainThreadId;
    public bool isPaused;
    public static bool AmIRippinOnDaMainThread { get { return Instance.mainThreadId == System.Threading.Thread.CurrentThread.ManagedThreadId; } }
    public IEnumerator Initialize()
    {
        mainThreadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
        yield return null;

    }
    [Serializable]
    public class PlayerLoopAction
    {
        public string id;
        public Action action;
        public readonly ManualResetEvent doneEvent = new ManualResetEvent(false);
        public Exception exception;
        public PlayerLoopAction(string id, Action action)
        {
            this.id = id;
            this.action = action;
        }


        public void Execute()
        {
            try
            {
                action.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                exception = e;
            }
            finally
            {
                doneEvent.Set();
            }
        }

        public void WaitOne(int timeout)
        {
            doneEvent.WaitOne(timeout);
            if (exception != null)
            {
                throw exception;
            }
        }
    }
    [SerializeField]
    private List<PlayerLoopAction> playerLoopRequests = new List<PlayerLoopAction>();

    private void Update()
    {

        List<PlayerLoopAction> _playerLoopRequests;
        lock (playerLoopRequests)
        {
            _playerLoopRequests = playerLoopRequests.ToList();
            playerLoopRequests.Clear();
        }
        for (int i = 0; i < _playerLoopRequests.Count; i++)
        {
            _playerLoopRequests[i].Execute();
        }
    }
    public PlayerLoopAction AddPlayerLoopAction(Action action, string id = null)
    {

        var playerLoopAction = new PlayerLoopAction(id, action);
        if (AmIRippinOnDaMainThread)
        {
            playerLoopAction.Execute();
        }
        else
        {
            while (isPaused) { Thread.Sleep(1); }
            lock (playerLoopRequests) { playerLoopRequests.Add(playerLoopAction); }
        }
        return playerLoopAction;
    }

}
