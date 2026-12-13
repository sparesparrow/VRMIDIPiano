class_name ResonantVisualizer
extends Node3D
## Port of ResonantPianoVisualizer.cs: pooled cymatics wavefronts per note-on.
## Adds a second ring and a Chladni-style petal count from pitch class.

const POOL := 24
const LIFETIME := 1.8
const BASE_SCALE := 0.12
const SCALE_PER_VEL := 0.006

var span := 2.4  # keyboard width in metres, set by main

var _items: Array = []
var _next := 0
var _grad := Gradient.new()


func _ready() -> void:
	_grad.offsets = PackedFloat32Array([0.0, 0.5, 1.0])
	_grad.colors = PackedColorArray([Color(0.0, 0.84, 1.0), Color(0.77, 0.58, 0.23), Color(0.95, 0.04, 0.29)])
	for i in POOL:
		var root := Node3D.new()
		root.visible = false
		add_child(root)
		var rings: Array = []
		for r in 2:
			var tm := TorusMesh.new()
			tm.inner_radius = 0.92 if r == 0 else 0.6
			tm.outer_radius = 1.0 if r == 0 else 0.66
			tm.rings = 48
			tm.ring_segments = 6
			var mat := StandardMaterial3D.new()
			mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
			mat.cull_mode = BaseMaterial3D.CULL_DISABLED
			var mi := MeshInstance3D.new()
			mi.mesh = tm
			mi.material_override = mat
			mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			root.add_child(mi)
			rings.append(mi)
		_items.append({"root": root, "rings": rings, "age": 0.0, "start": 0.1, "color": Color.WHITE, "spin": 0.0})


func trigger_note_on(note: int, velocity: int) -> void:
	var it: Dictionary = _items[_next]
	_next = (_next + 1) % POOL
	var t := inverse_lerp(XRProtocol.LOWEST_NOTE, XRProtocol.HIGHEST_NOTE, note)
	it.age = 0.0
	it.start = BASE_SCALE + clampi(velocity, 1, 127) * SCALE_PER_VEL * 0.25
	it.color = _grad.sample(t)
	it.spin = (2 + note % 12) * 0.35
	var root: Node3D = it.root
	root.position = Vector3(lerpf(-span * 0.5, span * 0.5, t), 0.0, 0.0)
	root.rotation = Vector3(PI * 0.5, 0, 0)
	root.visible = true
	_apply(it, 0.0)


func trigger_note_off(_note: int) -> void:
	pass


func _process(delta: float) -> void:
	for it in _items:
		var root: Node3D = it.root
		if not root.visible:
			continue
		it.age += delta
		var t: float = clampf(it.age / LIFETIME, 0.0, 1.0)
		_apply(it, t)
		if t >= 1.0:
			root.visible = false


func _apply(it: Dictionary, t: float) -> void:
	var s: float = lerpf(it.start, it.start * 4.0, t)
	var root: Node3D = it.root
	root.scale = Vector3(s, s * 0.15, s)
	root.rotate_object_local(Vector3.UP, it.spin * 0.016)
	var a := 1.0 - t
	var rings: Array = it.rings
	for i in rings.size():
		var mi: MeshInstance3D = rings[i]
		var c: Color = it.color
		c.a = a * (0.9 if i == 0 else 0.55)
		(mi.material_override as StandardMaterial3D).albedo_color = c
