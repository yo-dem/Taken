// A window seen from the lane, drawn on a flat sheet in front of the wall: a frame and its bars,
// and behind the glass what there is.
// A shop (kind 0) is a room with depth: a lit back wall with lamps, and what stands in front of it
// on three planes, far, middle and near, each drawn where it would be seen from the camera (they
// slide against each other as you move: the far ones less), the far ones soft and pale in the
// room's haze, the near ones sharp and dark against the light. What the room holds is one of three:
// a bar (bottles on shelves, two stools, the counter with a till and a plant), a store room
// (a rack of boxes, cartons stacked, an open one in front), a workshop (tools on a pegboard,
// a step ladder, a workbench with a vice).
// A lit room (1) and a dark one (2): window_room.gdshaderinc. An open door (3). Unshaded: it gives its own light.
shader_type spatial;
render_mode unshaded, cull_back;

uniform int kind = 0;
uniform vec3 glow : source_color = vec3(1.0, 0.6, 0.3);
uniform float energy = 0.3;
uniform vec2 size = vec2(1.0, 1.0);   // metres: wide, high
uniform vec2 panes = vec2(2.0, 1.0);  // glass panes across and up
uniform float seed = 0.0;
uniform int scene = -1;              // what a shop holds (0..5), or -1: by chance
uniform vec3 frame : source_color = vec3(0.08, 0.08, 0.09);

#include "res://scenes/alley/window_room.gdshaderinc"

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

// A room in true perspective: what is met first, going in from a place on the glass, of its back wall (deep in), ceiling, floor
// (low, below the sill) and side walls (beside the glass). Gives where (metres; z inward) and which: 0 back, 1 ceiling, 2 floor, 3 side.
vec4 room_box(vec2 m, vec2 slant, float deep, float high, float low, float beside) {
	float up_ = slant.y < -0.001 ? (high - m.y) / -slant.y : 99.0, down = slant.y > 0.001 ? (m.y - low) / slant.y : 99.0;
	float side = slant.x > 0.001 ? (m.x + beside) / slant.x : slant.x < -0.001 ? (size.x + beside - m.x) / -slant.x : 99.0;
	float d = min(min(deep, up_), min(down, side));
	return vec4(m - slant * d, d, d >= deep ? 0.0 : d >= up_ ? 1.0 : d >= down ? 2.0 : 3.0);
}

// Old boards on a wall or a floor: no two as wide, each its own shade, thin gaps.
float planks(float x, float wide, float b) {
	float n = x / wide + 0.3 * sin(x * 2.1 / wide * 0.7 + seed), id = floor(n), gap = min(n - id, id + 1.0 - n) * wide;
	return (0.78 + 0.34 * hash(vec2(id, 71.0))) * (1.0 - 0.5 * smoothstep(0.006 + b, 0.001, gap));
}

// The head of a neighbour's stair, seen through its open door (3): boards, a bulb, a coat and an umbrella on their hooks, steps going down.
vec3 stair_head(vec2 m, vec2 slant, float b) {
	vec4 r = room_box(m, slant, 0.95, size.y + 0.12, 0.0, 0.14);
	vec2 bulb = m - slant * 0.55 - vec2(size.x * 0.42, size.y - 0.16);
	vec3 from = vec3(r.xy, r.z) - vec3(size.x * 0.42, size.y - 0.16, 0.55);
	vec3 light = glow * energy * (0.1 + 0.42 / (0.35 + 2.4 * dot(from, from)));
	vec3 c = light;
	if (r.w < 0.5) {
		c *= vec3(0.95, 0.74, 0.55) * planks(r.x, 0.13, b * 2.0);
		c *= r.y < 0.42 ? 0.62 : 1.0;
		// A rail with hooks; a coat, an umbrella.
		c = mix(c, light * 0.32, room_rect(r.xy, vec2(-1.0, 0.93), vec2(2.0, 0.965), b * 2.0));
		vec2 q = r.xy - vec2(size.x * 0.68, 0.92);
		float coat = smoothstep(-b * 2.0, b * 2.0, mix(0.03, 0.115, smoothstep(0.0, 0.12, -q.y)) + 0.012 * sin(q.y * 23.0) - abs(q.x)) * step(q.y, 0.0) * smoothstep(-0.52 - 0.02 * sin(q.x * 40.0), -0.5, q.y);
		c = mix(c, light * vec3(0.2, 0.27, 0.36) * (0.75 + 0.35 * sin(q.x * 60.0 + q.y * 4.0)), coat);
		q = r.xy - vec2(size.x * 0.2, 0.92);
		float brolly = smoothstep(-b * 2.0, b * 2.0, mix(0.01, 0.036, smoothstep(-0.5, -0.12, q.y)) - abs(q.x)) * step(q.y, -0.08) * step(-0.55, q.y);
		c = mix(c, light * vec3(0.5, 0.13, 0.1), brolly);
	} else if (r.w < 1.5) c *= 0.5;
	else if (r.w < 2.5) c = r.z < 0.3 ? c * vec3(0.7, 0.52, 0.4) * planks(r.z, 0.1, b * 2.0) : light * (0.5 - 0.42 * smoothstep(0.3, 0.8, r.z)) * (fract((r.z - 0.3) / 0.14) < 0.22 ? 1.0 : 0.35);
	else c *= vec3(0.8, 0.62, 0.47) * planks(r.z, 0.15, b * 2.0) * 0.7;
	return c + glow * energy * (2.2 * smoothstep(0.034, 0.024, length(bulb)) + 0.22 * exp(-dot(bulb, bulb) * 30.0));
}

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	vec2 m = uv * size; // metres from the bottom left
	vec3 c;
	if (kind == 0) {
		vec3 v = normalize(eye - local);
		vec2 slant = v.xy / max(v.z, 0.08);
		int holds = scene >= 0 ? scene : int(hash(vec2(17.0)) * 6.0);
		// The room, 1.3 m deep: its back wall, lit, with darker boards below, beams across its ceiling, its sides; lamps hanging inside.
		float b_ = max(length(fwidth(m)) * 0.5, 0.0008);
		vec4 r = room_box(m, slant, 1.3, size.y + 0.1, -0.5, 0.2);
		vec2 wall = local.xy - slant * 1.3 + size * 0.5;
		vec3 light = glow * energy * (0.42 + 0.7 * clamp(wall.y / size.y, 0.0, 1.0)) * (0.55 + 0.45 * sin(clamp(wall.x / size.x, 0.0, 1.0) * 3.14159));
		vec2 hang = local.xy - slant * 0.8 + size * 0.5;
		// One to four lamps, hung at a height of their own; the wall a shade warmer or colder.
		light *= mix(vec3(1.0), vec3(1.15, 0.95, 0.8), hash(vec2(18.0))) * (0.75 + 0.5 * hash(vec2(19.0)));
		vec3 made = r.w < 0.5 ? (r.y < 0.3 ? vec3(0.62, 0.52, 0.46) * planks(r.x, 0.14, b_ * 2.0) : vec3(0.92 + 0.1 * sin(r.x * 1.7 + seed) * sin(r.y * 2.3)))
				: r.w < 1.5 ? vec3(0.62, 0.52, 0.45) * (abs(fract(r.z / 0.42 + 0.3) - 0.5) < 0.13 ? 0.42 : planks(r.x, 0.2, b_ * 2.0))
				: r.w < 2.5 ? vec3(0.4, 0.33, 0.28) * planks(r.x, 0.16, b_ * 2.0) : vec3(0.72, 0.68, 0.64) * (0.6 + 0.3 * r.z);
		vec3 room_light = light * made;
		int lamps = 1 + int(hash(vec2(20.0)) * 4.0);
		float drop = 0.78 + 0.12 * hash(vec2(21.0));
		for (int i = 0; i < 4; i++) {
			if (i >= lamps) break;
			vec2 lamp = vec2((float(i) + 0.5) / float(lamps) * size.x, size.y * drop);
			room_light += made * glow * energy * 0.5 * exp(-dot(r.xy - lamp, r.xy - lamp) * 5.0);
			if (abs(hang.x - lamp.x) < 0.005 && hang.y > lamp.y) room_light *= 0.4;
		}
		// Each lamp under a shade of its own.
		c = room_light;
		for (int i = 0; i < lamps; i++) {
			vec2 h = hang - vec2((float(i) + 0.5) / float(lamps) * size.x, size.y * drop);
			c += glow * energy * 0.6 * exp(-dot(h, h) * 22.0);
			float shade = smoothstep(-b_, b_, mix(0.095, 0.025, clamp(h.y / 0.075, 0.0, 1.0)) - abs(h.x)) * step(0.0, h.y) * step(h.y, 0.075);
			c = mix(c, glow * energy * vec3(0.32, 0.26, 0.22), shade);
			c += glow * energy * 1.6 * smoothstep(0.03, 0.02, length(h + vec2(0.0, 0.004))) * step(h.y, 0.0);
		}
		// Far, middle and near: each further in is softer and paler in the haze.
		float wide_ = size.x * 3.0 + seed;
		vec2 q = local.xy - slant * 1.05 + size * 0.5;
		float far = scene_layer(holds, 0, q, 0.012), lit = clamp(far - scene_layer(holds, 0, q + vec2(0.006, 0.016), 0.012), 0.0, 1.0);
		vec3 hue = 0.62 + 0.38 * cos(vec3(0.0, 1.7, 3.4) + hash(vec2(floor(q.x / 0.15), floor(q.y / 0.33))) * 6.28);
		if (holds == 1) hue = mix(vec3(0.95, 0.68, 0.42), vec3(0.62, 0.46, 0.34), hash(floor(q / vec2(0.24, 0.36)))); // cartons
		if (holds == 3 && q.y < 0.63) hue = vec3(1.15, 1.12, 1.05); // washing machines, white
		c = mix(c, light * (0.2 + 0.5 * hue) + glow * energy * 0.05, far * 0.85) + light * lit * 0.5;
		q = local.xy - slant * 0.55 + size * 0.5;
		float mid = scene_layer(holds, 1, q, 0.006);
		lit = clamp(mid - scene_layer(holds, 1, q + vec2(0.006, 0.014), 0.006), 0.0, 1.0);
		hue = 0.6 + 0.4 * cos(vec3(0.0, 0.9, 1.9) + sin(q.x * 2.0 + wide_) * 2.0);
		if (holds == 1) hue = vec3(0.95, 0.66, 0.42);
		float body = scene_layer(holds, 1, q + vec2(-0.012, -0.01), 0.07), other = scene_layer(holds, 1, q + vec2(0.05, 0.03), 0.05);
		c = mix(c, light * hue * (0.07 + 0.42 * body * body * (1.15 - 0.75 * other)) * (0.9 + 0.16 * sin(q.x * 70.0 + 3.0 * sin(q.y * 6.0)) * body), mid * 0.97) + light * lit * 0.4;
		q = local.xy - slant * 0.15 + size * 0.5;
		float near = scene_layer(holds, 2, q, 0.003);
		lit = clamp(near - scene_layer(holds, 2, q + vec2(0.004, 0.01), 0.003), 0.0, 1.0);
		float bulk = scene_layer(holds, 2, q + vec2(0.0, 0.012), 0.05);
		c = mix(c, light * vec3(0.3, 0.2, 0.15) * (0.25 + 0.6 * bulk), near) + light * lit * 0.4;
		// The glass itself: dull toward its edges, the lane hardly seen in it.
		vec2 e_ = min(m, size - m);
		c *= 0.72 + 0.28 * smoothstep(0.0, 0.22, min(e_.x, e_.y));
		c += vec3(0.012, 0.014, 0.022) * smoothstep(0.35, 0.9, sin((uv.x + uv.y * 0.6) * 5.0 + seed) * 0.5 + 0.5);
	} else {
		vec3 v = normalize(eye - local);
		vec2 slant = v.xy / max(v.z, 0.1);
		float b = max(length(fwidth(m)) * 0.5, 0.0008);
		c = kind == 3 ? stair_head(m, slant, b) : kind == 1 ? lit_room(m, size, slant, glow * energy * 1.7, seed, b) : dark_room(m, size, slant, seed, b);
	}
	// The frame round it and the bars between its panes: rounded, lighter where they look up, their shadow on the glass.
	vec2 e = min(m, size - m), g = abs(fract(uv * panes) - 0.5) / panes * size, to = size / panes * 0.5 - g;
	float edge = min(e.x, e.y) - 0.045, bars = min(to.x, to.y) - 0.013, d = min(edge, bars), soft = max(length(fwidth(m)) * 0.5, 0.0005);
	if (kind != 3) c *= 0.6 + 0.4 * smoothstep(0.0, 0.05, d);
	float up_ = edge < bars ? (e.y < e.x ? (m.y < size.y * 0.5 ? 1.0 : -0.6) : 0.0) : (to.y < to.x ? sign(fract(uv.y * panes.y) - 0.5) * -1.0 : 0.3);
	float round_ = edge < bars ? smoothstep(-0.045, 0.0, edge) : smoothstep(-0.013, 0.0, bars);
	vec3 wood = mix(frame, kind == 0 ? frame : frame * mix(vec3(1.0), room_cloth(40.0, seed) * 2.4, 0.7), 0.8);
	c = mix(c, wood * (0.8 + 0.5 * up_ * round_) + glow * energy * 0.05 * round_, smoothstep(soft, -soft, d) * (kind == 3 ? 0.0 : 1.0));
	ALBEDO = c;
}
