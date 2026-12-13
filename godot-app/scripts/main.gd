extends Node3D
## VR MIDI Piano (Godot/OpenXR). Builds the scene in code so the project stays diff-friendly.
## Settings live in user://settings.cfg (adb push to change the ESP32 IP without rebuilding).

const SETTINGS_PATH := "user://settings.cfg"
const PALETTE := [
	Color(0.0, 0.84, 1.0), Color(0.56, 0.89, 0.78), Color(0.9, 0.96, 0.78), Color(0.77, 0.58, 0.23),
	Color(1.0, 0.435, 0.35), Color(0.95, 0.04, 0.29), Color(0.61, 0.79, 1.0), Color(0.95, 0.95, 0.93),
]

var xr_interface: OpenXRInterface
var xr_active := false
var cfg := ConfigFile.new()

var origin: XROrigin3D
var piano: Piano
var udp: UdpMidi
var synth: PianoSynth
var looper: MidiLooper
var viz: ResonantVisualizer
var status: Label3D
var btn := {}
var swatches: Array = []


func _ready() -> void:
	_load_settings()
	_init_xr()
	_build_world()
	_build_rig()
	_build_instrument()
	_build_panel()
	_refresh_panel()
	print("VRMIDI ready xr=%s target=%s:%d" % [xr_active, udp.target_ip, udp.target_port])


# XR --------------------------------------------------------------------
func _init_xr() -> void:
	xr_interface = XRServer.find_interface("OpenXR") as OpenXRInterface
	if xr_interface and xr_interface.is_initialized():
		xr_active = true
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
		get_viewport().use_xr = true
		xr_interface.session_begun.connect(_on_session_begun)
	else:
		push_warning("OpenXR not initialised; running desktop fallback")


func _on_session_begun() -> void:
	var rates: Array = xr_interface.get_available_display_refresh_rates()
	var best := 0.0
	for r in rates:
		if r <= 90.5 and r > best:
			best = r
	if best > 0.0:
		xr_interface.display_refresh_rate = best
		Engine.physics_ticks_per_second = int(round(best))
	print("VRMIDI session rate=%s available=%s" % [xr_interface.display_refresh_rate, rates])


# Scene -----------------------------------------------------------------
func _build_world() -> void:
	var env := Environment.new()
	var sky := Sky.new()
	var sm := ProceduralSkyMaterial.new()
	sm.sky_top_color = Color(0.0, 0.16, 0.14)
	sm.sky_horizon_color = Color(0.0, 0.27, 0.235)
	sm.ground_bottom_color = Color(0.02, 0.05, 0.045)
	sm.ground_horizon_color = Color(0.0, 0.2, 0.17)
	sky.sky_material = sm
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.9
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-55, 30, 0)
	sun.light_energy = 1.1
	add_child(sun)
	var floor_mi := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 4.0
	cyl.bottom_radius = 4.0
	cyl.height = 0.02
	cyl.radial_segments = 64
	floor_mi.mesh = cyl
	var fm := StandardMaterial3D.new()
	fm.albedo_color = Color(0.03, 0.1, 0.09)
	fm.roughness = 0.9
	floor_mi.material_override = fm
	floor_mi.position.y = -0.01
	add_child(floor_mi)
	# grid of faint rings on the floor for spatial reference
	for i in range(1, 5):
		var ring := MeshInstance3D.new()
		var tm := TorusMesh.new()
		tm.inner_radius = i * 0.8 - 0.006
		tm.outer_radius = i * 0.8
		tm.rings = 96
		tm.ring_segments = 3
		ring.mesh = tm
		var rm := StandardMaterial3D.new()
		rm.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		rm.albedo_color = Color(0.56, 0.89, 0.78, 0.25)
		rm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		ring.material_override = rm
		ring.scale = Vector3(1, 0.1, 1)
		add_child(ring)


func _build_rig() -> void:
	origin = XROrigin3D.new()
	add_child(origin)
	var cam := XRCamera3D.new()
	cam.position = Vector3(0, 1.55, 0.35)
	cam.near = 0.02
	origin.add_child(cam)
	if xr_active:
		for hand in ["left_hand", "right_hand"]:
			var ctrl := XRController3D.new()
			ctrl.tracker = hand
			ctrl.pose = "aim"
			origin.add_child(ctrl)
			var tip := MeshInstance3D.new()
			var cm := CapsuleMesh.new()
			cm.radius = 0.012
			cm.height = 0.09
			tip.mesh = cm
			tip.rotation_degrees = Vector3(90, 0, 0)
			tip.position = Vector3(0, 0, 0.03)
			var tmat := StandardMaterial3D.new()
			tmat.albedo_color = Color(0.9, 0.96, 0.78) if hand == "right_hand" else Color(0.56, 0.89, 0.78)
			tip.material_override = tmat
			ctrl.add_child(tip)
			var p := RayPointer.new()
			p.controller = ctrl
			ctrl.add_child(p)
			ctrl.button_pressed.connect(_on_controller_button.bind(hand))
	else:
		cam.current = true
		cam.position = Vector3(0, 1.35, 0.7)
		cam.rotation_degrees = Vector3(-24, 0, 0)
		var p := RayPointer.new()
		p.camera = cam
		add_child(p)


func _build_instrument() -> void:
	udp = UdpMidi.new()
	udp.target_ip = cfg.get_value("midi", "target_ip", "192.168.4.1")
	udp.target_port = cfg.get_value("midi", "target_port", 5004)
	udp.enabled = cfg.get_value("midi", "udp_enabled", true)
	add_child(udp)
	udp.open()
	synth = PianoSynth.new()
	synth.enabled = cfg.get_value("audio", "synth_enabled", true)
	add_child(synth)
	looper = MidiLooper.new()
	looper.bpm = cfg.get_value("loop", "bpm", 120.0)
	add_child(looper)
	looper.play_note_on.connect(_on_loop_note_on)
	looper.play_note_off.connect(_on_loop_note_off)
	looper.state_changed.connect(_refresh_panel)

	piano = Piano.new()
	piano.position = Vector3(0, 0.86, -0.12)
	piano.rotation_degrees = Vector3(8, 0, 0)
	add_child(piano)
	piano.build(cfg.get_value("keys", "colors", {}))
	piano.note_on.connect(_on_note_on)
	piano.note_off.connect(_on_note_off)
	piano.color_assigned.connect(_on_color_assigned)

	viz = ResonantVisualizer.new()
	viz.span = piano.width
	viz.position = Vector3(0, 1.25, -0.75)
	add_child(viz)


func _build_panel() -> void:
	var panel := Node3D.new()
	panel.position = Vector3(0, 1.12, -0.42)
	panel.rotation_degrees = Vector3(-18, 0, 0)
	add_child(panel)
	var back := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(1.02, 0.24, 0.008)
	back.mesh = bm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.02, 0.08, 0.07)
	back.material_override = mat
	back.position.z = -0.01
	panel.add_child(back)

	var specs := [
		["mode", "Play", Vector3(-0.42, 0.06, 0)],
		["rec", "Rec", Vector3(-0.3, 0.06, 0)],
		["play", "Loop", Vector3(-0.18, 0.06, 0)],
		["clear", "Clear", Vector3(-0.06, 0.06, 0)],
		["bpm_dn", "BPM -", Vector3(0.06, 0.06, 0)],
		["bpm_up", "BPM +", Vector3(0.18, 0.06, 0)],
		["synth", "Synth", Vector3(0.3, 0.06, 0)],
		["udp", "MIDI out", Vector3(0.42, 0.06, 0)],
		["reset", "Reset colours", Vector3(0.36, -0.05, 0)],
	]
	for s in specs:
		var b := Button3D.new()
		b.position = s[2]
		panel.add_child(b)
		b.setup(s[1], Vector2(0.16, 0.06) if s[0] == "reset" else Vector2(0.1, 0.06))
		b.activated.connect(_on_panel.bind(s[0]))
		btn[s[0]] = b
	for i in PALETTE.size():
		var sw := Button3D.new()
		sw.position = Vector3(-0.44 + i * 0.062, -0.05, 0)
		panel.add_child(sw)
		sw.setup("", Vector2(0.05, 0.05), PALETTE[i])
		sw.activated.connect(_on_swatch.bind(i))
		swatches.append(sw)
	status = Label3D.new()
	status.font_size = 28
	status.pixel_size = 0.0005
	status.modulate = Color(0.9, 0.96, 0.78)
	status.horizontal_alignment = HORIZONTAL_ALIGNMENT_LEFT
	status.position = Vector3(0.06, -0.05, 0.002)
	status.width = 400
	panel.add_child(status)


func _refresh_panel() -> void:
	if btn.is_empty():
		return
	btn.mode.set_text("Colour" if piano.color_mode else "Play")
	btn.mode.set_active(piano.color_mode)
	btn.rec.set_active(looper.recording)
	btn.play.set_active(looper.playing)
	btn.synth.set_active(synth.enabled)
	btn.udp.set_active(udp.enabled)
	for i in swatches.size():
		swatches[i].set_active(piano.color_mode and PALETTE[i] == piano.paint_color)
	_update_status()


func _update_status() -> void:
	if status == null:
		return
	status.text = "%s:%d  sent %d  fail %d\n%d BPM  %d events%s" % [
		udp.target_ip, udp.target_port, udp.frames_sent, udp.frames_failed,
		int(looper.bpm), looper.event_count(), "  REC" if looper.recording else ""]


var _status_t := 0.0
func _process(delta: float) -> void:
	_status_t += delta
	if _status_t > 0.5:
		_status_t = 0.0
		_update_status()


# Events ----------------------------------------------------------------
func _on_note_on(note: int, velocity: int) -> void:
	udp.send_note_on(note, velocity)
	synth.note_on(note, velocity)
	viz.trigger_note_on(note, velocity)
	looper.capture_note_on(note, velocity)


func _on_note_off(note: int) -> void:
	udp.send_note_off(note)
	synth.note_off(note)
	looper.capture_note_off(note)


func _on_loop_note_on(note: int, velocity: int) -> void:
	udp.send_note_on(note, velocity)
	synth.note_on(note, velocity)
	viz.trigger_note_on(note, velocity)
	var k := piano.key_for(note)
	if k:
		k.show_playing(true)


func _on_loop_note_off(note: int) -> void:
	udp.send_note_off(note)
	synth.note_off(note)
	var k := piano.key_for(note)
	if k:
		k.show_playing(false)


func _on_color_assigned(note: int, color: Color) -> void:
	udp.send_key_color(note, color)
	_save_settings()


func _on_swatch(i: int) -> void:
	piano.paint_color = PALETTE[i]
	piano.color_mode = true
	_refresh_panel()


func _on_panel(id: String) -> void:
	match id:
		"mode":
			piano.color_mode = not piano.color_mode
		"rec":
			looper.toggle_record()
		"play":
			looper.toggle_play()
			if not looper.playing:
				print("VRMIDI trace: ", looper.export_csv())
		"clear":
			looper.clear()
		"bpm_dn":
			looper.set_bpm(looper.bpm - 5)
		"bpm_up":
			looper.set_bpm(looper.bpm + 5)
		"synth":
			synth.enabled = not synth.enabled
			if not synth.enabled:
				synth.all_off()
		"udp":
			udp.enabled = not udp.enabled
		"reset":
			piano.reset_colors()
			for n in piano.keys:
				udp.send_key_color(n, piano.key_for(n).assigned_color)
	_save_settings()
	_refresh_panel()


func _on_controller_button(button: String, hand: String) -> void:
	# A/X toggles colour mode, B/Y toggles loop record: quick access without the panel.
	if button == "ax_button":
		_on_panel("mode")
	elif button == "by_button":
		_on_panel("rec")
	elif button == "menu_button" and hand == "left_hand":
		_on_panel("play")


# Settings --------------------------------------------------------------
func _load_settings() -> void:
	cfg.load(SETTINGS_PATH)


func _save_settings() -> void:
	cfg.set_value("midi", "target_ip", udp.target_ip)
	cfg.set_value("midi", "target_port", udp.target_port)
	cfg.set_value("midi", "udp_enabled", udp.enabled)
	cfg.set_value("audio", "synth_enabled", synth.enabled)
	cfg.set_value("loop", "bpm", looper.bpm)
	cfg.set_value("keys", "colors", piano.saved_colors())
	cfg.save(SETTINGS_PATH)
