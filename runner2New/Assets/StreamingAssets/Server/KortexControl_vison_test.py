from kortex_api.autogen.client_stubs.BaseClientRpc import BaseClient
from kortex_api.autogen.messages import Base_pb2

##################
from kortex_api.autogen.client_stubs.VisionConfigClientRpc import VisionConfigClient
from kortex_api.autogen.client_stubs.DeviceConfigClientRpc import DeviceConfigClient
from kortex_api.autogen.client_stubs.DeviceManagerClientRpc import DeviceManagerClient

from kortex_api.autogen.messages import DeviceConfig_pb2, Session_pb2, DeviceManager_pb2, VisionConfig_pb2
##################

import sys
import os
import argparse
import threading
import socketserver
import struct
from time import sleep


class KortexControl:
    ##################
    # Lists of supported options for a sensor
    supported_color_options = []
    supported_depth_options = []

    ##################

    def __init__(self, threaded, parsed_arguments):
        import utilities

        # Parse arguments
        # parser = argparse.ArgumentParser()
        # parsed_arguments = utilities.parseConnectionArguments(parser)
        # parsed_arguments.ip = "172.18.0.200"  # TODO: don't hardcode
        # parsed_arguments.username = "admin"
        # parsed_arguments.password = "admin"  # excellent safety!

        self.args = parsed_arguments

        # Create connection to the device and get the router
        self.connection = utilities.DeviceConnection.createTcpConnection(parsed_arguments)
        self.router = self.connection.__enter__()  # probably not how you are supposed to do this (but works)

        # Create required services
        self.base = BaseClient(self.router)

        # private variables
        self.__threaded = threaded
        self.__continuous_movement_thread = None
        # self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_TOOL
        self.__tcp_control_mode = Base_pb2.CARTESIAN_REFERENCE_FRAME_MIXED

        # public variables
        self.continuous_movement = False
        print("Connected to robot")

    def clean_up(self):
        print("Kortex clean up")
        et = ""
        ev = ""
        tb = ""
        self.connection.__exit__(et, ev, tb)  # probably not how you are supposed to do this (but works)
        print("exc_type: {0}\nexc_value: {1}\ntraceback:\n{2}".format(et, ev, tb))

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

    def twist_command(self, linear=[0, 0, 0], angular=[0, 0, 0]):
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

        self.base.SendTwistCommand(command)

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

    def set_joint_angles(self, angles, wait_time=2):
        if self.__threaded:
            if not self.continuous_movement:
                self.continuous_movement = True
                self.__continuous_movement_thread = threading.Thread(target=self.__set_joint_angles_doit,
                                                                     args=(angles, wait_time,))
                self.__continuous_movement_thread.start()
        else:
            self.__set_joint_angles_doit(angles, wait_time)

    def __set_joint_angles_doit(self, angles, wait_time=2):
        print("Set actuators to angles {0}".format(angles))
        action = Base_pb2.Action()
        action.name = "Set actuators to angles {0}".format(angles)
        action.application_data = ""

        actuator_count = self.base.GetActuatorCount()
        joint_state = self.get_joint_state()

        for joint_id in range(actuator_count.count):
            joint_angle = action.reach_joint_angles.joint_angles.joint_angles.add()
            joint_angle.joint_identifier = joint_id
            if angles[joint_id] == "c":
                joint_angle.value = joint_state.joint_angles[joint_id].value
            else:
                joint_angle.value = angles[joint_id]

        print("Executing action")
        self.base.ExecuteAction(action)

        print("Waiting {0} seconds for movement to finish".format(wait_time))
        sleep(wait_time)

        print("Angular movement completed")

    def set_tcp_coordinates(self, coordinates):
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

        print("Executing action")
        self.base.ExecuteAction(action)

        # print("Waiting {0} seconds for movement to finish".format(wait_time))
        # sleep(wait_time)
        move_done = False
        while not move_done and self.continuous_movement:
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

            print(error)

            if error < 0.05:
                move_done = True

            sleep(0.05)

        self.continuous_movement = False
        print("Cartesian movement completed")

    def level_gripper(self):
        print("Levelling gripper")
        self.set_tcp_coordinates(["c", "c", "c", 180, 0, "c"])
        print("Started to level gripper")

    def stop_movement(self, force=False):
        if force:
            self.continuous_movement = False
            self.twist_command([0, 0, 0], [0, 0, 0])
            print("Stopped movement")
        else:
            if not self.continuous_movement:
                self.twist_command([0, 0, 0], [0, 0, 0])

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

    #####################

    #
    # Returns the device identifier of the Vision module, 0 if not found
    #
    def example_vision_get_device_id(self, device_manager):
        vision_device_id = 0

        # Getting all device routing information (from DeviceManagerClient service)
        all_devices_info = device_manager.ReadAllDevices()

        vision_handles = [hd for hd in all_devices_info.device_handle if hd.device_type == DeviceConfig_pb2.VISION]
        if len(vision_handles) == 0:
            print("Error: there is no vision device registered in the devices info")
        elif len(vision_handles) > 1:
            print("Error: there are more than one vision device registered in the devices info")
        else:
            handle = vision_handles[0]
            vision_device_id = handle.device_identifier
            print("Vision module found, device Id: {0}".format(vision_device_id))

        return vision_device_id

    #
    # Display how to use these examples
    #
    def example_display_usage(self):
        print("\n")
        print("\t######################################################################################")
        print("\t# To use these examples:                                                             #")
        print("\t#  - Connect to the robot's web page                                                 #")
        print("\t#  - Select the Camera view page                                                     #")
        print("\t#  - Observe the effects of changing the Color sensor options                        #")
        print("\t######################################################################################")
        print("\n")

    #
    # Get the name of a sensor
    #
    def example_get_sensor_name(self, sensor):
        if sensor == VisionConfig_pb2.SENSOR_COLOR:
            name = "COLOR"
        elif sensor == VisionConfig_pb2.SENSOR_DEPTH:
            name = "DEPTH"
        else:
            name = "***UNSUPPORTED***"
        return name

    #
    # Get the list of supported options for a sensor
    # Each list item is a dictionary describing an option information
    #
    def example_get_sensor_supported_options(self, sensor):
        if sensor == VisionConfig_pb2.SENSOR_COLOR:
            supported_option = self.supported_color_options
        elif sensor == VisionConfig_pb2.SENSOR_DEPTH:
            supported_option = self.supported_depth_options
        else:
            supported_option = []
        return supported_option

    #
    # Display the information of a specific sensor option
    #
    def example_display_sensor_option_information(self, option_info):
        print("Option id: {0:02d}  name: {1}  is_writable: {2}\n" \
              "minimum: {3:0.06f}  maximum: {4:0.06f}\n" \
              "   step: {5:0.06f}  default: {6:0.06f}\n" \
              .format(option_info['id'], option_info['name'], option_info['writable'], \
                      option_info['min'], option_info['max'], option_info['step'], option_info['default']))

    #
    # Add option information to a list of supported options for a sensor
    # The added item is a dictionary describing the option information, with the following fields:
    #   'id', 'name', 'writable', 'min', 'max', 'step', 'default'
    # Then, display the option information
    #
    def example_add_and_display_sensor_supported_option(self, option_info):
        display_option_info = True
        option_info_dict = {}

        option_info_dict['id'] = option_info.option
        option_info_dict['name'] = VisionConfig_pb2.Option.Name(option_info.option)
        option_info_dict['writable'] = True if int(option_info.read_only) == 0 else False
        option_info_dict['min'] = option_info.minimum
        option_info_dict['max'] = option_info.maximum
        option_info_dict['step'] = option_info.step
        option_info_dict['default'] = option_info.default_value

        if option_info.sensor == VisionConfig_pb2.SENSOR_COLOR:
            self.supported_color_options.append(option_info_dict)
        elif option_info.sensor == VisionConfig_pb2.SENSOR_DEPTH:
            self.supported_depth_options.append(option_info_dict)
        else:
            print("Unsupported sensor {0} for option id {1}, not adding to any list!".format(option_info.sensor,
                                                                                             option_info.option))
            display_option_info = False

        # Display option information
        if display_option_info:
            self.example_display_sensor_option_information(option_info_dict)

    #
    # For all sensor options, set their value based on the specified range
    #
    def example_set_sensor_options_values_by_range(self, sensor, value_range, vision_config, vision_device_id):
        option_value = VisionConfig_pb2.OptionValue()
        sensor_options = self.example_get_sensor_supported_options(sensor)
        option_value.sensor = sensor

        for option in sensor_options:
            if option['writable']:
                try:
                    option_value.option = option['id']
                    option_value.value = option[value_range]
                    vision_config.SetOptionValue(option_value, vision_device_id)
                    print("Set value ({0:0.06f}) for option '{1}'".format(option_value.value, option['name']))
                except Exception as ex:
                    print("Failed to set {0} value for option '{1}': {2}".format(value_range, option['name'], str(ex)))

    #
    # For all sensor options, validate their value based on the specified range
    #
    def example_validate_sensor_options_values_by_range(self, sensor, value_range, vision_config, vision_device_id):
        option_identifier = VisionConfig_pb2.OptionIdentifier()
        option_value_reply = VisionConfig_pb2.OptionValue()
        sensor_options = self.example_get_sensor_supported_options(sensor)
        option_identifier.sensor = sensor

        for option in sensor_options:
            if option['writable']:
                try:
                    option_identifier.option = option['id']
                    option_value_reply = vision_config.GetOptionValue(option_identifier, vision_device_id)
                    print("Confirm received value ({0:0.06f}) for option '{1}' --> {2}" \
                          .format(option_value_reply.value, option['name'], \
                                  "OK" if option_value_reply.value == option[value_range] else "*** FAILED ***"))
                except Exception as ex:
                    print("Failed to get value for option '{0}': {1}".format(option['name'], str(ex)))

    #
    # Example showing how to get the sensors options information
    # Note: This function must be called in order to fill up the lists of sensors supported options
    #
    def example_routed_vision_get_option_information(self, vision_config, vision_device_id):
        print("\n** Example showing how to get the sensors options information **")
        sensors = VisionConfig_pb2.Sensor.values()[1:]
        options = VisionConfig_pb2.Option.values()[1:]
        option_identifier = VisionConfig_pb2.OptionIdentifier()

        # For all sensors, determine which options are supported and populate specific list
        for sensor in sensors:
            option_identifier.sensor = sensor
            sensor_name = self.example_get_sensor_name(sensor)
            print(
                "\n-- Using Vision Config Service to get information for all {0} sensor options --".format(sensor_name))
            for option in options:
                try:
                    option_identifier.option = option
                    option_info = vision_config.GetOptionInformation(option_identifier, vision_device_id)
                    if option_info.sensor == sensor and option_info.option == option:
                        if int(option_info.supported) == 1:
                            self.example_add_and_display_sensor_supported_option(option_info)
                    else:
                        print(
                            "Unexpected mismatch of sensor or option in returned information for option id {0}!".format(
                                option))
                except Exception:
                    # The option is simply not supported
                    pass

    #
    # Example showing how to get the sensors options values
    #
    def example_routed_vision_get_sensor_options_values(self, vision_config, vision_device_id):
        print("\n** Example showing how to get the sensors options values **")
        sensors = VisionConfig_pb2.Sensor.values()[1:]
        option_identifier = VisionConfig_pb2.OptionIdentifier()

        # For all sensors, get their supported options value
        for sensor in sensors:
            option_identifier.sensor = sensor
            sensor_name = self.example_get_sensor_name(sensor)
            sensor_options = self.example_get_sensor_supported_options(sensor)
            print("\n-- Using Vision Config Service to get value for all {0} sensor options --".format(sensor_name))
            for option in sensor_options:
                try:
                    option_identifier.option = option['id']
                    option_value = vision_config.GetOptionValue(option_identifier, vision_device_id)
                    print("Option '{0}' has value {1:0.06f}".format(option['name'], option_value.value))
                except Exception as ex:
                    print("Failed to get value of option '{0}': {1}".format(option['name'], str(ex)))
            print("")

    #
    # Example showing how to set the sensors options values
    #
    def example_routed_vision_set_sensor_options_values(self, vision_config, vision_device_id):
        print("\n** Example showing how to set the sensors options values **")
        sensors = VisionConfig_pb2.Sensor.values()[1:]

        # For all sensors, set and confirm options values
        for value_range in ['max', 'default']:
            for sensor in sensors:
                sensor_name = self.example_get_sensor_name(sensor)

                print("\n-- Using Vision Config Service to set {0} value for all {1} sensor options --".format(
                    value_range, sensor_name))
                self.example_set_sensor_options_values_by_range(sensor, value_range, vision_config, vision_device_id)

                print(
                    "\n-- Using Vision Config Service to confirm {0} value was set for all {1} sensor options --".format(
                        value_range, sensor_name))
                self.example_validate_sensor_options_values_by_range(sensor, value_range, vision_config,
                                                                     vision_device_id)

                if sensor == VisionConfig_pb2.SENSOR_COLOR:
                    print(
                        "\n-- Waiting for 5 seconds to observe the effects of the new COLOR sensor options values... --")
                    sleep(5)
                else:
                    print("")

    #
    # Example confirming that sensors options values are restored upon a reboot of the Vision module
    #
    def example_routed_vision_confirm_saved_sensor_options_values(self, vision_config, device_config, vision_device_id):
        print("\n** Example confirming that sensors options values are restored upon a reboot of the Vision module **")
        sensors = VisionConfig_pb2.Sensor.values()[1:]

        # For all sensors, set and confirm options values
        for value_range in ['min', 'default']:
            for sensor in sensors:
                sensor_name = self.example_get_sensor_name(sensor)

                print("\n-- Using Vision Config Service to set {0} value for all {1} sensor options --".format(
                    value_range, sensor_name))
                self.example_set_sensor_options_values_by_range(sensor, value_range, vision_config, vision_device_id)

                print(
                    "\n-- Using Vision Config Service to confirm {0} value was set for all {1} sensor options --".format(
                        value_range, sensor_name))
                self.example_validate_sensor_options_values_by_range(sensor, value_range, vision_config,
                                                                     vision_device_id)

            # If we just set the options' minimum value, reboot the Vision module device
            if value_range == "min":
                # Reboot with a delay
                delay_to_reboot_ms = 5000
                reboot_request = DeviceConfig_pb2.RebootRqst()
                reboot_request.delay = delay_to_reboot_ms
                print(
                    "\n-- Using Device Config Service to reboot the Vision module in {0} milliseconds. Please wait... --".format(
                        delay_to_reboot_ms))
                device_config.RebootRequest(reboot_request, vision_device_id)

                # Wait until the Vision module is rebooted completely
                wait_after_reboot_sec = 35 + (delay_to_reboot_ms / 1000)
                sleep(wait_after_reboot_sec)

                # For all sensors, confirm their option values were restored
                for sensor in sensors:
                    sensor_name = self.example_get_sensor_name(sensor)

                    print(
                        "\n-- Using Vision Config Service to confirm {0} value was restored after reboot for all {1} sensor options --".format(
                            value_range, sensor_name))
                    self.example_validate_sensor_options_values_by_range(sensor, value_range, vision_config,
                                                                         vision_device_id)
            else:
                print("")

    def vision_test(self):
        import utilities

        # Create connection to the device and get the router
        with utilities.DeviceConnection.createTcpConnection(self.args) as router:
            device_manager = DeviceManagerClient(router)
            device_config = DeviceConfigClient(router)
            vision_config = VisionConfigClient(router)

            # example core
            vision_device_id = self.example_vision_get_device_id(device_manager)

            if vision_device_id != 0:
                self.example_routed_vision_get_option_information(vision_config, vision_device_id)
                self.example_routed_vision_get_sensor_options_values(vision_config, vision_device_id)
                self.example_routed_vision_set_sensor_options_values(vision_config, vision_device_id)
                self.example_routed_vision_confirm_saved_sensor_options_values(vision_config, device_config,
                                                                               vision_device_id)

    #####################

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
        # self.HOST = "172.18.0.100"  # TODO: don't hardcode
        # self.PORT = 23765
        self.HOST = parsed_arguments.local_ip
        self.PORT = parsed_arguments.local_port
        self.arguments = parsed_arguments

        self.tcp_server = None
        self.server_thread = None

    def run_server(self):
        self.server_thread = threading.Thread(target=self.server_thread_func, args=())
        self.server_thread.start()

    def stop_server(self):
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
            robot_control = KortexControl(threaded=True, parsed_arguments=self.server.arguments)
            data_struct = struct.Struct('iffffff')
            joint_and_tcp_struct = struct.Struct('>fffffffffffff')

            done = False
            while not done:
                data = self.request.recv(1024)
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
                    elif command[0] == 10:
                        robot_control.move_to_home_position(command[1])
                    elif command[0] == 20:
                        robot_control.set_gripper_position(command[1])
                    elif command[0] == 21:
                        if (command[1] > 0.0):
                            robot_control.set_gripper_speed(True, command[2])
                        else:
                            robot_control.set_gripper_speed(False, command[2])
                    elif command[0] == 22:
                        robot_control.set_gripper_speed(False, 0.0)
                    elif command[0] == 30:
                        robot_control.level_gripper()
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
                    else:
                        robot_control.stop_movement(False)  # default stop; should not interrupt running movements

                    joint_states = robot_control.get_joint_state().joint_angles
                    tcp_state = robot_control.get_tcp_state()
                    self.request.sendall(
                        joint_and_tcp_struct.pack(joint_states[0].value, joint_states[1].value, joint_states[2].value,
                                                  joint_states[3].value, joint_states[4].value, joint_states[5].value,
                                                  joint_states[6].value, tcp_state.x, tcp_state.y, tcp_state.z,
                                                  tcp_state.theta_x, tcp_state.theta_y, tcp_state.theta_z))

            robot_control.stop_movement()
            robot_control.clean_up()
            self.server.handler_callback()
            print("Handler finished")


parser = argparse.ArgumentParser()
parser.add_argument("--ip", type=str, help="IP address of destination", default="192.168.1.10")
parser.add_argument("-u", "--username", type=str, help="username to login", default="admin")
parser.add_argument("-p", "--password", type=str, help="password to login", default="admin")
parser.add_argument("--local_ip", type=str, help="IP address of local PC", default="192.168.1.100")
parser.add_argument("--local_port", type=int, help="Port for connection between local PC and this script",
                    default="23700")
args = parser.parse_args()

# ks = KortexServer(args)
# ks.run_server()

test_kc = KortexControl(threaded=True, parsed_arguments=args)
# test_kc.set_gripper_position(0.0)
test_kc.vision_test()
