// A night sky of paper: sheets of blue one over the other, torn along hills of cloud, each with a pale
// torn edge and a soft shadow on the sheet behind; pinholes for the far stars. Cheap on purpose.
shader_type sky;

uniform vec3 zenith : source_color = vec3(0.045, 0.06, 0.17);
uniform vec3 low : source_color = vec3(0.2, 0.22, 0.42);
uniform vec3 core : source_color = vec3(0.62, 0.64, 0.8);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

float hash13(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

void sky() {
	vec3 d = normalize(EYEDIR);
	vec3 c = zenith;
	if (!AT_CUBEMAP_PASS) {
		vec3 p = d * 170.0;
		vec3 cell = floor(p);
		float h = hash13(cell);
		if (h > 0.992) {
			float kind = hash13(cell + 17.3), pace = hash13(cell + 41.9);
			float shine = kind < 0.5 ? 1.0 : 1.0 - 0.6 * (0.5 + 0.5 * sin(TIME * mix(0.6, 4.0, pace) + kind * 60.0));
			c += vec3(1.0, 0.92, 0.75) * smoothstep(0.32, 0.22, length(fract(p) - 0.5)) * shine * (0.2 + 0.6 * pace);
		}
		// The sheets, from the farthest to the nearest: each lower, paler.
		float turn = atan(d.x, d.z) / TAU;
		for (int i = 0; i < 4; i++) {
			float k = float(i);
			vec2 at = vec2(turn * (1.0 + k * 0.0) + k * 0.37 + TIME * 0.0004 * (k + 1.0), k * 0.23);
			float top = 0.78 - k * 0.17 + (texture(noise, at * vec2(1.0, 1.0)).r - 0.5) * 0.34 + (texture(noise, at * 9.0).r - 0.5) * 0.012;
			float under = top - d.y;
			vec3 sheet = mix(zenith, low, (k + 1.0) / 4.5);
			c *= 1.0 - 0.45 * smoothstep(-0.035, 0.0, under) * step(under, 0.0);
			c = mix(c, mix(core * (0.35 + 0.12 * k), sheet, smoothstep(0.004, 0.008, under)), step(0.0, under));
		}
		c *= 0.94 + 0.12 * texture(noise, vec2(turn * 40.0, d.y * 9.0)).r;
	}
	COLOR = c;
}
