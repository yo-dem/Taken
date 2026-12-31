// The little town seen from the roof (Alley.Town.cs): low houses under tiled roofs, blocks of flats, the ground between them.
// No light and no fog falls on it: the haze is in its colours, paler further away. Vertex colour: red for a roof,
// green for the ground; the houses are one mesh, a metre each way, set out at their own sizes.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled;

uniform vec3 wall : source_color = vec3(0.2, 0.17, 0.27);
uniform vec3 tiles : source_color = vec3(0.085, 0.085, 0.17);
uniform vec3 trim : source_color = vec3(0.26, 0.21, 0.24); // the wood round the windows
uniform vec3 haze : source_color = vec3(0.3, 0.29, 0.4); // the air in between, the same in the sky, the town, the mist
uniform float flats = 0.0; // 1: a block of flats, a lit gallery on each floor
uniform float haste = 1.0; // for checking: how many times quicker lights go on and off
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;

varying vec3 at;   // on the thing itself, in metres
varying vec3 whole; // its size
varying vec3 world;
varying flat vec3 facing;
varying flat float own;
varying vec3 to_eye; // from here to the camera, along the thing's own sides, in metres

#include "res://scenes/alley/window_room.gdshaderinc"

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float rect(vec2 p, vec2 lo, vec2 hi, float b) { return room_rect(p, lo, hi, b); }

// What a wall is made of, not what lies on it: boards laid over each other, upright boards, or smooth plaster, each house its own.
// Clean, a little uneven, as things far off by night are. (Along it, up from its foot), its eaves, how large a dot of the screen is there.
vec3 built(vec3 c, vec2 p, float high, float px) {
	float kind = fract(own * 13.7), soft = texture(noise, p * 0.02 + own * 7.0).r; // hardly any shade of its own
	if (flats > 0.5) {
		// Concrete, the edge of each floor.
		float floor_ = abs(fract(p.y / 1.15) - 0.06);
		c *= 1.0 + 0.3 * smoothstep(0.06, 0.03, floor_) * smoothstep(0.12, 0.04, px);
	} else if (kind < 0.45) {
		// Boards laid over each other: none quite level, their ends met at odd places, each of its own shade.
		float n = p.y / 0.17 + 0.35 * (texture(noise, vec2(p.x * 0.011, own * 5.0)).r - 0.5) + 0.12 * sin(floor(p.y / 0.17) * 2.4 + own * 9.0), row = floor(n), lap = n - row;
		float ends = p.x / 1.9 + hash(vec2(row, own * 17.0)) * 3.0, board = floor(ends);
		float near = smoothstep(0.08, 0.025, px);
		c *= mix(1.0, 0.8 + 0.4 * hash(vec2(row, board + own * 31.0)), near) * (1.0 + (0.08 - 0.34 * smoothstep(0.8, 1.0, lap)) * near);
		c *= 1.0 - 0.4 * near * smoothstep(0.012 + px, 0.004, abs(ends - board - 0.5) * 1.9 * step(hash(vec2(row, board)), 0.7) + step(0.7, hash(vec2(row, board))));
		c *= 1.0 + (texture(noise, vec2(p.x * 0.05, n * 0.9)).r - 0.5) * 0.5 * near;
	} else if (kind < 0.75) {
		// Old planks: narrow and wide ones, grain down them, some paler where they were changed.
		float bent = p.x / 0.27 + 0.9 * (texture(noise, vec2(p.x * 0.085 + own * 3.0, 0.3)).r - 0.5) + 0.04 * sin(p.y * 1.3 + p.x * 5.0), n = floor(bent);
		float gap = min(bent - n, n + 1.0 - bent) * 0.27, one = hash(vec2(n, own * 31.0));
		float near = smoothstep(0.09, 0.03, px);
		c *= vec3(0.95, 0.8, 0.74) * mix(1.0, 0.76 + 0.42 * one + 0.25 * step(0.9, one), near);
		c *= 1.0 + (texture(noise, vec2(p.x * 0.8 + one * 5.0, p.y * 0.035 + one)).r - 0.5) * 0.7 * near;
		c *= 1.0 - (0.15 + 0.3 * hash(vec2(n, own * 7.0))) * smoothstep(0.016 + px * 0.5, 0.003, gap) * near;
	} else c *= vec3(1.22, 1.18, 1.14) * (0.88 + 0.24 * texture(noise, p * 0.09 + own).r);
	if (flats < 0.5) {
		c = mix(vec3(dot(c, vec3(0.33))) * 0.72, c, smoothstep(0.3, 0.34, p.y)); // its footing
		c *= 1.0 - 0.35 * smoothstep(0.035, 0.015, abs(p.y - high * 0.5)) * smoothstep(0.1, 0.03, px); // a band between the floors
	}
	c *= 0.93 + 0.14 * soft;
	return c * mix(0.55, 1.0, smoothstep(0.0, 0.7, high - p.y)); // in the shade of its eaves
}

void vertex() {
	whole = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	at = VERTEX * whole;
	vec3 there = CAMERA_POSITION_WORLD - (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	to_eye = vec3(dot(there, MODEL_MATRIX[0].xyz), dot(there, MODEL_MATRIX[1].xyz), dot(there, MODEL_MATRIX[2].xyz)) / whole;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	facing = NORMAL;
	own = fract(float(INSTANCE_ID) * 0.6180339 + flats * 0.37);
}

void fragment() {
	// The air between: more of it the further, and more low down in the valley, where it lies.
	float far = max(length(VERTEX) - 11.0, 0.0);
	float away = 1.0 - exp(-far * (0.022 + 0.03 * exp(-max(world.y + 2.6, 0.0) * 0.55)));
	vec3 world_normal = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 c = wall * (0.65 + 0.75 * own) * (fract(own * 7.0) < 0.4 ? vec3(1.12, 0.95, 0.85) : vec3(0.92, 1.0, 1.08));
	vec3 glow = vec3(0.0);
	float px = max(length(fwidth(at)), 1e-4);
	if (COLOR.g > 0.5) c = vec3(0.12, 0.08, 0.1) * (0.6 + 0.8 * texture(noise, world.xz * 0.05).r);
	else if (COLOR.r > 0.5 || abs(facing.y) > 0.9) {
		// Tiles: courses down the slope, the side toward the moon paler.
		vec3 hue = own < 0.3 ? vec3(1.0, 0.95, 1.1) : own < 0.6 ? vec3(1.25, 0.85, 0.85) : vec3(0.85, 1.05, 1.15);
		c = tiles * hue * (0.9 + 0.9 * max(dot(world_normal, normalize(vec3(0.6, 0.55, -0.4))), 0.0));
		// Round tiles in straight courses down the slope, each row lying over the next, a row of ridge tiles on top; a low gleam toward the moon.
		if (abs(facing.y) > 0.2 && abs(facing.y) < 0.95 && flats < 0.5) {
			float near = smoothstep(0.13, 0.035, px);
			vec2 q = vec2(at.x / 0.24, (whole.z * 0.63 - abs(at.z)) * 1.2 / 0.3);
			q += vec2(0.16 * (hash(vec2(floor(q.y), own * 7.0)) - 0.5) + 0.35 * (texture(noise, q * 0.02 + own).r - 0.5), 0.3 * (texture(noise, vec2(q.x * 0.03, own)).r - 0.5));
			float bend = (fract(q.x) - 0.5) * 2.0, row = fract(q.y), one = hash(floor(q) + own * 17.0);
			c *= mix(1.0, (1.06 - 0.34 * bend * bend) * (1.0 - 0.4 * smoothstep(0.22, 0.0, row)) * (0.74 + 0.46 * one + 0.4 * step(0.965, one)), near);
			c += vec3(0.007, 0.008, 0.013) * smoothstep(0.45, 0.0, abs(bend + 0.25)) * near * max(dot(world_normal, normalize(vec3(0.6, 0.55, -0.4))), 0.0);
			c *= 1.0 + 0.7 * smoothstep(0.13, 0.1, abs(at.z));
		} else c *= 0.9 + 0.2 * hash(vec2(own, 3.0));
	} else {
		bool gable = abs(facing.x) > 0.5;
		c *= gable ? 1.0 : 0.8;
		// (along: rightward as seen from outside, from the wall's middle)
		float along = gable ? -at.z * facing.x : at.x * facing.z, side = facing.x + facing.z * 2.0, broad = gable ? whole.z : whole.x;
		c = built(c, vec2(along + side * 3.0, at.y), whole.y, px);
		// So many windows as the wall has room for, each a little otherwise, here and there none.
		float unit = clamp(whole.y / 2.75, 0.5, 1.0);
		vec2 many = flats > 0.5 ? vec2(floor(broad / 1.15), whole.y / 1.15) : vec2(max(1.0, floor(broad / (1.45 * unit))), max(1.0, floor((whole.y - 0.35 * unit) / (1.15 * unit))));
		vec2 size = vec2(broad, flats > 0.5 ? whole.y : whole.y * 0.9) / many;
		vec2 p = vec2(along / size.x + many.x * 0.5, at.y / size.y);
		vec2 cell = floor(p), f = (p - cell) * size;
		float s = hash(cell + own * 91.0 + side * 7.0), t = hash(cell * 1.7 + own * 23.0 + side), up_ = size.y;
		vec2 open = flats > 0.5 ? vec2(0.62, 0.52) * size : vec2(mix(0.34, 0.66, t) * size.x, (t < 0.18 ? 0.3 : 0.46) * up_);
		vec2 lo = vec2((size.x - open.x) * (0.5 + (flats > 0.5 ? 0.0 : 0.5 * (s - 0.5))), (t < 0.18 ? 0.48 : 0.34) * up_), m = f - lo;
		float there = (flats > 0.5 || s > 0.13 ? 1.0 : 0.0) * step(cell.y, many.y - 0.9);
		float near = smoothstep(0.075, 0.03, px), b = px * 0.6, k = unit;
		float pane = rect(m, vec2(0.0), open, b) * there;
		// Round it a wooden frame standing out of the wall, a small roof over it, a sill, their shadows.
		c = mix(c, c * 0.45, rect(m, vec2(-0.05, -0.24) * k, open + vec2(0.1, 0.0) * k, b + 0.02) * there * near);
		c = mix(c, trim * (0.8 + 0.5 * s), rect(m, vec2(-0.065) * k, open + vec2(0.065) * k, b) * there * mix(0.6, 1.0, near));
		c = mix(c, trim * 1.7, rect(m, vec2(-0.12, -0.11) * k, vec2(open.x + 0.12 * k, -0.055 * k), b) * there * near);
		c = mix(c, trim * 1.45, rect(m, vec2(-0.13 * k, open.y + 0.065 * k), open + vec2(0.13, 0.12) * k, b) * there * near);
		// Mostly warm lamps, some green-white from a kitchen's tube, a bluish one with the television on.
		// Behind one window in five somebody comes and goes: every few minutes, each at its own times, its light may have gone on or off.
		float home = hash(cell * 2.3 + 5.9 + own * 37.0 + side), turn = home < 0.2 ? floor(TIME * haste / mix(110.0, 280.0, home * 5.0) + hash(cell + own * 71.0)) : 0.0;
		float tone = hash(cell + 7.7 + own * 13.0);
		vec3 lamp = tone > 0.93 ? vec3(0.35, 0.5, 0.95) * (0.75 + 0.25 * sin(TIME * 5.0 + own * 40.0) * sin(TIME * 2.3)) : tone > 0.72 ? vec3(0.72, 0.9, 0.74) : vec3(1.0, 0.6, 0.28);
		float lit = step(mix(0.62, 0.66, flats), hash(cell * 1.7 + 3.1 + own * 57.0 + side + turn * 3.7));
		vec3 seen = lit > 0.5 ? lamp * 0.62 * (0.6 + 0.5 * tone) : vec3(0.004, 0.0045, 0.01);
		if (pane > 0.0 && near > 0.0) {
			vec3 v = to_eye;
			vec3 n = gable ? vec3(-v.z * facing.x, v.y, v.x * facing.x) : vec3(v.x * facing.z, v.y, v.z * facing.z);
			vec2 slant = n.xy / max(n.z, 0.1 * length(n));
			float own_ = s * 17.0 + tone * 5.0;
			vec3 room = lit > 0.5 ? lit_room(m / k, open / k, slant, lamp * (1.0 + 0.5 * tone), own_, b / k) : dark_room(m / k, open / k, slant, own_, b / k);
			seen = mix(seen, room, near);
		}
		// Its sashes: two that slide past each other, a bar across; the frame's shadow on the glass.
		float mid = open.x * (0.5 + 0.03 * (s - 0.5));
		float bar_ = max(smoothstep(0.018 * k + b, 0.018 * k - b, abs(m.x - mid)), smoothstep(0.011 * k + b, 0.011 * k - b, abs(m.y - open.y * 0.68)) * step(0.45, t));
		bar_ = max(bar_, 1.0 - rect(m, vec2(0.022) * k, open - vec2(0.022) * k, b));
		seen *= mix(1.0, 0.55 + 0.45 * smoothstep(0.02 * k, 0.09 * k, min(open.y - m.y, m.x)), near);
		float sash = pane * bar_ * mix(0.4, 1.0, near);
		c = mix(c, vec3(0.0), pane);
		c = mix(c, trim * 0.7, sash);
		glow += seen * pane * (1.0 - sash);
		// The gallery along a block of flats: a rail.
		if (flats > 0.5 && !gable) c = mix(c, c * 1.5, step(f.y / size.y, 0.2));
	}
	ALBEDO = mix(c, haze, away * 0.95) + glow * (1.0 - 0.72 * away);
}
