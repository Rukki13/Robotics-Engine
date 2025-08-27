from robot import Robot

separator = ";"

r = Robot()

programs = []
try:
    programs = r.get_program_names()
except Exception as e:
    print("Error: " + str(e))

result = separator.join(programs)
print(f"PROGS{separator}{result}")
