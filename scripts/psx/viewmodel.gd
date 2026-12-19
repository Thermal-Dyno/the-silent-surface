class_name ViewModel
extends Node3D
## Lightweight viewmodel wrapper for THE SILENT SURFACE.
## Wraps the PSX Horror FPS Kit flashlight viewmodel.
## Loads the GLB, plays animations, exposes the Lens socket.

@export var meta: JSON
@export var skin := "survivor"
@export var psx := true
@export var psx_snap_resolution := 240.0
@export var psx_affine := 1.0
@export var psx_color_15bit := true
@export_range(1, 20) var render_layer := 20
@export var cast_shadows := false

## Arms texture directory (res://viewmodels/arms/).
var arms_texture_dir := "res://viewmodels/arms"

var model: Node3D
var anim: AnimationPlayer

var _glow_mats: Array[Material] = []
var _glow_base: Array[float] = []
var _glow := 1.0
static var _skinned := {}
static var _psx_copies := {}
var _skin_textures := {}


func _ready() -> void:
	model = _find_model()
	if model != null:
		anim = _first(model, "AnimationPlayer") as AnimationPlayer
	_refresh_materials()
	_apply_layers()


## Play a named animation clip (e.g. "Idle", "Walk", "Toggle").
func play(clip: StringName, blend := -1.0) -> void:
	if anim == null:
		return
	if anim.has_animation(clip):
		anim.play(clip, blend)


## True when the named animation clip exists.
func has_clip(clip: StringName) -> bool:
	return anim != null and anim.has_animation(clip)


## The bone / socket node at the given name (e.g. "Lens").
func socket(name: StringName) -> Node3D:
	if model == null:
		return null
	return model.find_child(name, true, false) as Node3D


## Connect to animation finished signal.
func on_animation_finished(callable: Callable) -> void:
	if anim != null:
		anim.animation_finished.connect(callable)


## Change the arm skin texture.
func set_skin(skin_name: String) -> void:
	skin = skin_name
	_refresh_materials()


func set_glow(strength: float) -> void:
	_glow = strength
	for i in _glow_mats.size():
		var m := _glow_mats[i]
		if m is ShaderMaterial:
			(m as ShaderMaterial).set_shader_parameter("emission_energy", _glow_base[i] * strength)
		elif m is BaseMaterial3D:
			(m as BaseMaterial3D).emission_energy_multiplier = _glow_base[i] * strength


func glow_strength() -> float:
	return _glow


func set_render_layer(layer: int) -> void:
	render_layer = layer
	_apply_layers()


func mesh_instances() -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if model == null:
		return found
	for n in model.find_children("*", "MeshInstance3D", true, false):
		found.append(n as MeshInstance3D)
	return found


func _apply_layers() -> void:
	var bits := 1 << (render_layer - 1)
	for n in find_children("*", "GeometryInstance3D", true, false):
		var g := n as GeometryInstance3D
		g.layers = bits
		if not cast_shadows:
			g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _refresh_materials() -> void:
	_glow_mats.clear()
	_glow_base.clear()
	var skin_tex := _skin_texture(skin)
	for mi in mesh_instances():
		if mi.mesh == null:
			continue
		for s in mi.mesh.get_surface_count():
			var base := mi.mesh.surface_get_material(s)
			if base == null:
				continue
			var mat := base
			if skin_tex != null and (base.resource_name == "Arms" or mi.name == &"Arms"):
				mat = _skin_material(base, skin_tex)
			var glow := _is_glow(base)
			if glow:
				mat = mat.duplicate() as Material
			mi.set_surface_override_material(s, null if mat == base else mat)
			if glow:
				_glow_mats.append(mat)
				_glow_base.append(_emission_energy(mat))
	set_glow(_glow)


func _is_glow(m: Material) -> bool:
	var n := m.resource_name
	if n.ends_with("_glow") or n.ends_with("_glowcut"):
		return true
	return m is BaseMaterial3D and (m as BaseMaterial3D).emission_enabled


func _emission_energy(m: Material) -> float:
	if m is ShaderMaterial:
		var v: Variant = (m as ShaderMaterial).get_shader_parameter("emission_energy")
		return float(v) if v != null else 1.0
	if m is BaseMaterial3D:
		return (m as BaseMaterial3D).emission_energy_multiplier
	return 1.0


func _skin_texture(skin_name: String) -> Texture2D:
	var path := arms_texture_dir.path_join("arms_%s.png" % skin_name)
	if _skin_textures.has(path):
		return _skin_textures[path] as Texture2D
	if not ResourceLoader.exists(path):
		return null
	var tex := load(path) as Texture2D
	_skin_textures[path] = tex
	return tex


static func _skin_material(base: Material, tex: Texture2D) -> Material:
	if not (base is BaseMaterial3D):
		return base
	var cache_key := "%d:%d" % [base.get_instance_id(), tex.get_instance_id()]
	if _skinned.has(cache_key):
		return _skinned[cache_key] as Material
	var m := base.duplicate() as BaseMaterial3D
	m.albedo_texture = tex
	_skinned[cache_key] = m
	return m


func _find_model() -> Node3D:
	var direct := get_node_or_null("Model") as Node3D
	if direct != null:
		return direct
	for c in get_children():
		if c is Node3D and _first(c, "AnimationPlayer") != null:
			return c as Node3D
	return null


static func _first(root: Node, type_name: String) -> Node:
	if root.is_class(type_name):
		return root
	var found := root.find_children("*", type_name, true, false)
	return found[0] if not found.is_empty() else null
