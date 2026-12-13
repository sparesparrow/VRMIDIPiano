class_name XRProtocol
extends RefCounted
## Godot port of XRHardwareBridge.XRMidiProtocol. Byte-for-byte identical frames.

const START_BYTE := 0xA5
const END_BYTE := 0x5A
const NOTE_OFF := 0x80
const NOTE_ON := 0x90
const CONTROL_CHANGE := 0xB0
const KEY_COLOR := 0xC1
const FRAME_LENGTH := 5
const LOWEST_NOTE := 21
const HIGHEST_NOTE := 108


static func clamp7(v: int) -> int:
	return clampi(v, 0, 127)


static func is_supported(command: int) -> bool:
	return command == NOTE_ON or command == NOTE_OFF or command == CONTROL_CHANGE or command == KEY_COLOR


static func encode_frame(data1: int, data2: int, command: int) -> PackedByteArray:
	assert(is_supported(command), "Unsupported XR bridge command")
	return PackedByteArray([START_BYTE, clamp7(data1), clamp7(data2), command, END_BYTE])


static func encode_note_on(note: int, velocity: int) -> PackedByteArray:
	return encode_frame(note, maxi(1, velocity), NOTE_ON)


static func encode_note_off(note: int) -> PackedByteArray:
	return encode_frame(note, 0, NOTE_OFF)


static func encode_control_change(controller: int, value: int) -> PackedByteArray:
	return encode_frame(controller, value, CONTROL_CHANGE)


static func encode_key_color(note: int, color: Color) -> PackedByteArray:
	return encode_frame(note, pack_rgb332(color), KEY_COLOR)


static func is_valid_frame(frame: PackedByteArray) -> bool:
	return frame.size() == FRAME_LENGTH and frame[0] == START_BYTE \
		and frame[FRAME_LENGTH - 1] == END_BYTE and is_supported(frame[3])


static func pack_rgb332(color: Color) -> int:
	var r := (color.r8 >> 5) & 0x07
	var g := (color.g8 >> 5) & 0x07
	var b := 1 if color.b8 >= 128 else 0
	return (r << 4) | (g << 1) | b


static func unpack_rgb332(packed: int) -> Color:
	var r := (((packed >> 4) & 0x07) * 255) / 7
	var g := (((packed >> 1) & 0x07) * 255) / 7
	var b := 255 if (packed & 0x01) != 0 else 0
	return Color8(r, g, b)


static func is_black_key(note: int) -> bool:
	var pc := note % 12
	return pc == 1 or pc == 3 or pc == 6 or pc == 8 or pc == 10


static func note_name(note: int) -> String:
	var names := ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]
	return "%s%d" % [names[note % 12], (note / 12) - 1]
