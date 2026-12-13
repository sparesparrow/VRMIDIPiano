class_name UdpMidi
extends Node
## UDP transport to the ESP32-S3 bridge (port of UdpMIDI.cs / XRUdpTransport.cs).

signal frame_sent(frame: PackedByteArray)

var target_ip := "192.168.4.1"
var target_port := 5004
var enabled := true
var frames_sent := 0
var frames_failed := 0

var _peer := PacketPeerUDP.new()
var _open := false


func open() -> bool:
	close()
	var err := _peer.set_dest_address(target_ip, target_port)
	_open = err == OK
	if not _open:
		push_warning("UDP MIDI open failed: %s:%d (%s)" % [target_ip, target_port, error_string(err)])
	return _open


func close() -> void:
	if _open:
		_peer.close()
	_open = false


func send_frame(frame: PackedByteArray) -> bool:
	if not enabled or not XRProtocol.is_valid_frame(frame):
		return false
	if not _open and not open():
		frames_failed += 1
		return false
	var err := _peer.put_packet(frame)
	if err != OK:
		frames_failed += 1
		close()
		return false
	frames_sent += 1
	frame_sent.emit(frame)
	return true


func send_note_on(note: int, velocity: int) -> bool:
	return send_frame(XRProtocol.encode_note_on(note, velocity))


func send_note_off(note: int) -> bool:
	return send_frame(XRProtocol.encode_note_off(note))


func send_key_color(note: int, color: Color) -> bool:
	return send_frame(XRProtocol.encode_key_color(note, color))


func send_cc(controller: int, value: int) -> bool:
	return send_frame(XRProtocol.encode_control_change(controller, value))


func _exit_tree() -> void:
	close()
