class_name PianoSynth
extends Node
## Small in-headset electric-piano synth so the app makes sound without the ESP32/DAW.
## Four pre-rendered base tones (A1, A3, A5, A7) are pitch-shifted per note (scale stays within 0.5..2).

const RATE := 22050
const SECONDS := 2.2
const VOICES := 12
const BASES := [33, 57, 81, 105]  # A1, A3, A5, A7

var enabled := true
var volume_db := -6.0

var _streams := {}  # base note -> AudioStreamWAV
var _players: Array[AudioStreamPlayer] = []
var _note_of := {}  # player -> note
var _next := 0


func _ready() -> void:
	for b in BASES:
		_streams[b] = _render(440.0 * pow(2.0, (b - 69) / 12.0))
	for i in VOICES:
		var p := AudioStreamPlayer.new()
		p.volume_db = volume_db
		add_child(p)
		_players.append(p)


func _render(freq: float) -> AudioStreamWAV:
	var n := int(RATE * SECONDS)
	var data := PackedByteArray()
	data.resize(n * 2)
	var nyq := RATE * 0.45
	var tau := TAU
	for i in n:
		var t := float(i) / RATE
		var attack := minf(1.0, t / 0.004)
		var s := sin(tau * freq * t) * exp(-t * 1.6)
		if freq * 2.0 < nyq:
			s += 0.45 * sin(tau * freq * 2.0 * t) * exp(-t * 3.2)
		if freq * 3.0 < nyq:
			s += 0.22 * sin(tau * freq * 3.0 * t + 0.3) * exp(-t * 5.0)
		if freq * 7.0 < nyq:
			s += 0.06 * sin(tau * freq * 7.0 * t) * exp(-t * 18.0)  # tine "bark"
		var v := clampi(int(s * attack * 0.55 * 32767.0), -32768, 32767)
		data.encode_s16(i * 2, v)
	var w := AudioStreamWAV.new()
	w.format = AudioStreamWAV.FORMAT_16_BITS
	w.mix_rate = RATE
	w.stereo = false
	w.data = data
	return w


func note_on(note: int, velocity: int) -> void:
	if not enabled:
		return
	note_off(note)
	var base: int = BASES[0]
	for b in BASES:
		if absi(note - b) < absi(note - base):
			base = b
	var p := _players[_next]
	_next = (_next + 1) % VOICES
	if p.has_meta("tw"):
		var tw: Tween = p.get_meta("tw")
		if tw != null and tw.is_valid():
			tw.kill()
	p.stop()
	p.stream = _streams[base]
	p.pitch_scale = pow(2.0, (note - base) / 12.0)
	p.volume_db = volume_db + linear_to_db(clampf(velocity / 127.0, 0.05, 1.0))
	p.play()
	_note_of[p] = note


func note_off(note: int) -> void:
	for p in _players:
		if _note_of.get(p, -1) == note and p.playing:
			_note_of.erase(p)
			var tw := create_tween()
			tw.tween_property(p, "volume_db", -60.0, 0.28)
			tw.tween_callback(p.stop)
			p.set_meta("tw", tw)


func all_off() -> void:
	for p in _players:
		p.stop()
	_note_of.clear()
