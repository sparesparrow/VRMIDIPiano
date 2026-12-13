class_name Piano
extends Node3D
## Builds the 88-key A0..C8 keyboard (port of PianoKeyboardBuilder.cs) and routes key events.

signal note_on(note: int, velocity: int)
signal note_off(note: int)
signal color_assigned(note: int, color: Color)

const WHITE_SPACING := 0.045
const WHITE_SIZE := Vector3(0.042, 0.022, 0.15)
const BLACK_SIZE := Vector3(0.026, 0.024, 0.095)
const BLACK_Y := 0.018
const BLACK_Z := -0.03
const WHITE_BASE := Color(0.95, 0.95, 0.93)
const BLACK_BASE := Color(0.07, 0.08, 0.08)

var color_mode := false
var paint_color := Color(0.0, 0.84, 1.0)
var keys := {}  # note -> PianoKey
var width := 0.0


func build(saved_colors: Dictionary) -> void:
	for c in get_children():
		c.queue_free()
	keys.clear()
	var white_count := 0
	for n in range(XRProtocol.LOWEST_NOTE, XRProtocol.HIGHEST_NOTE + 1):
		if not XRProtocol.is_black_key(n):
			white_count += 1
	width = white_count * WHITE_SPACING
	var x0 := -width * 0.5 + WHITE_SPACING * 0.5
	var white_index := 0
	for n in range(XRProtocol.LOWEST_NOTE, XRProtocol.HIGHEST_NOTE + 1):
		var key := PianoKey.new()
		var is_black := XRProtocol.is_black_key(n)
		if is_black:
			key.position = Vector3(x0 + (white_index - 0.5) * WHITE_SPACING, BLACK_Y, BLACK_Z)
		else:
			key.position = Vector3(x0 + white_index * WHITE_SPACING, 0.0, 0.0)
			white_index += 1
		add_child(key)
		var base := BLACK_BASE if is_black else WHITE_BASE
		if saved_colors.has(str(n)):
			base = saved_colors[str(n)]
		key.setup(n, BLACK_SIZE if is_black else WHITE_SIZE, base)
		key.pressed.connect(_on_key_pressed)
		key.released.connect(_on_key_released)
		keys[n] = key
		if n % 12 == 0:
			var lbl := Label3D.new()
			lbl.text = XRProtocol.note_name(n)
			lbl.font_size = 22
			lbl.pixel_size = 0.0006
			lbl.modulate = Color(0.33, 0.39, 0.37)
			lbl.rotation_degrees = Vector3(-90, 0, 0)
			lbl.position = key.position + Vector3(0, 0.0125, 0.06)
			add_child(lbl)
	# Body / key bed behind the keys
	var bed := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(width + 0.06, 0.05, 0.08)
	bed.mesh = bm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.0, 0.27, 0.235)
	mat.roughness = 0.4
	bed.material_override = mat
	bed.position = Vector3(0, 0.01, -0.115)
	add_child(bed)


func key_for(note: int) -> PianoKey:
	return keys.get(note)


func reset_colors() -> void:
	for n in keys:
		var k: PianoKey = keys[n]
		k.set_assigned_color(BLACK_BASE if k.black else WHITE_BASE)


func saved_colors() -> Dictionary:
	var out := {}
	for n in keys:
		var k: PianoKey = keys[n]
		var base := BLACK_BASE if k.black else WHITE_BASE
		if not k.assigned_color.is_equal_approx(base):
			out[str(n)] = k.assigned_color
	return out


func _on_key_pressed(key: PianoKey, velocity: int) -> void:
	if color_mode:
		key.set_assigned_color(paint_color)
		color_assigned.emit(key.note, paint_color)
		return
	note_on.emit(key.note, clampi(velocity, 1, 127))


func _on_key_released(key: PianoKey) -> void:
	if color_mode:
		return
	note_off.emit(key.note)
