// The things in a shop (Alley.Shops.cs): real ones, in the room behind its window. The wall they would be inside of is solid, so they
// are drawn as if just before the glass: each dot only where one looks through the opening, its depth that of the glass there,
// a hair nearer the nearer the thing is, so that they hide each other rightly, and all that stands in the lane hides them.
// The mesh is in the window's own space (x right, y up from the glass's bottom left, z out of it, so inside is below 0).
shader_type spatial;
render_mode unshaded, cull_back;

uniform vec3 glow : source_color = vec3(1.0, 0.6, 0.3);
uniform float energy = 0.3;
uniform vec2 size = vec2(1.0, 1.0);
uniform vec2 panes = vec2(2.0, 1.0);
uniform float seed = 0.0;
uniform vec3 frame : source_color = vec3(0.08, 0.08, 0.09);
uniform int lamps = 2;
uniform float drop = 0.85;
uniform sampler3D shadows : filter_linear, repeat_disable;

#include "res://scenes/alley/shop_glass.gdshaderinc"

varying vec3 local;
varying vec3 eye;
varying flat vec4 paint; // a: 0 gives light itself
varying vec3 facing;

void vertex() {
	local = VERTEX;
	facing = NORMAL;
	paint = vec4(pow(COLOR.rgb, vec3(2.2)), COLOR.a);
	eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
}

void fragment() {
	if (eye.z <= 0.01) discard;
	vec3 at = mix(eye, local, eye.z / (eye.z - local.z)); // where the look goes through the glass
	vec2 m = at.xy;
	float soft = max(length(fwidth(m)) * 0.5, 0.0005);
	if (min(min(m.x, m.y), min(size.x - m.x, size.y - m.y)) < 0.004) discard;
	vec3 n = normalize(facing), p = vec3(local.xy, -local.z);
	vec3 c = paint.a < 0.5 ? glow * energy * 5.0 * paint.rgb : paint.rgb * shop_light(p, vec3(n.xy, -n.z));
	// Lit edges of card, very faintly, and a little haze further in.
	c = mix(c, glow * energy * 0.35, 0.07 * p.z);
	ALBEDO = shop_glass(c, m, soft);
	vec3 near = at + normalize(eye - at) * (0.002 + 0.016 * (1.0 - p.z / SHOP_DEEP));
	vec4 clip = PROJECTION_MATRIX * VIEW_MATRIX * MODEL_MATRIX * vec4(near, 1.0);
	DEPTH = clip.z / clip.w;
}
