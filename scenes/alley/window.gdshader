// A window seen from the lane, drawn on a flat sheet in front of the wall: a frame and its bars,
// and behind the glass what there is.
// A shop (kind 0) is a room with depth: a lit back wall with lamps, and what stands in front of it
// on three planes, far, middle and near, each drawn where it would be seen from the camera (they
// slide against each other as you move: the far ones less), the far ones soft and pale in the
// room's haze, the near ones sharp and dark against the light. What the room holds is one of three:
// a bar (bottles on shelves, two stools, the counter with a till and a plant), a store room
// (a rack of boxes, cartons stacked, an open one in front), a workshop (tools on a pegboard,
// a step ladder, a workbench with a vice).
// A lit room (1): a curtain drawn to one side, a lamp's warm blot, a blind half down. A dark room
// (2): black glass, the sky's faint light, a streak of reflection. Unshaded: it gives its own light.
shader_type spatial;
render_mode unshaded, cull_back;

uniform int kind = 0;
uniform vec3 glow : source_color = vec3(1.0, 0.6, 0.3);
uniform float energy = 0.3;
uniform vec2 size = vec2(1.0, 1.0);   // metres: wide, high
uniform vec2 panes = vec2(2.0, 1.0);  // glass panes across and up
uniform float seed = 0.0;
uniform vec3 frame : source_color = vec3(0.08, 0.08, 0.09);

varying vec3 local;
varying vec3 eye; // the camera, in the sheet's own space (x right, y up, out of the glass +z)

void vertex() {
	local = VERTEX;
	eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
}

float hash(vec2 p) { return fract(sin(dot(p + seed, vec2(127.1, 311.7))) * 43758.5453); }

float rect(vec2 p, vec2 lo, vec2 hi, float b) { vec2 d = min(p - lo, hi - p); return smoothstep(-b, b, min(d.x, d.y)); }
float bar(vec2 p, vec2 a, vec2 c, float w, float b) {
	vec2 pa = p - a, ba = c - a;
	float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
	return smoothstep(w + b, w - b, length(pa - ba * h));
}
float disc(vec2 p, vec2 o, float r, float b) { return smoothstep(r + b, r - b, length(p - o)); }

// ---- A bar ----
float bar_far(vec2 p, float b) {
	float c = 0.0;
	for (int r = 0; r < 2; r++) {
		float base = 0.62 + float(r) * 0.33;
		c = max(c, rect(p, vec2(-1.0, base - 0.02), vec2(size.x + 1.0, base), b));
		float x = p.x / 0.075;
		float id = floor(x) + float(r) * 31.0;
		float k = hash(vec2(id, 1.0));
		float fx = fract(x) - 0.5;
		float y = p.y - base;
		if (k < 0.55) {
			float h = 0.13 + 0.07 * hash(vec2(id, 2.0));
			float w = y < h * 0.6 ? 0.22 : (y < h * 0.72 ? mix(0.22, 0.07, (y - h * 0.6) / (h * 0.12)) : 0.07);
			c = max(c, smoothstep(-b * 13.0, b * 13.0, w - abs(fx)) * step(0.0, y) * step(y, h));
		} else if (k < 0.8) {
			float h = 0.08 + 0.03 * hash(vec2(id, 3.0));
			c = max(c, rect(vec2(fx, y), vec2(-0.36, 0.0), vec2(0.36, h), b));
		}
	}
	return c;
}
float bar_mid(vec2 p, float b) {
	float c = 0.0;
	for (int i = 0; i < 2; i++) {
		float x = size.x * (0.3 + 0.38 * float(i)) + (hash(vec2(float(i), 4.0)) - 0.5) * 0.2;
		c = max(c, rect(p, vec2(x - 0.13, 0.52), vec2(x + 0.13, 0.57), b));
		c = max(c, bar(p, vec2(x - 0.09, 0.53), vec2(x - 0.13, -0.2), 0.012, b));
		c = max(c, bar(p, vec2(x + 0.09, 0.53), vec2(x + 0.13, -0.2), 0.012, b));
		c = max(c, bar(p, vec2(x - 0.12, 0.2), vec2(x + 0.12, 0.2), 0.008, b));
	}
	return c;
}
float bar_near(vec2 p, float b) {
	float c = rect(p, vec2(-1.0, -1.0), vec2(size.x + 1.0, 0.3), b);
	float tx = size.x * (0.25 + 0.5 * hash(vec2(9.0)));
	c = max(c, rect(p, vec2(tx - 0.1, 0.29), vec2(tx + 0.1, 0.36), b));
	c = max(c, rect(p, vec2(tx - 0.07, 0.35), vec2(tx + 0.05, 0.42), b));
	vec2 d = (p - vec2(size.x - 0.2, 0.47)) / vec2(0.13, 0.18);
	c = max(c, smoothstep(1.0 + b * 8.0, 1.0 - b * 8.0, length(d) + 0.25 * sin(atan(d.y, d.x) * 7.0)));
	return c;
}

// ---- A store room ----
float store_far(vec2 p, float b) {
	float c = 0.0;
	for (int i = 0; i < 3; i++) {
		float x = 0.12 + float(i) * (size.x - 0.24) * 0.5;
		c = max(c, rect(p, vec2(x - 0.015, -1.0), vec2(x + 0.015, 1.4), b));
	}
	for (int r = 0; r < 3; r++) {
		float base = 0.4 + float(r) * 0.36;
		c = max(c, rect(p, vec2(0.1, base - 0.02), vec2(size.x - 0.1, base), b));
		float x = (p.x - 0.12) / 0.24;
		float id = floor(x) + float(r) * 17.0;
		float h = 0.12 + 0.18 * hash(vec2(id, 5.0));
		float w = 0.3 + 0.18 * hash(vec2(id, 6.0));
		if (hash(vec2(id, 7.0)) < 0.75) c = max(c, rect(vec2(fract(x) - 0.5, p.y - base), vec2(-w, 0.0), vec2(w, h), b));
	}
	return c;
}
float store_mid(vec2 p, float b) {
	float c = 0.0;
	for (int col = 0; col < 2; col++) {
		float x = size.x * (col == 0 ? 0.28 : 0.72);
		float y = -0.1;
		int count = col == 0 ? 4 : 3;
		for (int i = 0; i < 4; i++) {
			if (i >= count) break;
			float h = 0.22 + 0.12 * hash(vec2(float(col), float(i) + 11.0));
			float w = 0.18 + 0.08 * hash(vec2(float(col), float(i) + 21.0));
			float dx = (hash(vec2(float(col), float(i) + 31.0)) - 0.5) * 0.08;
			c = max(c, rect(p, vec2(x + dx - w, y), vec2(x + dx + w, y + h - 0.01), b));
			y += h;
		}
	}
	return c;
}
float store_near(vec2 p, float b) {
	float x0 = size.x * (0.1 + 0.6 * hash(vec2(8.0)));
	float c = rect(p, vec2(x0, -1.0), vec2(x0 + 0.42, 0.2), b);
	c = max(c, bar(p, vec2(x0, 0.2), vec2(x0 - 0.12, 0.33), 0.01, b));
	c = max(c, bar(p, vec2(x0 + 0.42, 0.2), vec2(x0 + 0.55, 0.3), 0.01, b));
	return c;
}

// ---- A workshop ----
float shop_far(vec2 p, float b) {
	float board = rect(p, vec2(0.15, 0.5), vec2(size.x - 0.15, 1.15), b) * 0.35;
	float c = 0.0;
	int tools = int(clamp((size.x - 0.3) / 0.28, 2.0, 8.0));
	for (int i = 0; i < 8; i++) {
		if (i >= tools) break;
		float x = 0.3 + float(i) * 0.28;
		int t = int(hash(vec2(float(i), 12.0)) * 4.0);
		if (t == 0) { // a hammer
			c = max(c, bar(p, vec2(x, 0.62), vec2(x, 0.95), 0.012, b));
			c = max(c, rect(p, vec2(x - 0.06, 0.93), vec2(x + 0.06, 0.98), b));
		} else if (t == 1) { // a spanner
			c = max(c, bar(p, vec2(x, 0.6), vec2(x, 0.95), 0.012, b));
			c = max(c, disc(p, vec2(x, 0.98), 0.035, b) * (1.0 - disc(p, vec2(x, 1.0), 0.018, b)));
		} else if (t == 2) { // a saw
			c = max(c, rect(p, vec2(x - 0.04, 0.6), vec2(x + 0.04, 0.95), b) * step(p.x - x + 0.04, (p.y - 0.6) * 0.3 + 0.08));
			c = max(c, rect(p, vec2(x - 0.05, 0.95), vec2(x + 0.05, 1.03), b));
		} else { // a coil of rope
			float r = length(p - vec2(x, 0.82));
			c = max(c, smoothstep(0.03 + b, 0.03 - b, abs(r - 0.08)));
		}
	}
	return max(board, c);
}
float shop_mid(vec2 p, float b) {
	float x = size.x * (0.35 + 0.35 * hash(vec2(13.0)));
	float c = bar(p, vec2(x - 0.2, -0.2), vec2(x - 0.05, 1.2), 0.018, b);
	c = max(c, bar(p, vec2(x + 0.2, -0.2), vec2(x + 0.05, 1.2), 0.018, b));
	for (int i = 0; i < 5; i++) {
		float y = 0.05 + float(i) * 0.25;
		float half_w = mix(0.2, 0.05, (y + 0.2) / 1.4);
		c = max(c, bar(p, vec2(x - half_w, y), vec2(x + half_w, y), 0.012, b));
	}
	return c;
}
float shop_near(vec2 p, float b) {
	float w = size.x * 0.5;
	float x0 = hash(vec2(14.0)) < 0.5 ? -0.2 : size.x - w + 0.2;
	float c = rect(p, vec2(x0, 0.3), vec2(x0 + w, 0.36), b);
	c = max(c, rect(p, vec2(x0 + 0.05, -1.0), vec2(x0 + 0.09, 0.3), b));
	c = max(c, rect(p, vec2(x0 + w - 0.09, -1.0), vec2(x0 + w - 0.05, 0.3), b));
	c = max(c, rect(p, vec2(x0 + w * 0.4, 0.36), vec2(x0 + w * 0.4 + 0.1, 0.44), b));
	return c;
}

float scene_layer(int scene, int layer, vec2 p, float b) {
	if (scene == 0) return layer == 0 ? bar_far(p, b) : layer == 1 ? bar_mid(p, b) : bar_near(p, b);
	if (scene == 1) return layer == 0 ? store_far(p, b) : layer == 1 ? store_mid(p, b) : store_near(p, b);
	return layer == 0 ? shop_far(p, b) : layer == 1 ? shop_mid(p, b) : shop_near(p, b);
}

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	vec2 m = uv * size; // metres from the bottom left
	vec3 c;
	if (kind == 0) {
		vec3 v = normalize(eye - local);
		vec2 slant = v.xy / max(v.z, 0.08);
		int scene = int(hash(vec2(17.0)) * 3.0);
		// The back wall, 1.3 m in: lit, darker at its sides; lamps hanging inside.
		vec2 wall = local.xy - slant * 1.3 + size * 0.5;
		vec3 light = glow * energy * (0.5 + 0.7 * clamp(wall.y / size.y, 0.0, 1.2)) * (0.55 + 0.45 * sin(clamp(wall.x / size.x, 0.0, 1.0) * 3.14159));
		vec2 hang = local.xy - slant * 0.8 + size * 0.5;
		for (int i = 0; i < 3; i++) {
			vec2 lamp = vec2((float(i) + 0.5) / 3.0 * size.x, size.y * 0.86);
			light += glow * energy * 1.4 * exp(-dot(hang - lamp, hang - lamp) * 50.0);
			if (abs(hang.x - lamp.x) < 0.006 && hang.y > lamp.y) light *= 0.4;
		}
		c = light;
		// Far, middle and near: each further in is softer and paler in the haze.
		float far = scene_layer(scene, 0, local.xy - slant * 1.05 + size * 0.5, 0.02);
		c = mix(c, c * 0.5 + glow * energy * 0.12, far * 0.8);
		float mid = scene_layer(scene, 1, local.xy - slant * 0.55 + size * 0.5, 0.008);
		c = mix(c, c * 0.18, mid * 0.9);
		float near = scene_layer(scene, 2, local.xy - slant * 0.15 + size * 0.5, 0.003);
		c = mix(c, c * 0.06, near);
	} else if (kind == 1) {
		c = glow * energy;
		// A lamp somewhere inside.
		vec2 lamp = vec2(0.3 + 0.4 * hash(vec2(1.0)), 0.6);
		c *= 0.45 + 0.9 * exp(-dot(uv - lamp, uv - lamp) * 9.0);
		// A curtain to one side, in folds.
		bool left = hash(vec2(2.0)) < 0.5;
		float x = left ? uv.x : 1.0 - uv.x;
		float drawn = 0.25 + 0.15 * hash(vec2(3.0));
		if (x < drawn) c = glow * energy * (0.35 + 0.25 * sin(x * 70.0)) * vec3(1.0, 0.85, 0.75);
		// A blind half down, in slats.
		float down = 1.0 - 0.45 * hash(vec2(4.0));
		if (uv.y > down) c *= 0.55 + 0.25 * step(0.5, fract(m.y * 30.0));
	} else {
		// Dark: the sky's faint light, more up; a streak of reflection across.
		c = vec3(0.02, 0.025, 0.045) + vec3(0.03, 0.035, 0.06) * uv.y;
		float streak = smoothstep(0.08, 0.0, abs(uv.x - uv.y * 0.6 - 0.2 - 0.3 * hash(vec2(5.0))));
		c += vec3(0.05, 0.06, 0.09) * streak;
	}
	// The frame round it and the bars between its panes.
	vec2 e = min(m, size - m);
	float border = step(min(e.x, e.y), 0.045);
	vec2 p = fract(uv * panes);
	vec2 bars2 = min(p, 1.0 - p) / panes * size;
	float bars = step(min(bars2.x, bars2.y), 0.016);
	c = mix(c, frame, max(border, bars));
	ALBEDO = c;
}
