extends AnimatedSprite2D

# Back to idle once a one-shot animation (attack, cast, hit) ends. "die" stays on its last frame.
func _ready() -> void:
	animation_finished.connect(_on_animation_finished)

func _on_animation_finished() -> void:
	if animation != &"idle" and animation != &"die":
		play(&"idle")
