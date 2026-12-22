// Coloured paper and card, for a world cut out and glued by hand. Laid on in world space (each face
// takes the plane it faces most): fibres, broad shallow facets where the sheet was creased, a pale
// core showing along the cut edges of boxes. Walls can have bricks of paper stuck on and places torn
// open to the corrugated card beneath; the ground is made of sheets, with puddles of water.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec3 colour : source_color = vec3(0.5);
uniform vec3 core : source_color = vec3(0.86, 0.81, 0.72);    // the paper's pale inside, along its cuts
uniform vec3 card : source_color = vec3(0.5, 0.36, 0.23);     // the corrugated card under it
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D grain_noise : filter_linear_mipmap, repeat_enable;
uniform float crease = 0.6;        // metres: how big the facets are (0 none)
uniform float crumple = 0.05;      // how much each is tilted
uniform float edge = 1.0;          // how pale the cut edges are
uniform float bricks = 0.0;        // how many of the bricks are there (0..1)
uniform float torn = 0.0;          // 0..1
uniform float sheets = 0.0;        // the ground: metres a sheet
uniform float puddles = 0.0;
uniform vec3 puddle_colour : source_color = vec3(0.21, 0.21, 0.23);
uniform sampler2D cat_mirror : filter_linear, repeat_disable, hint_default_transparent; // the cat seen from under the ground (Alley.Mirror.cs)
uniform vec4 stripe = vec4(0.0);   // strips of paper glued along z: at x, half as wide, from z to z
uniform vec3 stripe_colour : source_color = vec3(0.86, 0.68, 0.3);
instance uniform vec3 extent = vec3(0.0); // half the box's size, for its cut edges (0: not a box)

varying vec3 world;
varying vec3 world_normal;
varying vec3 local;
varying vec3 local_normal;

void vertex() {
	local = VERTEX;
	local_normal = NORMAL;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float n(vec2 uv) { return texture(noise, uv).r; }
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
vec2 hash2(vec2 p) { return vec2(hash(p), hash(p + 19.7)); }

void fragment() {
	vec3 a = abs(world_normal);
	bool ground = a.y > a.x && a.y > a.z;
	vec2 uv = ground ? world.xz : (a.x > a.z ? world.zy : world.xy);
	vec3 across = a.x > a.z && !ground ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
	vec3 up = ground ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0);
	float away = length(VERTEX);

	float g1 = texture(grain_noise, uv / 0.9).r;
	float g2 = texture(grain_noise, uv / 2.3 + vec2(0.37, 0.71)).r;
	float shade = 1.0 + (g1 - 0.5) * 0.16 + (g2 - 0.5) * 0.12 + (n(uv / 14.0) - 0.5) * 0.16;
	vec2 tilt = (vec2(g1, g2) - 0.5) * 0.12;
	vec3 c = colour;
	float rough = 0.9;
	vec4 cat = vec4(0.0); // its reflection

	// The facets a creased sheet falls into: each leans its own way, a fine pale line between them.
	if (crease > 0.0) {
		vec2 p = uv / crease, cell = floor(p), f = fract(p);
		float d1 = 9.0, d2 = 9.0;
		vec2 id = cell;
		for (int y = -1; y <= 1; y++)
			for (int x = -1; x <= 1; x++) {
				vec2 o = vec2(float(x), float(y));
				vec2 r = o + hash2(cell + o) * 0.9 - f;
				float d = dot(r, r);
				if (d < d1) { d2 = d1; d1 = d; id = cell + o; } else if (d < d2) d2 = d;
			}
		vec2 lean = hash2(id + 3.1) - 0.5;
		tilt += lean * crumple * 6.0;
		shade *= 1.0 + lean.x * crumple * 2.0;
		float line = 1.0 - smoothstep(0.0, 0.03 + away * 0.004, sqrt(d2) - sqrt(d1));
		shade *= 1.0 + 0.12 * line * smoothstep(0.0, 0.05, crumple);
	}

	if (sheets > 0.0 && ground) {
		// Sheets glued side by side, not quite in line: each a shade its own, its edge pale, a thin shadow by it.
		float row = floor(uv.y / sheets);
		vec2 s = vec2(uv.x + hash(vec2(row, 4.0)) * sheets, uv.y);
		vec2 id = floor(s / sheets);
		shade *= 0.9 + 0.2 * hash(id + 8.3);
		vec2 q = fract(s / sheets) * sheets + (vec2(g2, g1) - 0.5) * 0.008;
		float e = min(q.x, q.y);
		c = mix(c, core * 0.6, (1.0 - smoothstep(0.004, 0.007 + away * 0.001, e)) * 0.35);
		shade *= 1.0 - 0.35 * (1.0 - smoothstep(0.0, 0.03, min(sheets - q.x, sheets - q.y)));
	}

	if (bricks > 0.0 && !ground) {
		// Bricks cut from paper of nearly the same colour and stuck on, here and there.
		vec2 size = vec2(0.32, 0.13);
		float row = floor(uv.y / size.y);
		vec2 q = vec2(uv.x / size.x + 0.5 * mod(row, 2.0), uv.y / size.y);
		vec2 id = floor(q);
		float has = step(hash(id + 2.2), bricks * smoothstep(0.35, 0.6, n(uv / 22.0 + vec2(0.3, 0.1))) * 1.6);
		vec2 in_cell = (fract(q) - 0.5) * size;
		float turn = (hash(id + 5.0) - 0.5) * 0.12;
		in_cell = vec2(in_cell.x - turn * in_cell.y, in_cell.y + turn * in_cell.x);
		vec2 d = size * vec2(0.43, 0.38) - abs(in_cell);
		float on = has * step(0.0, min(d.x, d.y));
		// The shadow it throws on the sheet, below it.
		vec2 ds = size * vec2(0.43, 0.38) - abs(in_cell + vec2(0.0, 0.008));
		shade *= 1.0 - 0.4 * has * (1.0 - on) * step(0.0, min(ds.x, ds.y));
		c = mix(c, c * (0.75 + 0.6 * hash(id + 6.1)) + 0.02, on);
		c = mix(c, core, on * (1.0 - smoothstep(0.002, 0.004 + away * 0.0008, min(d.x, d.y))) * 0.35);
	}

	if (torn > 0.0 && !ground) {
		// Torn open: a ragged white lip, and inside, card with its flutes.
		float t = n(uv / 26.0 + vec2(0.13, 0.77)) + (n(uv / 3.0) - 0.5) * 0.09 + (g1 - 0.5) * 0.02 - (0.83 - 0.15 * torn);
		float lip = smoothstep(0.0, 0.004, t), open = smoothstep(0.022, 0.026, t);
		float flute = sin(uv.x * 260.0);
		c = mix(c, core * 0.95, lip);
		c = mix(c, card * (0.85 + 0.25 * flute * clamp(1.0 - away * 0.12, 0.0, 1.0)), open);
		tilt = mix(tilt, vec2(cos(uv.x * 260.0) * 0.25, 0.0), open * clamp(1.0 - away * 0.12, 0.0, 1.0));
		shade *= 1.0 - 0.5 * open * (1.0 - smoothstep(0.026, 0.05, t)); // the lip's shadow
	}

	if (stripe.y > 0.0 && ground && world.z > stripe.z && world.z < stripe.w) {
		// Strips of paper a metre long, laid by hand.
		float k = floor(world.z / 1.05);
		float z = fract(world.z / 1.05) * 1.05;
		float x = world.x - stripe.x - (hash(vec2(k, 1.0)) - 0.5) * 0.03 - (z - 0.5) * (hash(vec2(k, 2.0)) - 0.5) * 0.04;
		float d = min(stripe.y - abs(x), min(z - 0.02, 0.85 - z));
		float on = smoothstep(0.0, 0.002, d);
		shade *= 1.0 - 0.35 * (1.0 - on) * smoothstep(-0.012, 0.0, d);
		c = mix(c, mix(core, stripe_colour * 0.7, smoothstep(0.003, 0.006, d)), on);
	}

	if (puddles > 0.0 && ground) {
		// Puddles: real water, as in scenes/alley/rough.gdshader (the same shapes): dark, flat, a mirror.
		float b = n(uv / 4.0) * 0.65 + n(uv / 1.08 + vec2(0.5)) * 0.35;
		float fray = texture(grain_noise, uv / 2.97 + vec2(0.37, 0.71)).r;
		float p = n(uv / 8.0 + vec2(0.2, 0.6)) * 0.75 + b * 0.25 + (fray - 0.5) * 0.025;
		float on = smoothstep(0.672, 0.702, p);
		c = mix(c, puddle_colour * 0.5, on);
		shade = mix(shade, 1.0, on);
		rough = mix(rough, 0.04, on);
		tilt *= 1.0 - on;
		if (on > 0.0) {
			// The cat in it, a little wavy; more the lower one looks, as water does.
			vec2 at = vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + (vec2(b, fray) - 0.5) * 0.006;
			float low = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.0);
			cat = texture(cat_mirror, at) * on * mix(0.45, 0.85, low);
		}
	}

	if (edge > 0.0 && extent.x > 0.0) {
		vec3 d = extent - abs(local) + abs(local_normal) * 100.0; // not the axis the face looks along
		float e = min(d.x, min(d.y, d.z));
		float small = min(extent.x, min(extent.y, extent.z));
		float wide = clamp(small * 0.12, 0.0012, 0.012);
		float cut = 1.0 - smoothstep(wide, wide + 0.001 + away * 0.0012, e + (g1 - 0.5) * wide);
		c = mix(c, core, cut * 0.5 * edge);
	}

	ALBEDO = c * max(shade, 0.05) * (1.0 - cat.a);
	EMISSION = cat.rgb;
	ROUGHNESS = rough;
	SPECULAR = mix(0.5, 0.2, smoothstep(0.1, 0.8, rough)) * (1.0 - cat.a);
	vec3 wn = normalize(world_normal + across * tilt.x + up * tilt.y);
	NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
}
