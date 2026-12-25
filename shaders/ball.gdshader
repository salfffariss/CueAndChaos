shader_type spatial;
render_mode specular_schlick_ggx;
uniform vec4 pigment : source_color;
uniform int number;
varying vec3 local_normal;
void vertex() {
    local_normal = NORMAL;
}
void fragment() {
    vec3 surface = pigment.rgb;
    vec3 ivory = vec3(0.94, 0.91, 0.78);
    if (number == 9) {
        float edge = abs(dot(normalize(local_normal), normalize(vec3(1.0, .08, -.25))));
        surface = mix(surface, ivory, smoothstep(0.56, 0.56 + fwidth(edge) + 0.001, edge));
    }
    if (number == 0) {
        float dot_mask = max(max(abs(local_normal.x), abs(local_normal.y)), abs(local_normal.z));
        surface = mix(surface, vec3(0.48, 0.04, 0.016), smoothstep(0.991, 0.997, dot_mask));
    }
    ALBEDO = surface;
    ROUGHNESS = 0.225;
    SPECULAR = 0.52;
    // A strip of reflected light on the resin and a narrow cool rim.
    vec3 r = reflect(-VIEW, NORMAL);
    float strip = pow(max(0.0, dot(r, normalize(vec3(-0.38, 0.86, 0.38)))), 56.0);
    float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.8);
    EMISSION = vec3(1.0, 0.96, 0.80) * (0.56 * strip + 0.055 * rim);
}
