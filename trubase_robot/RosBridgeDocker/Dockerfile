FROM ros:humble-ros-core AS ros_bridge_humble

SHELL ["/bin/bash", "-c"]

RUN apt-get update
RUN apt-get install software-properties-common -y
RUN add-apt-repository universe

RUN apt-get update && apt-get install curl -y
# RUN export ROS_APT_SOURCE_VERSION=$(curl -s https://api.github.com/repos/ros-infrastructure/ros-apt-source/releases/latest | grep -F "tag_name" | awk -F\" '{print $4}')
# ROS_APT_SOURCE_VERSION=1.1.0

RUN curl -L -o /tmp/ros2-apt-source.deb "https://github.com/ros-infrastructure/ros-apt-source/releases/download/1.1.0/ros2-apt-source_1.1.0.$(. /etc/os-release && echo $VERSION_CODENAME)_all.deb"
RUN dpkg -i /tmp/ros2-apt-source.deb

RUN apt-get update
RUN apt-get upgrade -y

# install ros package
RUN apt-get install ros-humble-rosbridge-server -y
RUN apt-get install python3-colcon-common-extensions -y
RUN apt-get install build-essential cmake ament-cmake -y

COPY ros2_ws /ros2_ws
COPY ros_entrypoint.sh /ros_entrypoint.sh
WORKDIR /ros2_ws
RUN source /opt/ros/humble/setup.bash && colcon build

# launch ros package
# /opt/ros/humble/share/rosbridge_server/launch/rosbridge_websocket_launch.xml
CMD ["ros2", "launch", "rosbridge_server", "rosbridge_websocket_launch.xml", "default_call_service_timeout:=5.0", "call_services_in_new_thread:=True", "send_action_goals_in_new_thread:=True"]
