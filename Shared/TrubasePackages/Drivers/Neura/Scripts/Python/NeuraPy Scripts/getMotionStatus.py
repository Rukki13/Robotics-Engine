from robot import Robot

separator = ";"

r = Robot()

result = ""
try:
    result = r.motion_status()
except Exception as e:
    print("Error: " + str(e))

print(f"MOTIONSTATUS{separator}{result}")
