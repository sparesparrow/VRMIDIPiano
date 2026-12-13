class_name PianoKey
extends StaticBody3D
## One key: hover/press visuals, persisted colour, press travel.

signal pressed(key: PianoKey, velocity: int)
signal released(key: PianoKey)

const PRESS_DEPTH := 0.008

var note := 60
var black := false
var assigned_color := Color.WHITE
var is_pressed := false
var _hovered := 0
var _mesh: MeshInstance3D
var _mat: StandardMaterial3D
var _rest_y := 0.0
var _press_count := 0


func setup(p_note: int, size: Vector3, base_color: Color) -> void:
	note = p_note
	black = XRProtocol.is_black_key(note)
	assigned_color = base_color
	name = "Key_%d" % note
	var box := BoxMesh.new()
	box.size = size
	_mat = StandardMaterial3D.new()
	_mat.roughness = 0.35 if black else 0.55
	_mat.metallic_specular = 0.6
	_mesh = MeshInstance3D.new()
	_mesh.mesh = box
	_mesh.material_override = _mat
	add_child(_mesh)
	var shape := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = size
	shape.shape = bs
	add_child(shape)
	_rest_y = position.y
	_refresh()


func set_assigned_color(c: Color) -> void:
	assigned_color = c
	_refresh()


# Pointer protocol -------------------------------------------------------
func ray_hover(on: bool) -> void:
	_hovered = maxi(0, _hovered + (1 if on else -1))
	_refresh()


func ray_press(velocity: int) -> void:
	_press_count += 1
	if _press_count == 1:
		is_pressed = true
		position.y = _rest_y - PRESS_DEPTH
		_refresh()
		pressed.emit(self, velocity)


func ray_release() -> void:
	if _press_count == 0:
		return
	_press_count -= 1
	if _press_count == 0:
		is_pressed = false
		position.y = _rest_y
		_refresh()
		released.emit(self)


## Visual-only press used by loop playback so the keyboard shows what plays.
func show_playing(on: bool) -> void:
	if _press_count > 0:
		return
	position.y = _rest_y - (PRESS_DEPTH if on else 0.0)
	_mat.emission_enabled = on
	if on:
		_mat.emission = assigned_color.lerp(Color(0.56, 0.89, 0.78), 0.5)
		_mat.emission_energy_multiplier = 0.6


func _refresh() -> void:
	if _mat == null:
		return
	var c := assigned_color
	if is_pressed:
		c = c.lerp(Color(0.56, 0.89, 0.78), 0.55)
	elif _hovered > 0:
		c = c.lerp(Color(0.9, 0.96, 0.78), 0.35) if black else c.darkened(0.12)
	_mat.albedo_color = c
	_mat.emission_enabled = is_pressed or _hovered > 0
	_mat.emission = c
	_mat.emission_energy_multiplier = 0.45 if is_pressed else 0.12
