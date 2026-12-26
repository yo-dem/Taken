shader_type canvas_item;
// All round what is looked at closely: dark and out of focus, the more so the further from it.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform vec2 at = vec2(0.5);   // its middle, on the screen (0 to 1)
uniform vec2 room = vec2(0.3); // half its size, in screen heights
uniform float much : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	float wide = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
	vec2 off = abs((SCREEN_UV - at) * vec2(wide, 1.0)) - room;
	float d = length(max(off, 0.0));
	float blur = smoothstep(0.0, 0.16, d) * much, dark = smoothstep(-0.01, 0.42, d) * much;
	vec3 seen = textureLod(screen, SCREEN_UV, 3.2 * blur).rgb;
	COLOR = vec4(mix(seen, vec3(0.018, 0.014, 0.03), 0.93 * dark), 1.0);
}
