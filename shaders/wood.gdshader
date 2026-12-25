shader_type spatial;
uniform vec4 stain : source_color = vec4(0.60,0.36,0.21,1.0);
uniform bool flooring = true;
varying vec3 pos;
void vertex() {
    pos = VERTEX;
}
float hash(vec2 p) {
    return fract(sin(dot(p,vec2(53.1,91.7))) * 1713.213);
}
void fragment() {
    vec2 point = pos.xz;
    if (!flooring) point.y += pos.y;
    vec2 plank = point * vec2(0.76, 6.6);
    plank.x += floor(plank.y) * .42;
    vec2 st = fract(plank);
    float shift = hash(floor(plank));
    float grain = point.y * 490.0 + sin(point.x * 5.3 + point.y * 19.0) * 2.6 + shift * 10.0;
    float wave = 0.042 * sin(grain) + 0.024 * sin(2.87 * grain);
    vec2 edge = min(st, 1.0 - st);
    float joinery = min(edge.x * 1.316, edge.y * 0.1515);
    vec2 pixel = max(fwidth(point), vec2(0.0001));
    float seam = 1.0 - smoothstep(0.00025, 0.0012 + min(pixel.y,0.012), joinery);
    float value = 0.82 + 0.30 * shift + wave * (1.0 - smoothstep(.4,3.14,fwidth(grain)));
    if (flooring) value *= 1.0 - 0.32 * seam;
    ALBEDO = stain.rgb * value;
    ROUGHNESS = flooring ? .60 + 0.12 * shift : .4;
    SPECULAR = .28;
}
