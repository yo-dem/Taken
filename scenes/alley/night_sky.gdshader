// The sky over the town by night. From far to near: the glow low down, stars and the milky way, the moon, clouds, a lone
// mountain, hills. Nothing in it is drawn clearly: distance takes the detail away (the user's wish; a moon with craters and clouds
// made of modelled puffs looked drawn on a sheet of paper). The clouds are vapour, gone through step by step (clouds()), in a
// pass of half the size: cheaper, and softer. Now and then a falling star.
// The light the sky gives the world is not used (the ambient light is a colour), so the cubemap pass only
// draws the gradient. Azimuths are in turns, from +x (the way one looks as the game begins) toward +z.
shader_type sky;
render_mode use_half_res_pass;

uniform vec3 zenith : source_color = vec3(0.012, 0.016, 0.055);
uniform vec3 middle : source_color = vec3(0.075, 0.06, 0.19);
uniform vec3 city : source_color = vec3(0.33, 0.27, 0.36);         // the glow low down
uniform vec3 haze : source_color = vec3(0.3, 0.29, 0.4); // the air in between, the same in the sky, the town, the mist
uniform vec3 cloud_dark : source_color = vec3(0.15, 0.13, 0.27); // a cloud's shade
uniform vec3 cloud_pale : source_color = vec3(0.68, 0.66, 0.84); // and where the moon reaches it
uniform vec3 cloud_warm : source_color = vec3(0.5, 0.25, 0.32);   // and low down, over the town
uniform vec3 moon_dir = vec3(0.93, 0.29, -0.24);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler3D billows : filter_linear_mipmap, repeat_enable;

const float DEEP = 0.34; // how thick the clouds' layer is, to its height
const float LOW = 0.11; // how much the clouds' layer bends down to the horizon: the less, the further it goes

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

// How thick the vapour is at a point of the layer the clouds lie in: p.y goes from 0, their foot, to 1, the highest top.
// Thin sheets drawn out long by the wind, in bands and threads, wide spread: no round heaps (the user found those like candy floss).
// Where the sheets lie the flat noise says, their threads are the noise in space, stretched along the wind.
float vapour(vec3 p, bool fine) {
	const vec2 WIND = vec2(0.36, 0.933);
	vec2 at = p.xz + vec2(0.0045, 0.0118) * TIME;
	float u = dot(at, WIND), v = dot(at, vec2(-WIND.y, WIND.x));
	// The wind does not blow straight: the bands bend, draw together and part again.
	v += (textureLod(noise, at * 0.021 + 0.37, 0.0).r - 0.5) * 1.9 + (textureLod(noise, at * 0.07 + 0.11, 0.0).r - 0.5) * 0.35;
	// (The moon keeps a clearer space round it.)
	vec2 off = p.xz - moon_dir.xz / (moon_dir.y + LOW) * 1.15;
	float sheet = textureLod(noise, vec2(u * 0.016 + 0.2, v * 0.034), 0.0).r * 0.7 + textureLod(noise, vec2(u * 0.05, v * 0.13 + 0.6), 0.0).r * 0.3;
	sheet = smoothstep(0.22, 0.78, sheet) - 0.16 * exp(-dot(off, off) * 1.2);
	float body = sheet * smoothstep(0.0, 0.25, p.y) * smoothstep(1.0, 0.35, p.y);
	if (body <= 0.02) return 0.0;
	float thread = textureLod(billows, vec3(u * 0.13, p.y * 0.22, v * 0.5), 0.0).r;
	if (fine) thread = thread * 0.6 + textureLod(billows, vec3(u * 0.3 + 0.3, p.y * 0.4, v * 1.5), 0.0).r * 0.27 + textureLod(billows, vec3(u * 0.75, p.y * 0.7 + 0.5, v * 4.1), 0.0).r * 0.13;
	return max(body - (1.0 - smoothstep(0.18, 0.82, thread)) * 0.6, 0.0);
}

// The clouds, gone through step by step: the light of the moon reaches so far into them, the town's glow lies under them,
// and the further off they are the more they are lost in the air. Colour (already weighed) and how much they hide.
vec4 clouds(vec3 d, float dither) {
	vec3 m = normalize(moon_dir);
	const int Steps = 28;
	float from = 1.0 / (d.y + LOW), step_ = DEEP * from / float(Steps);
	float t = from + step_ * dither, through = 1.0;
	vec3 light = vec3(0.0);
	float on = max(dot(d, m), 0.0);
	float ahead = 0.5 + 0.38 * pow(on, 4.0) + 0.6 * pow(on, 40.0); // against the light they shine at their thin edges
	for (int i = 0; i < Steps; i++) {
		vec3 p = vec3(d.x * t, (t - from) / (DEEP * from), d.z * t);
		float here = vapour(p, true);
		if (here > 0.0) {
			float shade = vapour(p + vec3(m.x * 0.16, 0.1, m.z * 0.16), false) + 1.7 * vapour(p + vec3(m.x * 0.42, 0.24, m.z * 0.42), false);
			float lit = exp(-shade * 2.6) * 0.6 + exp(-shade * 0.7) * 0.4;
			vec3 c = cloud_dark * (0.5 + 0.75 * p.y) + cloud_pale * lit * ahead + cloud_warm * 0.12 * (1.0 - p.y);
			c = mix(c, mix(haze, middle, smoothstep(0.02, 0.4, d.y)), 1.0 - exp(-max(t - 1.2, 0.0) * 0.17));
			float stop = 1.0 - exp(-here * step_ * 9.0);
			light += c * stop * through;
			through *= 1.0 - stop;
			if (through < 0.03) break;
		}
		t += step_;
	}
	return vec4(light, 1.0 - through) * smoothstep(0.01, 0.09, d.y);
}

// The mountain's rough ground, at a point of its flank (in the sky's radians): crags of every size, a little drawn out downhill.
float crags(vec3 p) {
	vec3 q = p * vec3(1.0, 0.62, 1.0);
	return textureLod(billows, q * 3.1 + 0.13, 0.0).r * 0.55 + textureLod(billows, q * 8.3 + 0.4, 0.0).r * 0.3 + textureLod(billows, q * 21.0 + 0.7, 0.0).r * 0.15;
}

// Where its flank is, seen at x aside from its middle and so high.
vec3 flank(float x, float el, float wide) {
	return vec3(x, el, -sqrt(max(wide * wide - x * x, 0.0)));
}

void sky() {
	vec3 d = normalize(EYEDIR);
	float el = d.y;
	if (AT_HALF_RES_PASS) {
		vec4 seen = vec4(0.0);
		if (!AT_CUBEMAP_PASS && el > 0.015) seen = clouds(d, fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))));
		COLOR = seen.rgb;
		ALPHA = seen.a;
	} else {
	vec3 c = mix(mix(city, middle, smoothstep(-0.03, 0.2, el)), zenith, smoothstep(0.12, 0.75, el));
	if (!AT_CUBEMAP_PASS && el > -0.12) {
		float az = atan(d.z, d.x) / TAU;
		vec3 m = normalize(moon_dir);
		float on = dot(d, m);
		float high = smoothstep(0.04, 0.3, el);

		// The milky way: a band right across, uneven, with a dark lane in it.
		vec3 pole = normalize(vec3(-0.5, 0.45, 0.74));
		float band = dot(d, pole);
		float grain = textureLod(billows, d * 0.55, 0.0).r * 0.7 + textureLod(billows, d * 1.7 + 0.2, 0.0).r * 0.3;
		float milk = exp(-band * band * 22.0) * smoothstep(0.25, 0.8, grain) * (1.0 - 0.6 * exp(-pow((band + 0.03 + (grain - 0.5) * 0.12) * 16.0, 2.0)));
		c += vec3(0.07, 0.065, 0.12) * milk * high;

		// Stars: nearly half shine still; the others tremble, each by its own amount and at its own pace.
		vec3 p = d * 260.0;
		vec3 cell = floor(p);
		if (hash13(cell) > 0.993 - 0.008 * milk && distance(d, m) > 0.045) { // (none through the moon)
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

		// A few larger and brighter than the rest, no two alike, that sparkle more (the user's wish).
		p = d * 135.0;
		cell = floor(p);
		float shell = abs(length(cell + 0.5) - 135.0); // (only cells the sky goes through the middle of: whole ones)
		if (shell < 0.15 && hash13(cell + 211.0) > 0.9955 && distance(d, m) > 0.06) {
			float large = hash13(cell + 223.0), pace = mix(1.2, 4.5, hash13(cell + 227.0)), phase = hash13(cell + 229.0) * TAU;
			float r = length(fract(p) - 0.5) / mix(0.34, 0.48, large);
			float wave = 0.5 * sin(TIME * pace + phase) + 0.3 * sin(TIME * pace * 1.73 + phase * 2.3) + 0.2 * sin(TIME * pace * 3.1 + phase * 4.1);
			vec3 tint = mix(vec3(0.72, 0.83, 1.0), vec3(1.0, 0.88, 0.74), smoothstep(0.5, 1.0, hash13(cell + 233.0)));
			c += tint * (smoothstep(1.0, 0.0, r) + 0.8 * smoothstep(0.5, 0.0, r)) * (0.75 + 0.5 * wave) * high * (1.2 + 0.9 * large);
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

		// The moon, far beyond all this air: a soft pale ball, its seas hardly there, its edge and its dark side melting
		// into the sky, dimmer toward its foot, where one looks through more haze.
		const float SIZE = 0.043;
		vec3 across = normalize(cross(vec3(0.0, 1.0, 0.0), m)), up = cross(m, across);
		vec2 on_moon = vec2(dot(d, across), dot(d, up)) / SIZE;
		float rr = dot(on_moon, on_moon);
		if (on > 0.0 && rr < 1.3) {
			vec3 ball = vec3(on_moon, sqrt(max(1.0 - rr, 0.0)));
			float seas = smoothstep(0.4, 0.68, textureLod(noise, on_moon / (1.0 + ball.z) * 0.17 + vec2(0.31, 0.62), 2.0).r);
			// Not quite full: the light comes round from beyond it, and fades over the ball toward the dark side, which the earth's own light shows dimly.
			float sun = max(dot(ball, normalize(vec3(-0.78, 0.36, 0.42))) + 0.02, 0.0);
			sun = smoothstep(0.0, 0.62, sun) * (0.2 + 0.8 * sun);
			vec3 face = (vec3(1.0, 0.95, 0.9) * sun + vec3(0.085, 0.09, 0.125) * (0.25 + 0.75 * ball.z)) * (1.0 - 0.26 * seas) * (0.86 + 0.14 * on_moon.y);
			c += face * smoothstep(1.1, 0.86, sqrt(rr));
		}
		float near = max(on, 0.0);
		c += vec3(0.24, 0.22, 0.36) * pow(near, 45.0) * 0.42 + vec3(0.32, 0.29, 0.38) * pow(near, 420.0) * 0.4;

		vec3 air = mix(haze, middle, 0.3); // what lies between here and there

		// The lone mountain, very far: the moon stands behind it, so what one sees is its shaded side, hardly darker than the air
		// before it; old snow above, broken by crags, a little light along the flank toward the moon. Its foot is lost altogether.
		float x = az * TAU - 0.13;
		if (el > 0.0 && el < 0.23 && abs(x) < 0.8) {
			float side = mix(2.9, 3.5, smoothstep(-0.16, 0.16, x)); // one flank longer than the other, passing softly into it
			float rough = (textureLod(billows, vec3(x * 2.3, 0.2, 0.6), 0.0).r - 0.5) * 0.016 + (textureLod(billows, vec3(x * 9.0, 0.7, 0.1), 0.0).r - 0.5) * 0.006;
			float top = 0.187 + 0.007 * smoothstep(-0.03, 0.03, x) - 0.004 * exp(-x * x / 0.0002);
			float line = min(0.222 * exp(-abs(x) * side), top) + rough * smoothstep(0.0, 0.12, abs(x) + 0.05);
			float is_ = smoothstep(-0.0028, 0.0028, line - el);
			if (is_ > 0.0) {
				float wide = max(-log(clamp(el, 0.01, 0.221) / 0.222) / side, abs(x) + 0.001);
				const float NEXT = 0.006;
				float h = crags(flank(x, el, wide)), hx = crags(flank(x + NEXT, el, wide + NEXT * 0.5)), hy = crags(flank(x, el + NEXT, wide));
				vec3 n = normalize(vec3(x / wide * 0.8 - (hx - h) * 5.0, 0.5 - (hy - h) * 5.0, 0.75));
				float sky_ = 0.5 + 0.5 * n.y, moon_ = max(dot(n, normalize(vec3(-0.85, 0.5, -0.05))), 0.0);
				float snow = smoothstep(0.1, 0.175, el + (h - 0.5) * 0.12) * smoothstep(0.05, 0.6, n.y + 0.25);
				vec3 ground = mix(vec3(0.02, 0.022, 0.05), vec3(0.17, 0.18, 0.29), snow) * (0.45 + 0.75 * sky_) + mix(vec3(0.03), vec3(0.22, 0.22, 0.29), snow) * moon_;
				// The air before it: some of it everywhere, all of it low down, in uneven banks.
				float bank = textureLod(noise, vec2(az * 1.7 + TIME * 0.0005, el * 1.2), 0.0).r;
				ground = mix(ground, c, 0.38);
				ground = mix(ground, air, smoothstep(0.13, 0.03, el + (bank - 0.5) * 0.09) * 0.97);
				c = mix(c, ground, is_);
			}
		}

		// (Of the clouds before the mountain, some thinner: it shows through.)
		vec4 vapour_ = HALF_RES_COLOR * (1.0 - 0.45 * exp(-x * x * 9.0) * smoothstep(0.24, 0.17, el) * smoothstep(0.06, 0.12, el));
		c = c * (1.0 - vapour_.a) + vapour_.rgb;

		if (el < 0.42) {
			// Hills before it, range behind range, each a little darker and clearer than the one beyond.
			for (int i = 0; i < 3; i++) {
				float k = float(i);
				float hill = (0.05 - 0.013 * k) * (0.55 + 0.75 * texture(noise, vec2(az * (2.0 + k), 0.11 + k * 0.27)).r) + 0.007 * texture(noise, vec2(az * (11.0 + 6.0 * k), 0.6 + k * 0.1)).r;
				float side = texture(noise, vec2(az * (11.0 + 6.0 * k) + 0.012, 0.6 + k * 0.1 + el)).r - texture(noise, vec2(az * (11.0 + 6.0 * k) - 0.012, 0.6 + k * 0.1 + el)).r;
				vec3 colour = mix(vec3(0.1, 0.07, 0.18), air, 0.74 - 0.15 * k) * (1.0 + side * 0.5);
				colour = mix(colour, air, 0.5 * smoothstep(hill, hill * 0.3, el));
				c = mix(c, colour, smoothstep(-0.0018, 0.0018, hill - el));
			}
			// Mist lying before them, in long banks, over the town's far side.
			float mist = texture(noise, vec2(az * 2.0 + TIME * 0.0006, el * 1.6)).r * 0.7 + texture(noise, vec2(az * 6.0 + TIME * 0.0011, el * 5.0 + 0.4)).r * 0.3;
			c = mix(c, air, (0.3 + 0.65 * smoothstep(0.35, 0.7, mist)) * smoothstep(0.13, 0.02, el + (mist - 0.5) * 0.05));
		}
	}
	COLOR = c;
	}
}
