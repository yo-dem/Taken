// A sheet on a wall of the lane: a bill (kind 0: a block of colour, a bold title, lines of print),
// an old newspaper (1: a headline and columns of grey lines), or a tag sprayed on (2: loops of paint,
// soft at their edges). Bills and papers are faded, stained, torn at their edges and peeled off in
// places; what is gone is not drawn (no blending: cheap, and sorted like any wall).
shader_type spatial;
render_mode diffuse_burley, cull_back;

uniform int kind = 0;
uniform float seed = 0.0;
uniform vec3 ink : source_color = vec3(0.7, 0.15, 0.1);
uniform vec3 paper : source_color = vec3(0.85, 0.82, 0.72);
uniform float torn = 0.4;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

float n(vec2 uv) { return texture(noise, uv).r; }
float hash(float x) { return fract(sin(x * 91.7 + seed * 13.1) * 43758.5453); }
float box(vec2 p, vec2 lo, vec2 hi) { return step(lo.x, p.x) * step(p.x, hi.x) * step(lo.y, p.y) * step(p.y, hi.y); }

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y); // 0..1, up is up
	vec2 s = vec2(seed * 0.071, seed * 0.113);
	float grain = n(uv * 1.5 + s);

	if (kind == 2) {
		// Loops of spray: where a slow noise crosses a few levels, a line; overspray round it.
		// Bubble letters: four or five fat blobs side by side, filled, with a dark outline.
		// (The noise holds about 13 features a tile: read slowly, so the shapes are big and whole.)
		float letters = 5.0;
		float i = floor(uv.x * letters);
		vec2 q = vec2(fract(uv.x * letters) - 0.5, (uv.y - 0.5) * 1.3);
		q.y += (hash(i) - 0.5) * 0.15;
		float body = length(q * vec2(1.0, 0.9)) + (n(uv * vec2(0.35, 0.2) + s + i * 0.13) - 0.5) * 0.7;
		float hole = length(q - vec2(0.0, 0.05)) + (n(uv * 0.3 + s + i * 0.31) - 0.5) * 0.4;
		float fill = step(body, 0.42) * step(0.12 + 0.08 * hash(i + 2.0), hole);
		float line = step(body, 0.5) * (1.0 - fill);
		if (fill + line < 0.5) discard;
		vec3 shade = ink * (0.8 + 0.2 * grain) * (0.85 + 0.3 * uv.y);
		ALBEDO = mix(vec3(0.03), shade, fill);
		ROUGHNESS = 0.6;
	} else {
	// Torn edges and peeled places.
	float edge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
	float rip = n(uv * 0.22 + s + 0.5);
	if (edge < 0.05 * rip * (0.4 + torn)) discard;
	float peel = n(uv * 0.07 + s + 0.9) + (n(uv * 0.5 + s) - 0.5) * 0.08;
	if (peel > 0.82 - torn * 0.25) discard;

	vec3 c = paper;
	if (kind == 0) {
		// A block of colour, a bold title over or under it, lines of print.
		bool top = hash(1.0) < 0.5;
		vec2 lo = top ? vec2(0.08, 0.42) : vec2(0.08, 0.08);
		vec2 hi = top ? vec2(0.92, 0.9) : vec2(0.92, 0.55);
		c = mix(c, ink * (0.8 + 0.4 * hash(2.0)), box(uv, lo, hi));
		float title = top ? 0.25 : 0.72;
		c = mix(c, ink * 0.35, box(uv, vec2(0.1, title), vec2(0.1 + 0.8 * (0.6 + 0.4 * hash(3.0)), title + 0.09)));
		float rows = top ? box(uv, vec2(0.12, 0.06), vec2(0.88, 0.2)) : box(uv, vec2(0.12, 0.6), vec2(0.88, 0.68));
		rows *= step(0.5, fract(uv.y * 55.0)) * step(0.25, n(vec2(uv.x * 0.5, floor(uv.y * 55.0) * 0.37) + s));
		c = mix(c, vec3(0.15), rows * 0.8);
	} else {
		// A headline, then columns of grey lines; a grey picture in one of them.
		c = mix(c, vec3(0.12), box(uv, vec2(0.07, 0.84), vec2(0.93, 0.93)) * step(0.3, n(vec2(uv.x * 0.7, 0.1) + s)));
		float col = fract(uv.x * 3.0);
		float text = step(0.08, col) * step(col, 0.92) * step(0.45, fract(uv.y * 70.0)) * box(uv, vec2(0.05, 0.05), vec2(0.95, 0.8));
		text *= step(0.2, n(vec2(uv.x * 1.0, floor(uv.y * 70.0) * 0.41) + s));
		c = mix(c, vec3(0.3), text * 0.7);
		float pic = box(uv, vec2(0.38, 0.45), vec2(0.62, 0.78));
		c = mix(c, vec3(0.25 + 0.3 * n(uv * 0.4 + s)), pic);
	}
	// Faded by the weather, yellowed, stained by rain running down; the paste soaked through.
	c = mix(c, paper * 0.9 + vec3(0.05, 0.03, -0.02), 0.25 + 0.2 * grain);
	float runs = smoothstep(0.55, 0.8, n(vec2(uv.x * 0.5, uv.y * 0.04) + s + 0.2));
	c *= 1.0 - 0.3 * runs;
	c *= 0.85 + 0.25 * grain;
	ALBEDO = c;
	ROUGHNESS = 0.9;
	}
}
