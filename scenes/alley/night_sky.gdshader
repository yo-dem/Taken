// The sky over the lane: cheap on purpose (the integrated graphics card). Dark blue overhead, the
// city's glow low down, stars, a thin moon, low clouds drifting, lit from below by the city, and now
// and then the blinking lights of a plane going over. The light the sky gives the world is not used
// (the night's ambient light is a colour), so the cubemap pass only draws the gradient.
shader_type sky;

uniform vec3 zenith : source_color = vec3(0.012, 0.016, 0.045);
uniform vec3 city : source_color = vec3(0.2, 0.11, 0.24);    // the glow low down
uniform vec3 cloud_lit : source_color = vec3(0.26, 0.17, 0.3); // clouds' undersides, in the city's light
uniform float stars = 1.0;       // how much they show (little, at dusk)
uniform vec3 moon_dir = vec3(0.35, 0.72, 0.6);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

float hash13(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

void sky() {
	vec3 d = normalize(EYEDIR);
	vec3 c = mix(city, zenith, pow(smoothstep(-0.05, 0.65, d.y), 0.7));
	if (!AT_CUBEMAP_PASS) {
		float high = smoothstep(0.04, 0.3, d.y);

		// Stars: few (the city's light hides most). Nearly half shine still; the others tremble, each
		// by its own amount and at its own pace (numbers of its own: h is nearly the same for all of them).
		vec3 p = d * 260.0;
		vec3 cell = floor(p);
		float h = hash13(cell);
		if (h > 0.993) {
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
			c += tint * smoothstep(0.42, 0.0, r) * twinkle * high * stars * (0.25 + 0.85 * bright * bright);
		}

		// The moon, thin: a bright disk less a disk a little aside; a faint halo.
		vec3 m = normalize(moon_dir);
		float on = dot(d, m);
		vec3 aside = normalize(m + normalize(cross(m, vec3(0.0, 1.0, 0.0))) * 0.012 + vec3(0.0, 0.006, 0.0));
		float disk = smoothstep(0.99955, 0.99962, on) * (1.0 - smoothstep(0.99955, 0.99962, dot(d, aside)));
		c += vec3(0.95, 0.93, 0.85) * disk * 1.6;
		c += vec3(0.25, 0.28, 0.4) * pow(max(on, 0.0), 900.0) * 0.5;

		// Low clouds: the noise on a plane overhead, drifting, thicker towards the horizon,
		// lit below by the city; the moon behind them dims.
		vec2 uv = d.xz / (d.y + 0.12) * 0.35 + vec2(TIME * 0.004, TIME * 0.0015);
		float cloud = texture(noise, uv).r * 0.6 + texture(noise, uv * 2.3 + vec2(0.4, 0.1)).r * 0.4;
		cloud = smoothstep(0.48, 0.78, cloud) * smoothstep(0.0, 0.12, d.y);
		vec3 lit = mix(cloud_lit, cloud_lit * 0.45, smoothstep(0.1, 0.8, d.y));
		c = mix(c, lit, cloud * 0.85);

		// A plane, now and then: a red light blinking, a white one flashing, crossing slowly.
		float t = mod(TIME, 70.0) / 70.0;
		float a = mix(-1.2, 2.4, t);
		vec3 plane = normalize(vec3(cos(a), 0.55 + 0.15 * sin(a * 0.7), sin(a) * 0.8 + 0.3));
		float near = dot(d, plane);
		vec3 lights = vec3(1.0, 0.25, 0.2) * step(0.5, fract(TIME * 0.9)) + vec3(1.6) * step(0.93, fract(TIME * 0.6 + 0.3));
		c += lights * smoothstep(0.99999, 0.999996, near) * (1.0 - cloud);
	}
	COLOR = c;
}
