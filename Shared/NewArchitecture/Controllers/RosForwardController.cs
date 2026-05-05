using System;
using System.Collections.Generic;
using RosSharp.RosBridgeClient;
using TruOS.Shared;
using UnityEngine;

public class RosForwardController : RobotController
{
    [Configurable]
    public RosDevice rosDevice;
    [Configurable]
    public string topicName = "robot_pose";
    [Configurable]
    public RosComType rosComType;
    public enum RosComType
    {
        Subscribe,
        Publish,
    }

    [Configurable]
    public RobotObject targetObject;
    [Configurable]
    public string variableName;
    [Configurable]
    public string messageTypeName;

    [Configurable]
    public int publishFrequency;
    public System.Diagnostics.Stopwatch publishStopwatch;

    [Configurable]
    public SubscriberCompression subscriberCompression = SubscriberCompression.Cbor;
    public override void Initialize()
    {
        base.Initialize();
#if ROBOT

        try
        {

            field = VarInfo.Create(targetObject.GetType(), variableName);

            messageType = typeof(Message).Assembly.GetType(messageTypeName);

            if (rosComType == RosComType.Subscribe)
            {
                Debug.Log("Subscribe " + topicName);
                Action<RosSharp.RosBridgeClient.Message> callback = OnReceive;
                var type = new System.Type[] { messageType };
                var methodInfo = typeof(RosDevice).GetMethod(nameof(RosDevice.SubscribeTopic)).MakeGenericMethod(type);

                //methodInfo.Invoke(rosDevice, new object[] { topicName, callback });
                methodInfo.Invoke(rosDevice, new object[] { topicName, callback,
                    TimeSpan.Zero, 1, int.MaxValue, subscriberCompression, false });
                Debug.Log("Subscribe2 " + topicName);

            }

            if (rosComType == RosComType.Publish)
            {
                var methodInfo = typeof(RosDevice).GetMethod(nameof(RosDevice.GetPublisher));
                methodInfo = methodInfo.MakeGenericMethod(new System.Type[] { messageType });
                publisher = (TruPublisher)methodInfo.Invoke(rosDevice, new object[] { topicName });
                publishStopwatch = new System.Diagnostics.Stopwatch();
                publishStopwatch.Start();

            }
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
        }
#endif
    }

#if ROBOT


    VarInfo field;
    Type messageType;
    TruPublisher publisher;

    static Dictionary<Type, Func<object, RosSharp.RosBridgeClient.Message>> convToMsg = new Dictionary<Type, Func<object, RosSharp.RosBridgeClient.Message>> {
        { typeof(RosSharp.RosBridgeClient.MessageTypes.Std.Float64), (object obj) => { return new RosSharp.RosBridgeClient.MessageTypes.Std.Float64((float)obj); } },
    };


    static Dictionary<Type, Func<RosSharp.RosBridgeClient.Message, object>> convFromMsg = new Dictionary<Type, Func<RosSharp.RosBridgeClient.Message, object>> {
        { typeof(RosSharp.RosBridgeClient.MessageTypes.Std.Float64), (RosSharp.RosBridgeClient.Message msg) => { return ((RosSharp.RosBridgeClient.MessageTypes.Std.Float64)msg).data; } },
    };



    protected override void Update()
    {
        if (publisher != null && publishStopwatch.ElapsedMilliseconds >= publishFrequency)
        {
            publishStopwatch.Restart();
            publisher._Publish(OnPublish());
        }
    }


    void OnReceive(RosSharp.RosBridgeClient.Message msg)
    {
        Debug.Log("Receive " + topicName);
        object value = convFromMsg[messageType].Invoke(msg);
        if (value.GetType() == typeof(double)) {
            value = (float)(double)value;

        }

        field.SetValue(targetObject, value);
    }

    RosSharp.RosBridgeClient.Message OnPublish()
    {
        Debug.Log("Publish " + topicName);

        object value = field.GetValue(targetObject);
        try {
            return (RosSharp.RosBridgeClient.Message)convToMsg[messageType].Invoke(value);

        } catch {
            return (RosSharp.RosBridgeClient.Message)value;

        }
    }
#endif

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

}
