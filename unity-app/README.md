# Unity App

Open this folder with Unity 2021.3 LTS.

## Scene assembly

1. Create a scene with an Oculus/Meta XR camera rig.
2. Add an empty GameObject named `MidiTransports` and attach `UdpMIDI` for ESP32-S3 or `BluetoothMIDI` for classic ESP32 SPP.
3. Add an empty GameObject named `PianoController` under the right-hand controller anchor and attach `VRPianoController`.
4. Assign the controller anchor to `rayOrigin`, add a `LineRenderer`, and wire the selected MIDI transport.
5. Optional: add `MidiLoopRecorder` to the controller or a nearby manager object and assign the same `VRPianoController`.
6. Create white and black key prefabs with colliders and `PianoKey`.
7. Add `PianoKeyboardBuilder`, assign prefabs, and run `Build 88 Key Piano` from the component menu.

## Loop recorder controls

`MidiLoopRecorder` exposes public methods that can be wired to buttons, controller gestures,
or debug UI: `StartRecording`, `StartOverdub`, `StopRecording`, `ToggleRecording`,
`StartPlayback`, `StopPlayback`, `TogglePlayback`, `Clear`, and `SaveCsvToPersistentDataPath`.
It records live `VRPianoController` note events, ignores its own playback while overdubbing,
and releases any active playback notes when stopped so the DAW does not receive stuck notes.

Use Android/IL2CPP/ARM64 for Quest builds.