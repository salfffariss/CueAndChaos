shader_type spatial;
varying vec2 pos;
void vertex() {
    pos = VERTEX.xz;
}
void fragment() {
    float weave = fract(sin(dot(floor(pos * 740.0), vec2(73.32, 175.47))) * 1723.4);
    float falloff = smoothstep(0.0, 0.055, min(1.1 - abs(pos.x), .55 - abs(pos.y)));
    float chalk = 1.0 - smoothstep(0.0038, 0.0055, length(vec2(abs(pos.x) - .55, pos.y)));
    vec3 green = vec3(.004, .138, .093) * (.96 + .08 * weave) * (.77 + .23 * falloff);
    ALBEDO = mix(green, vec3(.32,.52,.36), chalk * .52);
    ROUGHNESS = .96;
    SPECULAR = .16;
}
