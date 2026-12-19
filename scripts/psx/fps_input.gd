class_name FPSInput
extends RefCounted
## Input action registration for The Silent Surface FPS player.
## Adds missing actions so the player works even without project.godot entries.

const KEYS := {
	"move_forward": [KEY_W],
	"move_backward": [KEY_S],
	"move_left": [KEY_A],
	"move_right": [KEY_D],
	"sprint": [KEY_SHIFT],
	"jump": [KEY_SPACE],
	"toggle_flashlight": [KEY_F],
}

## Adds every action above that the project does not define yet.
static func ensure() -> void:
	for action in KEYS:
		if InputMap.has_action(action):
			continue
		InputMap.add_action(action)
		for code in KEYS[action] as Array:
			var ev := InputEventKey.new()
			ev.physical_keycode = code
			InputMap.action_add_event(action, ev)
