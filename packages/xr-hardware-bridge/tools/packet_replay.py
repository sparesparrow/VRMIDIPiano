from __future__ import annotations

import argparse
import csv
import socket
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "python"
sys.path.insert(0, str(ROOT))

from xr_hardware_bridge import (  # noqa: E402
    COMMAND_CONTROL_CHANGE,
    COMMAND_KEY_COLOR,
    COMMAND_NOTE_OFF,
    COMMAND_NOTE_ON,
    encode_control_change,
    encode_key_color,
    encode_note_off,
    encode_note_on,
)


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Replay XR hardware bridge packets over UDP.")
    parser.add_argument("--host", default="192.168.4.1", help="ESP32 host/IP")
    parser.add_argument("--port", type=int, default=5004, help="ESP32 UDP port")
    parser.add_argument("--interval", type=float, default=0.08, help="Delay between generated notes")
    parser.add_argument("--sequence", default="60,64,67,72", help="Comma-separated MIDI notes")
    parser.add_argument("--velocity", type=int, default=96, help="MIDI velocity")
    parser.add_argument("--csv", type=Path, help="Replay CSV with command,note,value[,r,g,b,delay_ms]")
    return parser


def send_frame(sock: socket.socket, endpoint: tuple[str, int], frame: bytes) -> None:
    sock.sendto(frame, endpoint)
    print(frame.hex("-"))


def replay_generated(args: argparse.Namespace) -> None:
    endpoint = (args.host, args.port)
    notes = [int(item.strip()) for item in args.sequence.split(",") if item.strip()]
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        for note in notes:
            send_frame(sock, endpoint, encode_note_on(note, args.velocity))
            time.sleep(args.interval)
            send_frame(sock, endpoint, encode_note_off(note))
            time.sleep(args.interval)


def replay_csv(args: argparse.Namespace) -> None:
    endpoint = (args.host, args.port)
    with args.csv.open(newline="", encoding="utf-8") as handle, socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        reader = csv.DictReader(handle)
        for row in reader:
            command = row["command"].strip().lower()
            note = int(row.get("note") or row.get("data1") or 0)
            value = int(row.get("value") or row.get("data2") or 0)
            delay_ms = float(row.get("delay_ms") or 0)

            if command in {"note_on", "on", f"0x{COMMAND_NOTE_ON:02x}"}:
                frame = encode_note_on(note, value)
            elif command in {"note_off", "off", f"0x{COMMAND_NOTE_OFF:02x}"}:
                frame = encode_note_off(note)
            elif command in {"cc", "control_change", f"0x{COMMAND_CONTROL_CHANGE:02x}"}:
                frame = encode_control_change(note, value)
            elif command in {"key_color", "color", f"0x{COMMAND_KEY_COLOR:02x}"}:
                frame = encode_key_color(note, int(row["r"]), int(row["g"]), int(row["b"]))
            else:
                raise ValueError(f"Unsupported command in CSV: {command}")

            send_frame(sock, endpoint, frame)
            if delay_ms > 0:
                time.sleep(delay_ms / 1000.0)


def main() -> None:
    args = build_parser().parse_args()
    if args.csv:
        replay_csv(args)
    else:
        replay_generated(args)


if __name__ == "__main__":
    main()