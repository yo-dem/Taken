// What is left of a box that vanishes, not to hide the cat: its edges, all twelve of them, and a faint blue on
// its faces, so that one still sees that something stands there. Drawn over the paper as it goes (Alley.Gone).
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

uniform vec3 colour : source_color = vec3(0.5, 0.74, 0.95);
uniform vec3 extent = vec3(0.25); // half the box's size
uniform float gone = 0.0;
uniform float face = 0.035;       // how much of the colour lies on the faces
uniform float edge = 0.4;        // and on the edges

varying vec3 local;
varying vec3 local_normal;

void vertex() {
	local = VERTEX;
	local_normal = NORMAL;
}

void fragment() {
	vec3 d = extent - abs(local) + abs(local_normal) * 100.0; // not the axis the face looks along
	float e = min(d.x, min(d.y, d.z)), away = length(VERTEX);
	float wide = away * 0.003; // as wide on screen near or far
	float line = 1.0 - smoothstep(wide, wide + away * 0.0015, e);
	ALBEDO = colour;
	// (No blue on the far faces: with the camera inside it, all one sees would be tinged.)
	ALPHA = clamp(gone, 0.0, 1.0) * (FRONT_FACING ? mix(face, edge, line) : edge * 0.7 * line);
}
