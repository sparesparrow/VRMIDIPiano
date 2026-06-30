from protocol_reference import (
    CONTROL_CHANGE,
    KEY_COLOR,
    NOTE_OFF,
    NOTE_ON,
    encode_frame,
    encode_key_color,
    pack_rgb332,
    parse_stream,
    unpack_rgb332,
)


def test_encode_note_on_frame() -> None:
    assert encode_frame(60, 100, NOTE_ON) == bytes([0xA5, 60, 100, 0x90, 0x5A])


def test_encode_clamps_to_seven_bit_values() -> None:
    assert encode_frame(200, -10, NOTE_ON) == bytes([0xA5, 127, 1, 0x90, 0x5A])


def test_parse_stream_recovers_after_noise() -> None:
    payload = b"noise" + encode_frame(64, 127, NOTE_ON) + b"x" + encode_frame(64, 0, NOTE_OFF)
    assert parse_stream(payload) == [(64, 127, NOTE_ON), (64, 0, NOTE_OFF)]


def test_parse_rejects_unknown_command() -> None:
    payload = bytes([0xA5, 60, 1, 0x01, 0x5A]) + encode_frame(7, 99, CONTROL_CHANGE)
    assert parse_stream(payload) == [(7, 99, CONTROL_CHANGE)]


def test_encode_key_color_frame() -> None:
    frame = encode_key_color(60, 127, 0, 127)
    assert frame == bytes([0xA5, 60, pack_rgb332(127, 0, 127), KEY_COLOR, 0x5A])
    assert parse_stream(frame) == [(60, pack_rgb332(127, 0, 127), KEY_COLOR)]


def test_rgb332_roundtrip_bounds() -> None:
    packed = pack_rgb332(127, 64, 0)
    red, green, blue = unpack_rgb332(packed)
    assert 0 <= packed <= 127
    assert red > 0
    assert green > 0
    assert blue == 0