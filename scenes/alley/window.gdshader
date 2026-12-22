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
uniform int scene = -1;              // what a shop holds (0..5), or -1: by chance
uniform vec3 frame : source_color = vec3(0.3, 0.24, 0.27);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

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

// ---- A laundry ----
float laundry_far(vec2 p, float b) {
	// A row of machines along the back, their round doors light, a shelf of soap over them.
	float c = rect(p, vec2(-1.0, -1.0), vec2(size.x + 1.0, 0.62), b) * 0.8;
	float x = p.x / 0.42;
	vec2 door = vec2((floor(x) + 0.5) * 0.42, 0.36);
	c *= 1.0 - 0.7 * disc(p, door, 0.12, b) * (1.0 - disc(p, door, 0.09, b));
	c = max(c, rect(p, vec2(-1.0, 0.9), vec2(size.x + 1.0, 0.92), b));
	float k = floor(p.x / 0.12);
	if (hash(vec2(k, 40.0)) < 0.6) c = max(c, rect(vec2(fract(p.x / 0.12) - 0.5, p.y), vec2(-0.3, 0.92), vec2(0.3, 0.92 + 0.06 + 0.05 * hash(vec2(k, 41.0))), b));
	return c;
}
float laundry_mid(vec2 p, float b) {
	// A basket on a table, a chair.
	float x = size.x * (0.25 + 0.5 * hash(vec2(42.0)));
	float c = rect(p, vec2(x - 0.3, 0.5), vec2(x + 0.3, 0.54), b);
	c = max(c, bar(p, vec2(x - 0.27, 0.5), vec2(x - 0.27, -0.2), 0.012, b));
	c = max(c, bar(p, vec2(x + 0.27, 0.5), vec2(x + 0.27, -0.2), 0.012, b));
	c = max(c, rect(p, vec2(x - 0.14, 0.54), vec2(x + 0.14, 0.68), b));
	float y = x + (x > size.x * 0.5 ? -0.55 : 0.55);
	c = max(c, rect(p, vec2(y - 0.12, 0.3), vec2(y + 0.12, 0.33), b));
	c = max(c, bar(p, vec2(y + 0.1, 0.3), vec2(y + 0.12, 0.62), 0.012, b));
	c = max(c, bar(p, vec2(y - 0.1, 0.3), vec2(y - 0.1, -0.2), 0.01, b));
	c = max(c, bar(p, vec2(y + 0.1, 0.3), vec2(y + 0.1, -0.2), 0.01, b));
	return c;
}
float laundry_near(vec2 p, float b) {
	// A machine right at the glass, its round door big.
	float x0 = hash(vec2(43.0)) < 0.5 ? 0.05 : size.x - 0.5;
	float c = rect(p, vec2(x0, -1.0), vec2(x0 + 0.45, 0.5), b);
	vec2 door = vec2(x0 + 0.225, 0.26);
	c *= 1.0 - disc(p, door, 0.15, b) * (1.0 - disc(p, door, 0.12, b) * 0.7);
	return c;
}

// ---- A clothes shop ----
float clothes_far(vec2 p, float b) {
	// A rail of hanging clothes along the back: shoulders, sleeves, lengths that vary.
	float c = rect(p, vec2(-1.0, 1.08), vec2(size.x + 1.0, 1.1), b);
	float x = p.x / 0.16;
	float id = floor(x);
	float fx = (fract(x) - 0.5) * 0.16;
	float len = 0.35 + 0.35 * hash(vec2(id, 50.0));
	float y = 1.06 - p.y;
	if (hash(vec2(id, 51.0)) < 0.8) {
		float w = y < 0.06 ? mix(0.02, 0.065, y / 0.06) : 0.065 - 0.01 * y;
		c = max(c, smoothstep(b, -b, abs(fx) - w) * step(0.0, y) * step(y, len));
	}
	return c;
}
float clothes_mid(vec2 p, float b) {
	// A dummy on a stand: head, shoulders, a dress flaring down.
	float x = size.x * (0.3 + 0.4 * hash(vec2(52.0)));
	float c = disc(p, vec2(x, 1.08), 0.07, b);
	c = max(c, bar(p, vec2(x, 1.0), vec2(x, 0.98), 0.03, b));
	float y = 0.95 - p.y;
	float w = y < 0.12 ? mix(0.15, 0.1, y / 0.12) : 0.1 + (y - 0.12) * 0.35;
	c = max(c, smoothstep(b, -b, abs(p.x - x) - w) * step(0.0, y) * step(y, 0.65));
	c = max(c, bar(p, vec2(x, 0.3), vec2(x, -0.2), 0.012, b));
	return c;
}
float clothes_near(vec2 p, float b) {
	// A low table with folded clothes piled on it.
	float x0 = size.x * (0.1 + 0.5 * hash(vec2(53.0)));
	float c = rect(p, vec2(x0, 0.28), vec2(x0 + 0.6, 0.32), b);
	c = max(c, rect(p, vec2(x0 + 0.04, -1.0), vec2(x0 + 0.08, 0.28), b));
	c = max(c, rect(p, vec2(x0 + 0.52, -1.0), vec2(x0 + 0.56, 0.28), b));
	for (int i = 0; i < 3; i++) {
		float h = 0.04 + 0.05 * hash(vec2(float(i), 54.0));
		float cx = x0 + 0.1 + float(i) * 0.17;
		c = max(c, rect(p, vec2(cx, 0.32), vec2(cx + 0.13, 0.32 + h), b));
	}
	return c;
}

// ---- A florist ----
float leaves(vec2 p, vec2 o, vec2 r, float lobes, float b) {
	vec2 d = (p - o) / r;
	return smoothstep(1.0 + b * 10.0, 1.0 - b * 10.0, length(d) + 0.22 * sin(atan(d.y, d.x) * lobes));
}
float florist_far(vec2 p, float b) {
	// Stepped shelves of pots, plants spilling over them.
	float c = 0.0;
	for (int r = 0; r < 3; r++) {
		float base = 0.4 + float(r) * 0.3;
		c = max(c, rect(p, vec2(-1.0, base - 0.02), vec2(size.x + 1.0, base), b));
		float x = p.x / 0.2;
		float id = floor(x) + float(r) * 13.0;
		float cx = (floor(x) + 0.5) * 0.2;
		if (hash(vec2(id, 60.0)) < 0.7) {
			c = max(c, rect(p, vec2(cx - 0.05, base), vec2(cx + 0.05, base + 0.08), b));
			c = max(c, leaves(p, vec2(cx, base + 0.15), vec2(0.08, 0.09) * (0.7 + 0.6 * hash(vec2(id, 61.0))), 5.0 + floor(hash(vec2(id, 62.0)) * 4.0), b));
		}
	}
	return c;
}
float florist_mid(vec2 p, float b) {
	// Buckets of cut flowers: stems up, heads round.
	float c = 0.0;
	for (int i = 0; i < 3; i++) {
		float x = size.x * (0.2 + 0.3 * float(i)) + (hash(vec2(float(i), 63.0)) - 0.5) * 0.15;
		c = max(c, rect(p, vec2(x - 0.1, -1.0), vec2(x + 0.1, 0.28), b));
		for (int k = 0; k < 5; k++) {
			float sx = x + (float(k) - 2.0) * 0.04;
			float top = 0.45 + 0.2 * hash(vec2(float(i * 5 + k), 64.0));
			c = max(c, bar(p, vec2(x + (float(k) - 2.0) * 0.015, 0.28), vec2(sx, top), 0.006, b));
			c = max(c, disc(p, vec2(sx, top), 0.03, b));
		}
	}
	return c;
}
float florist_near(vec2 p, float b) {
	// A big plant in a pot at the glass, its leaves long.
	float x = hash(vec2(65.0)) < 0.5 ? 0.25 : size.x - 0.25;
	float c = rect(p, vec2(x - 0.12, -1.0), vec2(x + 0.12, 0.25), b);
	for (int k = 0; k < 6; k++) {
		float a = -1.2 + float(k) * 0.48;
		vec2 tip = vec2(x + sin(a) * 0.35, 0.25 + cos(a) * 0.45 + 0.1);
		c = max(c, bar(p, vec2(x, 0.25), tip, 0.03 * (1.0 - 0.4 * abs(a)), b));
	}
	return c;
}

float scene_layer(int what, int layer, vec2 p, float b) {
	if (what == 0) return layer == 0 ? bar_far(p, b) : layer == 1 ? bar_mid(p, b) : bar_near(p, b);
	if (what == 1) return layer == 0 ? store_far(p, b) : layer == 1 ? store_mid(p, b) : store_near(p, b);
	if (what == 2) return layer == 0 ? shop_far(p, b) : layer == 1 ? shop_mid(p, b) : shop_near(p, b);
	if (what == 3) return layer == 0 ? laundry_far(p, b) : layer == 1 ? laundry_mid(p, b) : laundry_near(p, b);
	if (what == 4) return layer == 0 ? clothes_far(p, b) : layer == 1 ? clothes_mid(p, b) : clothes_near(p, b);
	return layer == 0 ? florist_far(p, b) : layer == 1 ? florist_mid(p, b) : florist_near(p, b);
}

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	vec2 m = uv * size; // metres from the bottom left
	vec3 c;
	if (kind == 0) {
		vec3 v = normalize(eye - local);
		vec2 slant = v.xy / max(v.z, 0.08);
		int holds = scene >= 0 ? scene : int(hash(vec2(17.0)) * 6.0);
		// The back wall, 1.3 m in: lit, darker at its sides; lamps hanging inside.
		vec2 wall = local.xy - slant * 1.3 + size * 0.5;
		vec3 light = glow * energy * (0.5 + 0.7 * clamp(wall.y / size.y, 0.0, 1.2)) * (0.55 + 0.45 * sin(clamp(wall.x / size.x, 0.0, 1.0) * 3.14159));
		vec2 hang = local.xy - slant * 0.8 + size * 0.5;
		// One to four lamps, hung at a height of their own; the wall a shade warmer or colder.
		light *= mix(vec3(1.0), vec3(1.15, 0.95, 0.8), hash(vec2(18.0))) * (0.75 + 0.5 * hash(vec2(19.0)));
		int lamps = 1 + int(hash(vec2(20.0)) * 4.0);
		float drop = 0.78 + 0.12 * hash(vec2(21.0));
		for (int i = 0; i < 4; i++) {
			if (i >= lamps) break;
			vec2 lamp = vec2((float(i) + 0.5) / float(lamps) * size.x, size.y * drop);
			light += glow * energy * 1.4 * exp(-dot(hang - lamp, hang - lamp) * 50.0);
			if (abs(hang.x - lamp.x) < 0.006 && hang.y > lamp.y) light *= 0.4;
		}
		c = light;
		// Far, middle and near: each further in is softer and paler in the haze.
		float far = scene_layer(holds, 0, local.xy - slant * 1.05 + size * 0.5, 0.02);
		c = mix(c, c * 0.5 + glow * energy * 0.12, far * 0.8);
		float mid = scene_layer(holds, 1, local.xy - slant * 0.55 + size * 0.5, 0.008);
		c = mix(c, c * 0.18, mid * 0.9);
		float near = scene_layer(holds, 2, local.xy - slant * 0.15 + size * 0.5, 0.003);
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
	// Tissue paper over the opening, the light behind it: its fibres, its creases, the shapes behind
	// only shadows on it.
	float fibre = texture(noise, vec2(m.x / 1.1 + seed, m.y / 0.35)).r * 0.6 + texture(noise, m / 0.22 + seed).r * 0.4;
	vec2 fold = abs(fract(m / vec2(0.47, 0.41) + 0.3) - 0.5);
	float folds = smoothstep(0.012, 0.0, min(fold.x * 0.47, fold.y * 0.41));
	c = kind == 2 ? c * 2.2 : max(c, glow * energy * 0.14);
	c *= (0.78 + 0.44 * fibre) * (1.0 - 0.16 * folds);
	// The frame round it and the bars between its panes.
	vec2 e = min(m, size - m);
	float border = step(min(e.x, e.y), 0.045);
	vec2 p = fract(uv * panes);
	vec2 bars2 = min(p, 1.0 - p) / panes * size;
	float bars = step(min(bars2.x, bars2.y), 0.016);
	c = mix(c, frame, max(border, bars));
	ALBEDO = c;
}
