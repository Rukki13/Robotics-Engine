from tru_test_interfaces.srv import SomeService

import rclpy
from rclpy.executors import ExternalShutdownException
from rclpy.node import Node


class ServiceImplementation(Node):

    def __init__(self):
        super().__init__('tru_service')
        self.srv = self.create_service(SomeService, 'tru_service_test', self.service_callback)

    def service_callback(self, request, response):
        response.banana = f"{request.blubb}? {request.blabb[0]}! {request.blabb[1]}!! {request.blabb[2]}!!! {request.blobb}."
        if request.blabb[0] % 2 == 0:
            response.pineapple = True
        else:
            response.pineapple = False
        self.get_logger().info('Incoming request')

        return response


def main():
    try:
        rclpy.init()
        tru_service = ServiceImplementation()
        rclpy.spin(tru_service)
    except (KeyboardInterrupt, ExternalShutdownException):
        pass
    rclpy.shutdown()


if __name__ == '__main__':
    main()
