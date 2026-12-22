// Steam rising from a drain: one upright quad turned to the camera, its wisps worked out from the
// noise climbing at two speeds, wider, thinner and more bent as it rises. It takes the lane's lights from
// every side alike (steam has no facing), and fades softly where it meets the ground, the cat, the camera.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, specular_disabled, fog_disabled;

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform vec2 size = vec2(0.9, 1.3); // metres
uniform float mouth = 0.12;         // half the width it comes out of, metres
uniform float amount = 0.35;
uniform float seed = 0.0;

varying float above;

void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz;
	vec3 to = CAMERA_POSITION_WORLD - at;
	float flat_ = length(to.xz);
	vec3 z = flat_ > 0.001 ? vec3(to.x, 0.0, to.z) / flat_ : vec3(0.0, 0.0, 1.0);
	vec3 x = cross(vec3(0.0, 1.0, 0.0), z);
	vec3 world = at + x * VERTEX.x + vec3(0.0, VERTEX.y, 0.0);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(world, 1.0)).xyz;
	NORMAL = z;
	above = abs(to.y) / max(length(to), 0.001);
}

void fragment() {
	float up = 1.0 - UV.y;
	float y = up * size.y;
	float x = (UV.x - 0.5) * size.x;
	// It comes in breaths, never quite stopping.
	float breath = 0.7 + 0.3 * sin(TIME * 0.45 + seed * 7.0) * sin(TIME * 0.17 + seed * 3.0);
	// Bent by the air, more the higher it is.
	x += (texture(noise, vec2(seed * 0.13, y / 16.0 - TIME * 0.009)).r - 0.5) * 0.5 * up;
	float wide = mouth * 1.2 + (size.x * 0.42 - mouth * 1.2) * pow(up, 0.75);
	float body = 1.0 - smoothstep(0.0, 1.0, abs(x) / wide);
	// Wisps stretched upwards, spreading with it.
	vec2 q = vec2(x * mix(1.0, mouth / wide, 0.4), y);
	vec2 warp = vec2(texture(noise, q / 3.0 + vec2(seed, -TIME * 0.02)).r - 0.5) * 0.2;
	float a = texture(noise, (q + warp) / vec2(4.2, 5.6) + vec2(seed * 0.7, TIME * 0.026)).r;
	float b = texture(noise, (q - warp) / vec2(1.9, 2.6) + vec2(seed * 1.3, TIME * 0.06)).r;
	float wisps = smoothstep(0.05, 1.0, a * 0.68 + b * 0.32);
	float thin = smoothstep(0.0, 0.05, up) * pow(1.0 - up, 1.4);
	// Soft against whatever stands in it, and as the camera goes through it.
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_texture, SCREEN_UV).r, 1.0);
	float gap = VERTEX.z - behind.z / behind.w;
	float soft = clamp(gap / 0.15, 0.0, 1.0) * smoothstep(0.15, 0.7, -VERTEX.z);
	ALBEDO = vec3(0.85, 0.89, 1.0);
	EMISSION = vec3(0.018, 0.022, 0.038);
	ALPHA = clamp(body * wisps * thin * soft * breath * amount * (1.0 - smoothstep(0.75, 0.97, above)), 0.0, 1.0);
}

void light() {
	// White steam keeps some of its white even in a coloured light (or by the red sign it looks like fire).
	vec3 l = LIGHT_COLOR * ATTENUATION;
	DIFFUSE_LIGHT += mix(l, vec3(dot(l, vec3(0.3, 0.5, 0.2))) * vec3(0.95, 0.98, 1.08), 0.88) * 0.5 / PI;
}
