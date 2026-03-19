# EtherNet/IP

EtherNet/IP client for communicating with industrial devices using the CIP protocol over EtherNet/IP.
Uses the EEIP library to establish sessions and perform explicit messaging, reading and writing CIP attributes such as FANUC numeric registers (R[]) and position registers (PR[]).

> **Warning:** This feature has never been tested on real hardware. It was developed alongside the FANUC robot, which does not offer EtherNet/IP as a free option.