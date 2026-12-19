class_name ViewModelOverlay
extends CanvasLayer
## Draws the first-person arms on top of the world, so they never clip into walls.
## Copied from PSX Horror FPS Kit (bitkiln) and adapted for The Silent Surface.

@export var main_camera: NodePath
@export_range(1, 20) var viewmodel_layer := 20
@export_range(20.0, 120.0) var fov := 60.0
@export var near := 0.01
@export var far := 40.0
@export var share_lights := true
@export_range(1, 4) var resolution_divider := 1
@export var shadow_atlas_size := 512

var viewport: SubViewport
var camera: Camera3D
var picture: TextureRect
var _main: Camera3D


func _ready() -> void:
	if layer == 1:
		layer = 2
	viewport = SubViewport.new()
	viewport.name = "Arms"
	viewport.transparent_bg = true
	viewport.own_world_3d = false
	viewport.handle_input_locally = false
	viewport.gui_disable_input = true
	viewport.msaa_3d = Viewport.MSAA_DISABLED
	viewport.positional_shadow_atlas_size = shadow_atlas_size
	viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	add_child(viewport)
	picture = TextureRect.new()
	picture.name = "ArmsView"
	picture.texture = viewport.get_texture()
	picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode = TextureRect.STRETCH_SCALE
	picture.mouse_filter = Control.MOUSE_FILTER_IGNORE
	picture.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	add_child(picture)
	picture.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	get_tree().root.size_changed.connect(_fit_size)
	_fit_size()
	camera = Camera3D.new()
	camera.name = "ArmsCamera"
	camera.cull_mask = 1 << (viewmodel_layer - 1)
	camera.fov = fov
	camera.near = near
	camera.far = far
	viewport.add_child(camera)
	camera.current = true
	_main = get_node_or_null(main_camera) as Camera3D
	if _main != null:
		_main.cull_mask &= ~(1 << (viewmodel_layer - 1))
	if share_lights:
		_share_lights(get_tree().root)
		get_tree().node_added.connect(_on_node_added)
	process_priority = 1000
	_sync()


func _exit_tree() -> void:
	if get_tree().node_added.is_connected(_on_node_added):
		get_tree().node_added.disconnect(_on_node_added)
	if get_tree().root.size_changed.is_connected(_fit_size):
		get_tree().root.size_changed.disconnect(_fit_size)


func _fit_size() -> void:
	var win := Vector2(get_tree().root.size) / float(resolution_divider)
	viewport.size = Vector2i(maxi(int(win.x), 1), maxi(int(win.y), 1))


func _process(_delta: float) -> void:
	_sync()


func set_main_camera(cam: Camera3D) -> void:
	if _main != null:
		_main.cull_mask |= 1 << (viewmodel_layer - 1)
	_main = cam
	if _main != null:
		_main.cull_mask &= ~(1 << (viewmodel_layer - 1))


func _sync() -> void:
	if _main == null or not is_instance_valid(_main):
		return
	camera.global_transform = _main.global_transform
	camera.fov = fov
	camera.near = near
	camera.far = far


func _share_lights(root: Node) -> void:
	for n in root.find_children("*", "Light3D", true, false):
		_add_layer(n as Light3D)


func _on_node_added(n: Node) -> void:
	if n is Light3D:
		_add_layer(n as Light3D)


func _add_layer(light: Light3D) -> void:
	light.light_cull_mask |= 1 << (viewmodel_layer - 1)
