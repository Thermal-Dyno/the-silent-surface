
class_name FlashlightController
extends Node3D
## Manages the PSX flashlight viewmodel and its SpotLight3D for The Silent Surface.
## Must be a child of the Camera3D.

@export var flashlight_scene: PackedScene
@export var start_on := true

# Enhanced flashlight settings
@export var light_range := 35.0
@export var light_angle := 35.0
@export var light_energy := 8.0

@export var shadows_enabled := true
@export_range(1, 20) var viewmodel_layer := 20

var _vm: ViewModel
var _spot: SpotLight3D
var _flashlight_audio: AudioStreamPlayer

var _on := true
var _busy := false


func _ready() -> void:
	FPSInput.ensure()

	# Find existing flashlight audio under PlayerAudio.
	_flashlight_audio = get_node_or_null(
		"../../../PlayerAudio/FlashlightAudio"
	) as AudioStreamPlayer

	if _flashlight_audio == null:
		push_warning("FlashlightController: FlashlightAudio node not found.")

	# Spawn PSX flashlight viewmodel.
	if flashlight_scene != null:
		_vm = flashlight_scene.instantiate() as ViewModel

		if _vm == null:
			push_warning(
				"FlashlightController: flashlight_scene did not produce a ViewModel node."
			)
		else:
			_vm.render_layer = viewmodel_layer
			add_child(_vm)
			_vm.on_animation_finished(_on_anim_finished)

	# Create brighter flashlight beam.
	_spot = SpotLight3D.new()
	_spot.name = "FlashlightBeam"

	_spot.spot_range = light_range
	_spot.spot_angle = light_angle
	_spot.light_energy = light_energy

	_spot.shadow_enabled = shadows_enabled
	_spot.spot_angle_attenuation = 0.3
	_spot.light_cull_mask = 0xFFFFF

	var lens := _lens_socket()

	if lens != null:
		lens.add_child(_spot)
	else:
		add_child(_spot)

	# Apply initial flashlight state.
	_on = start_on
	_apply_state()

	if _vm != null and _vm.has_clip(&"Idle"):
		_vm.play(&"Idle")


func _unhandled_input(event: InputEvent) -> void:
	if (
		event.is_action_pressed("toggle_flashlight")
		and not event.is_echo()
		and not _busy
	):
		_toggle()
		get_viewport().set_input_as_handled()


func _toggle() -> void:
	_on = not _on

	# Play sound on both ON and OFF.
	_play_flashlight_audio()

	_busy = true

	if _vm != null and _vm.has_clip(&"Toggle"):
		_vm.play(&"Toggle")
	else:
		_busy = false
		_apply_state()


func _play_flashlight_audio() -> void:
	if _flashlight_audio == null:
		return

	if _flashlight_audio.stream == null:
		return

	_flashlight_audio.stop()
	_flashlight_audio.play()


func _on_anim_finished(anim_name: StringName) -> void:
	if anim_name == &"Toggle":
		_busy = false
		_apply_state()

		if _vm != null and _vm.has_clip(&"Idle"):
			_vm.play(&"Idle")


func _apply_state() -> void:
	if _spot != null:
		_spot.visible = _on

	if _vm != null:
		_vm.set_glow(1.0 if _on else 0.0)


func _lens_socket() -> Node3D:
	if _vm == null:
		return null

	return _vm.socket(&"Lens")
