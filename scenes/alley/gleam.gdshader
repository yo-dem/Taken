// The gleam round the mouth of a passage: a thin warm line along its edges, softly spread, with glints that
// wander along it. On an upright quad just in front of the mouth; seen alike from both sides.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never;

uniform vec2 a;                       // the mouth's three corners, on the quad (metres from its middle)
uniform vec2 b;
uniform vec2 c;
uniform vec3 colour : source_color = vec3(1.0, 0.72, 0.4);
uniform float strength = 1.0;

varying vec2 at;

void vertex() { at = VERTEX.xy; }

float hash(float n) { return fract(sin(n * 91.7) * 43758.5453); }

// How far from an edge, and how far along it.
vec2 edge(vec2 p, vec2 from, vec2 to) {
	vec2 way = to - from;
	float t = clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0);
	return vec2(length(p - from - way * t), t * length(way));
}

void fragment() {
	// The nearest of the two edges that stand; the ground's, fainter.
	vec2 up = edge(at, a, b), slope = edge(at, b, c), ground = edge(at, c, a);
	float around = up.x < slope.x ? up.y : length(b - a) + slope.y;
	float d = min(up.x, slope.x);
	float line = 0.6 * exp(-d * d / 0.00001) + 0.26 * exp(-d / 0.012) + 0.12 * exp(-ground.x / 0.012);

	// It breathes, unevenly along its length; and here and there a glint swells and dies.
	float wave = 0.62 + 0.24 * sin(around * 9.0 - TIME * 0.9) + 0.14 * sin(around * 23.0 + TIME * 1.7);
	float cell = around / 0.07, n = floor(cell), slow = TIME * 0.45 + hash(n) * 7.0;
	float turn = floor(slow), swell = pow(sin(fract(slow) * PI), 6.0) * step(0.6, hash(n + turn * 13.0));
	float off = (fract(cell) - 0.3 - 0.4 * hash(n + turn * 5.0)) * 0.07;
	float glint = swell * exp(-(off * off + d * d) / 0.00002);

	float fade = smoothstep(0.0, 0.05, 0.5 - max(abs(UV.x - 0.5), abs(UV.y - 0.5)));
	ALBEDO = colour * (line * wave + glint * 1.8) * strength * fade;
}
