// A window seen from the lane, drawn on a flat sheet in front of the wall: a frame and its bars,
// and behind the glass what there is.
// A shop (kind 0) is only a room's shell here: back wall, floor, ceiling, sides, lit by its lamps with the shadows of its things, which are
// real ones: Alley.Shops.cs, behind_glass.gdshader.
// A lit room (1) and a dark one (2): window_room.gdshaderinc. An open door (3). Unshaded: it gives its own light.
shader_type spatial;
render_mode unshaded, cull_back;

uniform int kind = 0;
uniform vec3 glow : source_color = vec3(1.0, 0.6, 0.3);
uniform float energy = 0.3;
uniform vec2 size = vec2(1.0, 1.0);   // metres: wide, high
uniform vec2 panes = vec2(2.0, 1.0);  // glass panes across and up
uniform float seed = 0.0;
uniform int lamps = 2;               // a shop's: how many, how high (of the glass's height), and the shadows in it
uniform float drop = 0.85;
uniform sampler3D shadows : filter_linear, repeat_disable;
uniform vec3 frame : source_color = vec3(0.08, 0.08, 0.09);

#include "res://scenes/alley/window_room.gdshaderinc"
#include "res://scenes/alley/shop_glass.gdshaderinc"

varying vec3 local;
varying vec3 eye; // the camera, in the sheet's own space (x right, y up, out of the glass +z)

void vertex() {
	local = VERTEX;
	eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
}

float hash(vec2 p) { return fract(sin(dot(p + seed, vec2(127.1, 311.7))) * 43758.5453); }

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
		// The room, 1.3 m deep: its back wall, lit, with darker boards below, beams across its ceiling, its sides; lamps hanging inside.
		float b_ = max(length(fwidth(m)) * 0.5, 0.0008);
		vec4 r = room_box(m, slant, 1.3, size.y + 0.1, -0.5, 0.2);
		vec3 made = r.w < 0.5 ? (r.y < 0.3 ? vec3(0.62, 0.52, 0.46) * planks(r.x, 0.14, b_ * 2.0) : vec3(0.92 + 0.1 * sin(r.x * 1.7 + seed) * sin(r.y * 2.3)))
				: r.w < 1.5 ? vec3(0.62, 0.52, 0.45) * (abs(fract(r.z / 0.42 + 0.3) - 0.5) < 0.13 ? 0.42 : planks(r.x, 0.2, b_ * 2.0))
				: r.w < 2.5 ? vec3(0.4, 0.33, 0.28) * planks(r.x, 0.16, b_ * 2.0) : vec3(0.72, 0.68, 0.64) * (0.6 + 0.3 * r.z);
		vec3 n = r.w < 0.5 ? vec3(0.0, 0.0, -1.0) : r.w < 1.5 ? vec3(0.0, -1.0, 0.0) : r.w < 2.5 ? vec3(0.0, 1.0, 0.0) : vec3(sign(slant.x), 0.0, 0.0);
		c = made * shop_light(r.xyz, n);
		c = shop_glass(mix(c, glow * energy * 0.35, 0.07 * r.z), m, max(length(fwidth(m)) * 0.5, 0.0005));
	} else {
		vec3 v = normalize(eye - local);
		vec2 slant = v.xy / max(v.z, 0.1);
		float b = max(length(fwidth(m)) * 0.5, 0.0008);
		c = kind == 3 ? stair_head(m, slant, b) : kind == 1 ? lit_room(m, size, slant, glow * energy * 1.7, seed, b) : dark_room(m, size, slant, seed, b);
	}
	// The frame round it and the bars between its panes: rounded, lighter where they look up, their shadow on the glass.
	if (kind != 0) {
		vec2 e = min(m, size - m), g = abs(fract(uv * panes) - 0.5) / panes * size, to = size / panes * 0.5 - g;
		float edge = min(e.x, e.y) - 0.045, bars = min(to.x, to.y) - 0.013, d = min(edge, bars), soft = max(length(fwidth(m)) * 0.5, 0.0005);
		if (kind != 3) c *= 0.6 + 0.4 * smoothstep(0.0, 0.05, d);
		float up_ = edge < bars ? (e.y < e.x ? (m.y < size.y * 0.5 ? 1.0 : -0.6) : 0.0) : (to.y < to.x ? sign(fract(uv.y * panes.y) - 0.5) * -1.0 : 0.3);
		float round_ = edge < bars ? smoothstep(-0.045, 0.0, edge) : smoothstep(-0.013, 0.0, bars);
		vec3 wood = mix(frame, frame * mix(vec3(1.0), room_cloth(40.0, seed) * 2.4, 0.7), 0.8);
		c = mix(c, wood * (0.8 + 0.5 * up_ * round_) + glow * energy * 0.05 * round_, smoothstep(soft, -soft, d) * (kind == 3 ? 0.0 : 1.0));
	}
	ALBEDO = c;
}
