# Galaxy Buds3 transport

This is an independent, minimal implementation of Samsung's reverse-engineered SPP wire format, limited to Galaxy Buds3 (SM-R530). It does not include firmware, reset, diagnostics, tracking or account commands. No upstream application code is vendored.

Protocol research references (consulted 2026-11-11):

- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Model/Specifications/Buds3DeviceSpec.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Model/Constants.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Message/SppMessage.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Message/Decoder/StatusUpdateDecoder.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Message/Decoder/ExtendedStatusUpdateDecoder.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Message/Encoder/ManagerInfoEncoder.cs
- https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Utils/Crc16.cs
- https://learn.microsoft.com/en-us/windows/uwp/devices-sensors/send-or-receive-files-with-rfcomm

Service UUID: `2e73a4ad-332d-41fc-90e2-16bef06523f2`.
Frame: `FD size-low size-high|flags id payload crc-low crc-high DD`.
Size includes ID and CRC, not delimiters/header. The size field has ten bits. CRC-16/XMODEM: polynomial 0x1021, initial 0, calculated over ID + payload. Response bit: 0x1000; fragment bit: 0x2000 (ignored by this client).

Bits 14–15 in received Buds3 headers vary between packets and must not cause a frame to be rejected. Actual ANC replies captured from the user's Buds3: `FD05904278011CE2DD` (on) and `FD05D04278003DF2DD` (off). Their headers are 0x9005 and 0xD005; both lengths are 5. The former 0xCC00 invalid-header mask incorrectly rejected these packets before ACK decoding. The parser now tolerates these high bits while retaining length, CRC and end-marker validation.

Read messages:

| ID | Fields (zero-based payload offsets) |
|---|---|
| 0x60 | Battery L=1, R=2, case=6 |
| 0x61 | Battery L=2, R=3, case=7; noise mode=12 |
| 0x77 | Noise mode=0 |
| 0x51 | Command ID=0, result=1 (zero means success) |
| 0x42 | Universal acknowledgement: command ID=0, applied value=1; for command 0x78, value 0=off, 1=ANC |

Universal ANC acknowledgement is a state report: `[0x78, 0x01]` confirms ANC **on**, not a failure result. Both the stored state and a pending command are updated from it. Other command acknowledgements, truncated payloads and unknown modes cannot confirm ANC. Reference: https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsClient/Message/Decoder/AcknowledgementDecoder.cs

Write messages: initial status response, 0x88 manager info `[1,2,34]`, 0x78 noise mode `[0]` (off) or `[1]` (ANC). The UI does not assume success until the device reports matching state or a successful command response. A five-second timeout leaves the prior state unchanged.

Values above 100 are unavailable, not percentages. Unknown case data is not retained as fresh. Missing or unsupported ANC mode disables controls. An unavailable device never receives commands. Data is pushed by the earbuds; timestamps show when battery data last arrived, not a fabricated polling time.

Charging flags for Buds3 are read from payload offset 7 in short status (0x60) and offset 42 in extended status (0x61). Masks are 0x10 for the left earbud, 0x04 for the right earbud and 0x01 for the case. Missing flag bytes clear the charging values to unknown. Disconnected devices never show an active charging badge. Reference decoders are StatusUpdateDecoder.cs and ExtendedStatusUpdateDecoder.cs linked above. These offsets are covered by synthetic packet tests; physical charging transitions still require validation.

Hardware validation still required: physical Buds3 firmware revisions, case-open/closed transitions, charging, one-bud operation, control-channel arbitration with Galaxy Wearable, suspend/resume and Bluetooth-adapter changes.
