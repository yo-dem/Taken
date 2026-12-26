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
uniform sampler2D grain_noise : filter_linear_mipmap, repeat_enable;

varying vec3 at;   // on the thing itself, in metres
varying vec3 whole; // its size
varying vec3 world;
varying flat vec3 facing;
varying flat float own;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// Dirt, damp and grain on a wall: (along it, up from its foot), in metres, from its foot to its eaves; how large a dot of the screen is there.
vec3 weather(vec3 c, vec2 p, float high, float px) {
	vec2 q = p + own * vec2(37.0, 11.0);
	float blot = texture(noise, q * 0.045).r, small = texture(noise, q * 0.19 + 0.3).r, grain = texture(grain_noise, q * 0.55).r;
	float run = texture(noise, vec2(q.x * 0.34, q.y * 0.018)).r * 0.6 + texture(noise, vec2(q.x * 0.95, q.y * 0.04 + 0.5)).r * 0.4; // what the rain has drawn down
	c *= 0.72 + 0.56 * blot;
	c *= 1.0 + (grain - 0.5) * 0.45 * smoothstep(0.09, 0.02, px);
	c *= 1.0 - 0.55 * smoothstep(0.46, 0.68, run) * (0.35 + 0.65 * smoothstep(0.0, high, p.y));
	// Plaster fallen here and there: paler, rough, a dark edge under it.
	float gone = smoothstep(0.66, 0.7, blot * 0.55 + small * 0.45);
	c = mix(c, vec3(0.055, 0.045, 0.055) * (0.7 + 0.6 * grain), gone * 0.4);
	// Damp climbing from the ground, green black at its edge; soot under the eaves.
	float damp = smoothstep(0.75, 0.0, p.y - (small - 0.35) * 1.5);
	c = mix(c, c * vec3(0.4, 0.47, 0.45), damp * 0.85);
	return c * (1.0 - 0.45 * smoothstep(0.5, 0.0, high - p.y - (run - 0.5) * 0.8));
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
		float course = abs(fract(at.x / 0.24) - 0.5) * 2.0;
		c *= 1.0 - 0.28 * smoothstep(0.55, 0.9, course) * smoothstep(0.12, 0.03, px);
		// Old tiles: each its own shade, rows laid over each other, rain marks down the slope, moss in the damp corners.
		vec2 q = vec2(at.x, abs(at.z) * 1.25 + at.y * 0.02) + own * vec2(23.0, 7.0);
		float row = fract(q.y / 0.3);
		c *= mix(1.0, 0.68 + 0.64 * hash(floor(q / vec2(0.24, 0.3))), smoothstep(0.16, 0.05, px)) * (1.0 - 0.3 * smoothstep(0.82, 0.98, row) * smoothstep(0.1, 0.03, px));
		float blot = texture(noise, q * 0.06).r, run = texture(noise, vec2(q.x * 0.5, q.y * 0.03)).r, small = texture(noise, q * 0.27 + 0.4).r;
		c *= (0.6 + 0.8 * blot) * (1.0 - 0.4 * smoothstep(0.5, 0.72, run)) * (1.0 + (texture(grain_noise, q * 0.6).r - 0.5) * 0.5 * smoothstep(0.09, 0.02, px));
		c = mix(c, vec3(0.0085, 0.0125, 0.0105) * (0.6 + small), smoothstep(0.5, 0.75, blot * 0.5 + small * 0.5) * 0.6);
		// Still wet: the moon lies on them, broken.
		c += vec3(0.011, 0.012, 0.02) * max(dot(world_normal, normalize(vec3(0.6, 0.55, -0.4))), 0.0) * smoothstep(0.35, 0.8, small + (run - 0.5) * 0.6);
	} else {
		c *= abs(facing.x) > 0.5 ? 1.0 : 0.8;
		float along = abs(facing.x) > 0.5 ? at.z : at.x, side = facing.x + facing.z * 2.0;
		c = weather(c, vec2(along + side * 5.0, at.y), whole.y, px);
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
