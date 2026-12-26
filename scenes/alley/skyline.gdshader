// The city far off, seen from the roof: dark blocks against the glow, a window lit here and there. No light
// and no fog falls on it: the haze is in its colours, paler lower down and further away.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled;

uniform vec3 near_colour : source_color = vec3(0.1, 0.09, 0.19);
uniform vec3 far_colour : source_color = vec3(0.27, 0.17, 0.35);

varying vec3 world;
varying flat vec3 facing;
varying flat float own;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	facing = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	own = fract(float(INSTANCE_ID) * 0.6180339);
}

void fragment() {
	float away = smoothstep(14.0, 45.0, length(VERTEX));
	vec3 c = mix(near_colour, far_colour, clamp(away + 0.25 * smoothstep(8.0, 0.0, world.y), 0.0, 1.0));
	if (abs(facing.y) < 0.5) {
		c *= abs(facing.x) > 0.5 ? 1.0 : 0.82;
		vec2 p = vec2(abs(facing.x) > 0.5 ? world.z : world.x, world.y) / vec2(0.6, 0.95);
		vec2 cell = floor(p), f = fract(p);
		float lit = step(0.92, hash(cell + own * 91.0));
		vec2 soft = fwidth(p) + 0.02;
		vec2 in_ = smoothstep(vec2(0.28), vec2(0.28) + soft, f) * (1.0 - smoothstep(vec2(0.68), vec2(0.68) + soft, f));
		float tone = hash(cell + 7.7 + own * 13.0);
		vec3 warm = tone > 0.8 ? vec3(0.5, 0.65, 0.85) : vec3(1.0, 0.62, 0.3);
		c += warm * lit * in_.x * in_.y * mix(0.75, 0.35, away) * (0.4 + 0.6 * hash(cell + 3.1));
	}
	ALBEDO = c;
}
