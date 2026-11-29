extends Node2D

## Anthem's rainbow aura, the drawn part: glowing particles rising around the body and rare electric sparks crackling
## around it, every one of them cycling through the rainbow.
## Driven from C# (AnthemAuraFx in AnthemAura.cs) through set_area() and set_active().

@export var spawn_rate := 16.0  # particles per second
@export var min_lifetime := 0.8
@export var max_lifetime := 1.6
@export var min_speed := 40.0
@export var max_speed := 110.0
@export var min_size := 2.5
@export var max_size := 6.0
@export var hue_speed := 0.35  # rainbow cycles per second

@export var spark_min_interval := 0.4
@export var spark_max_interval := 1.3
@export var spark_lifetime := 0.14
@export var spark_segments := 6
@export var spark_length := 70.0

var _area := Rect2(-80.0, -300.0, 160.0, 300.0)
var _active := false
var _accumulator := 0.0
var _spark_timer := 0.0
var _particles: Array = []
var _sparks: Array = []


func _ready() -> void:
	var additive := CanvasItemMaterial.new()
	additive.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	additive.light_mode = CanvasItemMaterial.LIGHT_MODE_UNSHADED
	material = additive
	light_mask = 0


## area: the creature's bounds (local)
func set_area(area: Rect2) -> void:
	_area = area


func set_active(active: bool) -> void:
	if active and not _active:
		_spark_timer = randf_range(0.0, spark_min_interval)
	_active = active


func _hue(offset: float) -> Color:
	var t := Time.get_ticks_msec() / 1000.0
	return Color.from_hsv(fposmod(t * hue_speed + offset, 1.0), 0.75, 1.0)


func _process(delta: float) -> void:
	if _active:
		_accumulator += spawn_rate * delta
		while _accumulator >= 1.0:
			_accumulator -= 1.0
			_spawn_particle()
		_spark_timer -= delta
		if _spark_timer <= 0.0:
			_spark_timer = randf_range(spark_min_interval, spark_max_interval)
			_spawn_spark()
	for p in _particles:
		p["t"] += delta
		p["pos"] += p["velocity"] * delta
		p["pos"].x += sin(p["t"] * p["wobble_speed"] + p["wobble"]) * 20.0 * delta
	_particles = _particles.filter(func(p: Dictionary) -> bool: return p["t"] < p["life"])
	for s in _sparks:
		s["life"] = float(s["life"]) - delta
	_sparks = _sparks.filter(func(s: Dictionary) -> bool: return float(s["life"]) > 0.0)
	visible = not (_particles.is_empty() and _sparks.is_empty())
	if visible:
		queue_redraw()


func _spawn_particle() -> void:
	var wide := _area.grow_individual(_area.size.x * 0.15, 0.0, _area.size.x * 0.15, 0.0)
	_particles.append({
		"pos": Vector2(randf_range(wide.position.x, wide.end.x), randf_range(wide.position.y + wide.size.y * 0.3, wide.end.y)),
		"velocity": Vector2(randf_range(-10.0, 10.0), -randf_range(min_speed, max_speed)),
		"t": 0.0,
		"life": randf_range(min_lifetime, max_lifetime),
		"size": randf_range(min_size, max_size),
		"wobble": randf() * TAU,
		"wobble_speed": randf_range(2.0, 5.0),
		"hue": randf(),
	})


func _spawn_spark() -> void:
	var angle: float = randf() * TAU
	var center: Vector2 = _area.get_center()
	var point := center + Vector2(cos(angle) * _area.size.x * 0.45, sin(angle) * _area.size.y * 0.45)
	var direction := Vector2.from_angle(randf() * TAU)
	var points := PackedVector2Array([point])
	var step: float = spark_length / float(spark_segments)
	for i in spark_segments:
		point += direction * step + Vector2(randf_range(-1.0, 1.0), randf_range(-1.0, 1.0)) * step * 0.8
		points.append(point)
	_sparks.append({"points": points, "life": spark_lifetime, "hue": randf()})


func _draw() -> void:
	for p in _particles:
		var k: float = p["t"] / p["life"]
		var alpha := sin(k * PI)
		var size: float = p["size"] * (1.0 - k * 0.5)
		var color := _hue(p["hue"])
		draw_circle(p["pos"], size * 2.2, Color(color, alpha * 0.25))
		draw_circle(p["pos"], size, Color(color.lightened(0.35), alpha))
	for s in _sparks:
		var fade: float = float(s["life"]) / spark_lifetime
		var color := _hue(s["hue"])
		draw_polyline(s["points"], Color(color, 0.45 * fade), 6.0, true)
		draw_polyline(s["points"], Color(color.lerp(Color.WHITE, 0.6), fade), 2.0, true)
