// A puff of the far train's steam (Alley.Town.cs): soft, round, always toward the camera.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, depth_draw_never, blend_mix;

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 haze : source_color = vec3(0.3, 0.29, 0.4); // the same in the sky, the town, the mist
instance uniform float much = 0.0;
instance uniform float own = 0.0;

void vertex() {
	float size = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size, INV_VIEW_MATRIX[2] * size, MODEL_MATRIX[3]);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p) + (texture(noise, UV * 0.12 + own).r - 0.5) * 0.7;
	ALBEDO = haze * (1.65 - 0.25 * p.y);
	ALPHA = much * smoothstep(1.0, 0.15, r) * smoothstep(1.0, 0.8, length(p));
}
