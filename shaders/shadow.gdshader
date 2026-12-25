shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled;
void fragment() {
    float d = length(UV - 0.5) * 2.0;
    ALBEDO = vec3(0.002, 0.01, 0.007);
    ALPHA = 0.63 * (1.0 - smoothstep(0.16, 1.0, d));
}
