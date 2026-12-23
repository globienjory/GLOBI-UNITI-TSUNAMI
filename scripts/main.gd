extends Node3D
const LANE_WIDTH := 2.4
const PLAYER_Z := 3.0
const SPAWN_Z := 38.0
const SAVE_PATH := "user://globi_save.cfg"
var player: MeshInstance3D
var camera: Camera3D
var tsunami: MeshInstance3D
var hud: Label
var record_label: Label
var overlay: ColorRect
var overlay_title: Label
var restart_button: Button
var spawned: Array[Node3D] = []
var lane := 0
var score := 0
var coins := 0
var best_score := 0
var total_coins := 0
var speed := 11.0
var spawn_timer := 0.6
var score_timer := 0.0
var jump_velocity := 0.0
var sliding := false
var slide_left := 0.0
var dead := false
var touch_origin := Vector2.ZERO
var touch_active := false
var save := ConfigFile.new()

func _ready() -> void:
    _load_save()
    _build_world()
    _build_ui()
    _show_title()

func _process(delta: float) -> void:
    if dead:
        return
    _handle_keyboard()
    speed += 0.12 * delta
    score_timer += delta
    if score_timer >= 0.15:
        score += 1
        score_timer = 0.0
    spawn_timer -= delta
    if spawn_timer <= 0.0:
        _spawn_row()
        spawn_timer = maxf(0.72, 1.45 - speed * 0.025)
    _move_objects(delta)
    player.position.x = lerpf(player.position.x, float(lane) * LANE_WIDTH, minf(1.0, 13.0 * delta))
    if jump_velocity != 0.0 or player.position.y > 1.05:
        player.position.y += jump_velocity * delta
        jump_velocity -= 21.0 * delta
        if player.position.y <= 1.05:
            player.position.y = 1.05
            jump_velocity = 0.0
    if sliding:
        slide_left -= delta
        if slide_left <= 0.0:
            _end_slide()
    tsunami.position.z += 7.5 * delta
    tsunami.position.x = lerpf(tsunami.position.x, player.position.x, 0.35 * delta)
    if tsunami.position.z >= PLAYER_Z - 1.6:
        _die()
        return
    hud.text = "СЧЁТ  %d       🪙 %d       ⚡ %d" % [score, coins, int(speed)]
    record_label.text = "РЕКОРД %d     ВСЕГО МОНЕТ %d" % [best_score, total_coins]

func _build_world() -> void:
    var world_env := WorldEnvironment.new()
    var env := Environment.new()
    env.background_mode = Environment.BG_SKY
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color(0.48, 0.61, 0.78)
    env.ambient_light_energy = 0.8
    world_env.environment = env
    add_child(world_env)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-48.0, -28.0, 0.0)
    sun.light_energy = 1.3
    add_child(sun)
    _box("Морское дно", Vector3(0, -0.8, 80), Vector3(80, 1, 220), Color(0.025, 0.09, 0.14))
    _box("Трёхполосная дорога", Vector3(0, -0.18, 80), Vector3(8, 0.35, 220), Color(0.11, 0.17, 0.27))
    for side in [-1, 1]:
        _box("Край дороги", Vector3(float(side) * 4.05, 0.05, 80), Vector3(0.18, 0.3, 220), Color(1.0, 0.68, 0.05))
    for i in range(2):
        for z in range(0, 220, 8):
            var x := (-1.0 if i == 0 else 1.0) * LANE_WIDTH * 0.5
            _box("Разметка", Vector3(x, 0.01, float(z)), Vector3(0.045, 0.025, 3.2), Color(0.55, 0.72, 0.88))
    player = _make_box_node("ГЛЕБ — игрок", Vector3(0, 1.05, PLAYER_Z), Vector3(0.9, 1.8, 0.9), Color(0.04, 0.52, 1.0))
    player.mesh = CapsuleMesh.new()
    player.mesh.radius = 0.48
    player.mesh.height = 1.8
    camera = Camera3D.new()
    camera.position = Vector3(0, 6, -8)
    camera.rotation_degrees = Vector3(-22, 180, 0)
    camera.fov = 65
    add_child(camera)
    camera.current = true
    tsunami = _make_box_node("ЦУНАМИ", Vector3(0, 2, -48), Vector3(13, 5, 1.2), Color(0.02, 0.48, 0.95, 0.82))

func _build_ui() -> void:
    var layer := CanvasLayer.new()
    add_child(layer)
    var root := Control.new()
    root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    layer.add_child(root)
    hud = _label(root, "СЧЁТ  0       🪙 0", Vector2(0.04, 0.025), Vector2(0.92, 0.06), 27, Color.WHITE, HORIZONTAL_ALIGNMENT_CENTER)
    record_label = _label(root, "РЕКОРД 0     ВСЕГО МОНЕТ 0", Vector2(0.04, 0.085), Vector2(0.92, 0.045), 18, Color(0.62, 0.84, 1.0), HORIZONTAL_ALIGNMENT_CENTER)
    _label(root, "СВАЙПЫ: ← → ПОЛОСА   ↑ ПРЫЖОК   ↓ ПОДКАТ", Vector2(0.04, 0.91), Vector2(0.92, 0.045), 15, Color.WHITE, HORIZONTAL_ALIGNMENT_CENTER)
    _button(root, "◀", Vector2(0.04, 0.78), Vector2(0.17, 0.10), _change_lane.bind(-1), 32)
    _button(root, "▶", Vector2(0.79, 0.78), Vector2(0.17, 0.10), _change_lane.bind(1), 32)
    _button(root, "⬆", Vector2(0.60, 0.78), Vector2(0.16, 0.10), _jump, 30)
    _button(root, "⬇", Vector2(0.41, 0.78), Vector2(0.16, 0.10), _slide, 30)
    overlay = ColorRect.new()
    overlay.color = Color(0.015, 0.04, 0.09, 0.84)
    overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    overlay.visible = false
    root.add_child(overlay)
    overlay_title = _label(overlay, "", Vector2(0.06, 0.30), Vector2(0.88, 0.22), 38, Color(1.0, 0.82, 0.12), HORIZONTAL_ALIGNMENT_CENTER)
    restart_button = _button(overlay, "ИГРАТЬ СНОВА", Vector2(0.22, 0.57), Vector2(0.56, 0.09), _restart, 25)
    restart_button.visible = false

func _label(parent: Control, value: String, pos: Vector2, size: Vector2, font_size: int, color: Color, align: HorizontalAlignment) -> Label:
    var l := Label.new()
    l.text = value
    l.anchor_left = pos.x
    l.anchor_top = pos.y
    l.anchor_right = pos.x + size.x
    l.anchor_bottom = pos.y + size.y
    l.add_theme_font_size_override("font_size", font_size)
    l.add_theme_color_override("font_color", color)
    l.horizontal_alignment = align
    l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
    l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    parent.add_child(l)
    return l

func _button(parent: Control, value: String, pos: Vector2, size: Vector2, callback: Callable, font_size: int) -> Button:
    var b := Button.new()
    b.text = value
    b.anchor_left = pos.x
    b.anchor_top = pos.y
    b.anchor_right = pos.x + size.x
    b.anchor_bottom = pos.y + size.y
    b.add_theme_font_size_override("font_size", font_size)
    b.add_theme_color_override("font_color", Color.WHITE)
    b.add_theme_stylebox_override("normal", _button_style(Color(0.035, 0.19, 0.34, 0.94)))
    b.add_theme_stylebox_override("hover", _button_style(Color(0.05, 0.34, 0.56, 0.98)))
    b.add_theme_stylebox_override("pressed", _button_style(Color(0.02, 0.12, 0.24, 1.0)))
    b.pressed.connect(callback)
    parent.add_child(b)
    return b

func _button_style(color: Color) -> StyleBoxFlat:
    var s := StyleBoxFlat.new()
    s.bg_color = color
    s.corner_radius_top_left = 18
    s.corner_radius_top_right = 18
    s.corner_radius_bottom_left = 18
    s.corner_radius_bottom_right = 18
    s.border_width_left = 2
    s.border_width_right = 2
    s.border_width_top = 2
    s.border_width_bottom = 2
    s.border_color = Color(0.12, 0.62, 0.95, 1)
    return s

func _box(node_name: String, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    return _make_box_node(node_name, pos, size, color)

func _make_box_node(node_name: String, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    var m := MeshInstance3D.new()
    m.name = node_name
    var mesh := BoxMesh.new()
    mesh.size = size
    m.mesh = mesh
    m.position = pos
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.metallic = 0.12
    mat.roughness = 0.45
    m.material_override = mat
    add_child(m)
    return m

func _spawn_row() -> void:
    var safe_lane := randi_range(-1, 1)
    for l in range(-1, 2):
        if l == safe_lane:
            if randf() < 0.8:
                _spawn_coin(l)
        elif randf() < 0.72:
            _spawn_obstacle(l)
        else:
            _spawn_coin(l)

func _spawn_obstacle(l: int) -> void:
    var o := _make_box_node("Препятствие", Vector3(float(l) * LANE_WIDTH, 0.75, SPAWN_Z), Vector3(1.35, 1.5, 1.15), Color(0.9, 0.1, 0.13))
    spawned.append(o)

func _spawn_coin(l: int) -> void:
    var c := MeshInstance3D.new()
    c.name = "Монета"
    var mesh := SphereMesh.new()
    mesh.radius = 0.28
    mesh.height = 0.56
    c.mesh = mesh
    c.position = Vector3(float(l) * LANE_WIDTH, 1.25, SPAWN_Z)
    var mat := StandardMaterial3D.new()
    mat.albedo_color = Color(1.0, 0.72, 0.04)
    mat.metallic = 0.75
    mat.roughness = 0.2
    mat.emission_enabled = true
    mat.emission = Color(0.5, 0.25, 0.01)
    c.material_override = mat
    add_child(c)
    spawned.append(c)

func _move_objects(delta: float) -> void:
    for i in range(spawned.size() - 1, -1, -1):
        var item := spawned[i]
        if not is_instance_valid(item):
            spawned.remove_at(i)
            continue
        item.position.z -= speed * delta
        if item.name == "Монета":
            item.rotate_y(3.2 * delta)
        if item.position.z < PLAYER_Z - 4.0:
            item.queue_free()
            spawned.remove_at(i)
            continue
        if absf(item.position.z - PLAYER_Z) < 0.8 and absf(item.position.x - player.position.x) < 0.9:
            if item.name == "Монета":
                coins += 1
                total_coins += 1
                _save_progress()
                item.queue_free()
                spawned.remove_at(i)
            elif not sliding and player.position.y < 1.7:
                _die()
                return
    camera.position.x = lerpf(camera.position.x, player.position.x * 0.25, 4.0 * delta)

func _change_lane(direction: int) -> void:
    lane = clampi(lane + direction, -1, 1)

func _jump() -> void:
    if player.position.y <= 1.06 and not sliding:
        jump_velocity = 8.5

func _slide() -> void:
    if sliding:
        return
    sliding = true
    slide_left = 0.75
    player.scale = Vector3(0.9, 0.55, 0.9)
    player.position.y = 0.68

func _end_slide() -> void:
    sliding = false
    player.scale = Vector3.ONE
    player.position.y = 1.05

func _handle_keyboard() -> void:
    if Input.is_action_just_pressed("ui_left") or Input.is_key_pressed(KEY_A):
        _change_lane(-1)
    if Input.is_action_just_pressed("ui_right") or Input.is_key_pressed(KEY_D):
        _change_lane(1)
    if Input.is_action_just_pressed("ui_accept") or Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
        _jump()
    if Input.is_key_pressed(KEY_DOWN) or Input.is_key_pressed(KEY_S):
        _slide()

func _input(event: InputEvent) -> void:
    if event is InputEventScreenTouch:
        if event.pressed:
            touch_origin = event.position
            touch_active = true
        elif touch_active:
            _finish_swipe(event.position)
    elif event is InputEventMouseButton:
        if event.pressed:
            touch_origin = event.position
            touch_active = true
        elif touch_active:
            _finish_swipe(event.position)

func _finish_swipe(position: Vector2) -> void:
    var delta := position - touch_origin
    touch_active = false
    if delta.length() > 45.0:
        if absf(delta.x) > absf(delta.y):
            _change_lane(1 if delta.x > 0 else -1)
        elif delta.y < 0:
            _jump()
        else:
            _slide()

func _show_title() -> void:
    overlay.visible = true
    overlay_title.text = "GLOBI TEAM\nПОБЕГ ОТ ЦУНАМИ"
    restart_button.visible = false
    await get_tree().create_timer(2.0).timeout
    if not dead:
        overlay.visible = false

func _die() -> void:
    if dead:
        return
    dead = true
    if score > best_score:
        best_score = score
    _save_progress()
    overlay.visible = true
    overlay_title.text = "🌊 ЦУНАМИ ДОГНАЛО!\nСЧЁТ: %d\nМОНЕТЫ: %d" % [score, coins]
    restart_button.visible = true

func _restart() -> void:
    for item in spawned:
        if is_instance_valid(item):
            item.queue_free()
    spawned.clear()
    lane = 0
    score = 0
    coins = 0
    speed = 11.0
    spawn_timer = 0.5
    score_timer = 0.0
    jump_velocity = 0.0
    sliding = false
    player.position = Vector3(0, 1.05, PLAYER_Z)
    player.scale = Vector3.ONE
    tsunami.position = Vector3(0, 2, -48)
    dead = false
    overlay.visible = false

func _load_save() -> void:
    save.load(SAVE_PATH)
    best_score = int(save.get_value("stats", "best_score", 0))
    total_coins = int(save.get_value("stats", "total_coins", 0))

func _save_progress() -> void:
    save.set_value("stats", "best_score", best_score)
    save.set_value("stats", "total_coins", total_coins)
    save.save(SAVE_PATH)
