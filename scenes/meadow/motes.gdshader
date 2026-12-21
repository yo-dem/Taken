// Glowing motes in the air round the camera, after Alone's: fireflies wandering and blinking, lilac
// sparks drifting up, now and then a golden glint. No data: each mote takes its home, its drift and its
// colour from its index, wrapped into a box that follows the camera, so the air is full of them
// wherever the cat goes. Drawn as soft glowing dots, added to what is behind.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, skip_vertex_transform, fog_disabled;

uniform vec3 box = vec3(9.0, 1.6, 9.0);   // metres: the air they fill round the camera
uniform float ground = 0.0;               // the height of the ground under the cat: the box sits on it
uniform float size = 0.012;               // metres across a mote's bright core

varying vec3 glow;
varying vec2 corner;

float hash13(vec3 p)
{
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

void vertex()
{
	float id = float(INSTANCE_ID);
	vec3 seed = vec3(hash13(vec3(id, 1.0, 7.0)), hash13(vec3(id, 2.0, 3.0)), hash13(vec3(id, 3.0, 5.0)));
	float kind = hash13(vec3(id, 4.0, 1.0));
	vec3 drift = vec3(0.06, 0.02 + 0.03 * step(0.6, kind), 0.04) * TIME;
	vec3 centre = vec3(CAMERA_POSITION_WORLD.x, ground + box.y * 0.5, CAMERA_POSITION_WORLD.z);
	vec3 rel = mod(seed * box + drift - centre, box) - box * 0.5;
	vec3 wander = vec3(sin(TIME * (0.4 + seed.x) + id), sin(TIME * (0.3 + seed.y) + id * 1.7) * 0.5, cos(TIME * (0.5 + seed.z) + id * 0.3)) * 0.25;
	vec3 pos = centre + rel + wander;
	vec3 edge = abs(rel) / (box * 0.5);
	float fade = 1.0 - smoothstep(0.75, 1.0, max(edge.x, max(edge.y, edge.z)));

	float blink = pow(max(0.5 + 0.5 * sin(TIME * (1.2 + 1.6 * seed.y) + id * 3.1), 0.0), 5.0);
	vec3 firefly = mix(vec3(0.8, 1.0, 0.35), vec3(1.0, 0.8, 0.3), seed.x) * blink * 4.0;
	vec3 spark = mix(vec3(0.85, 0.55, 1.0), vec3(1.0, 0.6, 0.75), seed.z) * (0.6 + 0.4 * sin(TIME * 2.0 + id)) * 2.2;
	vec3 glint = vec3(1.0, 0.85, 0.5) * pow(max(sin(TIME * 0.9 + id * 5.7), 0.0), 30.0) * 6.0;
	glow = (kind < 0.55 ? firefly : kind < 0.93 ? spark : glint) * fade;

	corner = VERTEX.xy * 2.0; // the quad is 1 across: -1..1
	float s = size * (kind < 0.55 ? 1.0 : 0.7) * 5.0;
	VERTEX = (VIEW_MATRIX * vec4(pos, 1.0)).xyz + vec3(VERTEX.xy * s, 0.0);
}

void fragment()
{
	float r = dot(corner, corner);
	if (r > 1.0) discard;
	// A bright core and a soft halo round it.
	ALBEDO = glow * (exp(-r * 25.0) * 1.0 + exp(-r * 5.0) * 0.25);
}
