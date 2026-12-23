// The look of the lane's objects: creased card, coloured. Laid on in world space (each face takes the plane
// it faces most): fibres, broad shallow facets where the sheet was creased, with a fine pale line between
// them, and a pale core showing along the cut edges of boxes.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec3 colour : source_color = vec3(0.5);
uniform vec3 core : source_color = vec3(0.86, 0.81, 0.72);    // the paper's pale inside, along its cuts
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D grain_noise : filter_linear_mipmap, repeat_enable;
uniform float crease = 0.6;        // metres: how big the facets are (0 none)
uniform float crumple = 0.05;      // how much each is tilted
uniform float edge = 1.0;          // how pale the cut edges are
instance uniform vec3 extent = vec3(0.0); // half the box's size, for its cut edges (0: not a box)

varying vec3 world;
varying vec3 world_normal;
varying vec3 local;
varying vec3 local_normal;

void vertex() {
	local = VERTEX;
	local_normal = NORMAL;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float n(vec2 uv) { return texture(noise, uv).r; }
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
vec2 hash2(vec2 p) { return vec2(hash(p), hash(p + 19.7)); }

void fragment() {
	vec3 a = abs(world_normal);
	bool ground = a.y > a.x && a.y > a.z;
	vec2 uv = ground ? world.xz : (a.x > a.z ? world.zy : world.xy);
	vec3 across = a.x > a.z && !ground ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
	vec3 up = ground ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0);
	float away = length(VERTEX);

	float g1 = texture(grain_noise, uv / 0.9).r;
	float g2 = texture(grain_noise, uv / 2.3 + vec2(0.37, 0.71)).r;
	float shade = 1.0 + (g1 - 0.5) * 0.16 + (g2 - 0.5) * 0.12 + (n(uv / 14.0) - 0.5) * 0.16;
	vec2 tilt = (vec2(g1, g2) - 0.5) * 0.12;
	vec3 c = colour;
	float rough = 0.9;

	// The facets a creased sheet falls into: each leans its own way, a fine pale line between them.
	if (crease > 0.0) {
		vec2 p = uv / crease, cell = floor(p), f = fract(p);
		float d1 = 9.0, d2 = 9.0;
		vec2 id = cell;
		for (int y = -1; y <= 1; y++)
			for (int x = -1; x <= 1; x++) {
				vec2 o = vec2(float(x), float(y));
				vec2 r = o + hash2(cell + o) * 0.9 - f;
				float d = dot(r, r);
				if (d < d1) { d2 = d1; d1 = d; id = cell + o; } else if (d < d2) d2 = d;
			}
		vec2 lean = hash2(id + 3.1) - 0.5;
		tilt += lean * crumple * 6.0;
		shade *= 1.0 + lean.x * crumple * 2.0;
		float line = 1.0 - smoothstep(0.0, 0.03 + away * 0.004, sqrt(d2) - sqrt(d1));
		shade *= 1.0 + 0.12 * line * smoothstep(0.0, 0.05, crumple);
	}

	if (edge > 0.0 && extent.x > 0.0) {
		vec3 d = extent - abs(local) + abs(local_normal) * 100.0; // not the axis the face looks along
		float e = min(d.x, min(d.y, d.z));
		float small = min(extent.x, min(extent.y, extent.z));
		float wide = clamp(small * 0.12, 0.0012, 0.012);
		float cut = 1.0 - smoothstep(wide, wide + 0.001 + away * 0.0012, e + (g1 - 0.5) * wide);
		c = mix(c, core, cut * 0.5 * edge);
	}

	ALBEDO = c * max(shade, 0.05);
	ROUGHNESS = rough;
	SPECULAR = mix(0.5, 0.2, smoothstep(0.1, 0.8, rough));
	vec3 wn = normalize(world_normal + across * tilt.x + up * tilt.y);
	NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
}
