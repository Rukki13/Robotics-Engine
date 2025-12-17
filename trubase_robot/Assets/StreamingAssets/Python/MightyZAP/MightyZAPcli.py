import sys
from time import sleep
from time import time

from MightyZAP.MightyZAPClient import MightyZAPClient

if len(sys.argv) != 6:
    print(f"USAGE: {sys.argv[0]} SERIAL_PORT DEVICE_ID GOAL SPEED CURRENT")
    print(" - SERIAL_PORT: see device manager (Win) or try '/dev/ttyUSB0' (Linux)")
    print(" - DEVICE_ID: default is 1")
    print(" - GOAL: 0-10000")
    print(" - SPEED: 0-1000")
    print(" - CURRENT: 0-1600 (values over 800 can lead to overload error and strain the motor)")
    print("")
    print("Set GOAL to -1 to output current hardware error. SPEED and CURRENT are ignored, but still need to be set.")
    print("Set GOAL to -2 to restart the system. SPEED and CURRENT are ignored, but still need to be set.")
    exit(1)

port = str(sys.argv[1])
device_id = int(sys.argv[2])
goal = int(sys.argv[3])
speed = int(sys.argv[4])
current = int(sys.argv[5])

mighty = MightyZAPClient(port)

cnt = 0
while not mighty.connect():
    sleep(0.05)
    cnt += 1
    if cnt > 10:
        print(f"Could not connect to MightyZAP at port {port}")
        exit(2)

if goal == -1:
    error = mighty.get_hardware_error(device_id)
    if mighty.error_ocurred():
        print("Error getting hardware error")
        exit(7)
    if not error[MightyZAPClient.ANY_ERROR]:
        print("No hardware error")
        exit(0)
    else:
        print(error)
        exit(0)

if goal == -2:
    mighty.restart(device_id)
    if mighty.error_ocurred():
        print("Restart error")
        exit(8)

pos = mighty.get_present_position(device_id)
margin = mighty.get_start_compliance_margin(device_id)

if mighty.error_ocurred():
    print("Pos or margin error")
    exit(3)

if abs(goal-pos) <= margin:
    exit(0)

mighty.set_goal_speed(speed, device_id)
if mighty.error_ocurred():
    print("Speed error")
    exit(4)

mighty.set_goal_position(goal, device_id)
if mighty.error_ocurred():
    print("Goal error")
    exit(5)

mighty.set_goal_current(current, device_id)
if mighty.error_ocurred():
    print("Current error")
    exit(6)

start = time()

pwm = mighty.get_present_motor_pwm(device_id)
while pwm == 0 and time() - start < 20.0:
    pwm = mighty.get_present_motor_pwm(device_id)
    sleep(0.01)

pwm = mighty.get_present_motor_pwm(device_id)
while pwm != 0 and time() - start < 20.0:
    pwm = mighty.get_present_motor_pwm(device_id)
    sleep(0.01)

mighty.disconnect()
