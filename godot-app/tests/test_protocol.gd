extends SceneTree
## Run: godot --headless -s tests/test_protocol.gd  (mirrors tests/test_midi_protocol.py)

func _init() -> void:
	var fails := 0
	var cases := [
		[XRProtocol.encode_note_on(60, 100), [0xA5, 60, 100, 0x90, 0x5A]],
		[XRProtocol.encode_note_on(60, 0), [0xA5, 60, 1, 0x90, 0x5A]],
		[XRProtocol.encode_note_off(108), [0xA5, 108, 0, 0x80, 0x5A]],
		[XRProtocol.encode_control_change(64, 200), [0xA5, 64, 127, 0xB0, 0x5A]],
		[XRProtocol.encode_note_on(-5, 64), [0xA5, 0, 64, 0x90, 0x5A]],
		[XRProtocol.encode_key_color(21, Color8(255, 0, 255)), [0xA5, 21, 0x71, 0xC1, 0x5A]],
		[XRProtocol.encode_key_color(21, Color8(0, 255, 0)), [0xA5, 21, 0x0E, 0xC1, 0x5A]],
	]
	for c in cases:
		var got: PackedByteArray = c[0]
		var want := PackedByteArray(c[1])
		if got != want:
			fails += 1
			printerr("FAIL got=%s want=%s" % [got, want])
	if XRProtocol.unpack_rgb332(0x7F) != Color8(255, 255, 255):
		fails += 1; printerr("FAIL unpack white")
	if not XRProtocol.is_valid_frame(XRProtocol.encode_note_on(1, 1)):
		fails += 1; printerr("FAIL valid frame")
	if XRProtocol.is_valid_frame(PackedByteArray([0xA5, 1, 1, 0x12, 0x5A])):
		fails += 1; printerr("FAIL invalid command accepted")
	var black := 0
	for n in range(21, 109):
		if XRProtocol.is_black_key(n): black += 1
	if black != 36:
		fails += 1; printerr("FAIL black keys %d" % black)
	print("protocol tests: %d failures" % fails)
	quit(1 if fails else 0)
