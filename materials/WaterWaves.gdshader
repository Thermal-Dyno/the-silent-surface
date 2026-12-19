
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

group_uniforms Water_Colours;

uniform vec4 deep_water : source_color =
    vec4(0.008, 0.045, 0.065, 1.0);

uniform vec4 shallow_water : source_color =
    vec4(0.025, 0.16, 0.19, 1.0);

uniform vec4 foam_color : source_color =
    vec4(0.25, 0.42, 0.43, 1.0);

group_uniforms Wave_Settings;

uniform float wave_height : hint_range(0.0, 0.5) = 0.10;
uniform float wave_frequency : hint_range(0.1, 5.0) = 1.2;
uniform float wave_speed : hint_range(0.0, 5.0) = 0.7;

uniform float detail_strength : hint_range(0.0, 1.0) = 0.35;

group_uniforms Surface_Settings;

uniform float roughness : hint_range(0.0, 1.0) = 0.16;
uniform float metallic : hint_range(0.0, 1.0) = 0.05;
uniform float refraction_strength : hint_range(0.0, 0.1) = 0.025;
uniform float fresnel_strength : hint_range(0.0, 1.0) = 0.65;

uniform sampler2D screen_texture :
    hint_screen_texture, filter_linear_mipmap;

varying vec3 world_position;

float ocean_height(vec2 p, float t) {
    float wave1 = sin(
        dot(p, vec2(1.0, 0.35)) * wave_frequency
        + t * wave_speed
    );

    float wave2 = sin(
        dot(p, vec2(-0.3, 1.0)) * wave_frequency * 1.6
        - t * wave_speed * 0.75
    );

    float wave3 = sin(
        dot(p, vec2(0.8, 0.7)) * wave_frequency * 2.2
        + t * wave_speed * 0.5
    );

    return wave_height *
        (wave1 * 0.50 + wave2 * 0.30 + wave3 * 0.20);
}

void vertex() {
    vec2 p = VERTEX.xz;
    float t = TIME;

    VERTEX.y += ocean_height(p, t);

    float e = 0.05;

    float hx1 = ocean_height(p + vec2(e, 0.0), t);
    float hx0 = ocean_height(p - vec2(e, 0.0), t);
    float hz1 = ocean_height(p + vec2(0.0, e), t);
    float hz0 = ocean_height(p - vec2(0.0, e), t);

    NORMAL = normalize(vec3(
        -(hx1 - hx0) / (2.0 * e),
        1.0,
        -(hz1 - hz0) / (2.0 * e)
    ));

    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec3 view_dir = normalize(VIEW);
    vec3 normal_dir = normalize(NORMAL);

    float fresnel = pow(
        1.0 - clamp(dot(normal_dir, view_dir), 0.0, 1.0),
        5.0
    );

    vec2 wave_detail = vec2(
        sin(world_position.x * 3.0 + TIME * 0.6),
        cos(world_position.z * 2.5 - TIME * 0.45)
    );

    float detail = (wave_detail.x + wave_detail.y) * 0.5;

    vec3 water = mix(
        deep_water.rgb,
        shallow_water.rgb,
        clamp(0.25 + detail * detail_strength, 0.0, 1.0)
    );

    vec2 screen_uv = SCREEN_UV;
    vec2 distortion = normal_dir.xz * refraction_strength;

    vec3 refracted_scene = texture(
        screen_texture,
        clamp(screen_uv + distortion, vec2(0.001), vec2(0.999))
    ).rgb;

    ALBEDO = mix(
        water,
        water * refracted_scene,
        0.12
    );

    ALBEDO += foam_color.rgb *
        smoothstep(0.75, 1.0, fresnel) * 0.08;

    METALLIC = metallic;
    ROUGHNESS = roughness;
    SPECULAR = 0.8;

    EMISSION = water * fresnel * fresnel_strength * 0.08;
}
