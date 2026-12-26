// Mist lying between the rows of houses in the valley: upright sheets, one behind the other, slowly drifting, thick at the foot
// and gone at the top. Where a house stands in one it goes in softly.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, cull_disabled, depth_draw_never, blend_mix;

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth : hint_depth_texture, filter_nearest;
uniform vec3 haze : source_color = vec3(0.3, 0.29, 0.4); // the air in between, the same in the sky, the town, the mist
uniform float thick = 0.5;
uniform float own = 0.0;

void fragment() {
	vec2 at = UV * vec2(3.0, 0.22) + vec2(TIME * (0.0012 + 0.0007 * own) + own * 0.37, own * 0.21);
	float cloud = texture(noise, at).r * 0.65 + texture(noise, at * vec2(3.1, 2.3) + 0.4).r * 0.35;
	float high = UV.y + (cloud - 0.5) * 0.7;
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth, SCREEN_UV, 0.0).r, 1.0);
	float soft = clamp((VERTEX.z - behind.z / behind.w) / 1.6, 0.0, 1.0);
	ALBEDO = haze * (1.1 + 0.35 * smoothstep(0.4, 0.7, cloud)); // the moon on its thicker banks
	ALPHA = thick * (0.12 + 1.05 * smoothstep(0.36, 0.64, cloud)) * (1.0 - smoothstep(0.15, 0.95, high)) * soft;
}
