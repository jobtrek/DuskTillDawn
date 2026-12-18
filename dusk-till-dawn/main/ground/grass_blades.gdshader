shader_type spatial;
render_mode cull_disabled;

// One patch of blades travels with the camera: each blade wraps to the far side of the patch when the
// camera walks away from it, so the lawn looks endless while only the patch around the camera is drawn.
// INSTANCE_CUSTOM per blade: xy = home spot in the patch, z = random 0..1, w = height scale.

uniform float patch_half_size = 20.0;
uniform float lawn_half_size = 150.0;
uniform sampler2D lawn_mask : filter_nearest, repeat_disable;
uniform vec3 root_color : source_color = vec3(0.07, 0.17, 0.05);
uniform vec3 tip_color : source_color = vec3(0.42, 0.62, 0.22);
uniform vec3 dry_color : source_color = vec3(0.62, 0.6, 0.3);
uniform float wind_strength = 0.12;
uniform float wind_speed = 1.4;
uniform vec2 wind_direction = vec2(1.0, 0.35);

varying float tip;
varying vec2 lawn_spot;
varying float shade;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void vertex() {
	vec3 node = MODEL_MATRIX[3].xyz;
	vec2 camera = CAMERA_POSITION_WORLD.xz - node.xz;
	float span = patch_half_size * 2.0;
	vec2 spot = camera + mod(INSTANCE_CUSTOM.xy - camera + patch_half_size, span) - patch_half_size;
	float rnd = INSTANCE_CUSTOM.z;

	vec2 mask_uv = (spot + lawn_half_size) / (lawn_half_size * 2.0);
	float on_lawn = texture(lawn_mask, mask_uv).r;
	float edge = smoothstep(patch_half_size, patch_half_size * 0.75, length(spot - camera));
	// Patches of the lawn grow taller than others, like an unmown corner.
	float clump = mix(0.6, 1.25, noise(spot * 0.35));
	float height = INSTANCE_CUSTOM.w * clump * on_lawn * edge;

	tip = UV.y;
	float angle = rnd * TAU;
	vec3 blade = vec3(VERTEX.x * cos(angle), VERTEX.y * height, VERTEX.x * sin(angle));

	vec2 lean = vec2(cos(angle * 3.0), sin(angle * 3.0)) * 0.08 * height;
	float gust = noise((spot + node.xz) * 0.15 + TIME * wind_speed * 0.3);
	vec2 sway = normalize(wind_direction) * (sin(TIME * wind_speed + rnd * 6.0) * 0.3 + gust) * wind_strength * height;
	blade.xz += (lean + sway) * tip * tip;

	VERTEX = vec3(spot.x, 0.0, spot.y) + blade;
	NORMAL = vec3(0.0, 1.0, 0.0);
	lawn_spot = spot + node.xz;
	shade = rnd;
}

void fragment() {
	float dry = smoothstep(0.55, 0.85, noise(lawn_spot * 0.08)) * 0.6;
	vec3 tip_tint = mix(tip_color, dry_color, dry) * mix(0.8, 1.1, shade);
	ALBEDO = mix(root_color, tip_tint, tip);
	ROUGHNESS = 0.85;
	SPECULAR = 0.2;
	BACKLIGHT = vec3(0.15, 0.25, 0.05) * tip;
}
