// The mist lying in the lane: thick along the feet of the walls and over the pavement's edge, thin in
// the middle where one walks, low, torn into drifting banks. A fog volume, so the lane's lights colour it.
shader_type fog;

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float amount = 1.0;
uniform vec4 lane = vec4(0.0, 3.0, 0.0, 24.0); // the walls: x from, x to, z from, z to
uniform float corner = -1000.0;                 // before this x it is open toward +z: another lane goes off there
uniform float mouth = 20.0;                     // where the lane opens on the street: no side walls after it

void fog() {
	vec3 w = WORLD_POSITION;
	float side = min(max(w.x - lane.x, 0.0), max(lane.y - w.x, 0.0));
	side = mix(side, 2.0, smoothstep(mouth - 0.3, mouth + 1.0, w.z));
	float near = min(side, min(max(w.z - lane.z, 0.0), mix(max(lane.w - w.z, 0.0), 2.0, smoothstep(corner + 0.5, corner - 0.5, w.x))));
	// Banks: two readings of the noise drifting apart (it has some 13 features a tile).
	float banks = texture(noise, w.xz / 14.0 + vec2(TIME * 0.003, TIME * 0.006)).r * 0.6
		+ texture(noise, w.xz / 5.5 + vec2(-TIME * 0.007, TIME * 0.011) + vec2(w.y * 0.08)).r * 0.4;
	banks = smoothstep(0.3, 0.72, banks);
	float margin = exp(-near / 0.42);
	// Higher where it is banked against a wall.
	float tall = mix(0.09, 0.3, margin) * (0.6 + 0.8 * banks);
	float low = exp(-max(w.y, 0.0) / tall);
	DENSITY = amount * low * (0.12 + margin * (1.0 + 4.0 * banks)) * smoothstep(0.0, 0.3, UVW.y < 0.5 ? 1.0 : (1.0 - UVW.y) * 2.0);
	ALBEDO = vec3(0.8, 0.86, 1.0);
	EMISSION = vec3(0.022, 0.028, 0.052) * DENSITY; // the night sky's own faint light on it
}
