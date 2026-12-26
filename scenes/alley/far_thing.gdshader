// Things far off over the town (the railway, its train, the poles): no real light reaches them, so their faces are shaded here,
// paler toward the moon, and lost in the haze as the houses are (skyline.gdshader). What glows by itself does so.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, cull_disabled;

uniform vec3 colour : source_color = vec3(0.3);
uniform float glow = 0.0;
uniform vec3 haze : source_color = vec3(0.4, 0.32, 0.5); // the air in between, the same in the sky, the town, the mist
uniform vec3 train = vec3(0.0); // the light of its windows on what it goes by: where it is (world z), half its length, how strong

varying vec3 world;

void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	if (dot(NORMAL, VIEW) < 0.0) n = -n;
	float moon = max(dot(n, normalize(vec3(0.35, 0.8, -0.5))), 0.0);
	vec3 c = colour * mix(vec3(0.2, 0.18, 0.3), vec3(0.95, 0.95, 1.2), moon * 0.8);
	c += colour * vec3(1.6, 1.0, 0.55) * train.z * (1.0 - smoothstep(train.y - 1.0, train.y + 2.5, abs(world.z - train.x))) * (0.4 + 0.6 * max(n.y, 0.0));
	float away = 1.0 - exp(-max(length(VERTEX) - 11.0, 0.0) * 0.026);
	c = mix(c, haze, away * (glow > 0.0 ? 0.25 : 0.8));
	ALBEDO = glow > 0.0 ? mix(colour * glow, c, 0.12) : c;
}
