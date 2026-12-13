extends SceneTree
## Headless smoke test: builds the scene, plays notes, records + replays a loop, checks UDP frames.
var main
var frames := 0
var rx := PacketPeerUDP.new()
var got := 0

func _init() -> void:
	rx.bind(5004, "127.0.0.1")
	var cfg := ConfigFile.new()
	cfg.set_value("midi", "target_ip", "127.0.0.1")
	cfg.save("user://settings.cfg")
	main = load("res://main.tscn").instantiate()
	root.add_child(main)

func _process(_d: float) -> bool:
	OS.delay_msec(11)
	frames += 1
	while rx.get_available_packet_count() > 0:
		var p := rx.get_packet()
		if XRProtocol.is_valid_frame(p): got += 1
	match frames:
		5:
			main.looper.toggle_record()
			main.piano.key_for(60).ray_press(100)
		20:
			main.piano.key_for(60).ray_release()
			main.piano.key_for(64).ray_press(90)
		35:
			main.piano.key_for(64).ray_release()
			main.looper.toggle_record()
		40:
			main._on_swatch(4)
			main.piano.key_for(72).ray_press(1)
			main.piano.key_for(72).ray_release()
			main._on_panel("mode")
		900:
			print("events=%d frames_sent=%d udp_rx=%d keys=%d color72=%s" % [main.looper.event_count(), main.udp.frames_sent, got, main.piano.keys.size(), main.piano.key_for(72).assigned_color])
			print("csv=", main.looper.export_csv())
			return true
	return false
