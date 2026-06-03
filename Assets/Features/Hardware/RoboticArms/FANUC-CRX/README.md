# FANUC CRX Communication

Register-based communication with FANUC CRX controllers over TCP, plus real-time state streaming.

## Architecture

Two Karel programs run independently on the controller:

- **REG_SERVER** (S4, port 59003) — request/response server for reading/writing registers. Single-client: one TCP connection at a time. Supports R[] (integer), F[] (flags), PR[] (position), JP[] (joint position).
- **STATE_BROADCASTER** (S3, port 59002) — pushes CSV state lines at ~20Hz. Contains joint angles, TCP pose, servo status, fault code, program state, controller mode, e-stop, and speed override.

On the C# side, `FanucCRXDriver` orchestrates two plain C# clients:

- **RegServerClient** — single TCP connection to REG_SERVER, serialized via lock. Supports direct reads/writes and polling subscriptions.
- **StateBroadcasterClient** — background thread reading the state stream. Feeds joint angles and TCP pose into `ArmDevice` automatically.

Both clients share a `ConcurrentQueue<Action>` that the driver drains in `Update()` to dispatch callbacks on the main thread.

## Karel Protocol

This is the critical part. Karel's formatted `READ` with `ATR_IA` (Interactive ASCII) consumes **one full `\r\n`-terminated line per READ call**. Each field must be sent as its own line. Commas do NOT work as field separators within a single line.

Read R[2]:
```
R\r\n       <- READ sock_file(cmd_type)  STRING[1] -> "R"
R\r\n       <- READ sock_file(reg_type)  STRING[2] -> "R"
2\r\n       <- READ sock_file(idx)       INTEGER   -> 2
```
Response: `R,R, 2, 42\r\n` (comma-separated, values may be space-padded)

Write R[5] = 42:
```
W\r\n
R\r\n
5\r\n
42\r\n      <- READ sock_file(real_val)  REAL -> 42.0, then ROUND()
```
Response: `OK\r\n`

Write PR[1]:
```
W\r\n
PR\r\n
1\r\n
100.000\r\n   <- values[1] (X)
200.000\r\n   <- values[2] (Y)
300.000\r\n   <- values[3] (Z)
0.000\r\n     <- values[4] (W)
0.000\r\n     <- values[5] (P)
0.000\r\n     <- values[6] (R)
```
Response: `OK\r\n`

IK config (F/N, U/D, T/B, turns) is **not** set over the wire — KTRANS V9.40 doesn't support the `CONFIG` type. Karel's `GET_POS_REG` preserves whatever config is already on the register, so pre-set it once on the Teach Pendant.

Heartbeat: `H\r\n` -> `OK\r\n`

Error responses: `ERROR,1` (unknown command/register type), `ERROR,2` (flag index out of range 1-512), `ERROR,4` (register access failed).

`NoDelay = true` (TCP_NODELAY) is required on the socket — without it, Nagle's algorithm may coalesce small writes and Karel won't see individual lines.

## Usage

```csharp
// Direct reads/writes (blocking, thread-safe)
int val = driver.ReadRegister(1);
driver.WriteRegister(1, 42);
bool flag = driver.ReadFlag(1);
driver.WriteFlag(1, true);
float[] pos = driver.ReadPositionRegister(1);    // {X,Y,Z,W,P,R}
driver.WritePositionRegister(1, new float[] { 100, 200, 300, 0, 0, 0 });
// IK config (F/N, U/D, T/B, turns) preserved from register — pre-set on TP
float[] joints = driver.ReadJointPositionRegister(1); // {j1..j6}

// Subscriptions (callback on main thread)
var sub = driver.Subscribe(RegServerClient.RegisterType.R, 1, value =>
{
    int regValue = (int)value;
}, intervalMs: 100);
sub.Dispose(); // stop

// State broadcaster (auto-feeds Arm, also available as snapshot)
var state = driver.LatestState;
// state.JointAngles, state.TcpPosition, state.TcpRotation,
// state.ServoOn, state.FaultCode, state.EStopActive, etc.
```

Subscription callbacks receive `object`: cast to `int` for R, `bool` for F, `float[]` for PR/JP. The polling thread is only started when the first subscription is created.

## Controller Setup

Configure two SM server tags on the Teach Pendant:

- S3: Protocol=SM, Port=59002
- S4: Protocol=SM, Port=59003

Start REG_SERVER and STATE_BROADCASTER independently from the program list. The Karel programs set the port via `SET_VAR` on startup, but the S3/S4 tags must exist.

## Uploading

```bash
cd Features/FANUC-CRX/Karel
./upload.sh              # default IP: 192.168.12.183
./upload.sh 192.168.1.50 # custom IP
```

Abort running programs on the TP before uploading `.pc` files, or the FTP write will fail. If on windows, run from WSL, but it requires mirrored networking (`networkingMode=mirrored` in `%USERPROFILE%\.wslconfig`).
