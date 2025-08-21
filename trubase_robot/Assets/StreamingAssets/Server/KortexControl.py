from kortex_api import UDPTransport, SessionManager, TCPTransport
from kortex_api.autogen.client_stubs.BaseClientRpc import BaseClient
from kortex_api.autogen.client_stubs.BaseCyclicClientRpc import BaseCyclicClient
from kortex_api.autogen.client_stubs.SessionClientRpc import SessionClient

from kortex_api.autogen.messages import Base_pb2
from kortex_api.autogen.messages import Session_pb2
from kortex_api.autogen.client_stubs.ActuatorConfigClientRpc import ActuatorConfigClient

from kortex_api.RouterClient import RouterClient

import sys
import os
import argparse
import threading
import socketserver
import struct
from time import sleep
import MarkerDetection


class KortexControl:
    def __init__(self, threaded, parsed_arguments):
        import utilities

        # Parse arguments
        # parser = argparse.ArgumentParser()
        # parsed_arguments = utilities.parseConnectionArguments(parser)
        # parsed_arguments.ip = "172.18.0.200"  # TODO: don't hardcode
        # parsed_arguments.username = "admin"
        # parsed_arguments.password = "admin"  # excellent safety!

        # Create connection to the device and get the router
        # # self.connection = utilities.DeviceConnection.createTcpConnection(parsed_arguments)
        # self.connection = utilities.DeviceConnection.createUdpConnection(parsed_arguments)

        # self.connection = MqttTransport()

        session_info = Session_pb2.CreateSessionInfo()
        session_info.username = parsed_arguments.username
        session_info.password = parsed_arguments.password
        session_info.session_inactivity_timeout = 60000  # (milliseconds)
        session_info.connection_inactivity_timeout = 2000  # (milliseconds)

        # MQTT port on the controller
        MQTT_PORT = 1883
        UDP_PORT = 10001
        TCP_PORT = 10000

        # IP Address of the controller
        CONTROLLER_ADDRESS = parsed_arguments.ip

        error_callback = lambda kException: print("_________ callback error _________ {}".format(kException))

        print(f"Connecting to Kinova at {CONTROLLER_ADDRESS} with user {session_info.username}")

        # self.transport = MqttTransport()
        # self.transport = UDPTransport.UDPTransport()
        self.transport = TCPTransport.TCPTransport()
        router = RouterClient(self.transport, error_callback)
        # self.transport.connect(CONTROLLER_ADDRESS, MQTT_PORT)
        # self.transport.connect(CONTROLLER_ADDRESS, UDP_PORT)
        self.transport.connect(CONTROLLER_ADDRESS, TCP_PORT)

        # self.session_client = SessionClient(router)
        # self.session_client.CreateSession(session_info)
        self.session_client = SessionManager.SessionManager(router)
        self.session_client.CreateSession(session_info)

        # self.router = self.connection.__enter__()  # probably not how you are supposed to do this (but works)

        # Create required services
        # self.base = BaseClient(self.router)

        self.base = BaseClient(router)
        self.base_cyclic = BaseCyclicClient(router)
        self.actuator_config_client = ActuatorConfigClient(router)

        # private variables
        self.__threaded = threaded
        self.__continuous_movement_thread = None
        self.__admittance_thread = None
        self.__continue_admittance = False
        # self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_TOOL
        self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_MIXED

        # public variables
        self.continuous_movement = False
        self.no_twist_movement = False

        print("Connected to robot")

    def clean_up(self):
        # print("Kortex clean up")
        # et = ""
        # ev = ""
        # tb = ""
        # self.connection.__exit__(et, ev, tb)  # probably not how you are supposed to do this (but works)
        # print("exc_type: {0}\nexc_value: {1}\ntraceback:\n{2}".format(et, ev, tb))

        # Close API session
        self.session_client.CloseSession()

        # Disconnect from the transport object
        self.transport.disconnect()

    def move_to_home_position(self, time=10):
        if self.__threaded:
            if not self.continuous_movement:
                self.continuous_movement = True
                self.__continuous_movement_thread = threading.Thread(target=self.__move_to_home_position_doit,
                                                                     args=(time,))
                self.__continuous_movement_thread.start()
        else:
            self.__move_to_home_position_doit(time)

    def __move_to_home_position_doit(self, time=10):
        # Make sure the arm is in Single Level Servoing mode
        base_servo_mode = Base_pb2.ServoingModeInformation()
        base_servo_mode.servoing_mode = Base_pb2.SINGLE_LEVEL_SERVOING
        self.base.SetServoingMode(base_servo_mode)

        # Move arm to ready position
        print("Moving the arm to a safe position, for {0} seconds".format(time))
        action_type = Base_pb2.RequestedActionType()
        action_type.action_type = Base_pb2.REACH_JOINT_ANGLES
        action_list = self.base.ReadAllActions(action_type)
        action_handle = None
        for action in action_list.action_list:
            if action.name == "Home":
                action_handle = action.handle

        if action_handle is None:
            print("Can't reach safe position. Exiting")
            sys.exit(0)

        self.base.ExecuteActionFromReference(action_handle)
        sleep(time)  # Leave time to action to complete

        self.continuous_movement = False
        print("Moved the arm to a safe position")

    def twist_command(self, linear, angular):
        # print("Executing twist command for {0}/{1}".format(linear, angular))
        command = Base_pb2.TwistCommand()

        command.reference_frame = self.__tcp_control_mode
        command.duration = 0

        twist = command.twist
        twist.linear_x = linear[0]
        twist.linear_y = linear[1]
        twist.linear_z = linear[2]
        twist.angular_x = angular[0]
        twist.angular_y = angular[1]
        twist.angular_z = angular[2]

        self.no_twist_movement = False
        self.base.SendTwistCommand(command)

    def send_joint_speeds(self, speeds):

        joint_speeds = Base_pb2.JointSpeeds()

        i = 0
        for speed in speeds:
            joint_speed = joint_speeds.joint_speeds.add()
            joint_speed.joint_identifier = i
            joint_speed.value = speed
            joint_speed.duration = 0
            i = i + 1
        self.base.SendJointSpeedsCommand(joint_speeds)

    def set_joint_angle(self, actuator_id, angle, wait_time=2):
        if self.__threaded:
            if not self.continuous_movement:
                self.continuous_movement = True
                self.__continuous_movement_thread = threading.Thread(target=self.set_joint_angle_doit,
                                                                     args=(actuator_id, angle, wait_time,))
                self.__continuous_movement_thread.start()
        else:
            self.set_joint_angle_doit(actuator_id, angle, wait_time)

    def set_joint_angle_doit(self, actuator_id, angle, wait_time=2):
        print("Set actuator {0} to angle {1}".format(actuator_id, angle))
        action = Base_pb2.Action()
        action.name = "Set actuator {0} to angle {1}".format(actuator_id, angle)
        action.application_data = ""

        actuator_count = self.base.GetActuatorCount()
        joint_state = self.get_joint_state()

        for joint_id in range(actuator_count.count):
            joint_angle = action.reach_joint_angles.joint_angles.joint_angles.add()
            joint_angle.joint_identifier = joint_id
            if joint_id == actuator_id:
                joint_angle.value = angle
            else:
                joint_angle.value = joint_state.joint_angles[joint_id].value

        print("Executing action")
        self.base.ExecuteAction(action)

        print("Waiting {0} seconds for movement to finish".format(wait_time))
        sleep(wait_time)

        print("Angular movement completed")

    def set_joint_angles(self, angles, wait_time=0.5):
        self.stop_movement(True)
        if self.__threaded:
            if not self.continuous_movement:
                self.continuous_movement = True
                self.__continuous_movement_thread = threading.Thread(target=self.__set_joint_angles_doit,
                                                                     args=(angles, wait_time,))
                self.__continuous_movement_thread.start()
        else:
            self.__set_joint_angles_doit(angles, wait_time)

    def __set_joint_angles_doit(self, angles, wait_time=0.5):
        print("Set actuators to angles {0}".format(angles))
        action = Base_pb2.Action()
        action.name = "Set actuators to angles {0}".format(angles)
        action.application_data = ""

        actuator_count = self.base.GetActuatorCount()
        joint_state = self.get_joint_state()

        goal_angles = []
        for joint_id in range(actuator_count.count):
            # joint_angle = action.reach_joint_angles.joint_angles.joint_angles.add()
            joint_angle = action.reach_joint_angles.joint_angles.joint_angles.add()
            joint_angle.joint_identifier = joint_id
            if angles[joint_id] == "c":
                joint_angle.value = joint_state.joint_angles[joint_id].value
                goal_angles.append(joint_state.joint_angles[joint_id].value)
            else:
                joint_angle.value = angles[joint_id]
                goal_angles.append(angles[joint_id])

        print("Executing joint move action")
        self.base.ExecuteAction(action)

        # print("Waiting {0} seconds for movement to finish".format(wait_time))
        # sleep(wait_time)

        self.no_twist_movement = True
        move_done = False
        sleep(0.5)
        # print("Joint, before: {0} {1} {2}".format(move_done, self.continuous_movement, self.no_twist_movement))
        while not move_done and self.continuous_movement and self.no_twist_movement:
            joint_state = self.get_joint_state()
            error = 0

            # print(joint_state)
            # print(goal_angles)
            for joint_id in range(actuator_count.count):
                # error += abs(joint_state.joint_angles[joint_id].value - goal_angles[joint_id])
                error += min(
                    abs(joint_state.joint_angles[joint_id].value - goal_angles[joint_id]),
                    abs(joint_state.joint_angles[joint_id].value - 360 - goal_angles[joint_id]),
                    abs(joint_state.joint_angles[joint_id].value + 360 - goal_angles[joint_id])
                )

            print("joint error: " + str(error))

            if error < 1:
                move_done = True

            sleep(0.05)
            # print("Joint, running: {0} {1} {2}".format(move_done, self.continuous_movement, self.no_twist_movement))

        self.continuous_movement = False

        print("Angular movement completed")

    def set_tcp_coordinates(self, coordinates):
        self.stop_movement(True)
        if self.__threaded:
            if not self.continuous_movement:
                self.continuous_movement = True
                self.__continuous_movement_thread = threading.Thread(target=self.__set_tcp_coordinates_doit,
                                                                     args=(coordinates,))
                self.__continuous_movement_thread.start()
        else:
            self.__set_tcp_coordinates_doit(coordinates)

    def __set_tcp_coordinates_doit(self, coordinates):
        print("Moving TCP to {0}".format(coordinates))
        action = Base_pb2.Action()
        action.name = "Moving TCP to {0}".format(coordinates)
        action.application_data = ""

        pose = self.base.GetMeasuredCartesianPose()
        p = [pose.x, pose.y, pose.z, pose.theta_x, pose.theta_y, pose.theta_z]

        coords = []
        for i in range(6):
            if coordinates[i] == "c":
                coords.append(p[i])
            else:
                coords.append(coordinates[i])

        cartesian_pose = action.reach_pose.target_pose
        cartesian_pose.x = coords[0]
        cartesian_pose.y = coords[1]
        cartesian_pose.z = coords[2]
        cartesian_pose.theta_x = coords[3]
        cartesian_pose.theta_y = coords[4]
        cartesian_pose.theta_z = coords[5]

        action.reach_pose.constraint.speed.translation = 1.0
        action.reach_pose.constraint.speed.orientation = 1.0
        # cartesian_constraint.duration = 0.1  # Dont' set this, or nothing will happen

        print("Executing tcp move action")
        self.base.ExecuteAction(action)

        # print("Waiting {0} seconds for movement to finish".format(wait_time))
        # sleep(wait_time)
        self.no_twist_movement = True
        move_done = False
        # print("TCP, before: {0} {1} {2}".format(move_done, self.continuous_movement, self.no_twist_movement))
        while not move_done and self.continuous_movement and self.no_twist_movement:
            pose = self.base.GetMeasuredCartesianPose()
            error = 0

            error += abs(pose.x - coords[0])
            error += abs(pose.y - coords[1])
            error += abs(pose.z - coords[2])
            error += min(abs(pose.theta_x - coords[3]), abs(pose.theta_x - 360 - coords[3]),
                         abs(pose.theta_x + 360 - coords[3]))
            error += min(abs(pose.theta_y - coords[4]), abs(pose.theta_y - 360 - coords[4]),
                         abs(pose.theta_y + 360 - coords[4]))
            error += min(abs(pose.theta_z - coords[5]), abs(pose.theta_z - 360 - coords[5]),
                         abs(pose.theta_z + 360 - coords[5]))

            print("tcp error: " + str(error))

            if error < 0.05:
                move_done = True

            sleep(0.05)
            # print("TCP, running: {0} {1} {2}".format(move_done, self.continuous_movement, self.no_twist_movement))

        self.continuous_movement = False
        print("Cartesian movement completed")

    def level_gripper(self, coordinates):
        print("Levelling gripper")
        print(coordinates)
        self.set_tcp_coordinates(["c", "c", "c", coordinates[0], coordinates[1], coordinates[2]])  # standing up configuration TODO: This needs some work
        # mounted sideways configuration (probably not universal)
        # self.set_tcp_coordinates(["c", "c", "c", 90, "c", 180])
        print("Started to level gripper")

    def stop_movement(self, force=False):
        if force:
            self.continuous_movement = False
            self.twist_command([0, 0, 0], [0, 0, 0])
            print("Stopped movement")
        else:
            if not self.continuous_movement:
                # self.twist_command([0, 0, 0], [0, 0, 0])
                pass

    def set_gripper_position(self, position):
        gc = self.GripperCommand(self.base, (position / 100))
        gc.send_gripper_command_position()

    def set_gripper_speed(self, opening, speed):
        gc = self.GripperCommand(self.base, 0.0)
        gc.send_gripper_command_speed(opening, speed)

    def get_joint_state(self):
        return self.base.GetMeasuredJointAngles()

    def get_tcp_state(self):
        return self.base.GetMeasuredCartesianPose()

    def set_reference_frame(self, new_frame):
        if new_frame == "tool":
            self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_TOOL
        elif new_frame == "base":
            self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_BASE
        elif new_frame == "mixed":
            self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_MIXED
        else:
            print("Unknown reference frame name: " + new_frame)
            return

        print("Set reference frame to " + new_frame)

    def set_null_space_admittance(self, null_space_on):
        # admit = Base_pb2.Admittance()
        control = Base_pb2.ControlModeInformation()
        if null_space_on:
            print("Set Admittance to Null Space")
            # admit.admittance_mode = Base_pb2.NULL_SPACE
            control.mode = Base_pb2.NULL_SPACE_ADMITTANCE

        else:
            print("Unset Admittance")
            # admit.admittance_mode = Base_pb2.DISABLED
            control.mode = Base_pb2.IDLE

        # self.base.SetAdmittance(admit)
        self.actuator_config_client.SetControlMode(control)

    def get_tool_force(self):
        feedback = self.base_cyclic.RefreshFeedback()
        base_feedback = feedback.base
        return [base_feedback.tool_external_wrench_force_x,
                base_feedback.tool_external_wrench_force_y,
                base_feedback.tool_external_wrench_force_z,
                base_feedback.tool_external_wrench_torque_x,
                base_feedback.tool_external_wrench_torque_y,
                base_feedback.tool_external_wrench_torque_z]

    class GripperCommand:
        def __init__(self, client, position, proportional_gain=2.0):
            self.proportional_gain = proportional_gain

            # Create base client using TCP router
            self.base = client
            self.position = position  # TODO: Refactor this nonsense, when there is a robot to test on

        def send_gripper_command_position(self):
            # Create the GripperCommand we will send
            gripper_command = Base_pb2.GripperCommand()
            finger = gripper_command.gripper.finger.add()

            # Close the gripper with position increments
            print("Setting gripper to position " + str(self.position))
            gripper_command.mode = Base_pb2.GRIPPER_POSITION
            finger.finger_identifier = 1
            finger.value = self.position
            self.base.SendGripperCommand(gripper_command)
            sleep(0.1)  # Leave time to action to complete

        def send_gripper_command_speed(self, opening, speed):
            # Create the GripperCommand we will send
            gripper_command = Base_pb2.GripperCommand()
            finger = gripper_command.gripper.finger.add()

            # Set speed to open gripper
            print("Opening gripper using speed command...")
            gripper_command.mode = Base_pb2.GRIPPER_SPEED
            if opening:
                finger.value = speed
            else:
                finger.value = -speed
            self.base.SendGripperCommand(gripper_command)


class KortexServer:
    done_message = bytes("TRUDONE", "utf-8")

    def __init__(self, parsed_arguments):
        self.HOST = parsed_arguments.local_ip
        self.PORT = parsed_arguments.local_port
        self.arguments = parsed_arguments

        self.tcp_server = None
        self.server_thread = None

    def run_server(self):
        self.server_thread = threading.Thread(target=self.server_thread_func, args=())
        self.server_thread.start()




    def stop_server(self):
        if self.tcp_server is not None or self.server_thread is not None:
            print("Stopping server")
            if self.tcp_server is not None:
                self.tcp_server.shutdown()
                self.tcp_server = None


            if self.server_thread is not None:
                self.server_thread.join()
                self.server_thread = None

            print("Server stopped")

    def server_thread_func(self):
        print("Starting server")
        # Create the server
        self.tcp_server = socketserver.TCPServer((self.HOST, self.PORT), self.TCPHandler)

        self.tcp_server.handler_callback = self.on_handler_done
        self.tcp_server.done_message = self.done_message
        self.tcp_server.arguments = self.arguments

        print(f"Server running on {self.HOST}:{self.PORT}")
        self.tcp_server.serve_forever()
        print("Server done")

    def on_handler_done(self):
        stop_thread = threading.Thread(target=self.stop_server, args=())
        stop_thread.start()



    @staticmethod
    def approx(num1, num2, precision=0.1):
        return (num1 - precision < num2) and (num1 + precision > num2)

    class TCPHandler(socketserver.BaseRequestHandler):

        def handle(self):
            print(f"Connection from {self.client_address}")

            robot_control = KortexControl(threaded=True, parsed_arguments=self.server.arguments)
            data_struct = struct.Struct('i7f')
            joint_and_tcp_struct = struct.Struct('>i19f')

            done = False
            # marker_detectoion = MarkerDetection.TruMarkerDetection()

            while not done:
                robot_control.get_tool_force()
                data = self.request.recv(1024)
                send_joint_value = True
                if data == self.server.done_message:
                    self.request.sendall(bytes("TRUDONE!", "utf-8"))
                    done = True
                else:
                    command = data_struct.unpack(data)
                    # if command[0] > 0:
                    #     print(command[0], [command[1], command[2], command[3]], [command[4], command[5], command[6]])
                    if command[0] == -1:
                        robot_control.stop_movement(True)  # explicit stop; should interrupt running movements
                    elif command[0] == 1:
                        robot_control.twist_command([command[1], command[2], command[3]],
                                                    [command[4], command[5], command[6]])
                    elif command[0] == 2:
                        robot_control.send_joint_speeds(
                            [command[1], command[2], command[3], command[4], command[5], command[6], command[7]])
                    elif command[0] == 10:
                        robot_control.move_to_home_position(command[1])
                    elif command[0] == 20:
                        robot_control.set_gripper_position(command[1])
                    elif command[0] == 21:
                        if command[1] > 0.0:
                            robot_control.set_gripper_speed(True, command[2])
                        else:
                            robot_control.set_gripper_speed(False, command[2])
                    elif command[0] == 22:
                        robot_control.set_gripper_speed(False, 0.0)
                    elif command[0] == 30:
                        robot_control.level_gripper([command[4], command[5], command[6]])
                    elif command[0] == 40:
                        if KortexServer.approx(command[1], 0):
                            robot_control.set_reference_frame("tool")
                        elif KortexServer.approx(command[1], 10):
                            robot_control.set_reference_frame("base")
                        elif KortexServer.approx(command[1], 20):
                            robot_control.set_reference_frame("mixed")
                    elif command[0] == 50:
                        robot_control.set_tcp_coordinates(
                            [command[1], command[2], command[3], command[4], command[5], command[6]])
                    elif command[0] == 60:
                        robot_control.set_joint_angles(
                            [command[1], command[2], command[3], command[4], command[5], command[6], command[7]])
                    elif command[0] == 70:
                        if KortexServer.approx(command[1], 0):
                            if command[2] > 0:
                                robot_control.set_null_space_admittance(True)
                            else:
                                robot_control.set_null_space_admittance(False)
                    # elif command[0] == 110:
                    #     t_tvec, t_rvec = marker_detectoion.get_charuco_board_pose()
                    #     self.request.sendall(
                    #         joint_and_tcp_struct.pack(1, t_tvec[0], t_tvec[1], t_tvec[2],
                    #                                   t_rvec[0], t_rvec[1], t_rvec[2],
                    #                                   0, 0, 0, 0,
                    #                                   0, 0, 0))
                    #     send_joint_value = False
                    #     sleep(0.5)

                    else:
                        robot_control.stop_movement(False)  # default stop; should not interrupt running movements

                    if send_joint_value:
                        joint_states = robot_control.get_joint_state().joint_angles
                        tcp_state = robot_control.get_tcp_state()
                        tool_force = robot_control.get_tool_force()
                        self.request.sendall(
                            joint_and_tcp_struct.pack(0, joint_states[0].value, joint_states[1].value,
                                                      joint_states[2].value, joint_states[3].value,
                                                      joint_states[4].value, joint_states[5].value,
                                                      joint_states[6].value, tcp_state.x, tcp_state.y, tcp_state.z,
                                                      tcp_state.theta_x, tcp_state.theta_y, tcp_state.theta_z,
                                                      tool_force[0], tool_force[1], tool_force[2], tool_force[3],
                                                      tool_force[4], tool_force[5]))

            robot_control.stop_movement()
            robot_control.clean_up()
            self.server.handler_callback()
            print(f"Disconnected from {self.client_address}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--ip", type=str, help="IP address of destination", default="192.168.12.20")
    parser.add_argument("-u", "--username", type=str, help="username to login", default="admin")
    parser.add_argument("-p", "--password", type=str, help="password to login", default="admin")
    parser.add_argument("--local_ip", type=str, help="IP address of local PC", default="0.0.0.0")
    parser.add_argument("--local_port", type=int, help="Port for connection between local PC and this script",
                        default="23765")
    args = parser.parse_args()

    ks = KortexServer(args)

    try:
        ks.run_server()
        while True:
            sleep(0.1)
    except KeyboardInterrupt:
        ks.stop_server()

    print("Finished")

    # test = KortexControl(True, args)
    # sleep(0.5)

    # # tcp_state = test.get_tcp_state()
    # # test.twist_command([0.0,0.0,0.0],[0.0,-40.0,0.0])
    # # sleep(0.5)
    # # # test.stop_movement(True)
    # # sleep(0.1)
    # # test.set_tcp_coordinates([tcp_state.x, tcp_state.y, tcp_state.z, tcp_state.theta_x,
    # tcp_state.theta_y, tcp_state.theta_z])
    # # sleep(2.5)
    # # test.stop_movement(False)
    # # print("asd")
    # # sleep(1.0)

    # test.level_gripper()
    # sleep(8.0)

    # test.stop_movement(True)
    # test.clean_up()
