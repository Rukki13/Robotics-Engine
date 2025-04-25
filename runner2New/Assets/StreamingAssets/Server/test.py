import argparse
import sys
from time import sleep

class Bla:
    def __init__(self, parsed_arguments):
        self.args = parsed_arguments

    def do_bla(self):
        print("Hello")
        print("ip: " + self.args.ip)
        print("username: " + self.args.username)
        print("password: " + self.args.password)
        print("Goodbye")


class Blubb:
    def __init__(self, parsed_arguments):
        self.args = parsed_arguments

    def do_blubb(self):
        print("Hello")
        print("local_ip: " + self.args.local_ip)
        print("Goodbye")

    def do_more_blubb(self):
        for i in range(5):
            for __ in range(200):
                print(str(i) + " Asdfg!")
            sleep(1)


parser = argparse.ArgumentParser()
parser.add_argument("--ip", type=str, help="IP address of destination", default="192.168.1.10")
parser.add_argument("-u", "--username", type=str, help="username to login", default="admin")
parser.add_argument("-p", "--password", type=str, help="password to login", default="admin")
parser.add_argument("--local_ip", type=str, help="IP address of local PC", default="192.168.1.20")
args = parser.parse_args()

asd = Bla(parsed_arguments=args)
qwe = Blubb(parsed_arguments=args)

# asd.do_bla()
# qwe.do_blubb()
# qwe.do_more_blubb()

print("blubb")
print("bla")
