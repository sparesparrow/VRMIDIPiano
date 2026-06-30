from __future__ import annotations

START_BYTE = 0xA5
END_BYTE = 0x5A
COMMAND_NOTE_OFF = 0x80
COMMAND_NOTE_ON = 0x90
COMMAND_CONTROL_CHANGE = 0xB0
COMMAND_KEY_COLOR = 0xC1
FRAME_LENGTH = 5

SUPPORTED_COMMANDS = {
    COMMAND_NOTE_OFF,
    COMMAND_NOTE_ON,
    COMMAND_CONTROL_CHANGE,
    COMMAND_KEY_COLOR,
}


def clamp_7bit(value: int) -> int:
    return max(0, min(127, int(value)))


def encode_frame(data1: int, data2: int, command: int) -> bytes:
    if command not in SUPPORTED_COMMANDS:
        raise ValueError(f"Unsupported command: 0x{command:02X}")
    return bytes([START_BYTE, clamp_7bit(data1), clamp_7bit(data2), command, END_BYTE])


def encode_note_on(note: int, velocity: int) -> bytes:
    return encode_frame(note, max(1, velocity), COMMAND_NOTE_ON)


def encode_note_off(note: int) -> bytes:
    return encode_frame(note, 0, COMMAND_NOTE_OFF)


def encode_control_change(controller: int, value: int) -> bytes:
    return encode_frame(controller, value, COMMAND_CONTROL_CHANGE)


def encode_key_color(note: int, red: int, green: int, blue: int) -> bytes:
    return encode_frame(note, pack_rgb332(red, green, blue), COMMAND_KEY_COLOR)


def pack_rgb332(red: int, green: int, blue: int) -> int:
    r = (clamp_7bit(red) >> 4) & 0x07
    g = (clamp_7bit(green) >> 4) & 0x07
    b = 1 if clamp_7bit(blue) >= 64 else 0
    return (r << 4) | (g << 1) | b


def unpack_rgb332(value: int) -> tuple[int, int, int]:
    packed = clamp_7bit(value)
    red = ((packed >> 4) & 0x07) * 255 // 7
    green = ((packed >> 1) & 0x07) * 255 // 7
    blue = 255 if (packed & 0x01) else 0
    return red, green, blue


def parse_stream(payload: bytes) -> list[tuple[int, int, int]]:
    frames: list[tuple[int, int, int]] = []
    index = 0
    buffer = bytearray(FRAME_LENGTH)

    for byte in payload:
        if index == 0 and byte != START_BYTE:
            continue

        buffer[index] = byte
        index += 1

        if index < FRAME_LENGTH:
            continue

        index = 0
        if buffer[0] != START_BYTE or buffer[4] != END_BYTE:
            continue
        if buffer[3] not in SUPPORTED_COMMANDS:
            continue

        frames.append((buffer[1] & 0x7F, buffer[2] & 0x7F, buffer[3]))

    return frames