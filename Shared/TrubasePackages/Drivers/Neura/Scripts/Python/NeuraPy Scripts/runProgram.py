from sys import argv
from robot import Robot
from time import sleep

if len(argv) != 2:
    print(f"Bad arguments: {str(argv)}")

program = argv[1]

print("Hello")
r = Robot()
print("Connected to robot")

# r.power_on()
r.set_mode("Automatic")
sleep(1)

try:
    success = r.switch_to_automatic_mode()
    print("Automatic mode")
    if success:
        print(f"Attempting to run program {program}")
        result = r.execute_program(program)
        print(result)
except Exception as e:
    print("Error: " + str(e))

# r.power_off()
r.stop()
print("Done")
