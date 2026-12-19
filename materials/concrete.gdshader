
shader_type spatial;

uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform vec3 base_color : source_color = vec3(0.16, 0.165, 0.16);
uniform float tex_scale = 0.35;
uniform float edge_width = 0.25;
instance uniform vec3 box_size = vec3(6.0, 1.0, 6.0);

varying vec3 v_pos;
varying vec3 v_nrm;

void vertex() {
    v_pos = VERTEX;
    v_nrm = NORMAL;
}

void fragment() {
    vec3 w = pow(abs(v_nrm), vec3(4.0));
    w /= (w.x + w.y + w.z);

    float n = texture(noise_tex, v_pos.zy * tex_scale).r * w.x
            + texture(noise_tex, v_pos.xz * tex_scale).r * w.y
            + texture(noise_tex, v_pos.xy * tex_scale).r * w.z;

    vec3 d = box_size * 0.5 - abs(v_pos);
    float lo = min(d.x, min(d.y, d.z));
    float hi = max(d.x, max(d.y, d.z));
    float mid = d.x + d.y + d.z - lo - hi;
    float edge = 1.0 - smoothstep(0.0, edge_width, mid);

    vec3 col = base_color * mix(0.55, 1.2, n);
    col = mix(col, col * 1.6, edge * n);

    ALBEDO = col;
    ROUGHNESS = mix(0.82, 1.0, n);
    SPECULAR = 0.25;
}
