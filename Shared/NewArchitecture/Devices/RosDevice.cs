using UnityEngine;
using System;
using System.Threading;
using RosSharp.RosBridgeClient;
using RosSharp.RosBridgeClient.Actionlib;
using RosSharp.RosBridgeClient.Protocols;
using TruOS.Shared;

#if ROBOT
using RosSharp.RosBridgeClient.MessageTypes.Action;
using RosSharp.RosBridgeClient.MessageTypes.TruTestInterfaces;
#endif
public class RosDevice : RobotDevice
{
    // TODO:
    //
    //
    //
    //
    // Create interface for rosDriver and seperate specific rosimplementation logic into driver (instead of Device)
    //
    //
    //
    //
    //



    [Configurable]
    public RosVersion selectedRosVersion = RosVersion.ROS2;

    [Configurable]
    public int SecondsTimeout = 10;

    [Configurable]
    public RosSocket.SerializerEnum Serializer;

    [Configurable]
    public Protocol protocol;

    [Configurable]
    public string RosBridgeServerUrl = "ws://localhost:9090";



    private TruRosConnector _connector = null;

    public override void Initialize()
    {
        base.Initialize();
        if (Ownership == Ownership.Local)
        {
            OperationState = OperationState.Initializing;

            _connector = new(RosBridgeServerUrl, TimeSpan.FromSeconds(SecondsTimeout), Serializer, protocol, selectedRosVersion);

            while (_connector.ConnectionState == TruRosConnector.ConnState.Connecting)
            {
                Thread.Sleep(25);
            }

            if (_connector.ConnectionState == TruRosConnector.ConnState.Failed)
            {
                OperationState = OperationState.Fault;
            }
            else
            {
                OperationState = OperationState.Ready;
            }
        }

    }

    protected override void Update()
    {
        base.Update();


        // Device update code
    }
    private void OnApplicationQuit() {
        _connector?.RosSocket?.Close();
    }
    /// <summary>
    /// Look in the namespace RosSharp.RosBridgeClient.MessageTypes for available message types.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic"></param>
    /// <param name="callback"></param>
    public void Subscribe<T>(string topic, System.Action<T> callback) where T : RosSharp.RosBridgeClient.Message
    {
        new TruSubscriber<T>(_connector, topic, callback);
    }

    public void Subscribe<T>(string topic, System.Action<RosSharp.RosBridgeClient.Message> callback) where T : RosSharp.RosBridgeClient.Message
    {
        new TruSubscriber<T>(_connector, topic, delegate (T msg) { callback.Invoke(msg); });
    }

    public void Subscribe<T>(string topic, System.Action<T> callback,
        TimeSpan timeStep,
        int queueLength,
        int fragtmentSize,
        SubscriberCompression compression,
        bool ensureThreadSafety
        ) where T : RosSharp.RosBridgeClient.Message
    {
        new TruSubscriber<T>(_connector, topic, callback, timeStep, queueLength, fragtmentSize, compression, ensureThreadSafety);
    }

    public void SubscribeTopic<T>(string topic, System.Action<RosSharp.RosBridgeClient.Message> callback,
        TimeSpan timeStep,
        int queueLength,
        int fragtmentSize,
        SubscriberCompression compression,
        bool ensureThreadSafety
        ) where T : RosSharp.RosBridgeClient.Message
    {
        new TruSubscriber<T>(_connector, topic, delegate (T msg) { callback.Invoke(msg); }, timeStep, queueLength, fragtmentSize, compression, ensureThreadSafety);
    }

    /// <summary>
    /// Look in the namespace RosSharp.RosBridgeClient.MessageTypes for available message types.
    /// Use the Publish() function of the returned object to publish.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic"></param>
    /// <returns></returns>
    public TruPublisher<T> GetPublisher<T>(string topic) where T : RosSharp.RosBridgeClient.Message
    {
        return new TruPublisher<T>(_connector, topic);
    }


    public void CallService<T, R>(string serviceName, T message, Action<R> response) where T : RosSharp.RosBridgeClient.Message where R : RosSharp.RosBridgeClient.Message
    {

#if ROBOT
        _connector.RosSocket.CallService<T, R>(serviceName,
            (r) =>
            {
                response.Invoke(r);

            }, message
        );
#else
#endif

    }

#if ROBOT
    // SERVICES AND ACTIONS

    // To generate code for new message types and new actions and services, go into the "RosBridgeClient" menu in the editor
    // and use "Auto Generate Messages" (or Services or Actions). Select the .msg, .srv or .action file as Input File. Then
    // press the "Generate" button (enlarge the Window if you do not see the button). 
    // I have already done this for the "SomeService"-service and the "TruAction"-action, so that the example code works.

    // Example code to call a Service called "/tru_service_test":
    private void CallService()
    {
        _connector.RosSocket.CallService<
            RosSharp.RosBridgeClient.MessageTypes.TruTestInterfaces.SomeServiceRequest,
            RosSharp.RosBridgeClient.MessageTypes.TruTestInterfaces.SomeServiceResponse>("/tru_service_test",
            (r) =>
            {
                Debug.Log($"Service response: {r.banana} {r.pineapple}");
            }, new("Hello", new int[] { 5, 69, 2225 }, 1.34f)
            );
    }

    // Example code to call an Action called "/lets_do_it":
    private void CallAction()
    {
        TruActionClient tac = new("/lets_do_it", _connector.RosSocket);
        tac.SetActionGoal(new("EEEEEEEE"));
        tac.SendGoal();
    }
#endif
}

// Example ActionClient:
#if ROBOT
public class TruActionClient : ActionClient<TruActionAction, TruActionActionGoal, TruActionActionResult, TruActionActionFeedback, TruActionGoal, TruActionResult, TruActionFeedback>
{
    public TruActionClient(string actionName, RosSocket rosSocket)
    {
        this.actionName = actionName;
        this.rosSocket = rosSocket;

        action = new TruActionAction();
        goalStatus = new GoalStatus();
    }

    public override void SetActionGoal(TruActionGoal TruActionOrder, bool feedback = true, int fragmentSize = int.MaxValue, string compression = "none")
    {
        action.action_goal.action = actionName;
        action.action_goal.args = TruActionOrder;
        action.action_goal.feedback = feedback;
        action.action_goal.fragment_size = fragmentSize;
        action.action_goal.compression = compression;
    }

    public override TruActionActionGoal GetActionGoal()
    {
        return action.action_goal;
    }

    protected override void OnStatusUpdated()
    {
        Debug.Log($"Status Update: {GetStatusString()}");
    }

    protected override void OnFeedbackReceived()
    {
        Debug.Log("Feedback received: " + GetFeedbackString());
    }

    protected override void OnResultReceived()
    {
        Debug.Log("Result received: " + GetResultString());
        Debug.Log("Status: " + GetStatusString());
        Debug.Log("Result (success?): " + lastResultSuccess); // todo: needs better naming
        Debug.Log("Frame ID: " + action.action_result.id);
    }

    public string GetStatusString()
    {
        if (goalStatus != null)
        {
            return ((ActionStatus)(goalStatus.status)).ToString();
        }
        return "";
    }

    public string GetFeedbackString()
    {
        if (action != null)
        {
            return action.action_feedback.values.conversation.ToString();
        }

        return "";
    }

    public string GetResultString()
    {
        if (action != null)
        {
            return action.action_result.values.bye;
        }
        return "";
    }
}
#endif