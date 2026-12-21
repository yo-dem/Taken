// Blades of grass at the kitten's scale (a few cm to a hand tall), after Alone's: each blade one strip,
// shaped, bent and swayed here. The wind runs over the meadow in slow waves; the cat parts the grass
// it walks through; far from the camera the blades thin out.
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_lambert, specular_disabled;

uniform vec3 cat_position = vec3(0.0, -100.0, 0.0);
uniform float thin_from = 5.0;   // metres from the camera where the blades begin to thin out
uniform float thin_to = 10.0;    // and where they are all gone

varying float tip;
varying vec3 tint;

float hash(float n) { return fract(sin(n * 12.9898) * 43758.5453); }

void vertex()
{
	// INSTANCE_CUSTOM: x lean (radians, the way the blade bends), y its own phase, z height, w width.
	float along = UV.y;            // 0 at the root, 1 at the tip
	tip = along;
	tint = pow(COLOR.rgb, vec3(2.2)); // the colours are given in sRGB
	vec3 root = MODEL_MATRIX[3].xyz;
	vec3 side = normalize(MODEL_MATRIX[0].xyz);
	float h = INSTANCE_CUSTOM.z;
	float width = INSTANCE_CUSTOM.w * (1.0 - along * 0.85);
	float lean = INSTANCE_CUSTOM.x;

	// Wind: broad waves rolling across the meadow, and each blade's own flutter.
	float wave = sin(dot(root.xz, vec2(0.9, 0.5)) * 1.3 - TIME * 1.6) * 0.5 + 0.5;
	float gust = 0.12 + 0.28 * wave + 0.05 * sin(TIME * 4.0 + INSTANCE_CUSTOM.y * 6.28);
	vec2 wind_dir = normalize(vec2(0.9, 0.5));

	// The cat parts the grass: blades near it lean away from it.
	vec2 away = root.xz - cat_position.xz;
	float near = (1.0 - smoothstep(0.03, 0.16, length(away))) * step(abs(root.y - cat_position.y), 0.2);
	vec2 push = normalize(away + vec2(1e-4)) * near * 1.1;

	// Bent along its length, more toward the tip.
	vec2 bend_dir = vec2(cos(lean), sin(lean)) * 0.35 + wind_dir * gust + push;
	float bend = along * along;
	vec3 world = root + side * (UV.x * width) + vec3(0.0, along * h * (1.0 - 0.25 * length(bend_dir) * along), 0.0);
	world.xz += bend_dir * bend * h * 0.6;

	// Thinning out with distance: the blade shrinks away before it is dropped.
	float dist = length(world - CAMERA_POSITION_WORLD);
	float keep = hash(INSTANCE_CUSTOM.y * 91.7 + root.x * 3.1 + root.z * 7.7);
	float end = mix(thin_to, thin_from, keep);
	float fade = 1.0 - smoothstep(end - 1.0, end, dist);
	world = mix(root, world, fade);

	VERTEX = world;
	NORMAL = normalize(vec3(bend_dir.x * 0.3, 1.0, bend_dir.y * 0.3));
}

void fragment()
{
	// Darker at the root, where the blades shade one another; a little lighter at the tip.
	ALBEDO = tint * mix(0.7, 1.3, tip);
	ROUGHNESS = 1.0;
	BACKLIGHT = vec3(0.25);
}
