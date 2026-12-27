// What a shop's window (window.gdshader, kind 0: the room's shell) and the things in it (behind_glass.gdshader) have in common.
// Places are in metres: x from the glass's left, y from its bottom, z inward. The room: 1.3 m deep, 20 cm wider at each side,
// its floor 50 cm below the glass, its ceiling 10 cm over it. The uniforms are those of whoever includes this.

const float SHOP_DEEP = 1.3;

// The light at a place of the room on a face looking that way: its lamps, and what comes back from everywhere; with the shadows
// worked out as the level is built (Alley.Shops.cs): x how much of the lamps is seen from there, y how open it is.
vec3 shop_light(vec3 p, vec3 n) {
	vec3 lo = vec3(-0.2, -0.5, 0.0), wide = vec3(size.x + 0.4, size.y + 0.6, SHOP_DEEP);
	vec2 seen = texture(shadows, (p + n * 0.045 - lo) / wide).rg;
	float sum = 0.0;
	for (int i = 0; i < lamps; i++) {
		vec3 to = vec3((float(i) + 0.5) / float(lamps) * size.x, size.y * drop - 0.04, 0.8) - p;
		float far = dot(to, to);
		sum += clamp(dot(n, to) / sqrt(far + 0.001) * 0.8 + 0.2, 0.0, 1.0) / (0.16 + far * 1.5);
	}
	float round_ = (0.36 + 0.12 * n.y - 0.3 * n.z) * seen.y * seen.y;
	vec3 colour = mix(glow, vec3(dot(glow, vec3(0.4, 0.4, 0.2))), 0.12);
	return colour * energy * (0.9 * sum * seen.x + 1.15 * round_);
}

// The glass before it all: dull toward its edges, the lane hardly seen in it; then the frame and the bars between its panes, rounded.
vec3 shop_glass(vec3 c, vec2 m, float soft) {
	vec2 uv = m / size, e = min(m, size - m), g = abs(fract(uv * panes) - 0.5) / panes * size, to = size / panes * 0.5 - g;
	c *= 0.72 + 0.28 * smoothstep(0.0, 0.22, min(e.x, e.y));
	c += vec3(0.012, 0.014, 0.022) * smoothstep(0.35, 0.9, sin((uv.x + uv.y * 0.6) * 5.0 + seed) * 0.5 + 0.5);
	float edge = min(e.x, e.y) - 0.045, bars = min(to.x, to.y) - 0.013, d = min(edge, bars);
	c *= 0.6 + 0.4 * smoothstep(0.0, 0.05, d);
	float up_ = edge < bars ? (e.y < e.x ? (m.y < size.y * 0.5 ? 1.0 : -0.6) : 0.0) : 0.3;
	float round_ = edge < bars ? smoothstep(-0.045, 0.0, edge) : smoothstep(-0.013, 0.0, bars);
	return mix(c, frame * (0.8 + 0.5 * up_ * round_) + glow * energy * 0.05 * round_, smoothstep(soft, -soft, d));
}
