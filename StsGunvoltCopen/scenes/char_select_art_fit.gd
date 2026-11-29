extends TextureRect

# Fits the duo art to the SCREEN (not to the background container, which the game scales and moves),
# re-done every frame so window resizes and the screen's slide-in animation can't throw it off.
#
# The art's own left and bottom edges are hard cuts, so its bottom-left corner is pinned just past the
# screen's bottom-left corner: it fills the screen down and left, and is tall enough that GV's face
# (~35% down the art) stays above the info panel (which starts ~32% down the screen). The top of the
# art (Copen's hair tips) goes off-screen instead. It always covers the full width too.

@export var height_share := 1.13  # Art height, as a share of the screen height (GV's face at ~26%)
@export var overscan := 0.01      # How far past the left and bottom edges the corner sits (share of the screen)

func _ready() -> void:
	set_anchors_preset(Control.PRESET_TOP_LEFT)
	stretch_mode = TextureRect.STRETCH_KEEP_ASPECT
	expand_mode = TextureRect.EXPAND_IGNORE_SIZE

func _process(_delta: float) -> void:
	var parent := get_parent() as Control
	if texture == null or parent == null:
		return
	var screen := get_viewport_rect().size
	var aspect := float(texture.get_width()) / texture.get_height()
	var h := screen.y * height_share
	# Very wide windows: grow until the right edge is covered as well
	h = max(h, screen.x * (1.0 + overscan) / aspect)
	var w := h * aspect
	var target_position := Vector2(-screen.x * overscan, screen.y * (1.0 + overscan) - h)
	# Screen coordinates -> the parent's own coordinates
	var to_local := parent.get_global_transform().affine_inverse()
	position = to_local * target_position
	size = to_local.basis_xform(Vector2(w, h))
