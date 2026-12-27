// What is behind an ordinary window, for the lane's (window.gdshader) and the neighbours' (skyline.gdshader): a room with depth.
// m: where on the opening, metres from its bottom left; opening: the opening's, metres; slant: how far one looks aside for each metre
// further in; s: the window's own number; b: how soft its edges are (about a dot of the screen, in metres).

float room_hash(float k, float s) { return fract(sin(k * 127.1 + s * 311.7) * 43758.5453); }
float room_rect(vec2 p, vec2 lo, vec2 hi, float b) { vec2 d = min(p - lo, hi - p); return smoothstep(-b, b, min(d.x, d.y)); }

// A cloth's colour, quiet ones.
vec3 room_cloth(float k, float s) {
	float h = room_hash(k, s);
	return h < 0.3 ? vec3(0.85, 0.72, 0.55) : h < 0.5 ? vec3(0.75, 0.36, 0.26) : h < 0.7 ? vec3(0.42, 0.55, 0.48) : h < 0.85 ? vec3(0.8, 0.8, 0.76) : vec3(0.42, 0.46, 0.62);
}

// The curtains at both sides (or one; or drawn): cloth hanging straight down from its rail by its own weight, a little fuller toward the
// bottom, in soft pleats no two as wide, that run from top to bottom. (Held back at the waist, they looked bent, wrongly.)
// How they take the light (x) and how surely one is there (y).
vec2 room_curtain(vec2 p, vec2 opening, float s, float b, bool closed) {
	float left = opening.x * (room_hash(11.0, s) < 0.2 ? 0.0 : 0.12 + 0.14 * room_hash(12.0, s)), right = opening.x * (0.12 + 0.14 * room_hash(13.0, s));
	if (closed) { left = opening.x * (0.42 + 0.14 * room_hash(12.0, s)); right = opening.x - left - 0.05 * room_hash(15.0, s); }
	bool is_left = closed ? p.x < left : p.x < opening.x * 0.5;
	float down = clamp(1.0 - p.y / opening.y, 0.0, 1.0), full_ = is_left ? left : right, from = is_left ? p.x : opening.x - p.x;
	float wide = full_ * (closed ? 1.0 : 0.88 + 0.12 * down);
	// (Pleats about 5 cm wide, pressed together or let out; deeper lower down.)
	float along = from / max(wide, 0.01) * full_ / 0.05, one = is_left ? s : s + 4.0;
	along += 0.7 * sin(along * 0.9 + one * 5.0) + 0.45 * sin(along * 0.37 + one * 11.0);
	float pleat = abs(sin(along * 1.5708)), round_ = sqrt(pleat + 0.01), id = floor(along * 0.5);
	float light_ = mix(0.75, round_, 0.55 + 0.45 * down) * (0.82 + 0.3 * room_hash(id + 60.0, s)) * smoothstep(0.0, 0.045, opening.y - p.y + 0.012);
	wide += 0.006 * down * sin(along * 1.5708);
	return vec2(mix(0.6, clamp(light_, 0.0, 1.0), smoothstep(0.05, 0.012, b)), smoothstep(-b, b, wide - from));
}

// Small things standing on the sill: 0 nothing there, else how light they are is left to whoever draws them.
float room_things(vec2 p, vec2 opening, float s, float b) {
	float c = 0.0;
	for (int i = 0; i < 3; i++) {
		float k = float(i), what = room_hash(20.0 + k, s), x = opening.x * (0.22 + 0.28 * k) + 0.05 * (room_hash(25.0 + k, s) - 0.5);
		vec2 q = p - vec2(x, 0.0);
		if (what < 0.22) { // a bottle
			c = max(c, room_rect(q, vec2(-0.028, -0.1), vec2(0.028, 0.13), b));
			c = max(c, room_rect(q, vec2(-0.01, 0.1), vec2(0.01, 0.2), b));
		} else if (what < 0.5) { // a plant in its pot
			float r = 0.075 + 0.05 * room_hash(30.0 + k, s);
			c = max(c, room_rect(q, vec2(-0.045 - q.y * 0.15, -0.1), vec2(0.045 + q.y * 0.15, 0.09), b));
			vec2 l = q - vec2(0.0, 0.1 + r);
			float a = atan(l.y, l.x);
			c = max(c, smoothstep(-b, b, r * (0.72 + 0.28 * sin(a * (5.0 + floor(4.0 * room_hash(33.0 + k, s))) + s * 7.0) + 0.12 * sin(a * 3.0 + s)) - length(l * vec2(1.0, 0.8))));
		} else if (what < 0.65) { // books, one leaning
			c = max(c, room_rect(q, vec2(-0.05, -0.1), vec2(-0.015, 0.16), b));
			c = max(c, room_rect(q, vec2(-0.012, -0.1), vec2(0.018, 0.14), b));
			c = max(c, room_rect(q - vec2(q.y * 0.3, 0.0), vec2(0.022, -0.1), vec2(0.045, 0.15), b));
		}
	}
	return c;
}

vec3 lit_room(vec2 m, vec2 opening, vec2 slant, vec3 light, float s, float b) {
	slant = clamp(slant, vec2(-3.0), vec2(3.0));
	vec2 lamp = vec2(opening.x * (0.3 + 0.4 * room_hash(1.0, s)), opening.y * (0.66 + 0.16 * room_hash(2.0, s)));
	float sort = room_hash(3.0, s);
	float spread = exp(-dot(m - slant * 0.4 - lamp, m - slant * 0.4 - lamp) * 1.6 / (opening.y * opening.y));
	if (sort < 0.2) {
		// Paper screens: the light even behind them, thin bars, somebody's plant or chair throwing its shadow on them.
		vec3 c = light * (0.32 + 0.55 * spread);
		vec2 n = vec2(4.0, max(3.0, floor(opening.y / 0.2))), g = abs(fract(m / opening * n) - 0.5) / n * opening;
		vec2 to = opening / n * 0.5 - g;
		c *= 1.0 - 0.3 * room_things((m - vec2(0.03, 0.02)) / 1.7, opening / 1.7, s + 3.0, b + 0.035);
		return c * (1.0 - 0.62 * smoothstep(0.007 + b, 0.007 - b, min(to.x, to.y)));
	}
	// The wall across the room.
	vec2 w = m - slant * 1.5;
	vec3 paper = mix(vec3(1.0, 0.84, 0.62), vec3(0.82, 0.92, 0.8), room_hash(4.0, s));
	vec3 c = paper * light * (0.14 + 0.5 * exp(-dot(w - lamp, w - lamp) * 1.1));
	c *= mix(0.5, 1.0, smoothstep(-0.02, 0.02, w.y + 0.02));                       // darker panels below
	c = mix(c, light * 0.2, smoothstep(opening.y + 0.28, opening.y + 0.32, w.y));           // the ceiling
	c *= 1.0 - 0.45 * smoothstep(opening.x * 0.5 + 0.55, opening.x * 0.5 + 0.6, abs(w.x - opening.x * 0.5)); // the side walls
	// A picture, or a shelf of books, or a cupboard.
	float x = opening.x * (0.15 + 0.7 * room_hash(5.0, s)), stands = room_hash(6.0, s);
	if (stands < 0.4) {
		float in_ = room_rect(w, vec2(x - 0.17, 0.42), vec2(x + 0.17, 0.72), b * 2.0);
		c = mix(c, c * 0.3, room_rect(w, vec2(x - 0.2, 0.39), vec2(x + 0.2, 0.75), b * 2.0));
		c = mix(c, light * room_cloth(7.0, s) * (0.22 + 0.18 * step(0.55 + 0.05 * sin(w.x * 14.0 + s), w.y)), in_);
	} else if (stands < 0.75) {
		for (int r = 0; r < 2; r++) {
			vec2 q = w - vec2(x, 0.3 + 0.32 * float(r));
			float id = floor(q.x / 0.045) + float(r) * 40.0, tall = 0.13 + 0.1 * room_hash(id + 50.0, s);
			float book = step(room_hash(id + 90.0, s), 0.8) * room_rect(q, vec2(-0.33, 0.0), vec2(0.33, tall), b * 2.0);
			c = mix(c, c * 0.55 * room_cloth(id + 130.0, s) * 1.3, book);
			c = mix(c, c * 0.3, room_rect(q, vec2(-0.36, -0.03), vec2(0.36, 0.0), b * 2.0));
		}
	} else {
		c = mix(c, c * vec3(0.45, 0.32, 0.25), room_rect(w, vec2(x - 0.38, -1.0), vec2(x + 0.38, 0.8), b * 2.0));
		c *= 1.0 - 0.5 * room_rect(w, vec2(x - 0.008, -1.0), vec2(x + 0.008, 0.78), b * 2.0);
	}
	// The lamp, hung from the ceiling in the middle of the room.
	vec2 h = m - slant * 0.85 - lamp;
	c *= 1.0 - 0.6 * smoothstep(0.006 + b, 0.006 - b, abs(h.x)) * step(0.1, h.y);
	float shade = smoothstep(-b, b, mix(0.15, 0.05, clamp((h.y + 0.02) / 0.12, 0.0, 1.0)) - abs(h.x)) * smoothstep(-0.02 - b, -0.02 + b, h.y) * smoothstep(0.1 + b, 0.1 - b, h.y);
	c = mix(c, light * mix(1.5, 0.6, clamp((h.y + 0.02) / 0.12, 0.0, 1.0)), shade);
	c += light * 0.3 * exp(-dot(h, h) * 14.0);
	// On the sill, dark against the room, a little colour left on them.
	float things = room_things(m - slant * 0.07, opening, s, b);
	c = mix(c, c * 0.16 + light * room_cloth(8.0, s) * 0.035, things);
	if (sort < 0.8) {
		vec2 cloth = room_curtain(m - slant * 0.03, opening, s, b, false);
		c = mix(c, light * room_cloth(9.0, s) * (0.13 + 0.3 * cloth.x) * (0.45 + 0.75 * spread), cloth.y);
	} else {
		// A blind part of the way down, not quite level.
		float down = opening.y * (0.45 + 0.35 * room_hash(16.0, s)) + (m.x - opening.x * 0.5) * 0.05 * (room_hash(17.0, s) - 0.5);
		float slat = fract((m.y - down) / 0.045);
		c = mix(c, light * vec3(0.9, 0.82, 0.66) * mix(0.32, 0.12 + 0.4 * slat, smoothstep(0.03, 0.008, b)) * (0.5 + 0.6 * spread), smoothstep(-b, b, m.y - down));
	}
	return c;
}

// No light in it: the glass gives back a little of the sky, and lets one guess the curtains.
vec3 dark_room(vec2 m, vec2 opening, vec2 slant, float s, float b) {
	slant = clamp(slant, vec2(-3.0), vec2(3.0));
	vec2 part = m / opening;
	vec3 c = vec3(0.007, 0.008, 0.016);
	float sort = room_hash(3.0, s);
	vec2 cloth = room_curtain(m - slant * 0.03, opening, s, b, sort < 0.4);
	c = mix(c, room_cloth(9.0, s) * vec3(0.05, 0.053, 0.075) * (0.3 + 0.8 * cloth.x), cloth.y);
	c = mix(c, vec3(0.03, 0.031, 0.042), room_things(m - slant * 0.07, opening, s, b) * step(0.4, sort));
	// The sky in the glass, broken: no pane is quite flat.
	float lies = part.y * 0.8 + 0.25 * sin(part.x * 3.0 + s) + 0.12 * sin(part.y * 7.0 + part.x * 5.0 + s * 3.0);
	return c * 0.8 + vec3(0.02, 0.022, 0.036) * smoothstep(0.2, 1.1, lies);
}
