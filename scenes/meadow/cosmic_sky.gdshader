// The cosmic night sky of the meadow, after the user's game Alone: a gradient from a violet horizon
// to a deep indigo zenith, a huge spiral galaxy, veils of nebula, dense twinkling stars, shooting
// stars now and then, a giant crescent planet with two small moons, and auroras over the horizon.
// Output is linear HDR: the bright parts bloom (the environment's glow), the tone map is Godot's.
shader_type sky;

uniform sampler3D noise : repeat_enable, filter_linear_mipmap; // tileable 64^3 value noise (CosmicSky)

uniform vec3 zenith = vec3(0.0024, 0.0012, 0.013);
uniform vec3 horizon = vec3(0.023, 0.006, 0.089);
uniform vec3 sun_horizon = vec3(0.061, 0.012, 0.157);
uniform float haze = 0.3;
uniform float night = 1.0;
uniform vec3 moon_dir = vec3(0.0, 0.35, -0.94);   // the giant planet
uniform vec3 galaxy_dir = vec3(0.5, 0.65, 0.57);
uniform float galaxy_glow = 1.0;
uniform float sky_angle = 0.0;                     // stars and nebulae turn slowly
uniform vec4 satellite_a = vec4(1.28, 0.28, 0.09, 1.0); // centre on the planet's disk, radius, near/far
uniform vec4 satellite_b = vec4(-1.4, 0.6, 0.065, -1.0);
uniform float shooting_period = 9.0;               // seconds between chances of a shooting star
uniform float stars_density = 0.988;               // the higher, the fewer stars

const float PlanetSize = 0.36; // tangent of its angular radius (about 20 degrees)
const vec3 PlanetLight = vec3(-0.55, -0.4, -0.75); // mostly from behind: a thin crescent

float hash13(vec3 p)
{
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

float n3(vec3 p) { return texture(noise, p).r; }
float n3l(vec3 p, float lod) { return textureLod(noise, p, lod).r; }

vec3 sky_gradient(vec3 d)
{
	float up = clamp(d.y, 0.0, 1.0);
	vec2 flat_dir = normalize(d.xz + vec2(1e-5, 0.0));
	vec2 flat_sun = normalize(-moon_dir.xz + vec2(1e-5, 0.0));
	float sun_side = pow(clamp(0.5 + 0.5 * dot(flat_dir, flat_sun), 0.0, 1.0), 2.5);
	vec3 hor = mix(horizon, sun_horizon, sun_side);
	vec3 c = mix(hor, zenith, pow(up, 0.45));
	c += sun_horizon * exp(-up * 9.0) * sun_side * 0.5 * haze;
	float belt = smoothstep(0.04, 0.1, up) * smoothstep(0.32, 0.12, up);
	c += vec3(0.5, 0.28, 0.38) * belt * (1.0 - sun_side) * haze * 0.3;
	c = mix(c, hor * 0.85, clamp(-d.y * 4.0, 0.0, 1.0));
	float md = max(dot(d, moon_dir), 0.0);
	c += vec3(0.35, 0.45, 0.8) * (pow(md, 12.0) * 0.25 + pow(md, 80.0) * 0.3) * night;
	return c;
}

vec2 body_coords(vec3 d, vec3 center, float half_size, float tilt)
{
	vec3 t1 = normalize(cross(center, vec3(0.0, 0.0, 1.0)));
	vec3 t2 = cross(t1, center);
	vec2 q = vec2(dot(d, t1), dot(d, t2)) / (max(dot(d, center), 0.05) * half_size);
	float c = cos(tilt), s = sin(tilt);
	return vec2(c * q.x - s * q.y, s * q.x + c * q.y);
}

float disk_mask(vec2 q, vec3 d, vec3 center, float soft)
{
	float e = length(q);
	float w = max(min(fwidth(e), 0.1), soft);
	return (1.0 - smoothstep(1.0 - w, 1.0 + w, e)) * step(0.5, dot(d, center));
}

float moon_craters(vec2 uv, vec2 light, float density)
{
	float shade = 1.0;
	vec2 cell = floor(uv);
	for (int y = -1; y <= 1; y++)
	for (int x = -1; x <= 1; x++)
	{
		vec2 id = cell + vec2(float(x), float(y));
		if (hash13(vec3(id, 21.0)) > density) continue;
		vec2 center = id + vec2(hash13(vec3(id, 5.0)), hash13(vec3(id, 8.0)));
		float radius = 0.18 + 0.3 * hash13(vec3(id, 13.0));
		vec2 off = (uv - center) / radius;
		float r = length(off);
		if (r > 1.4) continue;
		float facing = dot(off, light);
		float bowl = smoothstep(1.0, 0.75, r);
		shade *= mix(1.0, 0.82 + 0.25 * facing, bowl);
		shade *= 1.0 + 0.25 * exp(-(r - 1.0) * (r - 1.0) * 40.0) * max(-facing, 0.3);
	}
	return shade;
}

vec3 planet_surface(vec2 q)
{
	float rr = min(dot(q, q), 1.0);
	vec3 n = vec3(q, sqrt(1.0 - rr));
	vec3 light = normalize(PlanetLight);
	vec2 flat_light = normalize(light.xy);
	float grain = n3(n * 1.4 + vec3(0.2)) * 0.6 + n3(n * 3.5 + vec3(0.5)) * 0.4;
	float v = n3(n * 0.9 + vec3(0.7, 0.2, 0.4));
	float cracks = pow(max(1.0 - abs(v - 0.5) * 2.0, 0.0), 14.0);
	float craters = moon_craters(q * 4.0 + 7.0, flat_light, 0.3) * moon_craters(q * 9.0 + 3.0, flat_light, 0.16);
	vec3 shadowed = vec3(0.09, 0.05, 0.2) * (0.7 + 0.5 * grain) * craters + vec3(0.6, 0.3, 0.95) * cracks * 0.22;
	float lit = smoothstep(-0.05, 0.35, dot(n, light));
	vec3 crescent = vec3(0.78, 0.62, 1.0) * (0.75 + 0.35 * grain) * craters * lit * 0.5;
	float limb = pow(1.0 - n.z, 3.0);
	vec3 rim = mix(vec3(0.55, 0.38, 1.0), vec3(1.0, 0.5, 0.95), lit)
	* limb * (0.2 + 0.9 * smoothstep(-0.4, 0.5, dot(normalize(q + vec2(1e-4)), flat_light)));
	return shadowed + crescent + rim;
}

vec3 moon_halo(vec3 d, vec2 q)
{
	float a = acos(clamp(dot(d, moon_dir), -1.0, 1.0));
	float edge = max(a - 0.346, 0.0);
	float side = 0.5 + 0.5 * dot(normalize(q + vec2(1e-4)), normalize(PlanetLight.xy));
	return mix(vec3(0.5, 0.4, 1.0), vec3(0.95, 0.4, 0.95), side)
	* (exp(-edge * 22.0) * (0.15 + 0.35 * side) + exp(-edge * 5.0) * 0.12);
}

vec3 aurora(vec3 d)
{
	if (night < 0.05 || d.y < 0.0) return vec3(0.0);
	float az = atan(d.z, d.x);
	vec2 ring = vec2(cos(az), sin(az));
	float t = TIME * 0.015;
	float sector = smoothstep(0.42, 0.6, n3(vec3(ring * 0.6, 0.2 + t * 0.3)));
	if (sector <= 0.0) return vec3(0.0);
	float hem = 0.02 + 0.1 * n3(vec3(ring * 1.5, 0.6 + t));
	float top = hem + 0.25 + 0.4 * n3(vec3(ring * 2.5, 0.8 + t * 0.5));
	float h = clamp((d.y - hem) / (top - hem), 0.0, 1.0);
	if (d.y < hem - 0.02) return vec3(0.0);
	float rays = smoothstep(0.2, 0.85, n3l(vec3(ring * 4.0, 0.4 + t * 2.0 + h * 0.1), 1.0))
	* (0.7 + 0.3 * n3l(vec3(ring * 10.0, 0.1 + t * 4.0), 1.0));
	float profile = smoothstep(-0.05, 0.12, h) * pow(1.0 - h, 1.3);
	vec3 color = mix(vec3(0.05, 1.0, 0.8), vec3(0.25, 0.35, 1.0), smoothstep(0.1, 0.5, h));
	color = mix(color, vec3(1.0, 0.2, 0.85), smoothstep(0.5, 0.95, h));
	return color * rays * profile * sector * night * 1.9;
}

vec3 galaxy(vec3 d)
{
	float facing = clamp(dot(d, galaxy_dir), -1.0, 1.0);
	float r = acos(facing) / 1.19;
	if (r > 1.8) return vec3(0.0);
	vec3 t1 = normalize(cross(galaxy_dir, vec3(0.0, 1.0, 0.0)));
	vec3 t2 = cross(t1, galaxy_dir);
	vec2 flat2 = vec2(dot(d, t1), dot(d, t2));
	vec2 q = flat2 / max(length(flat2), 1e-5) * r;
	float angle = atan(q.y, q.x);
	float swirl = angle - log(r + 0.12) * 3.0 + TIME * 0.02;
	float streaks = n3l(vec3(cos(swirl) * r * 0.9, sin(swirl) * r * 0.9, 0.37 + r * 0.4), 3.0);
	float clouds = n3l(vec3(cos(swirl) * r * 0.6 + 0.5, sin(swirl) * r * 0.6, 0.71 + r * 0.3), 3.5);
	float bend = n3l(vec3(q * 0.55 + 0.3, 0.13), 2.5);
	float wavy = swirl + (streaks - 0.5) * 2.6 + (bend - 0.5) * 3.0;
	float arm_index = mod(floor((wavy * 5.0 + 3.14159) / 6.28318), 5.0);
	float arm_strength = 0.45 + 0.8 * hash13(vec3(arm_index, 11.0, 5.0));
	float clump = smoothstep(0.25, 0.75, streaks);
	float arms = pow(max(0.5 + 0.5 * cos(wavy * 5.0), 0.0), 0.9) * (0.1 + 1.35 * clump) * arm_strength * smoothstep(0.08, 0.35, r);
	float spurs = pow(max(0.5 + 0.5 * cos(wavy * 5.0 + 2.6 + clouds * 2.0), 0.0), 2.0) * 0.35 * clouds;
	float inside = smoothstep(1.2, 0.6, r);
	vec3 arm_color = mix(vec3(0.22, 0.12, 0.8), vec3(1.0, 0.45, 0.95), arms * exp(-r * 1.0));
	arm_color = mix(arm_color, vec3(0.3, 0.8, 1.0), smoothstep(0.45, 0.8, clouds) * smoothstep(0.2, 0.7, r) * 0.6);
	float glow = arms * 1.7 + spurs;
	float lanes = mix(0.2, 1.0, smoothstep(0.0, 0.45, arms + spurs + smoothstep(0.3, 0.05, r)));
	vec3 c = arm_color * (0.25 + glow) * exp(-r * 1.5) * inside * lanes;
	c += vec3(1.0, 0.82, 1.0) * (exp(-r * 12.0) * 0.55 + exp(-r * r * 18.0) * 0.3 + exp(-r * 3.5) * 0.12);
	c += vec3(0.55, 0.4, 1.0) * exp(-((r - 1.0) * 3.5) * ((r - 1.0) * 3.5)) * 0.7;
	vec2 dust = floor(q * 420.0);
	float sparkle = step(0.97, hash13(vec3(dust, 3.0))) * (0.5 + 0.5 * sin(TIME * 3.0 + hash13(vec3(dust, 9.0)) * 40.0));
	c += vec3(1.0, 0.9, 1.0) * sparkle * (0.2 + arms) * inside * 0.5;
	float outer = smoothstep(0.9, 1.25, r) * exp(-(r - 1.0) * 1.6) * smoothstep(1.8, 1.45, r);
	c += vec3(0.4, 0.3, 1.0) * pow(max(0.5 + 0.5 * cos(wavy * 5.0 + 0.6), 0.0), 1.5) * (0.5 + streaks) * outer * 0.6;
	return c * galaxy_glow;
}

vec3 nebula(vec3 s)
{
	float a = n3(s * 0.9 + vec3(0.2, 0.5, 0.1));
	float b = n3(s * 2.3 + vec3(a * 0.4));
	float veil = smoothstep(0.45, 0.8, a * 0.7 + b * 0.3);
	return mix(vec3(0.35, 0.1, 0.6), vec3(0.1, 0.25, 0.7), b) * veil * 0.55;
}

// One shooting star, `age` seconds old, gliding along the great circle from `start` round `axis`,
// with a long tail, brightening quickly and fading out slowly.
vec3 streak(vec3 d, float seed, float age, vec3 start, vec3 axis)
{
	float duration = 3.0 + 1.5 * hash13(vec3(seed, 3.0, 8.0));
	float progress = age / duration;
	if (progress < 0.0 || progress > 1.0) return vec3(0.0);
	vec3 velocity = normalize(cross(start, axis));
	vec3 normal = cross(start, velocity);
	float sweep = (0.7 + 0.9 * hash13(vec3(seed, 5.0, 2.0))) * progress;
	float angle = atan(dot(d, velocity), dot(d, start));
	float behind = sweep - angle;
	float across = dot(d, normal);
	float tail_length = 0.3 + 0.25 * hash13(vec3(seed, 1.0, 9.0));
	float tail = pow(smoothstep(tail_length, 0.0, behind), 1.5) * step(-0.002, behind);
	float life = smoothstep(0.0, 0.08, progress) * (1.0 - smoothstep(0.45, 1.0, progress));
	return vec3(1.0, 0.9, 1.0) * tail * exp(-across * across * 3e5) * life * 4.0;
}

vec3 shooting_star(vec3 d, float visibility)
{
	float slot = floor(TIME / shooting_period);
	if (hash13(vec3(slot, 7.0, 1.0)) <= 0.5) return vec3(0.0);
	float a = hash13(vec3(slot, 2.0, 5.0)) * 6.283;
	vec3 start = normalize(vec3(cos(a), 0.12 + 0.7 * hash13(vec3(slot, 4.0, 4.0)), sin(a)));
	vec3 axis = normalize(vec3(hash13(vec3(slot, 6.0, 1.0)) - 0.5, 1.0, hash13(vec3(slot, 9.0, 3.0)) - 0.5));
	return streak(d, slot, TIME - slot * shooting_period, start, axis) * visibility;
}

float star_visibility(vec3 c) { return smoothstep(0.45, 0.08, dot(c, vec3(0.3, 0.5, 0.2))); }

vec3 sky_turned(vec3 d)
{
	float ca = cos(sky_angle * 0.25), sa = sin(sky_angle * 0.25);
	return vec3(ca * d.x + sa * d.z, d.y, -sa * d.x + ca * d.z);
}

void sky()
{
	vec3 d = normalize(EYEDIR);
	vec3 c = sky_gradient(d);
	float vis = star_visibility(c);
	float above = smoothstep(-0.02, 0.03, d.y);
	vec2 mq = body_coords(d, moon_dir, PlanetSize, -0.35);
	float moon_alpha = smoothstep(-0.02, 0.3, d.y) * night;
	float moon = disk_mask(mq, d, moon_dir, 0.02) * moon_alpha;
	vec3 layers = nebula(sky_turned(d)) * vis + galaxy(d);
	if (moon_alpha > 0.0) layers += moon_halo(d, mq) * moon_alpha;
	c += layers * above * (1.0 - moon);
	if (!AT_CUBEMAP_PASS)
	{
		vec3 s = sky_turned(d);
		if (vis > 0.0)
		{
			vec3 p = s * 220.0;
			vec3 cell = floor(p);
			if (hash13(cell) > stars_density)
			{
				float up = clamp(d.y, 0.0, 1.0);
				float r = length(fract(p) - 0.5);
				float magnitude = 0.3 + 0.7 * pow(hash13(cell + 17.0), 3.0);
				float phase = hash13(cell + 41.0) * 6.283;
				float wave = 0.45 * sin(TIME * 2.1 + phase) + 0.35 * sin(TIME * 4.7 + phase * 3.1) + 0.2 * sin(TIME * 9.3 + phase * 7.3);
				float twinkle = max(1.0 + wave * mix(0.7, 0.35, up), 0.0);
				float fade = smoothstep(0.0, 0.25, d.y);
				c += vec3(1.8, 1.8, 2.1) * smoothstep(0.45, 0.0, r) * magnitude * twinkle * fade * vis * (1.0 - moon);
			}
		}
	}
	// The planet is solid: what lies beyond it (nebulae, galaxy, stars) is hidden by its disk.
	if (moon > 0.0)
	{
		vec3 veiled = mix(planet_surface(mq), c * 0.8 + vec3(0.1, 0.08, 0.2), 0.15);
		c = mix(c, c * 0.2 + veiled, moon);
	}
	if (moon_alpha > 0.0 && dot(d, moon_dir) > 0.5)
	{
		for (int i = 0; i < 2; i++)
		{
			vec4 satellite = i == 0 ? satellite_a : satellite_b;
			vec2 lq = (mq - satellite.xy) / satellite.z;
			float w = min(fwidth(lq.x) + fwidth(lq.y), 0.5);
			float m = (1.0 - smoothstep(1.0 - w, 1.0 + w, length(lq))) * moon_alpha;
			if (satellite.w < 0.0) m *= 1.0 - moon;
			if (m > 0.0) c = mix(c, planet_surface(lq), m);
		}
	}
	c += aurora(d) * above;
	if (!AT_CUBEMAP_PASS)
	{
		c += shooting_star(d, vis) * above;
	}
	// Alone shows its colours as they come out of its soft tone map, with no gamma: they are colours as
	// seen. Godot expects light, so the colour seen is turned back into light (its own tone map is linear).
	vec3 over = max(c - 0.7, 0.0);
	c = min(c, 0.7) + 0.3 * (1.0 - exp(-over / 0.3));
	c = max(mix(vec3(dot(c, vec3(0.3, 0.59, 0.11))), c, 1.25), 0.0);
	COLOR = pow(c, vec3(2.2));
}
