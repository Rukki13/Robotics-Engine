using System;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;
using RosMsg = RosSharp.RosBridgeClient.MessageTypes;

public class NavigationDriverRos : Driver, INavigationDriver
{
    [Configurable]
    public RosDevice rosDevice;

    public bool build;

    private TruPublisher initialPosePub;
    private TruPublisher initialPose2dPub;
    private TruPublisher leftRpmPub;
    private TruPublisher rightRpmPub;

    protected override void Update()
    {
        base.Update();

#if ROBOT
        if (build)
        {
            build = false;
        }
#endif
    }

    protected override void OnEnable()
    {
        base.OnEnable();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

    public override void Initialize()
    {
        base.Initialize();
#if ROBOT
        if (ownership == Ownership.Local)
        {
            rosDevice.Subscribe<RosMsg.Sensor.LaserScan>("/scan/merged", HandleScanMerged);
            rosDevice.Subscribe<RosMsg.Geometry.PoseWithCovarianceStamped>("/robot_pose", HandleRobotPose);
            rosDevice.Subscribe<RosMsg.Geometry.Pose2D>("/robot_pose_2d", HandleRobotPose2d);
            rosDevice.Subscribe<RosMsg.Nav.OccupancyGrid>("/map", HandleMap);
            rosDevice.Subscribe<RosMsg.Std.Float64>("/left_rpm_cmd", HandleleftRpmCmd);
            rosDevice.Subscribe<RosMsg.Std.Float64>("/right_rpm_cmd", HandlerightRpmCmd);
            rosDevice.Subscribe<RosMsg.Sensor.PointCloud>("/camera/projected_points", HandleCameraProjectedPoints);

            initialPosePub = rosDevice.GetPublisher<RosMsg.Geometry.PoseWithCovarianceStamped>("/initialpose");
            initialPose2dPub = rosDevice.GetPublisher<RosMsg.Geometry.Pose2D>("/initialpose_2d");
            leftRpmPub = rosDevice.GetPublisher<RosMsg.Std.Float64>("/left_rpm");
            rightRpmPub = rosDevice.GetPublisher<RosMsg.Std.Float64>("/right_rpm");
        }
#endif
    }

    private void HandleScanMerged(RosMsg.Sensor.LaserScan lazor)
    {

    }

    private void HandleRobotPose(RosMsg.Geometry.PoseWithCovarianceStamped pose)
    {

    }

    private void HandleRobotPose2d(RosMsg.Geometry.Pose2D pose2d)
    {

    }

    private void HandleMap(RosMsg.Nav.OccupancyGrid map)
    {

    }

    private void HandleleftRpmCmd(RosMsg.Std.Float64 rpm)
    {

    }

    private void HandlerightRpmCmd(RosMsg.Std.Float64 rpm)
    {

    }

    private void HandleCameraProjectedPoints(RosMsg.Sensor.PointCloud cloud)
    {

    }

    void INavigationDriver.DockTo(EnvironmentMarker targetMarker, float timeout)
    {
        throw new NotImplementedException();
    }

    void INavigationDriver.MoveOnPath(List<Vector2> positions, bool backward)
    {
        throw new NotImplementedException();
    }

    void INavigationDriver.MoveRelative(float distance)
    {
        throw new NotImplementedException();
    }

    void INavigationDriver.MoveTo(Transformation targetPose, float timeout)
    {
        throw new NotImplementedException();
    }

    void INavigationDriver.Undock()
    {
        throw new NotImplementedException();
    }
}
