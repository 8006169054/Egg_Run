shader_type spatial;

uniform vec4 stone : source_color = vec4(0.67, 0.39, 0.26, 1.0);
uniform vec4 mortar : source_color = vec4(0.27, 0.23, 0.18, 1.0);

varying vec3 courtyard_position;

float mottling(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void vertex() {
	courtyard_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 p = courtyard_position.xz / vec2(1.37, 0.87);
	p.x += mod(floor(p.y), 2.0) * 0.5;
	vec2 cell = floor(p);
	vec2 local = fract(p);
	float edge = min(min(local.x, 1.0 - local.x), min(local.y, 1.0 - local.y));
	float blend = smoothstep(0.02, 0.047, edge);
	float tone = 0.82 + 0.28 * mottling(cell) + 0.04 * mottling(floor(courtyard_position.xz * 58.0));
	ALBEDO = mix(mortar.rgb, stone.rgb * tone, blend);
	ROUGHNESS = 0.86;
}
