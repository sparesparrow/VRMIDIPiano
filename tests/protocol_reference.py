from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "packages" / "xr-hardware-bridge" / "python"))

from xr_hardware_bridge import (  # noqa: E402
    COMMAND_CONTROL_CHANGE as CONTROL_CHANGE,
    COMMAND_KEY_COLOR as KEY_COLOR,
    COMMAND_NOTE_OFF as NOTE_OFF,
    COMMAND_NOTE_ON as NOTE_ON,
    END_BYTE,
    FRAME_LENGTH,
    START_BYTE,
    encode_control_change,
    encode_key_color,
    encode_note_off,
    encode_note_on,
    parse_stream,
    pack_rgb332,
    unpack_rgb332,
)


def encode_frame(data1: int, data2: int, command: int) -> bytes:
    if command == NOTE_ON:
        return encode_note_on(data1, data2)
    if command == NOTE_OFF:
        return encode_note_off(data1)
    if command == CONTROL_CHANGE:
        return encode_control_change(data1, data2)
    if command == KEY_COLOR:
        return bytes([START_BYTE, max(0, min(127, data1)), max(0, min(127, data2)), KEY_COLOR, END_BYTE])
    raise ValueError(f"Unsupported command: {command}")