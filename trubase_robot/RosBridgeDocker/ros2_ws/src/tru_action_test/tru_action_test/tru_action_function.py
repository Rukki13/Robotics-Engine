import rclpy
from rclpy.action import ActionServer
from rclpy.executors import ExternalShutdownException
from rclpy.node import Node
from time import sleep

from tru_test_interfaces.action import TruAction


class TruActionServer(Node):

    def __init__(self):
        super().__init__('tru_action_server')
        self._action_server = ActionServer(
            self,
            TruAction,
            'lets_do_it',
            self.execute_callback)
        print("ACTIONNN!")

    def execute_callback(self, goal_handle):
        self.get_logger().info('Executing goal...')
        
        feedback_msg = TruAction.Feedback()
        
        for i in range(1, 10):
            feedback_msg.conversation = i
            self.get_logger().info(f"ACTION!: {i}")
            goal_handle.publish_feedback(feedback_msg)
            sleep(0.25)
        
        goal_handle.succeed()
        
        result = TruAction.Result()
        result.bye = goal_handle.request.hello
        return result


def main(args=None):
    try:
        rclpy.init()
        tru_action_server = TruActionServer()
        rclpy.spin(tru_action_server)
    except (KeyboardInterrupt, ExternalShutdownException):
        pass
    rclpy.shutdown()


if __name__ == '__main__':
    main()
