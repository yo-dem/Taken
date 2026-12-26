// The sky over the town by night. From far to near: the glow low down, stars and the milky way, a large moon, faint veils,
// clouds, a lone mountain, hills. Everything has a body: the moon is a ball with craters, the mountain a cone with gullies, and all
// clouds, overhead and tall over the horizon, are built of the same round puffs under one light, the moon's (cloud()): the user
// wants them to look like one family. The further off, the more lost in the haze. Now and then a falling star.
// The light the sky gives the world is not used (the ambient light is a colour), so the cubemap pass only
// draws the gradient. Azimuths are in turns, from +x (the way one looks as the game begins) toward +z.
shader_type sky;

uniform vec3 zenith : source_color = vec3(0.012, 0.016, 0.055);
uniform vec3 middle : source_color = vec3(0.075, 0.06, 0.19);
uniform vec3 city : source_color = vec3(0.4, 0.25, 0.4);          // the glow low down
uniform vec3 haze : source_color = vec3(0.4, 0.32, 0.5); // the air in between, the same in the sky, the town, the mist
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

// How thick the clouds overhead are gathered, at a point of their sheet; there are clouds from Least up.
const float Least = 0.575;
float gather(vec2 s) {
	// (The moon keeps a clear space round it.)
	vec2 off = s - vec2(TIME * 0.006, TIME * 0.002) - moon_dir.xz / (moon_dir.y + 0.2 * length(moon_dir));
	return -0.13 * exp(-dot(off, off) * 3.5) + textureLod(noise, s * 0.052 + vec2(0.18, 0.07), 0.0).r * 0.8 + textureLod(noise, s * 0.13 + 0.53, 0.0).r * 0.2;
}

// Puffs on the sheet, so many to a unit of it: smaller toward a cloud's edge. Faces (xy along the sheet, z toward us), and how surely.
vec4 sheet(vec2 s, float many, float seed, float over) {
	vec2 q = s * many, base = floor(q);
	float all = 0.0, thick = 0.0;
	vec3 face = vec3(0.0);
	for (int i = -1; i <= 1; i++) {
		for (int j = -1; j <= 1; j++) {
			vec2 cell = base + vec2(float(i), float(j));
			vec3 r = hash32(cell + seed);
			vec2 middle_ = cell + 0.5 + (r.xy - 0.5) * 0.75;
			float in_ = gather(middle_ / many) + over - Least;
			if (in_ <= 0.0) continue;
			float radius = mix(0.62, 0.98, r.z) * smoothstep(-0.02, 0.045, in_);
			vec2 d = q - middle_;
			float h = radius * radius - dot(d, d);
			if (h <= 0.0) continue;
			float weight = h * h;
			face += vec3(d, sqrt(h)) / radius * weight;
			all += weight;
			thick = max(thick, h);
		}
	}
	return vec4(all > 0.0 ? normalize(face) : vec3(0.0, 0.0, 1.0), smoothstep(0.0, 0.28, thick));
}

// A cloud's colour, the same for all of them: which way it faces, where the moon is from there, how near its thin edge.
vec3 cloud(vec3 n, vec2 to_moon, float el, float edge) {
	float far = length(to_moon);
	vec3 light = normalize(vec3(to_moon / max(far, 0.35), 0.45));
	float lit = smoothstep(0.05, 1.12, dot(n, light));
	float shade = smoothstep(-1.0, 0.45, dot(n, light)); // in the shade too its puffs stand out
	vec3 c = mix(cloud_dark * (0.55 + 0.8 * shade), cloud_pale, lit * lit * (0.42 + 0.58 * smoothstep(1.7, 0.15, far)));
	c += vec3(0.17, 0.15, 0.25) * edge * (0.25 + 0.9 * shade) * smoothstep(0.9, 0.1, far);        // the light comes through where it is thin
	c += cloud_warm * 0.55 * smoothstep(0.17, 0.0, el) * smoothstep(0.7, -0.4, n.y); // the town's, from below
	return mix(c, haze, smoothstep(0.13, 0.0, el) * 0.85); // lost in the haze low down
}

// The mountain's ridges: how far out its flank stands, so far round it and so far down from the top.
float ridges(float phi, float down) {
	return textureLod(noise, vec2(phi * 0.21 + 0.3, down * 0.35), 0.0).r * 0.62 + textureLod(noise, vec2(phi * 0.62 + 0.1, down * 0.9 + 0.5), 0.0).r * 0.38;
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

		// The moon: a ball, lit from one side, its seas and craters lying on it as on a ball; a wide soft halo.
		const float SIZE = 0.058;
		vec3 across = normalize(cross(vec3(0.0, 1.0, 0.0), m)), up = cross(m, across);
		vec2 on_moon = vec2(dot(d, across), dot(d, up)) / SIZE;
		float rr = dot(on_moon, on_moon), disk = 0.0;
		if (on > 0.0 && rr < 1.0) {
			disk = 1.0 - smoothstep(0.965, 1.0, sqrt(rr));
			vec3 ball = vec3(on_moon, sqrt(1.0 - rr));
			vec2 q = on_moon / (1.0 + ball.z); // flattened out: what lies near the rim is seen aslant
			vec2 tilt = vec2(0.0);
			float rays = 0.0;
			for (int s = 0; s < 3; s++) {
				float n = s == 0 ? 3.2 : s == 1 ? 7.0 : 15.0;
				vec2 g = q * n + float(s) * 5.3, id = floor(g);
				for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) {
					vec2 at = id + vec2(float(i), float(j));
					vec3 r = hash32(at + 71.0 + float(s) * 13.0);
					if (r.z < 0.42) continue;
					vec2 off = g - at - 0.2 - r.xy * 0.6;
					float wide = 0.16 + 0.26 * fract(r.z * 7.3), far = length(off) / wide;
					// A bowl with a raised rim: its slope, inward and then out.
					float slope = far < 1.0 ? far * far : -exp(-(far - 1.0) * 5.0) * 0.8;
					tilt -= off / max(length(off), 1e-4) * slope * smoothstep(2.0, 1.4, far) * (s == 0 ? 0.42 : s == 1 ? 0.34 : 0.22);
					if (s == 1 && r.z > 0.86) rays += exp(-far * 0.9);
				}
			}
			float seas = texture(noise, q * 0.27 + vec2(0.31, 0.62)).r * 0.75 + texture(noise, q * 0.9 + 0.1).r * 0.25;
			vec3 face = mix(vec3(1.0, 0.96, 0.86), vec3(0.52, 0.52, 0.6), smoothstep(0.47, 0.6, seas)) * (1.0 + 0.18 * min(rays, 1.0));
			vec3 n = normalize(ball + vec3(tilt * smoothstep(1.0, 0.8, sqrt(rr)), 0.0));
			float sun = smoothstep(-0.12, 0.85, dot(n, normalize(vec3(-0.62, 0.42, 0.55))));
			c = mix(c, face * mix(vec3(0.09, 0.09, 0.18), vec3(1.08), sun), disk);
		}
		float near = max(on, 0.0);
		c += (vec3(0.24, 0.23, 0.36) * pow(near, 60.0) * 0.5 + vec3(0.3, 0.28, 0.34) * pow(near, 700.0) * 0.35) * (1.0 - disk);

		vec2 to_moon = vec2(fract(moon_az - az + 0.5) - 0.5, (m.y - el) / TAU) * TAU;
		to_moon.x *= sqrt(max(1.0 - el * el, 0.05));

		if (el > 0.0) {
			// High up, hardly there, veils drawn out long by the wind.
			vec2 flat_ = d.xz / (el + 0.22);
			vec2 v = mat2(vec2(0.83, 0.56), vec2(-0.56, 0.83)) * flat_ + vec2(TIME * 0.0016, 0.0);
			float veil = texture(noise, v * vec2(0.021, 0.2)).r * 0.55 + texture(noise, v * vec2(0.055, 0.52) + 0.37).r * 0.45;
			c = mix(c, vec3(0.2, 0.18, 0.36) + vec3(0.3, 0.29, 0.36) * pow(near, 14.0), smoothstep(0.5, 0.9, veil) * smoothstep(0.08, 0.4, el) * 0.09);
		}

		// Clouds overhead: the same puffs as the tall ones, on a level sheet, wherever the noise gathers them; wide open sky between.
		if (el > 0.1) {
			vec2 out_ = normalize(d.xz), round_ = vec2(-out_.y, out_.x);
			vec2 s = d.xz / (el + 0.2) + vec2(TIME * 0.006, TIME * 0.002);
			vec2 fray = (vec2(texture(noise, s * 0.31).r, texture(noise, s * 0.31 + 0.4).r) - 0.5) * 0.34 + (vec2(texture(noise, s * 1.3).r, texture(noise, s * 1.3 + 0.7).r) - 0.5) * 0.09;
			vec4 big = sheet(s + fray, 3.4, 5.0, 0.0);
			vec4 small = sheet(s + fray, 8.5, 17.0, 0.05);
			vec4 tiny = sheet(s + fray, 19.0, 31.0, 0.056);
			float solid = max(max(big.w, small.w), tiny.w) * smoothstep(0.1, 0.24, el);
			if (solid > 0.0) {
				float here = gather(s), out1 = gather(s + out_ * 0.16), round1 = gather(s + round_ * 0.16);
				vec2 lean = vec2(here - round1, out1 - here) * 7.0;
				lean /= max(1.0, length(lean) * 2.2); // (never so far over that its middle looks like a hole)
				vec3 whole = vec3(lean, 0.6);
				vec3 n = whole * 0.75;
				vec3 f = big.xyz * 0.6 + small.xyz * small.w * 0.5 + tiny.xyz * tiny.w * 0.28; // (x, z on the sheet, y toward us)
				n += vec3(dot(f.xy, round_), -dot(f.xy, out_), f.z);
				c = mix(c, cloud(normalize(n), to_moon, el, smoothstep(0.62, 0.53, here)) + vec3(0.035, 0.035, 0.07), solid * 0.96);
			}
		}

		// Tall clouds over the horizon, slowly on their way.
		if (el < 0.42) {
			float a = az + TIME * 0.00012;
			// Frayed: the puffs are looked up a little aside, by the noise.
			vec2 fray = (vec2(texture(noise, vec2(a * 11.0, el * 1.75)).r, texture(noise, vec2(a * 11.0 + 0.4, el * 1.75 + 0.3)).r) - 0.5) * 0.05
					+ (vec2(texture(noise, vec2(a * 47.0, el * 7.5)).r, texture(noise, vec2(a * 47.0 + 0.7, el * 7.5 + 0.1)).r) - 0.5) * 0.014;
			float fa = a + fray.x / TAU, fe = el + fray.y;
			vec4 big = puffs(fa, fe, 46.0, 3.0, 0.0);
			vec4 small = puffs(fa, fe, 118.0, 11.0, 0.012);
			vec4 tiny = puffs(fa, fe, 260.0, 29.0, 0.018);
			float solid = max(max(big.w, small.w), tiny.w);
			if (solid > 0.0) {
				// The whole cloud's shape first (the slope of its top, how near that is), then its puffs, softly.
				float top = tall(a), slope = clamp((tall(a - 0.004) - tall(a + 0.004)) * 5.0, -1.0, 1.0);
				vec3 whole = vec3(slope, smoothstep(0.5, 1.0, el / top) * 0.8, 0.5);
				vec3 n = normalize(whole * 0.9 + big.xyz * 0.55 + small.xyz * small.w * 0.42 + tiny.xyz * tiny.w * 0.2);
				c = mix(c, cloud(n, to_moon, el, smoothstep(0.75, 1.02, el / top)), solid);
			}

			vec3 air = haze; // what lies between here and there

			// The lone mountain: a cone, its flanks cut by gullies running down from the crater, snow on its shoulders.
			float x = az * TAU - 0.13;
			float ragged = texture(noise, vec2(az * 9.0, 0.3)).r - 0.5;
			float cone = min(0.215 * exp(-abs(x) * 3.9 * (1.0 + ragged * 0.12)), 0.187 + ragged * 0.007 - 0.0035 * sqrt(max(1.0 - x * x / 0.0013, 0.0)));
			if (el < cone + 0.002) {
				float half_ = -log(clamp(el, 0.004, 0.19) / 0.215) / 3.9;
				float phi = asin(clamp(x / half_, -1.0, 1.0)); // how far round the cone, seen from here
				float down = 0.2 - el;
				float low_ = ridges(phi - 0.05, down), high_ = ridges(phi + 0.05, down);
				vec3 n = normalize(vec3(sin(phi) - (high_ - low_) * 4.2 * cos(phi), 0.42, cos(phi) * 0.9));
				float lit = smoothstep(0.0, 0.95, dot(n, normalize(vec3(-0.78, 0.45, 0.42))));
				float ridge = ridges(phi, down);
				vec3 rock = mix(vec3(0.055, 0.045, 0.13), vec3(0.3, 0.25, 0.42), lit);
				float snow = smoothstep(-0.006, 0.01, el - 0.128 + (ridge - 0.5) * 0.11);
				rock = mix(rock, mix(vec3(0.17, 0.17, 0.38), vec3(0.88, 0.87, 1.0), lit), snow);
				rock = mix(rock, air, 0.16 + 0.78 * smoothstep(0.13, 0.015, el)); // the haze at its feet
				c = mix(c, rock, smoothstep(-0.0008, 0.0008, cone - el));
			}
			// Hills before it, range behind range, each a little darker and clearer than the one beyond.
			for (int i = 0; i < 3; i++) {
				float k = float(i);
				float hill = (0.05 - 0.013 * k) * (0.55 + 0.75 * texture(noise, vec2(az * (2.0 + k), 0.11 + k * 0.27)).r) + 0.007 * texture(noise, vec2(az * (11.0 + 6.0 * k), 0.6 + k * 0.1)).r;
				float side = texture(noise, vec2(az * (11.0 + 6.0 * k) + 0.012, 0.6 + k * 0.1 + el)).r - texture(noise, vec2(az * (11.0 + 6.0 * k) - 0.012, 0.6 + k * 0.1 + el)).r;
				vec3 colour = mix(vec3(0.1, 0.07, 0.18), air, 0.62 - 0.17 * k) * (1.0 + side * 1.2);
				colour = mix(colour, air, 0.5 * smoothstep(hill, hill * 0.3, el));
				c = mix(c, colour, smoothstep(-0.001, 0.001, hill - el));
			}
			// Mist lying before them, in long banks, over the town's far side.
			float mist = texture(noise, vec2(az * 2.0 + TIME * 0.0006, el * 1.6)).r * 0.7 + texture(noise, vec2(az * 6.0 + TIME * 0.0011, el * 5.0 + 0.4)).r * 0.3;
			c = mix(c, air, (0.25 + 0.6 * smoothstep(0.35, 0.75, mist)) * smoothstep(0.11, 0.015, el));
		}
	}
	COLOR = c;
}
