shader_type canvas_item;

// Copen & Gunvolt's character-select → run transition (CopenGunvolt.CustomCharacterSelectTransitionPath), styled
// after Gunvolt's "DISPATCH" mission-start screen.
// NTransition.FadeOut tweens `threshold` 0 → 1 linearly; CharacterSelectTransition stretches it to `duration` seconds
// and hands us the "DISPATCH" text texture. At threshold 1 the screen must be black.
//   1. A light line shoots across the middle and the screen opens from it onto a dark navy backdrop: everything
//      behind is hidden. Big translucent chevrons (">") slide in on the right.
//   2. Copen (high) and Gunvolt (low) run in place on the right, white silhouettes with a light rim of their colour.
//   3. "DISPATCH" gets written left → right, upper left, standing on the light line: white, light indigo stroke.
//   4. Everything fades to black.
// Note: NTransition draws on an oversized rect, so everything is positioned with SCREEN_UV, not UV.

uniform float threshold : hint_range(0.0, 1.0) = 0.0;
uniform float duration = 2.6;

uniform sampler2D gunvolt_tex : filter_nearest, repeat_disable;
uniform float gunvolt_frames = 9.0;
uniform sampler2D copen_tex : filter_nearest, repeat_disable;
uniform float copen_frames = 8.0;
uniform float run_fps = 15.0;
uniform sampler2D text_tex : filter_linear, repeat_disable;

uniform vec4 gunvolt_color : source_color = vec4(0.3, 0.78, 1.0, 1.0);
uniform vec4 copen_color : source_color = vec4(1.0, 0.3, 0.47, 1.0);
uniform vec4 stroke_color : source_color = vec4(0.62, 0.54, 1.0, 1.0);
uniform vec4 backdrop_dark : source_color = vec4(0.01, 0.015, 0.04, 1.0);
uniform vec4 backdrop_light : source_color = vec4(0.07, 0.15, 0.3, 1.0);
uniform vec4 chevron_color : source_color = vec4(0.25, 0.47, 0.9, 1.0);

// Layout (p space: y from -0.5 at the top to 0.5 at the bottom, x scaled by the aspect ratio, 0 = centre)
uniform vec2 copen_pos = vec2(0.66, -0.13);
uniform vec2 gunvolt_pos = vec2(0.56, 0.2);
uniform float runner_height = 0.4;
// The text texture: its glyphs start `text_pad` (fraction of its width) from the left and stand on the row
// `text_baseline` (fraction of its height); CharacterSelectTransition lays the label out to match.
uniform float text_height = 0.17;
uniform float text_pad = 0.0167;
uniform float text_baseline = 0.75;
// Where the first letter starts, as a fraction of the screen width from the left edge
uniform float text_left = 0.06;
uniform float line_y = -0.17;
uniform float line_gap = 0.006;
// Chevron tip, as a fraction of the screen width from the right edge
uniform float chevron_tip = 0.16;

// Timeline, in seconds
uniform float line_time = 0.14;
uniform float cover_time = 0.22;
uniform float chevron_in = 0.12;
uniform float copen_in = 0.2;
uniform float gunvolt_in = 0.28;
uniform float write_start = 0.36;
uniform float write_time = 0.6;
uniform float fade_time = 0.5;

const float STEPS = 16.0;

float hash11(float n) {
	return fract(sin(n * 127.1) * 43758.5453);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	float a = hash11(dot(i, vec2(1.0, 57.0)));
	float b = hash11(dot(i + vec2(1.0, 0.0), vec2(1.0, 57.0)));
	float c = hash11(dot(i + vec2(0.0, 1.0), vec2(1.0, 57.0)));
	float d = hash11(dot(i + vec2(1.0, 1.0), vec2(1.0, 57.0)));
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float ease_out(float x) {
	x = clamp(x, 0.0, 1.0);
	return 1.0 - pow(1.0 - x, 3.0);
}

float cell_alpha(sampler2D tex, vec2 luv, float frame, float frames) {
	if (luv.x < 0.0 || luv.y < 0.0 || luv.x > 1.0 || luv.y > 1.0) {
		return 0.0;
	}
	return texture(tex, vec2((frame + luv.x) / frames, luv.y)).a;
}

// One runner: run cycle at `center`, a white silhouette with a crisp rim and soft light of `rim_col`.
void runner(vec2 p, sampler2D tex, float frames, vec2 center, float t, float start, vec3 rim_col, float phase,
		inout vec3 col) {
	float lt = t - start;
	if (lt < 0.0) {
		return;
	}
	vec2 ts = vec2(textureSize(tex, 0));
	vec2 cell = vec2(ts.x / frames, ts.y);
	vec2 size = vec2(runner_height * cell.x / cell.y, runner_height);
	// Dashes in from the left and settles
	center.x -= 0.25 * (1.0 - ease_out(lt / 0.22));
	vec2 luv = (p - center) / size + vec2(0.5, 0.5);
	if (luv.x < -0.05 || luv.y < -0.05 || luv.x > 1.05 || luv.y > 1.05) {
		return;
	}
	float frame = mod(floor(lt * run_fps + phase), frames);
	vec2 texel = 1.0 / cell;

	float body = cell_alpha(tex, luv, frame, frames);
	float rim = 0.0;
	float glow = 0.0;
	for (float i = 0.0; i < STEPS; i += 1.0) {
		float a = i / STEPS * TAU;
		vec2 d = vec2(cos(a), sin(a)) * texel;
		rim = max(rim, cell_alpha(tex, luv + d * 1.0, frame, frames));
		rim = max(rim, cell_alpha(tex, luv + d * 1.8, frame, frames));
		glow += cell_alpha(tex, luv + d * 3.5, frame, frames) * 0.5
				+ cell_alpha(tex, luv + d * 6.0, frame, frames) * 0.3
				+ cell_alpha(tex, luv + d * 9.0, frame, frames) * 0.2;
	}
	glow /= STEPS;

	float appear = smoothstep(0.0, 0.08, lt);
	float flicker = 0.9 + 0.1 * sin(t * 41.0 + phase * 2.3) * sin(t * 17.0 + phase);
	// Motion trail while dashing in
	float trail = 1.0 - smoothstep(0.1, 0.3, lt);

	col += rim_col * glow * 1.5 * flicker * appear * (1.0 + trail);
	col = mix(col, rim_col * 1.25, rim * (1.0 - body) * appear);
	// White silhouette, its colour creeping in at the edges
	vec3 fill = mix(vec3(1.0), mix(vec3(1.0), rim_col, 0.25), smoothstep(0.6, 1.0, 1.0 - glow));
	col = mix(col, fill, body * appear);
}

float text_alpha(vec2 tuv) {
	if (tuv.x < 0.0 || tuv.y < 0.0 || tuv.x > 1.0 || tuv.y > 1.0) {
		return 0.0;
	}
	return texture(text_tex, tuv).a;
}

void dispatch_text(vec2 p, float left_x, float t, inout vec3 col) {
	float lt = t - write_start;
	if (lt < 0.0) {
		return;
	}
	vec2 ts = vec2(textureSize(text_tex, 0));
	if (ts.x < 2.0) {
		return;
	}
	vec2 size = vec2(text_height * ts.x / ts.y, text_height);
	vec2 origin = vec2(left_x - text_pad * size.x, line_y - line_gap - text_baseline * size.y);
	vec2 tuv = (p - origin) / size;
	if (tuv.x < -0.03 || tuv.y < -0.15 || tuv.x > 1.03 || tuv.y > 1.15) {
		return;
	}
	vec2 texel = 1.0 / ts;

	float fill = text_alpha(tuv);
	float stroke = 0.0;
	float glow = 0.0;
	for (float i = 0.0; i < STEPS; i += 1.0) {
		float a = i / STEPS * TAU;
		vec2 d = vec2(cos(a), sin(a)) * texel;
		stroke = max(stroke, text_alpha(tuv + d * 3.0));
		stroke = max(stroke, text_alpha(tuv + d * 6.0));
		glow += text_alpha(tuv + d * 12.0) * 0.45 + text_alpha(tuv + d * 20.0) * 0.33 + text_alpha(tuv + d * 30.0) * 0.22;
	}
	glow /= STEPS;

	// Written left → right; freshly written letters flicker for a moment
	float w = clamp(lt / write_time, 0.0, 1.0);
	float edge = mix(-0.04, 1.04, w);
	float mask = smoothstep(edge + 0.006, edge - 0.006, tuv.x);
	float fresh = smoothstep(edge - 0.12, edge, tuv.x) * mask * (1.0 - step(1.0, w));
	mask *= 1.0 - fresh * 0.6 * step(0.5, hash11(floor(t * 30.0) + floor(tuv.x * 9.0)));
	float writing = 1.0 - smoothstep(0.85, 1.0, w);
	float pen = exp(-pow((tuv.x - edge) / 0.01, 2.0)) * writing;

	col += stroke_color.rgb * glow * 1.3 * mask;
	col = mix(col, stroke_color.rgb * 1.1, stroke * mask);
	col = mix(col, vec3(1.0), fill * mask);
	col += mix(stroke_color.rgb, vec3(1.0), 0.6) * pen * (stroke * 1.4 + glow * 2.0);
}

// Distance inside a ">" band: tip at (tip_x, tip_y), arms going back to the left at `slope`, `width` thick.
float chevron(vec2 p, float tip_x, float tip_y, float slope, float width) {
	float back = tip_x - slope * abs(p.y - tip_y) - p.x;
	return smoothstep(-0.003, 0.003, back) * smoothstep(width + 0.003, width - 0.003, back);
}

float chevron_edge(vec2 p, float tip_x, float tip_y, float slope, float width) {
	float back = tip_x - slope * abs(p.y - tip_y) - p.x;
	return exp(-pow(back / 0.004, 2.0)) + exp(-pow((back - width) / 0.004, 2.0));
}

void fragment() {
	if (threshold <= 0.0) {
		COLOR = vec4(0.0);
	} else {
		float t = threshold * duration;
		float aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
		vec2 p = vec2((SCREEN_UV.x - 0.5) * aspect, SCREEN_UV.y - 0.5);
		float half_w = aspect * 0.5;

		// 1. The light line shoots in from the left, then the screen opens from it
		float shoot = ease_out(t / line_time);
		float line_end = mix(-half_w - 0.1, half_w * 0.42, shoot);
		float c = clamp((t - line_time * 0.6) / cover_time, 0.0, 1.0);
		float open_h = 0.72 * ease_out(c);
		float dy = abs(p.y - line_y);
		float cover = smoothstep(open_h + 0.004, open_h - 0.004, dy) * step(0.001, c);
		float slit_edge = exp(-pow((dy - open_h) / 0.01, 2.0)) * step(0.001, c) * (1.0 - smoothstep(0.6, 1.0, c));

		// Backdrop: near black on the left, deep blue on the right, a slow fog drifting through
		float side = smoothstep(-half_w, half_w, p.x);
		vec3 col = mix(backdrop_dark.rgb, backdrop_light.rgb, side * side);
		float fog = vnoise(vec2(p.x * 3.0 + t * 0.25, p.y * 5.0)) * vnoise(vec2(p.x * 1.3 - t * 0.12, p.y * 2.0 + 3.0));
		col += backdrop_light.rgb * fog * 0.55 * side;
		col *= 1.0 - 0.35 * smoothstep(0.25, 0.5, abs(p.y));

		// Faint streaks in the fog (they're running right)
		float row = floor(p.y / 0.006);
		if (hash11(row) > 0.86) {
			float len = 0.1 + 0.35 * hash11(row + 3.1);
			float speed = 1.4 + 1.6 * hash11(row + 7.7);
			float span = aspect + 1.0;
			float head = fract(hash11(row + 1.9) - t * speed / span) * span - span * 0.5;
			float along = (p.x - head) / len;
			col += chevron_color.rgb * step(0.0, along) * step(along, 1.0) * (1.0 - along) * 0.18 * side;
		}

		// Chevrons slide in from the right
		float ch = ease_out((t - chevron_in) / 0.3);
		float tip = half_w - chevron_tip * aspect + (1.0 - ch) * 0.6;
		float tip_y = 0.06;
		float big = chevron(p, tip, tip_y, 0.42, 0.12);
		float thin = chevron(p, tip - 0.2, tip_y, 0.42, 0.018);
		float outer = chevron(p, tip + 0.1, tip_y, 0.42, 0.012);
		float edges = chevron_edge(p, tip, tip_y, 0.42, 0.12);
		col = mix(col, chevron_color.rgb * 0.75, big * 0.42);
		col = mix(col, chevron_color.rgb, (thin + outer) * 0.55);
		col += chevron_color.rgb * edges * 0.35;

		// The light line, under the text
		float along_line = smoothstep(line_end, line_end - 0.5, p.x) * smoothstep(-half_w - 0.2, -half_w + 0.1, p.x);
		float ly = p.y - line_y;
		float core = exp(-pow(ly / 0.0022, 2.0));
		float halo = exp(-pow(ly / 0.012, 2.0));
		vec3 line_col = mix(gunvolt_color.rgb, stroke_color.rgb, 0.5);
		float head_flare = exp(-pow((p.x - line_end) / 0.05, 2.0)) * halo * (1.0 - smoothstep(0.0, 0.2, t - line_time));
		col += (vec3(1.0) * core * 1.2 + line_col * halo * 0.7) * along_line;
		vec3 line_light = (vec3(1.0) * core + line_col * halo) * along_line + vec3(1.0) * head_flare * 2.0;

		// 2. The runners, both facing right
		runner(p, copen_tex, copen_frames, copen_pos, t, copen_in, copen_color.rgb, 3.0, col);
		runner(p, gunvolt_tex, gunvolt_frames, gunvolt_pos, t, gunvolt_in, gunvolt_color.rgb, 0.0, col);

		// 3. DISPATCH
		dispatch_text(p, -half_w + text_left * aspect, t, col);

		col += mix(stroke_color.rgb, vec3(1.0), 0.5) * slit_edge * 1.5;

		// 4. Fade to black
		float fade_start = duration - fade_time - 0.08;
		col *= 1.0 - smoothstep(fade_start, fade_start + fade_time, t);

		// Before the screen opens, only the line is drawn over the game
		float alpha = max(cover, max(slit_edge, clamp(max(core, halo * 0.7) * along_line + head_flare, 0.0, 1.0)));
		col = mix(line_light, col, cover);
		COLOR = vec4(col, alpha);
		if (threshold >= 0.995) {
			COLOR = vec4(0.0, 0.0, 0.0, 1.0);
		}
	}
}
