// The little town seen from the roof (Alley.Town.cs): low houses under tiled roofs, blocks of flats, the ground between them.
// No light and no fog falls on it: the haze is in its colours, paler further away. Vertex colour: red for a roof,
// green for the ground; the houses are one mesh, a metre each way, set out at their own sizes.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled;

uniform vec3 wall : source_color = vec3(0.2, 0.17, 0.27);
uniform vec3 tiles : source_color = vec3(0.085, 0.085, 0.17);
uniform vec3 haze : source_color = vec3(0.3, 0.29, 0.4); // the air in between, the same in the sky, the town, the mist
uniform float flats = 0.0; // 1: a block of flats, a lit gallery on each floor
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;

varying vec3 at;   // on the thing itself, in metres
varying vec3 whole; // its size
varying vec3 world;
varying flat vec3 facing;
varying flat float own;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// What a wall is made of, not what lies on it: boards laid over each other, upright boards, or smooth plaster, each house its own.
// Clean, a little uneven, as things far off by night are. (Along it, up from its foot), its eaves, how large a dot of the screen is there.
vec3 built(vec3 c, vec2 p, float high, float px) {
	float kind = fract(own * 13.7), soft = texture(noise, p * 0.02 + own * 7.0).r; // hardly any shade of its own
	if (flats > 0.5) {
		// Concrete, the edge of each floor.
		float floor_ = abs(fract(p.y / 1.15) - 0.06);
		c *= 1.0 + 0.3 * smoothstep(0.06, 0.03, floor_) * smoothstep(0.12, 0.04, px);
	} else if (kind < 0.45) {
		float lap = fract(p.y / 0.17);
		c *= 1.0 + (0.14 - 0.42 * smoothstep(0.8, 1.0, lap) - 0.12 * lap) * smoothstep(0.08, 0.025, px);
	} else if (kind < 0.75) {
		float n = p.x / 0.2, seam = abs(fract(n) - 0.5) * 2.0;
		float near = smoothstep(0.09, 0.03, px);
		c *= vec3(0.95, 0.8, 0.74) * mix(1.0, 0.87 + 0.26 * hash(vec2(floor(n), own * 31.0)), near) * (1.0 - 0.45 * smoothstep(0.88, 0.99, seam) * near);
	} else c *= vec3(1.22, 1.18, 1.14);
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
			float bend = (fract(q.x) - 0.5) * 2.0, row = fract(q.y);
			c *= mix(1.0, (1.12 - 0.6 * bend * bend) * (1.0 - 0.45 * smoothstep(0.2, 0.0, row)) * (0.9 + 0.2 * hash(floor(q) + own * 17.0)), near);
			c += vec3(0.007, 0.008, 0.013) * smoothstep(0.45, 0.0, abs(bend + 0.25)) * near * max(dot(world_normal, normalize(vec3(0.6, 0.55, -0.4))), 0.0);
			c *= 1.0 + 0.7 * smoothstep(0.13, 0.1, abs(at.z));
		} else c *= 0.9 + 0.2 * hash(vec2(own, 3.0));
	} else {
		c *= abs(facing.x) > 0.5 ? 1.0 : 0.8;
		float along = abs(facing.x) > 0.5 ? at.z : at.x, side = facing.x + facing.z * 2.0;
		c = built(c, vec2(along, at.y), whole.y, px);
		vec2 size = mix(vec2(1.5, 1.45), vec2(1.15, 1.15), flats);
		vec2 p = vec2(along / size.x, at.y / size.y);
		vec2 cell = floor(p), f = fract(p);
		float odd = hash(cell + own * 91.0 + side * 7.0);
		vec2 lo = mix(vec2(0.24 + 0.1 * odd, 0.36), vec2(0.2, 0.3), flats), hi = mix(vec2(0.76, 0.72), vec2(0.8, 0.78), flats);
		vec2 soft = fwidth(p) + 0.01;
		vec2 in_ = smoothstep(lo - soft, lo + soft, f) * (1.0 - smoothstep(hi - soft, hi + soft, f));
		float pane = in_.x * in_.y;
		// Paper screens and curtains: mostly warm, some green-white from a kitchen's tube, a bluish one with the television on.
		float tone = hash(cell + 7.7 + own * 13.0);
		vec3 lamp = tone > 0.93 ? vec3(0.35, 0.5, 0.95) * (0.75 + 0.25 * sin(TIME * 5.0 + own * 40.0) * sin(TIME * 2.3)) : tone > 0.72 ? vec3(0.72, 0.9, 0.74) : vec3(1.0, 0.6, 0.28);
		float lit = step(mix(0.62, 0.66, flats), hash(cell * 1.7 + 3.1 + own * 57.0 + side));
		float bars = 1.0 - 0.45 * smoothstep(0.42, 0.5, abs(fract((f.x - lo.x) / (hi.x - lo.x) * 2.0) - 0.5)) * smoothstep(0.08, 0.02, px);
		c = mix(c, vec3(0.04, 0.045, 0.1), pane * 0.8);
		glow += lamp * lit * pane * bars * (0.72 + 0.4 * texture(noise, p * 0.31 + own).r) * mix(0.9, 0.6, away) * (0.5 + 0.5 * tone);
		// The gallery along a block of flats: a rail, and a tube over every other door.
		if (flats > 0.5 && abs(facing.z) > 0.5) c = mix(c, c * 1.5, step(f.y, 0.2));
	}
	ALBEDO = mix(c, haze, away * 0.95) + glow * (1.0 - 0.72 * away);
}
