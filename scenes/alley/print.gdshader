// The print of a wet paw: a pad and four toes of water on the ground, dark and shining. It dries from its
// edges in, and its sheen goes first. Each print's own: when it was made, how long it lasts (seconds),
// how much water, whether a front paw's.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, shadows_disabled;

uniform float now = 0.0;

varying flat vec4 own;

void vertex() { own = INSTANCE_CUSTOM; }

// How far inside an ellipse (1 at its middle, 0 at its edge, less outside).
float pad(vec2 p, vec2 at, vec2 size) { return 1.0 - length((p - at) / size); }

void fragment() {
	float age = (now - own.x) / own.y;
	if (age >= 1.0) discard;
	// x to the cat's side, y ahead; -1 to 1 over the quad.
	vec2 p = vec2(UV.x, UV.y) * 2.0 - 1.0;
	p.x = abs(p.x);
	float wide = mix(0.92, 1.0, own.w); // the front paws are rounder
	p.x /= wide;
	float d = pad(p, vec2(0.0, -0.32), vec2(0.5, 0.42));
	d = max(d, pad(p, vec2(0.21, 0.4), vec2(0.18, 0.25)) * 0.6);
	d = max(d, pad(p, vec2(0.6, 0.1), vec2(0.17, 0.23)) * 0.6);
	float gone = age * age * 0.45;
	float soft = max(fwidth(d), 0.06);
	float on = smoothstep(gone, gone + soft, d);
	float left = (1.0 - smoothstep(0.35, 1.0, age)) * mix(0.35, 1.0, own.z);
	ALBEDO = vec3(0.02, 0.022, 0.028);
	ROUGHNESS = mix(0.06, 0.6, smoothstep(0.1, 0.7, age));
	SPECULAR = 0.6;
	// The film of water gives back a little of the sky: what tells it on dark asphalt; more seen from low down.
	float low = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.0);
	EMISSION = vec3(0.3, 0.38, 0.55) * mix(0.08, 0.32, low) * (1.0 - smoothstep(0.0, 0.8, age));
	ALPHA = on * left * 0.8;
}
