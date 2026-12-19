
using Godot;

public partial class StormEnvironment : Node
{
	[ExportGroup("Environment")]
	[Export] public WorldEnvironment WorldEnvironmentNode { get; set; }

	[ExportGroup("Distance Fog")]
	[Export] public float FogDensity { get; set; } = 0.025f;

	[ExportGroup("Volumetric Fog")]
	[Export] public float VolumetricFogDensity { get; set; } = 0.025f;

	[ExportGroup("Lightning Timing")]
	[Export] public float MinimumLightningInterval { get; set; } = 7.0f;
	[Export] public float MaximumLightningInterval { get; set; } = 16.0f;

	[ExportGroup("Lightning Brightness")]
	[Export] public float FirstFlashEnergy { get; set; } = 4.0f;
	[Export] public float SecondFlashEnergy { get; set; } = 2.5f;
	[Export] public float AmbientFlashEnergy { get; set; } = 0.75f;
	[Export] public AmbienceAudio AmbienceAudioNode { get; set; }

	private DirectionalLight3D _lightningLight;
	private RandomNumberGenerator _rng = new();

	private float _lightningTimer;
	private float _flashTimer;
	private int _flashPhase;

	private float _originalAmbientEnergy;

	public override void _Ready()
	{
		_rng.Randomize();

		if (WorldEnvironmentNode == null)
		{
			GD.PushError(
                "StormEnvironment: Assign WorldEnvironmentNode in the Inspector."
			);
			SetProcess(false);
			return;
		}

		ConfigureEnvironment();
		CreateLightning();

		_lightningTimer = GetRandomInterval();
	}

	private float GetRandomInterval()
	{
		float minimum = Mathf.Max(1.0f, MinimumLightningInterval);
		float maximum = Mathf.Max(minimum, MaximumLightningInterval);

		return _rng.RandfRange(minimum, maximum);
	}

	private void ConfigureEnvironment()
	{
		Godot.Environment env = WorldEnvironmentNode.Environment;

		if (env == null)
		{
			env = new Godot.Environment();
			WorldEnvironmentNode.Environment = env;
		}

		// ------------------------------------------------
		// STATIC DARK STORM SKY
		// ------------------------------------------------

		env.BackgroundMode = Godot.Environment.BGMode.Sky;

		Sky stormSky = new Sky();
		ShaderMaterial skyMaterial = new ShaderMaterial();
		Shader skyShader = new Shader();

		skyShader.Code = @"
shader_type sky;
render_mode use_debanding;

float hash(vec2 p)
{
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p)
{
    vec2 i = floor(p);
    vec2 f = fract(p);

    f = f * f * (3.0 - 2.0 * f);

    float a = hash(i);
    float b = hash(i + vec2(1.0, 0.0));
    float c = hash(i + vec2(0.0, 1.0));
    float d = hash(i + vec2(1.0, 1.0));

    return mix(
        mix(a, b, f.x),
        mix(c, d, f.x),
        f.y
    );
}

float fbm(vec2 p)
{
    float value = 0.0;
    float amplitude = 0.5;

    for (int i = 0; i < 5; i++)
    {
        value += noise(p) * amplitude;
        p = p * 2.0 + vec2(13.7, 9.2);
        amplitude *= 0.5;
    }

    return value;
}

void sky()
{
    vec3 dir = normalize(EYEDIR);

    // Dark blue-grey sky
    vec3 horizonColor = vec3(0.045, 0.060, 0.078);
    vec3 upperColor = vec3(0.009, 0.014, 0.025);

    float height = clamp(dir.y, 0.0, 1.0);

    vec3 skyColor = mix(
        horizonColor,
        upperColor,
        pow(height, 0.65)
    );

    // Cloud projection
    vec2 cloudUV = dir.xz / max(dir.y + 0.18, 0.12);

    cloudUV *= 1.25;

    // Multiple cloud noise layers
    float broadClouds = fbm(cloudUV * 0.75);
    float mediumClouds = fbm(cloudUV * 1.6);
    float fineClouds = fbm(cloudUV * 3.2);

    float cloudNoise =
        broadClouds * 0.60 +
        mediumClouds * 0.27 +
        fineClouds * 0.13;

    // Stronger cloud definition
    float cloudMask = smoothstep(
        0.38,
        0.57,
        cloudNoise
    );

    // Dark cloud shadows and lighter cloud tops
    vec3 cloudDark = vec3(0.035, 0.045, 0.060);
    vec3 cloudLight = vec3(0.19, 0.21, 0.24);

    vec3 cloudColor = mix(
        cloudDark,
        cloudLight,
        smoothstep(0.45, 0.72, cloudNoise)
    );

    float cloudHorizonFade = smoothstep(
        -0.03,
        0.20,
        dir.y
    );

    float cloudAmount = cloudMask * cloudHorizonFade;

    skyColor = mix(
        skyColor,
        cloudColor,
        cloudAmount
    );

    // Atmospheric horizon
    float horizon = 1.0 - smoothstep(
        0.0,
        0.16,
        abs(dir.y)
    );

    skyColor += vec3(0.012, 0.016, 0.023) * horizon;

    COLOR = skyColor;
}
";

		skyMaterial.Shader = skyShader;
		stormSky.SkyMaterial = skyMaterial;
		env.Sky = stormSky;

		// ------------------------------------------------
		// FIXED AMBIENT LIGHTING
		// ------------------------------------------------

		env.AmbientLightEnergy = 0.35f;
		env.AmbientLightColor = new Color(
			0.30f,
			0.36f,
			0.44f
		);

		_originalAmbientEnergy = env.AmbientLightEnergy;

		// ------------------------------------------------
		// CONSTANT DISTANCE FOG
		// ------------------------------------------------

		env.FogEnabled = true;

		env.FogLightColor = new Color(
			0.36f,
			0.42f,
			0.49f
		);

		env.FogLightEnergy = 0.35f;
		env.FogDensity = FogDensity;
		env.FogSkyAffect = 0.15f;

		// ------------------------------------------------
		// CONSTANT VOLUMETRIC FOG
		// ------------------------------------------------

		env.VolumetricFogEnabled = true;
		env.VolumetricFogDensity = VolumetricFogDensity;

		env.VolumetricFogAlbedo = new Color(
			0.34f,
			0.40f,
			0.47f
		);

		env.VolumetricFogEmission = new Color(
			0.008f,
			0.012f,
			0.020f
		);

		env.VolumetricFogLength = 150.0f;
		env.VolumetricFogAnisotropy = 0.30f;

		// ------------------------------------------------
		// DARK CINEMATIC EXPOSURE
		// ------------------------------------------------

		env.TonemapMode = Godot.Environment.ToneMapper.Filmic;
		env.TonemapExposure = 0.8f;

		GD.Print("Static storm atmosphere configured.");
	}

	private void CreateLightning()
	{
		_lightningLight = new DirectionalLight3D();

		_lightningLight.Name = "StormLightning";

		_lightningLight.LightColor = new Color(
			0.78f,
			0.86f,
			1.0f
		);

		_lightningLight.LightEnergy = 0.0f;
		_lightningLight.ShadowEnabled = true;

		_lightningLight.Rotation = new Vector3(
			Mathf.DegToRad(-55.0f),
			Mathf.DegToRad(-25.0f),
			0.0f
		);

		AddChild(_lightningLight);
	}

	public override void _Process(double delta)
	{
		if (_lightningLight == null)
			return;

		float dt = (float)delta;

		if (_flashPhase == 0)
		{
			_lightningTimer -= dt;

			if (_lightningTimer <= 0.0f)
				StartLightningFlash();
		}
		else
		{
			UpdateLightningFlash(dt);
		}
	}

	private void StartLightningFlash()
{
	_flashPhase = 1;
	_flashTimer = 0.10f;

	_lightningLight.LightEnergy = FirstFlashEnergy;

	WorldEnvironmentNode.Environment.AmbientLightEnergy =
		AmbientFlashEnergy;

	// Play thunder whenever lightning strikes.
	if (AmbienceAudioNode != null)
	{
		AmbienceAudioNode.PlayThunder();
	}
	else
	{
		GD.PushWarning(
            "StormEnvironment: AmbienceAudioNode is not assigned."
		);
	}
}

	private void UpdateLightningFlash(float delta)
	{
		_flashTimer -= delta;

		if (_flashTimer > 0.0f)
			return;

		switch (_flashPhase)
		{
			case 1:
				_lightningLight.LightEnergy = 0.0f;

				_flashPhase = 2;
				_flashTimer = 0.12f;
				break;

			case 2:
				_lightningLight.LightEnergy = SecondFlashEnergy;

				_flashPhase = 3;
				_flashTimer = 0.14f;
				break;

			case 3:
				_lightningLight.LightEnergy = 0.0f;

				WorldEnvironmentNode.Environment.AmbientLightEnergy =
					_originalAmbientEnergy;

				_flashPhase = 0;
				_lightningTimer = GetRandomInterval();
				break;
		}
	}

	public override void _ExitTree()
	{
		if (WorldEnvironmentNode != null &&
			WorldEnvironmentNode.Environment != null)
		{
			WorldEnvironmentNode.Environment.AmbientLightEnergy =
				_originalAmbientEnergy;
		}
	}
}
