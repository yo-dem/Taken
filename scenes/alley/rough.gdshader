// A rough surface for the lane: asphalt, concrete, plaster, bricks. Laid on in world space (each
// face takes the plane it faces most), from one seamless noise read at several sizes: fine grain (the
// stones in asphalt, the sand in plaster), larger blotches (worn, stained, patched places), and, on
// the ground, puddles. The grain also roughens the light: bumps worked out on screen from how the
// grain changes (no normal map), none in the puddles, which lie flat and shine.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec3 colour : source_color = vec3(0.3);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable; // seamless, 0..1
uniform sampler2D grain_noise : filter_linear_mipmap, repeat_enable; // seamless, sharp and fine: the grain
uniform float grain_tile = 0.25;   // metres the noise spans, read as grain
uniform float grain = 0.35;        // how much lighter and darker the grain makes it
uniform float blotch_tile = 30.0;  // metres, read as blotches
uniform float blotch = 0.3;
uniform float bump = 0.0015;       // metres: how deep the grain is
uniform float rough = 0.85;
uniform float wet = 0.0;           // 0 dry; more, more of it under puddles
uniform float puddle_tile = 20.0;
// Bricks (walls): their size in metres (0 none), and the mortar between them.
uniform vec2 brick = vec2(0.0);
uniform float mortar = 0.012;
uniform float brick_vary = 0.12;   // how different one brick is from the next
// Slabs (pavements): joints every so many metres (0 none).
uniform float slab = 0.0;

varying vec3 world;
varying vec3 world_normal;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float n(vec2 uv) { return texture(noise, uv).r; }

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

void fragment() {
	vec3 a = abs(world_normal);
	bool ground = a.y > a.x && a.y > a.z;
	vec2 uv = ground ? world.xz : (a.x > a.z ? world.zy : world.xy);

	// Grain at two sizes, not lined up, so it never shows a pattern; blotches at two.
	float g1 = texture(grain_noise, uv / grain_tile).r;
	float g2 = texture(grain_noise, uv / (grain_tile * 2.7) + vec2(0.37, 0.71)).r;
	float g3 = texture(grain_noise, uv / (grain_tile * 0.43) + vec2(0.13, 0.29)).r;
	float fine = g1 * 0.5 + g2 * 0.3 + g3 * 0.2;
	float b = n(uv / blotch_tile) * 0.65 + n(uv / (blotch_tile * 0.27) + vec2(0.5)) * 0.35;
	float shade = 1.0 + grain * (fine - 0.5) * 2.0 + blotch * (b - 0.5) * 2.0;
	// Specks: here and there a stone much lighter or darker than the rest.
	float speck = smoothstep(0.78, 0.82, g3) - smoothstep(0.78, 0.82, 1.0 - g1) * 0.7;
	shade += grain * speck * 0.6;
	float height = fine;

	if (brick.x > 0.0) {
		float row = floor(uv.y / brick.y);
		vec2 cell = vec2(uv.x / brick.x + 0.5 * mod(row, 2.0), uv.y / brick.y);
		vec2 id = floor(cell);
		vec2 in_cell = fract(cell) * brick;
		float edge = min(min(in_cell.x, brick.x - in_cell.x), min(in_cell.y, brick.y - in_cell.y));
		float joint = 1.0 - smoothstep(mortar * 0.5, mortar * 0.5 + 0.003, edge);
		shade *= 1.0 + brick_vary * (hash(id) - 0.5) * 2.0;
		shade = mix(shade, shade * 0.62, joint);
		height -= joint * 0.8;
	}
	if (slab > 0.0 && ground) {
		vec2 s = fract(uv / slab) * slab;
		float edge = min(min(s.x, slab - s.x), min(s.y, slab - s.y));
		float joint = 1.0 - smoothstep(0.004, 0.008, edge);
		shade = mix(shade, shade * 0.55, joint);
		height -= joint * 0.8;
	}

	float puddle = 0.0;
	if (wet > 0.0 && ground) {
		// Few and large where the ground sinks, their edges frayed by the grain, and broken up inside:
		// the asphalt shows through in islands, so a puddle is a scatter of wet pieces, not one blot.
		float p = n(uv / puddle_tile + vec2(0.2, 0.6)) * 0.8 + b * 0.2;
		p += (g1 - 0.5) * 0.06 + (n(uv / (puddle_tile * 0.08) + vec2(0.7, 0.1)) - 0.5) * 0.1;
		float sink = smoothstep(0.72 - wet * 0.3, 0.75 - wet * 0.3, p);
		float islands = smoothstep(0.38, 0.46, n(uv / (puddle_tile * 0.05) + vec2(0.31, 0.83)) + (g2 - 0.5) * 0.15);
		puddle = sink * islands;
	}

	vec3 c = colour * max(shade, 0.05);
	ALBEDO = mix(c, c * 0.5, puddle);
	ROUGHNESS = mix(clamp(rough + (fine - 0.5) * 0.25, 0.0, 1.0), 0.04, puddle);
	SPECULAR = 0.5;

	// Bumps from the grain, on screen: the surface tilted by how its height changes from pixel to pixel.
	float h = height * bump * (1.0 - puddle);
	vec3 dpdx = dFdx(VERTEX), dpdy = dFdy(VERTEX);
	float dhx = dFdx(h), dhy = dFdy(h);
	vec3 r1 = cross(dpdy, NORMAL), r2 = cross(NORMAL, dpdx);
	float det = dot(dpdx, r1);
	vec3 tilt = sign(det) * (dhx * r1 + dhy * r2);
	NORMAL = normalize(abs(det) * NORMAL - tilt);
}
