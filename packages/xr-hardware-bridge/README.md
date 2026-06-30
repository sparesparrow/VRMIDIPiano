# XR Hardware Bridge

Shared protocol, tooling, and engine adapters for Quest-to-hardware event streams.

The first consumer is `VRMIDIPiano`, but the package is intentionally generic enough for:

- Unity Quest apps
- Unreal Quest apps via a future UDP plugin
- ESP32 USB-MIDI / LED / display bridges
- Offline packet replay and latency testing

## Protocol modes

- **Fast MIDI frame**: fixed 5-byte frame for low-latency MIDI and small hardware events.
- **Extended event frame**: planned variable-length frame for telemetry, OSC-like messages, richer LED data, and cross-engine events.

See `protocols/` for wire details.