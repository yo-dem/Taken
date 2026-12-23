// The gleam round the mouth of a passage, or round the face of a thing to push (four corners): a thin warm line along its edges, softly spread, with glints that
// wander along it. On an upright quad just in front of the mouth; seen alike from both sides.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never;

uniform vec2 a;                       // the mouth's three corners, on the quad (metres from its middle)
uniform vec2 b;
uniform vec2 c;
uniform vec2 e;
uniform bool four = false;            // a fourth corner, and all its edges alike
uniform vec3 round_side = vec3(0.0);   // a round thing instead: on a shell round it, its rim (b.y) and foot (a.y), on this side
uniform vec3 colour : source_color = vec3(1.0, 0.72, 0.4);
uniform float strength = 1.0;

varying vec2 at;
varying vec3 shell;

void vertex() {
	at = VERTEX.xy;
	shell = VERTEX;
}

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

	if (four) {
		vec2 top = edge(at, b, c), down = edge(at, c, e), foot = edge(at, e, a);
		d = up.x;
		around = up.y;
		if (top.x < d) { d = top.x; around = length(b - a) + top.y; }
		if (down.x < d) { d = down.x; around = length(b - a) + length(c - b) + down.y; }
		if (foot.x < d) { d = foot.x; around = length(b - a) + length(c - b) + length(e - c) + foot.y; }
		line = 0.6 * exp(-d * d / 0.00001) + 0.26 * exp(-d / 0.012);
	}

	float side = 1.0;
	bool shelled = dot(round_side, round_side) > 0.0;
	if (shelled) {
		vec3 out_ = normalize(vec3(shell.x, 0.0, shell.z));
		vec3 across = vec3(round_side.z, 0.0, -round_side.x);
		d = min(abs(shell.y - a.y), abs(shell.y - b.y));
		around = atan(dot(out_, across), dot(out_, round_side)) * length(shell.xz) + (shell.y > 0.0 ? 1.0 : 0.0);
		line = 0.6 * exp(-d * d / 0.000006) + 0.3 * exp(-d / 0.01);
		side = smoothstep(-0.1, 0.7, dot(out_, round_side));
	}

	// It breathes, unevenly along its length; and here and there a glint swells and dies.
	float wave = 0.62 + 0.24 * sin(around * 9.0 - TIME * 0.9) + 0.14 * sin(around * 23.0 + TIME * 1.7);
	float cell = around / 0.07, n = floor(cell), slow = TIME * 0.45 + hash(n) * 7.0;
	float turn = floor(slow), swell = pow(sin(fract(slow) * PI), 6.0) * step(0.6, hash(n + turn * 13.0));
	float off = (fract(cell) - 0.3 - 0.4 * hash(n + turn * 5.0)) * 0.07;
	float glint = swell * exp(-(off * off + d * d) / 0.00002);

	float fade = smoothstep(0.0, 0.05, 0.5 - max(abs(UV.x - 0.5), abs(UV.y - 0.5)));
	ALBEDO = colour * (line * wave + glint * 1.8) * strength * (shelled ? side : fade);
}
