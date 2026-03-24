# FANUC CRX Communication

Bidirectional communication with FANUC CRX-25iA over TCP sockets. Supports real-time joint/TCP streaming at 20Hz and motion commands (MoveJ, MoveL, Jog, Stop, etc.).

## Architecture

Four programs run on the Fanuc controller, launched by a single TP program:

- **TRUCOMM** (KAREL, port 59002) — Streams joint positions, TCP pose, and robot status (servo, fault, mode, e-stop, speed) at ~20Hz.
- **TRUCMDRX** (KAREL, port 59003) — Receives motion commands, writes to registers/flags for the TP program.
- **TRUCMD** (TP program) — Holds the motion group and executes actual robot moves (MoveJ, MoveL, Jog).
- **TRUSTART** (TP program) — Launcher: starts TRUCOMM and TRUCMDRX as background tasks, then runs TRUCMD.

KAREL programs use `%NOLOCKGROUP` (no motion access) and communicate with TRUCMD via flags (`F[1]`–`F[8]`), registers (`R[1]`–`R[9]`), and position registers (`PR[1]`–`PR[2]`).

## Unity Driver

`FanucCRXDriver.cs` (in `Shared/NewArchitecture/Drivers/`) supports three connection modes:

- **FTP** — Legacy read-only polling of `curpos.dg` (~3Hz)
- **JStream** — Lightweight TCP stream, joints only (~20Hz)
- **TruComm** — Full bidirectional: dual TCP sockets for state streaming + commands

Set `connectionMode` to `TruComm` for production use.

## Controller Setup

On the Teach Pendant, configure two SM server tags:

1. **S3:** Protocol=SM, Port=59002, Startup=START
2. **S4:** Protocol=SM, Port=59003, Startup=START

Then run **TRUSTART** from the program list. It launches everything.

## Uploading to the Controller

`Karel/upload.sh` uploads all compiled programs to the controller via FTP:

```bash
cd Features/FANUC-CRX/Karel
./upload.sh              # default IP: 192.168.12.183
./upload.sh 192.168.1.50 # custom IP
```

> **Windows:** Run from WSL/WSL2. Requires mirrored networking (`networkingMode=mirrored` in `%USERPROFILE%\.wslconfig`).

Abort running programs on the TP before uploading `.pc` files, or the FTP write will fail.
