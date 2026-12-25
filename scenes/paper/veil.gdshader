// What is left of a box that vanishes, not to hide the cat: a faint blue on its faces, so that one still sees
// that something stands there. Drawn over the paper as it goes (Alley.Gone). Only on the near faces: with the
// camera inside it, all one sees would be tinged.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled;

uniform vec3 colour : source_color = vec3(0.5, 0.74, 0.95);
uniform float gone = 0.0;
uniform float face = 0.045;       // how much of the colour lies on them

void fragment() {
	ALBEDO = colour;
	ALPHA = clamp(gone, 0.0, 1.0) * face;
}
