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
uniform sampler2D cat_mirror : filter_linear, repeat_disable, hint_default_transparent; // the cat seen from under the ground (Alley.Mirror.cs)
// Rings in the puddles where a paw came down (WetPaws.cs): where (x, z), when, how strong; and the time now.
uniform vec4 ripples[16];
uniform float ripple_now = 0.0;
// Bricks (walls): their size in metres (0 none), and the mortar between them.
uniform vec2 brick = vec2(0.0);
uniform float mortar = 0.012;
uniform float brick_vary = 0.12;   // how different one brick is from the next
// Slabs (pavements): joints every so many metres (0 none).
uniform float slab = 0.0;
uniform float slab_vary = 0.0;    // how different one slab is from the next
// Walls: how old and neglected (0 clean): dirt splashed up from the ground, streaks run down from
// the sills, damp stains, patches of new plaster, and on plaster, places fallen away to the bricks.
uniform float age = 0.0;
// A line painted on the ground along z: at x (metres), half as wide, from z to z (w 0: none).
uniform vec4 stripe = vec4(0.0);
uniform vec4 stripe_across = vec4(0.0); // another along x: at z, half as wide, from x to x
uniform vec3 stripe_colour : source_color = vec3(0.85, 0.62, 0.12);

varying vec3 world;
varying vec3 world_normal;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float n(vec2 uv) { return texture(noise, uv).r; }

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// How the water leans at a point (its slope along x and z): rings running out from each paw, dying away.
vec2 rings(vec2 at) {
	vec2 lean = vec2(0.0);
	for (int i = 0; i < 16; i++) {
		float since = ripple_now - ripples[i].z;
		if (ripples[i].w <= 0.0 || since > 2.6) continue;
		vec2 to = at - ripples[i].xy;
		float d = length(to), out_ = d - 0.02 - 0.13 * since; // from the foremost ring, which runs 13 cm a second
		if (out_ > 0.02 || d < 0.002) continue;
		float ring = cos(out_ * 285.0) * smoothstep(0.02, 0.0, out_) * exp(out_ * 22.0); // 2.2 cm from one to the next
		lean += to / d * ring * ripples[i].w * exp(-since * 1.7) * (1.0 - smoothstep(1.8, 2.6, since));
	}
	return lean;
}

void fragment() {
	vec3 tint = vec3(1.0);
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
		shade *= 1.0 + slab_vary * (hash(floor(uv / slab)) - 0.5) * 2.0;
		shade = mix(shade, shade * 0.55, joint);
		height -= joint * 0.8;
	}

	if (age > 0.0 && !ground) {
		vec3 c0 = vec3(1.0);
		// Dirt splashed up from the lane, ragged at its top.
		float splash = 1.0 - smoothstep(0.0, 0.25 + 0.55 * n(vec2(uv.x / 20.0, 0.3)), world.y + (g2 - 0.5) * 0.12);
		shade *= 1.0 - 0.45 * age * splash;
		// Streaks run down: a noise stretched tall, thin, here and there.
		float streak = n(vec2(uv.x / 2.5, world.y / 110.0 + 0.4)) * n(vec2(uv.x / 16.0 + 0.2, 0.7));
		shade *= 1.0 - 0.5 * age * smoothstep(0.32, 0.5, streak) * smoothstep(0.3, 1.5, world.y);
		// Damp: large, soft, darker and greener, low on the wall.
		float damp = smoothstep(0.55, 0.72, n(uv / 36.0 + vec2(0.61, 0.17))) * (1.0 - smoothstep(0.4, 2.2, world.y));
		shade *= 1.0 - 0.3 * age * damp;
		// Patches: plaster put on later, squarish, a shade off, with a dark seam round them.
		vec2 cell = floor(uv / vec2(1.4, 1.1));
		float has = step(0.8, hash(cell + 7.1));
		vec2 lo = vec2(hash(cell + 1.3), hash(cell + 2.9)) * 0.35;
		vec2 hi = 1.0 - vec2(hash(cell + 3.7), hash(cell + 5.3)) * 0.35;
		vec2 f = fract(uv / vec2(1.4, 1.1));
		vec2 frayed = f + (vec2(g1, g2) - 0.5) * 0.03;
		float inside = step(lo.x, frayed.x) * step(frayed.x, hi.x) * step(lo.y, frayed.y) * step(frayed.y, hi.y);
		float seam = inside * (1.0 - smoothstep(0.0, 0.012, min(min(frayed.x - lo.x, hi.x - frayed.x), min(frayed.y - lo.y, hi.y - frayed.y))));
		float patch = has * inside * age;
		shade = mix(shade, shade * (0.85 + 0.35 * hash(cell + 9.2)) * (1.0 + (g3 - 0.5) * 0.2), patch);
		shade *= 1.0 - 0.4 * has * seam * age;
		height += patch * 0.5;
		// On plaster, places fallen away to the bricks under it.
		if (brick.x == 0.0) {
			// The noise spans about 13 of its features a tile: 30 m a tile is a place fallen away every few metres.
			float gone = smoothstep(0.68, 0.7, n(uv / 30.0 + vec2(0.13, 0.77)) + (n(uv / 2.0) - 0.5) * 0.06 + (g1 - 0.5) * 0.03) * age;
			vec2 bs = vec2(0.24, 0.075);
			float row = floor(uv.y / bs.y);
			vec2 bc = vec2(uv.x / bs.x + 0.5 * mod(row, 2.0), uv.y / bs.y);
			vec2 inb = fract(bc) * bs;
			float e = min(min(inb.x, bs.x - inb.x), min(inb.y, bs.y - inb.y));
			float joint = 1.0 - smoothstep(0.004, 0.008, e);
			vec3 red = vec3(1.25, 0.78, 0.62) * (0.85 + 0.3 * hash(floor(bc)));
			c0 = mix(c0, mix(red, vec3(0.6), joint), gone);
			height -= gone * (0.6 + joint);
		}
		tint = c0;
	}

	// The painted line: its edges a little uneven, worn through in places to the asphalt, more
	// where the wheels go; the grain shows through it, and it is a little smoother.
	float paint = 0.0;
	for (int i = 0; i < 2; i++) {
		vec4 s = i == 0 ? stripe : stripe_across;
		vec2 at = i == 0 ? world.xz : world.zx; // across it, along it
		if (s.y <= 0.0 || !ground || at.y < s.z || at.y > s.w) continue;
		float wobble = (n(vec2(at.y / 12.0, 0.4)) - 0.5) * 0.02 + (g2 - 0.5) * 0.006;
		float line = smoothstep(s.y + 0.002, s.y - 0.002, abs(at.x - s.x + wobble));
		float worn = n(vec2(at.x / 1.5, at.y / 9.0) + vec2(0.3, 0.9)) * 0.7 + g1 * 0.3;
		line *= smoothstep(0.32, 0.42, worn);
		line *= 0.75 + 0.25 * g3;
		// It ends where it was painted: its ends ragged.
		line *= smoothstep(s.z, s.z + 0.05, at.y + (g1 - 0.5) * 0.04) * smoothstep(s.w, s.w - 0.05, at.y + (g1 - 0.5) * 0.04);
		paint = max(paint, line);
	}
	height += paint * 0.3;

	float puddle = 0.0;
	vec4 cat = vec4(0.0); // its reflection
	vec2 lean = vec2(0.0); // the water's, rippled
	if (wet > 0.0 && ground) {
		// Whole puddles where the ground sinks, few, their edges a little frayed by the grain.
		float p = n(uv / puddle_tile + vec2(0.2, 0.6)) * 0.75 + b * 0.25 + (g2 - 0.5) * 0.025;
		puddle = smoothstep(0.7 - wet * 0.35, 0.73 - wet * 0.35, p);
		if (puddle > 0.0) {
			lean = rings(uv) * puddle;
			// The cat in it, a little wavy; more the lower one looks, as water does.
			vec2 at = vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + (vec2(b, g2) - 0.5) * 0.006 + lean * 0.05;
			float low = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.0);
			cat = texture(cat_mirror, at) * puddle * mix(0.45, 0.85, low);
		}
	}

	vec3 c = colour * tint * max(shade, 0.05);
	c = mix(c, stripe_colour * (0.6 + 0.4 * max(shade, 0.3)), paint);
	ALBEDO = mix(c, c * 0.5, puddle) * (1.0 - cat.a);
	EMISSION = cat.rgb;
	ROUGHNESS = mix(mix(clamp(rough + (fine - 0.5) * 0.25, 0.0, 1.0), 0.6, paint), 0.04, puddle);
	SPECULAR = 0.5 * (1.0 - cat.a);

	// Bumps from the grain, on screen: the surface tilted by how its height changes from pixel to pixel.
	float h = height * bump * (1.0 - puddle);
	vec3 dpdx = dFdx(VERTEX), dpdy = dFdy(VERTEX);
	float dhx = dFdx(h), dhy = dFdy(h);
	vec3 r1 = cross(dpdy, NORMAL), r2 = cross(NORMAL, dpdx);
	float det = dot(dpdx, r1);
	vec3 tilt = sign(det) * (dhx * r1 + dhy * r2);
	NORMAL = normalize(abs(det) * NORMAL - tilt);
	if (puddle > 0.0) NORMAL = normalize(NORMAL - (VIEW_MATRIX * vec4(lean.x, 0.0, lean.y, 0.0)).xyz * 0.3);
}
