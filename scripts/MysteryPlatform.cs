using Godot;

/// <summary>
/// Dedicated Mystery Platform (Exit Platform) for THE SILENT SURFACE.
/// Features atmospheric glowing cyan/pale blue details, vertical light beam,
/// pulsing energy ring, omni illumination, and an Area3D victory trigger.
/// Triggers victory exactly once when the player steps or jumps onto it.
/// </summary>
[Tool]
[GlobalClass]
public partial class MysteryPlatform : StaticBody3D
{
	[Signal]
	public delegate void PlayerReachedExitEventHandler();

	[Export]
	public Vector3 PlatformSize { get; set; } = new Vector3(8.0f, 1.2f, 8.0f);

	[ExportGroup("Visual Styling")]
	[Export] public Color CyanGlowColor { get; set; } = new Color(0.08f, 0.92f, 1.0f);
	[Export] public float BeamHeight { get; set; } = 22.0f;
	[Export] public float LightRange { get; set; } = 28.0f;
	[Export] public float LightEnergy { get; set; } = 3.5f;

	private MeshInstance3D _meshInstance;
	private CollisionShape3D _collisionShape;
	private Area3D _exitArea;
	private MeshInstance3D _victoryRing;
	private OmniLight3D _victoryLight;
	private MeshInstance3D _verticalBeam;

	private float _pulseTimer = 0.0f;
	private bool _victoryTriggered = false;

	public override void _Ready()
	{
		AddToGroup("safe_surface");
		AddToGroup("victory_platform");

		SetupPlatform();
		SetupVisualAura();
		SetupExitTrigger();
	}

	public override void _Process(double delta)
	{
		_pulseTimer += (float)delta;

		// Subtle pulsing glow
		float ringPulse = 1.0f + Mathf.Sin(_pulseTimer * 2.2f) * 0.08f;
		if (_victoryRing != null && GodotObject.IsInstanceValid(_victoryRing))
		{
			_victoryRing.Scale = new Vector3(ringPulse, 1.0f, ringPulse);
		}

		if (_victoryLight != null && GodotObject.IsInstanceValid(_victoryLight))
		{
			_victoryLight.LightEnergy = LightEnergy + Mathf.Sin(_pulseTimer * 3.0f) * 0.8f;
		}
	}

	private void SetupPlatform()
	{
		_meshInstance = GetNodeOrNull<MeshInstance3D>("Mesh");
		if (_meshInstance == null)
		{
			_meshInstance = new MeshInstance3D();
			_meshInstance.Name = "Mesh";
			AddChild(_meshInstance);
		}

		_collisionShape = GetNodeOrNull<CollisionShape3D>("Collision");
		if (_collisionShape == null)
		{
			_collisionShape = new CollisionShape3D();
			_collisionShape.Name = "Collision";
			AddChild(_collisionShape);
		}

		_meshInstance.Mesh = new BoxMesh { Size = PlatformSize };
		_collisionShape.Shape = new BoxShape3D { Size = PlatformSize };

		Vector3 offset = new Vector3(0, -PlatformSize.Y / 2.0f, 0);
		_meshInstance.Position = offset;
		_collisionShape.Position = offset;
	}

	private void SetupVisualAura()
	{
		if (Engine.IsEditorHint())
			return;

		// Emissive material overlay
		var glowMaterial = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = new Color(CyanGlowColor.R, CyanGlowColor.G, CyanGlowColor.B, 0.35f),
			EmissionEnabled = true,
			Emission = CyanGlowColor,
			EmissionEnergyMultiplier = 3.0f
		};
		_meshInstance.MaterialOverlay = glowMaterial;

		// Vertical beacon beam
		var beamMesh = new CylinderMesh
		{
			TopRadius = 0.1f,
			BottomRadius = 0.35f,
			Height = BeamHeight,
			RadialSegments = 16
		};

		var beamMat = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = new Color(CyanGlowColor.R, CyanGlowColor.G, CyanGlowColor.B, 0.22f),
			EmissionEnabled = true,
			Emission = CyanGlowColor,
			EmissionEnergyMultiplier = 4.5f
		};

		_verticalBeam = new MeshInstance3D
		{
			Name = "MysteryBeam",
			Mesh = beamMesh,
			MaterialOverride = beamMat,
			Position = new Vector3(0, BeamHeight / 2.0f, 0)
		};
		AddChild(_verticalBeam);

		// Glowing horizontal ring
		float outerRadius = Mathf.Max(PlatformSize.X, PlatformSize.Z) * 0.46f;
		var ringMesh = new TorusMesh
		{
			InnerRadius = outerRadius - 0.15f,
			OuterRadius = outerRadius,
			RingSegments = 48,
			Rings = 12
		};

		var ringMat = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			AlbedoColor = CyanGlowColor,
			EmissionEnabled = true,
			Emission = CyanGlowColor,
			EmissionEnergyMultiplier = 5.0f
		};

		_victoryRing = new MeshInstance3D
		{
			Name = "MysteryRing",
			Mesh = ringMesh,
			MaterialOverride = ringMat,
			Position = new Vector3(0, 0.12f, 0)
		};
		AddChild(_victoryRing);

		// Omni illumination light
		_victoryLight = new OmniLight3D
		{
			Name = "MysteryLight",
			LightColor = CyanGlowColor,
			LightEnergy = LightEnergy,
			OmniRange = LightRange,
			Position = new Vector3(0, 2.0f, 0)
		};
		AddChild(_victoryLight);
	}

	private void SetupExitTrigger()
	{
		_exitArea = GetNodeOrNull<Area3D>("ExitArea");
		if (_exitArea == null)
		{
			_exitArea = new Area3D
			{
				Name = "ExitArea",
				CollisionLayer = 0,
				CollisionMask = uint.MaxValue,
				Monitoring = true
			};

			var shape = new CollisionShape3D();
			var box = new BoxShape3D
			{
				Size = new Vector3(Mathf.Max(PlatformSize.X * 0.9f, 1.0f), 3.5f, Mathf.Max(PlatformSize.Z * 0.9f, 1.0f))
			};
			shape.Shape = box;
			shape.Position = new Vector3(0, 1.75f, 0);

			_exitArea.AddChild(shape);
			AddChild(_exitArea);
		}

		_exitArea.BodyEntered += OnExitAreaBodyEntered;
	}

	private void OnExitAreaBodyEntered(Node3D body)
	{
		if (_victoryTriggered)
			return;

		if (!body.IsInGroup("player"))
			return;

		// Disallow victory if game over has already activated
		if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
			return;

		if (GameOver.Instance != null && GameOver.Instance.IsGameOverActive)
			return;

		_victoryTriggered = true;
		EmitSignal(SignalName.PlayerReachedExit);

		GD.Print("MysteryPlatform: Player reached the mystery exit platform!");

		if (GameManager.Instance != null)
		{
			GameManager.Instance.TriggerVictory();
			return;
		}

		GameOver gameOver = GameOver.Instance ?? GetTree()?.GetFirstNodeInGroup("game_over_ui") as GameOver;
		if (gameOver != null)
		{
			gameOver.ShowVictory();
		}
	}
}
