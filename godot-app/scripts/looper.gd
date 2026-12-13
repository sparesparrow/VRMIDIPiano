class_name MidiLooper
extends Node
## Port of MidiLoopRecorder/MidiLoopPlayback: 4 bars at 120 BPM, 1/16 quantize, overdub,
## active-note cleanup and a CSV timing trace in user://.

signal play_note_on(note: int, velocity: int)
signal play_note_off(note: int)
signal state_changed

const STEPS_PER_BEAT := 4
const MAX_EVENTS := 512

var bpm := 120.0
var bars := 4
var beats_per_bar := 4
var recording := false
var playing := false
var position_sec := 0.0

var _events: Array = []  # {step, note, vel, on}
var _open_notes := {}  # note -> step recorded on
var _sounding := {}  # notes currently sounding from playback
var _trace: Array = []


func step_seconds() -> float:
	return 60.0 / bpm / STEPS_PER_BEAT


func total_steps() -> int:
	return bars * beats_per_bar * STEPS_PER_BEAT


func loop_seconds() -> float:
	return step_seconds() * total_steps()


func event_count() -> int:
	return _events.size()


func toggle_record() -> void:
	recording = not recording
	if recording and not playing:
		position_sec = 0.0
		playing = true
	if not recording:
		_close_open_notes()
	state_changed.emit()


func toggle_play() -> void:
	playing = not playing
	if not playing:
		recording = false
		_close_open_notes()
		_silence()
	else:
		position_sec = 0.0
	state_changed.emit()


func clear() -> void:
	_silence()
	_events.clear()
	_open_notes.clear()
	recording = false
	state_changed.emit()


func set_bpm(v: float) -> void:
	bpm = clampf(v, 60.0, 180.0)
	state_changed.emit()


func capture_note_on(note: int, velocity: int) -> void:
	_trace.append("%d,on,%d,%d" % [Time.get_ticks_usec(), note, velocity])
	if not recording or _events.size() >= MAX_EVENTS:
		return
	var step := _quantize(position_sec)
	_open_notes[note] = step
	_events.append({"step": step, "note": note, "vel": velocity, "on": true})


func capture_note_off(note: int) -> void:
	_trace.append("%d,off,%d,0" % [Time.get_ticks_usec(), note])
	if not recording or not _open_notes.has(note):
		return
	var on_step: int = _open_notes[note]
	_open_notes.erase(note)
	var step := _quantize(position_sec)
	if step == on_step:
		step = (on_step + 1) % total_steps()
	_events.append({"step": step, "note": note, "vel": 0, "on": false})


func _quantize(sec: float) -> int:
	return int(round(sec / step_seconds())) % total_steps()


func _close_open_notes() -> void:
	for note in _open_notes.keys():
		capture_note_off(note)
	_open_notes.clear()


func _silence() -> void:
	for note in _sounding.keys():
		play_note_off.emit(note)
	_sounding.clear()


func _process(delta: float) -> void:
	if not playing:
		return
	var steps := total_steps()
	var prev := int(floor(position_sec / step_seconds()))
	position_sec += delta
	if position_sec >= loop_seconds():
		position_sec -= loop_seconds()
	var cur := int(floor(position_sec / step_seconds()))
	if cur == prev:
		return
	var s := (prev + 1) % steps
	while true:
		_fire_step(s)
		if s == cur:
			break
		s = (s + 1) % steps


func _fire_step(step: int) -> void:
	for e in _events:
		if e.step != step:
			continue
		# Do not replay notes the player is holding right now while overdubbing.
		if recording and _open_notes.has(e.note):
			continue
		if e.on:
			if _sounding.has(e.note):
				play_note_off.emit(e.note)
			_sounding[e.note] = true
			play_note_on.emit(e.note, e.vel)
		elif _sounding.has(e.note):
			_sounding.erase(e.note)
			play_note_off.emit(e.note)


func export_csv() -> String:
	var path := "user://loop_trace.csv"
	var f := FileAccess.open(path, FileAccess.WRITE)
	if f == null:
		return ""
	f.store_line("ticks_usec,kind,note,velocity")
	for line in _trace:
		f.store_line(line)
	f.store_line("# loop events (step,note,velocity,on) bpm=%d bars=%d" % [bpm, bars])
	for e in _events:
		f.store_line("%d,%d,%d,%s" % [e.step, e.note, e.vel, "1" if e.on else "0"])
	return ProjectSettings.globalize_path(path)
