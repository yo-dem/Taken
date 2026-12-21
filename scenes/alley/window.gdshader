// A window seen from the lane, drawn on a flat sheet in front of the wall: a frame and its bars,
// and behind the glass what there is. A shop (kind 0): lit from a lamp up inside, shelves with
// goods on them, a counter low down. A lit room (1): a curtain drawn to one side, a lamp's warm
// blot, a blind half down. A dark room (2): black glass, the sky's faint light, a streak of
// reflection. Unshaded: it gives its own light, as the panels did.
shader_type spatial;
render_mode unshaded, cull_back;

uniform int kind = 0;
uniform vec3 glow : source_color = vec3(1.0, 0.6, 0.3);
uniform float energy = 0.3;
uniform vec2 size = vec2(1.0, 1.0);   // metres: wide, high
uniform vec2 panes = vec2(2.0, 1.0);  // glass panes across and up
uniform float seed = 0.0;
uniform vec3 frame : source_color = vec3(0.08, 0.08, 0.09);

float hash(vec2 p) { return fract(sin(dot(p + seed, vec2(127.1, 311.7))) * 43758.5453); }

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	vec2 m = uv * size; // metres from the bottom left
	vec3 c;
	if (kind == 0) {
		// Seen against the light: a bright back wall, darker at its sides, and lamps hanging inside.
		c = glow * energy * (0.5 + 0.7 * uv.y) * (0.55 + 0.45 * sin(uv.x * 3.14159));
		for (int i = 0; i < 3; i++) {
			vec2 lamp = vec2((float(i) + 0.5) / 3.0, 0.88) * size;
			c += glow * energy * 1.5 * exp(-dot(m - lamp, m - lamp) * 40.0);
			if (abs(m.x - lamp.x) < 0.006 && m.y > lamp.y) c *= 0.3; // its cord
		}
		// Two shelves on the back wall, with bottles and jars on them, all dark against it.
		float dark = 0.0;
		for (int r = 0; r < 2; r++) {
			float base = 0.55 + float(r) * 0.32;
			if (abs(m.y - base) < 0.012) dark = 1.0;
			float x = m.x / 0.075;
			float id = floor(x) + float(r) * 31.0;
			float k = hash(vec2(id, 1.0));
			float fx = fract(x) - 0.5;
			float y = m.y - base;
			if (k < 0.55) {
				// A bottle: a body, a shoulder, a neck.
				float h = 0.13 + 0.07 * hash(vec2(id, 2.0));
				float w = y < h * 0.6 ? 0.22 : (y < h * 0.72 ? mix(0.22, 0.07, (y - h * 0.6) / (h * 0.12)) : 0.07);
				if (y > 0.0 && y < h && abs(fx) < w) dark = 1.0;
			} else if (k < 0.8) {
				// A jar with a lid.
				float h = 0.08 + 0.03 * hash(vec2(id, 3.0));
				if (y > 0.0 && y < h && abs(fx) < 0.36) dark = 1.0;
			}
		}
		// The counter low down, with a till on it, and a plant at one end.
		if (m.y < 0.32) dark = 1.0;
		vec2 till = vec2(size.x * (0.25 + 0.5 * hash(vec2(9.0))), 0.32);
		if (abs(m.x - till.x) < 0.1 && m.y < till.y + 0.12 - (m.x - till.x + 0.1) * 0.3) dark = 1.0;
		vec2 plant = vec2(size.x - 0.2, 0.32);
		vec2 d = (m - plant - vec2(0.0, 0.16)) / vec2(0.13, 0.18);
		if (length(d) + 0.25 * sin(atan(d.y, d.x) * 7.0) < 1.0) dark = 1.0;
		c = mix(c, c * 0.12, dark);
		// A small sign hung in the glass, lit.
		vec2 sign = vec2(size.x * 0.82, size.y * 0.62);
		vec2 q = abs(m - sign);
		if (q.x < 0.12 && q.y < 0.05) c = mix(vec3(1.0, 0.3, 0.35) * 1.8, vec3(0.05), step(0.008, min(0.12 - q.x, 0.05 - q.y)) * step(q.y, 0.035) * step(0.5, fract(m.x * 28.0)));
	} else if (kind == 1) {
		c = glow * energy;
		// A lamp somewhere inside.
		vec2 lamp = vec2(0.3 + 0.4 * hash(vec2(1.0)), 0.6);
		c *= 0.45 + 0.9 * exp(-dot(uv - lamp, uv - lamp) * 9.0);
		// A curtain to one side, in folds.
		bool left = hash(vec2(2.0)) < 0.5;
		float x = left ? uv.x : 1.0 - uv.x;
		float drawn = 0.25 + 0.15 * hash(vec2(3.0));
		if (x < drawn) c = glow * energy * (0.35 + 0.25 * sin(x * 70.0)) * vec3(1.0, 0.85, 0.75);
		// A blind half down, in slats.
		float down = 1.0 - 0.45 * hash(vec2(4.0));
		if (uv.y > down) c *= 0.55 + 0.25 * step(0.5, fract(m.y * 30.0));
	} else {
		// Dark: the sky's faint light, more up; a streak of reflection across.
		c = vec3(0.02, 0.025, 0.045) + vec3(0.03, 0.035, 0.06) * uv.y;
		float streak = smoothstep(0.08, 0.0, abs(uv.x - uv.y * 0.6 - 0.2 - 0.3 * hash(vec2(5.0))));
		c += vec3(0.05, 0.06, 0.09) * streak;
	}
	// The frame round it and the bars between its panes.
	vec2 e = min(m, size - m);
	float border = step(min(e.x, e.y), 0.045);
	vec2 p = fract(uv * panes);
	vec2 bar = min(p, 1.0 - p) / panes * size;
	float bars = step(min(bar.x, bar.y), 0.016);
	c = mix(c, frame, max(border, bars));
	ALBEDO = c;
}
