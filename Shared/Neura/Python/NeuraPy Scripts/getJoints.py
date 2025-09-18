from robot import Robot
from time import sleep
from threading import Thread

continue_program = True


def input_thread():
    global continue_program
    while continue_program:
        inp = input().strip()
        if inp == "e":
            continue_program = False


r = Robot()

pose = []
try:
    thread = Thread(target=input_thread)
    thread.name = "Input Thread"
    thread.start()
    while continue_program:
        pose = r.get_current_joint_angles()
        print(pose)
        sleep(2)
except Exception as e:
    print("Error: " + str(e))
except KeyboardInterrupt:
    pass
