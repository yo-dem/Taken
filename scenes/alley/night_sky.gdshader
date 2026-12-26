// The sky over the town by night. From far to near: the glow low down, stars and the milky way, a large moon,
// thin veils high up, a few broad clouds below them, the hills with a lone mountain, and standing over the horizon
// tall clouds built of round puffs (spheres on a grid round the sky), pale where the moon catches them, violet in the shade,
// warm underneath with the town's light; each at its own height and pace. Now and then a plane, a falling star.
// The light the sky gives the world is not used (the ambient light is a colour), so the cubemap pass only
// draws the gradient. Azimuths are in turns, from +x (the way one looks as the game begins) toward +z.
shader_type sky;

uniform vec3 zenith : source_color = vec3(0.012, 0.016, 0.055);
uniform vec3 middle : source_color = vec3(0.075, 0.06, 0.19);
uniform vec3 city : source_color = vec3(0.42, 0.2, 0.3);         // the glow low down
uniform vec3 cloud_dark : source_color = vec3(0.09, 0.075, 0.2);  // a tall cloud's shade
uniform vec3 cloud_pale : source_color = vec3(0.56, 0.55, 0.78);  // and where the moon catches it
uniform vec3 cloud_warm : source_color = vec3(0.5, 0.25, 0.32);   // and low down, over the town
uniform vec3 moon_dir = vec3(0.93, 0.29, -0.24);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

float hash13(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

vec3 hash32(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yxz + 33.33);
	return fract((q.xxy + q.yzz) * q.zyx);
}

float tower(float az, float at, float wide, float high) {
	float d = abs(fract(az - at + 0.5) - 0.5) / wide;
	return high * exp(-d * d);
}

// How high the tall clouds reach (radians).
float tall(float az) {
	return 0.05 + 0.02 * sin(az * TAU * 5.0 + 1.0) + tower(az, -0.105, 0.028, 0.23) + tower(az, -0.155, 0.03, 0.13) + tower(az, 0.12, 0.045, 0.17)
			+ tower(az, 0.27, 0.05, 0.3) + tower(az, 0.45, 0.06, 0.2) + tower(az, -0.32, 0.05, 0.27);
}

// Round puffs on a grid, n of them round the sky, wherever their middles are below the clouds' top, melting into each other.
// Gives which way they face (xy across and up, z toward us) and how surely there is one.
vec4 puffs(float az, float el, float n, float seed, float over) {
	vec2 q = vec2(az * n, el * n / TAU);
	vec2 base = floor(q);
	float all = 0.0, thick = 0.0;
	vec3 face = vec3(0.0);
	for (int i = -1; i <= 1; i++) {
		for (int j = -1; j <= 1; j++) {
			vec2 cell = base + vec2(float(i), float(j));
			vec3 r = hash32(vec2(mod(cell.x, n), cell.y) + seed);
			vec2 middle_ = cell + 0.5 + (r.xy - 0.5) * 0.75;
			float top = tall(middle_.x / n);
			if (middle_.y * TAU / n > top + over) continue;
			float radius = mix(0.62, 0.98, r.z);
			vec2 d = q - middle_;
			float h = radius * radius - dot(d, d);
			if (h <= 0.0) continue;
			// The higher ones lie before the lower: each keeps its own upper edge, and is lost below in the next.
			float weight = h * h * (1.0 + 2.5 * max(d.y, 0.0));
			face += vec3(d, sqrt(h)) / radius * weight;
			all += weight;
			thick = max(thick, h);
		}
	}
	return vec4(all > 0.0 ? normalize(face) : vec3(0.0, 0.0, 1.0), smoothstep(0.0, 0.28, thick));
}

void sky() {
	vec3 d = normalize(EYEDIR);
	float el = d.y;
	vec3 c = mix(mix(city, middle, smoothstep(-0.03, 0.2, el)), zenith, smoothstep(0.12, 0.75, el));
	if (!AT_CUBEMAP_PASS && el > -0.12) {
		float az = atan(d.z, d.x) / TAU;
		vec3 m = normalize(moon_dir);
		float on = dot(d, m);
		float moon_az = atan(m.z, m.x) / TAU;
		float high = smoothstep(0.04, 0.3, el);

		// The milky way: a band right across, uneven, with a dark lane in it.
		vec3 pole = normalize(vec3(-0.5, 0.45, 0.74));
		float band = dot(d, pole);
		float grain = texture(noise, vec2(az * 3.0, band * 1.3)).r;
		float milk = exp(-band * band * 22.0) * smoothstep(0.25, 0.8, grain) * (1.0 - 0.6 * exp(-pow((band + 0.03 + (grain - 0.5) * 0.12) * 16.0, 2.0)));
		c += vec3(0.1, 0.09, 0.17) * milk * high;

		// Stars: nearly half shine still; the others tremble, each by its own amount and at its own pace.
		vec3 p = d * 260.0;
		vec3 cell = floor(p);
		if (hash13(cell) > 0.993 - 0.008 * milk) {
			float kind = hash13(cell + 17.3), pace = hash13(cell + 41.9), phase = hash13(cell + 73.1) * TAU;
			float bright = hash13(cell + 101.7), hue = hash13(cell + 139.3);
			float r = length(fract(p) - 0.5);
			float twinkle = 1.0;
			if (kind > 0.45) {
				float deep = mix(0.2, 0.9, pow((kind - 0.45) / 0.55, 1.5)); // most a little, a few a lot
				float w = mix(0.7, 7.0, pace * pace);
				// Two waves out of step, so it never beats evenly.
				float wave = 0.6 * sin(TIME * w + phase) + 0.4 * sin(TIME * w * 1.73 + phase * 2.3);
				twinkle = 1.0 - deep * (0.5 + 0.5 * wave);
			}
			vec3 tint = mix(vec3(0.72, 0.83, 1.0), vec3(1.0, 0.88, 0.74), smoothstep(0.55, 1.0, hue));
			c += tint * smoothstep(0.42, 0.0, r) * twinkle * high * (0.25 + 0.85 * bright * bright);
		}

		// A falling star, now and then, each time elsewhere.
		float turn = floor(TIME / 23.0), t = fract(TIME / 23.0) * 23.0 / 0.7;
		if (t < 1.0) {
			vec3 r = hash32(vec2(turn, 5.0));
			float a = (r.x - 0.5) * 2.0;
			vec3 from = normalize(vec3(cos(a), 0.75 + 0.3 * r.y, sin(a))), way = normalize(cross(from, vec3(0.3 - r.z, 0.4, 0.5)));
			vec3 head = normalize(from + way * t * 0.35);
			vec3 back = d - head;
			float along = -dot(back, way), side = length(back + way * along);
			c += vec3(0.9, 0.95, 1.0) * smoothstep(0.0022, 0.0, side) * step(0.0, along) * smoothstep(0.13, 0.0, along) * sin(t * PI);
		}

		// The moon, large and pale, with its seas; a wide soft halo.
		const float SIZE = 0.052;
		vec3 across = normalize(cross(vec3(0.0, 1.0, 0.0), m)), up = cross(m, across);
		vec2 on_moon = vec2(dot(d, across), dot(d, up)) / SIZE;
		float disk = on > 0.0 ? 1.0 - smoothstep(0.975, 1.0, length(on_moon)) : 0.0;
		if (disk > 0.0) {
			float seas = texture(noise, on_moon * 0.13 + vec2(0.31, 0.62)).r * 0.7 + texture(noise, on_moon * 0.4 + 0.1).r * 0.3;
			vec3 face = mix(vec3(0.98, 0.94, 0.82), vec3(0.68, 0.66, 0.7), smoothstep(0.45, 0.62, seas));
			c = mix(c, face * mix(1.0, 0.82, dot(on_moon, on_moon)), disk);
		}
		float near = max(on, 0.0);
		c += (vec3(0.24, 0.23, 0.36) * pow(near, 60.0) * 0.5 + vec3(0.3, 0.28, 0.34) * pow(near, 700.0) * 0.4) * (1.0 - disk);

		if (el > 0.0) {
			// High up, thin veils drawn out long by the wind.
			vec2 flat_ = d.xz / (el + 0.22);
			vec2 v = mat2(vec2(0.83, 0.56), vec2(-0.56, 0.83)) * flat_ + vec2(TIME * 0.0016, 0.0);
			v += (texture(noise, flat_ * 0.05).rg - 0.5) * 0.22;
			float veil = texture(noise, v * vec2(0.021, 0.2)).r * 0.55 + texture(noise, v * vec2(0.055, 0.52) + 0.37).r * 0.45;
			veil = smoothstep(0.53, 0.88, veil) * smoothstep(0.08, 0.4, el);
			c = mix(c, vec3(0.2, 0.18, 0.36) + vec3(0.3, 0.29, 0.36) * pow(near, 14.0), veil * 0.5);

			// Below them a few broad clouds, wide open sky between; their edges toward the moon shine.
			vec2 w = d.xz / (el + 0.16) * 0.055 + vec2(TIME * 0.0007, TIME * 0.0003);
			w += (texture(noise, w * 2.0 + 0.2).rg - 0.5) * 0.02;
			vec2 toward = normalize(m.xz) * 0.022;
			float broad = texture(noise, w).r * 0.72 + texture(noise, w * 3.7 + 0.53).r * 0.2 + texture(noise, w * 11.0).r * 0.08;
			float beyond = texture(noise, w + toward).r * 0.72 + texture(noise, (w + toward) * 3.7 + 0.53).r * 0.2 + 0.04;
			float cover = smoothstep(0.57, 0.72, broad) * smoothstep(0.1, 0.3, el);
			float shine = clamp((broad - beyond) * 5.0 + 0.25, 0.0, 1.0);
			vec3 sheet = mix(vec3(0.07, 0.06, 0.16), vec3(0.3, 0.29, 0.46), shine) + vec3(0.25, 0.23, 0.28) * pow(near, 20.0) * (1.0 - cover * 0.6);
			c = mix(c, sheet, cover * 0.9);
		}

		// Tall clouds over the horizon, slowly on their way.
		if (el < 0.42) {
			float a = az + TIME * 0.00012;
			// Frayed: the puffs are looked up a little aside, by the noise.
			vec2 fray = (vec2(texture(noise, vec2(a * 11.0, el * 1.75)).r, texture(noise, vec2(a * 11.0 + 0.4, el * 1.75 + 0.3)).r) - 0.5) * 0.05
					+ (vec2(texture(noise, vec2(a * 47.0, el * 7.5)).r, texture(noise, vec2(a * 47.0 + 0.7, el * 7.5 + 0.1)).r) - 0.5) * 0.014;
			float fa = a + fray.x / TAU, fe = el + fray.y;
			vec2 to_moon = vec2(fract(moon_az - az + 0.5) - 0.5, (m.y - el) / TAU) * TAU;
			vec3 light = normalize(vec3(to_moon / max(length(to_moon), 0.35), 0.45));
			vec4 big = puffs(fa, fe, 46.0, 3.0, 0.0);
			vec4 small = puffs(fa, fe, 118.0, 11.0, 0.012);
			vec4 tiny = puffs(fa, fe, 260.0, 29.0, 0.018);
			float solid = max(max(big.w, small.w), tiny.w);
			if (solid > 0.0) {
				// The whole cloud's shape first (the slope of its top, how near that is), then its puffs, softly.
				float top = tall(a), slope = clamp((tall(a - 0.004) - tall(a + 0.004)) * 5.0, -1.0, 1.0);
				vec3 whole = vec3(slope, smoothstep(0.5, 1.0, el / top) * 0.8, 0.5);
				vec3 n = normalize(whole * 0.9 + big.xyz * 0.55 + small.xyz * small.w * 0.42 + tiny.xyz * tiny.w * 0.2);
				float lit = smoothstep(0.1, 1.0, dot(n, light));
				vec3 cloud = mix(cloud_dark, cloud_pale, lit * lit * (0.45 + 0.55 * smoothstep(1.7, 0.15, length(to_moon))));
				// Where it is thin, by its edge toward the moon, the light comes through.
				cloud += vec3(0.3, 0.29, 0.34) * smoothstep(0.75, 1.02, el / top) * smoothstep(0.9, 0.1, length(to_moon));
				cloud += cloud_warm * 0.55 * smoothstep(0.17, 0.0, el) * smoothstep(0.7, -0.4, n.y);
				cloud = mix(cloud, mix(city, middle, 0.5), smoothstep(0.09, -0.01, el) * 0.75); // lost in the haze low down
				c = mix(c, cloud, solid);
			}
			// The lone mountain, snow on it, and the hills before it: paler the further.
			float off = abs(az * TAU - 0.13);
			float ragged = texture(noise, vec2(az * 9.0, 0.3)).r - 0.5;
			float cone = 0.215 * exp(-off * 3.9);
			cone = min(cone, 0.187 + ragged * 0.008);
			if (el < cone) {
				float side = az * TAU > 0.13 ? 0.0 : 1.0;
				vec3 rock = mix(vec3(0.13, 0.1, 0.25), vec3(0.19, 0.15, 0.32), side);
				float gully = texture(noise, vec2((az * TAU - 0.13) / (0.26 - el) * 0.4, 0.7)).r;
				float snow = smoothstep(0.0, 0.006, el - 0.135 - (gully - 0.5) * 0.1);
				rock = mix(rock, mix(vec3(0.3, 0.29, 0.5), vec3(0.62, 0.6, 0.8), side), snow);
				c = mix(rock, mix(city, middle, 0.45), smoothstep(0.12, 0.02, el) * 0.75);
			}
			float hills = 0.03 + 0.03 * texture(noise, vec2(az * 2.0, 0.11)).r + 0.012 * texture(noise, vec2(az * 13.0, 0.6)).r;
			c = mix(c, vec3(0.1, 0.065, 0.17), 1.0 - smoothstep(hills - 0.0012, hills + 0.0012, el));
			// Mist lying before them, in long banks, over the town's far side.
			float mist = texture(noise, vec2(az * 2.0 + TIME * 0.0006, el * 1.6)).r * 0.7 + texture(noise, vec2(az * 6.0 + TIME * 0.0011, el * 5.0 + 0.4)).r * 0.3;
			c = mix(c, vec3(0.38, 0.27, 0.42), smoothstep(0.4, 0.75, mist) * smoothstep(0.13, 0.03, el) * 0.6);
		}

		// A plane, now and then: a red light blinking, a white one flashing, crossing slowly.
		float go = mix(-1.2, 2.4, mod(TIME, 70.0) / 70.0);
		vec3 plane = normalize(vec3(cos(go), 0.55 + 0.15 * sin(go * 0.7), sin(go) * 0.8 + 0.3));
		vec3 lights = vec3(1.0, 0.25, 0.2) * step(0.5, fract(TIME * 0.9)) + vec3(1.6) * step(0.93, fract(TIME * 0.6 + 0.3));
		c += lights * smoothstep(0.99999, 0.999996, dot(d, plane));
	}
	COLOR = c;
}
