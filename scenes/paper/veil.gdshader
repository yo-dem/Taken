// What is left of a box that vanishes, not to hide the cat: its edges alone, in its own colour, as the trees in
// the user's game Roads. Drawn over the paper as it goes (Alley.Gone). The far ones too, fainter: with
// the camera close by, the near ones are out of sight.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

uniform vec3 colour : source_color = vec3(0.6, 0.47, 0.35); // the card's
uniform vec3 core : source_color = vec3(0.86, 0.81, 0.72);  // and its pale cut
uniform vec3 extent = vec3(0.25); // half the box's size
uniform float gone = 0.0;
uniform float edge = 0.75;        // how solid the edges are
uniform float far_edge = 0.4;    // and the far ones
uniform float bright = 0.45;      // and how bright: by night they have no light of their own
uniform float wide = 1.6;         // and how wide, in pixels

varying vec3 local;
varying vec3 local_normal;

void vertex() {
	local = VERTEX;
	local_normal = NORMAL;
}

void fragment() {
	vec3 d = extent - abs(local);
	vec3 px = max(fwidth(local), vec3(1e-6));
	vec3 line = 1.0 - smoothstep(px * (wide - 0.7), px * (wide + 0.7), d);
	line *= 1.0 - step(0.5, abs(local_normal)); // not the axis the face looks along
	ALBEDO = mix(colour, core, 0.5) * bright;
	ALPHA = clamp(gone, 0.0, 1.0) * max(line.x, max(line.y, line.z)) * (FRONT_FACING ? edge : far_edge);
}
