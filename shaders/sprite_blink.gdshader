shader_type canvas_item;

uniform bool active = false;	// toggles sprite blink
uniform float speed = 2.0;		// blinks per second

void fragment() {
	vec4 color = texture(TEXTURE, UV);
	if (active && fract(TIME * speed) < 0.5) {
		color.rgb = vec3(1.0);
	}

	COLOR  = color;
}
