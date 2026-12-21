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
		// Lit from above inside: brighter up, darker down.
		c = glow * energy * (0.35 + 0.9 * smoothstep(0.0, 1.0, uv.y));
		// Shelves every 30 cm above the counter, and goods on them.
		float above = m.y - 0.35;
		if (above > 0.0) {
			float row = floor(above / 0.3);
			float on = fract(above / 0.3);
			float shelf = step(on, 0.06);
			vec2 cell = vec2(floor(m.x / 0.09), row);
			float tall = 0.35 + 0.55 * hash(cell);
			float good = step(0.1, on) * step(on, 0.1 + tall * 0.85) * step(0.15, fract(m.x / 0.09)) * step(0.3, hash(cell + 3.1));
			vec3 tint = mix(vec3(0.9, 0.4, 0.3), vec3(0.3, 0.6, 0.9), hash(cell + 7.7));
			c = mix(c, c * tint * 1.4, good * 0.8);
			c = mix(c, c * 0.25, shelf);
		} else {
			c *= 0.3; // the counter
		}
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
