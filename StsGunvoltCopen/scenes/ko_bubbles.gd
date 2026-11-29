extends Node2D

## KO explosion: a white flash, then rings of white bubbles bursting outwards from the body in 8 directions
## (an inner, slower ring between the outer one's bubbles). Frees itself when done.
## Spawned from C# (DuoKoFx.cs), centered on the body.

@export var directions := 8
@export var speeds := PackedFloat32Array([560.0, 300.0])
@export var radius := 20.0
@export var lifetime := 1.3
@export var flash_time := 0.18
@export var flash_radius := 90.0

var _t := 0.0


func _process(delta: float) -> void:
	_t += delta
	if _t >= lifetime:
		queue_free()
		return
	queue_redraw()


func _draw() -> void:
	# Central flash
	if _t < flash_time:
		var f := _t / flash_time
		draw_circle(Vector2.ZERO, flash_radius * (0.6 + f), Color(1, 1, 1, 0.9 * (1.0 - f)))

	var k := _t / lifetime
	var alpha := 1.0 if k < 0.7 else 1.0 - (k - 0.7) / 0.3
	for ring in speeds.size():
		var distance: float = speeds[ring] * _t
		var stagger := PI / directions * ring
		for i in directions:
			var p := Vector2.from_angle(TAU * i / directions + stagger) * distance
			# Bubbles pulse a little as they fly
			var r := radius * (1.0 + 0.18 * sin(_t * 28.0 + i * 1.3 + ring))
			draw_circle(p, r * 1.4, Color(0.7, 0.88, 1.0, 0.3 * alpha))
			draw_circle(p, r, Color(1, 1, 1, alpha))
			draw_circle(p + Vector2(-r, -r) * 0.32, r * 0.28, Color(0.82, 0.93, 1.0, alpha))
