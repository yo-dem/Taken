// A small glowing butterfly, after Alone's: two wings that beat, lit from within with a colour of
// its own (INSTANCE_CUSTOM: rgb its colour, a its own phase). The mesh is a pair of flat wings
// either side of x = 0, the body along z.
shader_type spatial;
render_mode cull_disabled, unshaded, blend_add, depth_draw_never, fog_disabled;

varying vec3 color;
varying float edge;

void vertex()
{
	color = INSTANCE_CUSTOM.rgb;
	float phase = INSTANCE_CUSTOM.a * 6.283;
	// Beats now fast, now a glide with the wings held up.
	float glide = smoothstep(0.6, 0.9, sin(TIME * 0.7 + phase));
	float beat = mix(sin(TIME * 22.0 + phase) * 0.9, 0.55, glide);
	float side = sign(VERTEX.x);
	float reach = abs(VERTEX.x);
	VERTEX = vec3(side * reach * cos(beat), reach * sin(beat) + VERTEX.y, VERTEX.z);
	edge = UV.x;
}

void fragment()
{
	// Brighter toward the edge of the wing, a glowing rim.
	ALBEDO = color * (0.5 + 1.8 * edge * edge);
}
