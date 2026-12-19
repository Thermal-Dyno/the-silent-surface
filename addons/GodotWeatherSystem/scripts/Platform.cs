
using Godot;
using System;

[Tool]
[GlobalClass]
public partial class Platform : StaticBody3D
{
	private Vector3 _size = new Vector3(6, 1, 6);

	[Export]
	public Vector3 Size
	{
		get => _size;
		set
		{
			_size = value;

			if (IsNodeReady())
				Apply();
		}
	}

	private bool _isVictoryPlatform = false;

	private MeshInstance3D _victoryRing;
	private OmniLight3D _victoryLight;
	private float _auraTime = 0.0f;

	private GameOver _gameOver;

	[ExportGroup("Victory Aura")]
	[Export] public Color VictoryColor { get; set; } =
		new Color(0.05f, 0.9f, 1.0f);

	[Export] public float BeamHeight { get; set; } = 18.0f;

	[Export] public float LightRange { get; set; } = 25.0f;

	public override void _Ready()
	{
		AddToGroup("safe_surface");
		Apply();
	}

	public override void _Process(double delta)
	{
		if (!_isVictoryPlatform)
			return;

		_auraTime += (float)delta;

		float pulse = 1.0f + Mathf.Sin(_auraTime * 2.0f) * 0.10f;

		if (_victoryRing != null && GodotObject.IsInstanceValid(_victoryRing))
		{
			_victoryRing.Scale = new Vector3(pulse, 1.0f, pulse);
		}

		if (_victoryLight != null && GodotObject.IsInstanceValid(_victoryLight))
		{
			_victoryLight.LightEnergy =
				3.0f + Mathf.Sin(_auraTime * 2.5f) * 1.0f;
		}
	}

	private void Apply()
	{
		var mesh = GetNode<MeshInstance3D>("Mesh");
		var collision = GetNode<CollisionShape3D>("Collision");

		mesh.Mesh = new BoxMesh { Size = _size };
		collision.Shape = new BoxShape3D { Size = _size };

		Vector3 offset = new Vector3(0, -_size.Y / 2.0f, 0);

		mesh.Position = offset;
		collision.Position = offset;

		mesh.SetInstanceShaderParameter("box_size", _size);
	}

	// =========================================================
	// MAKE THIS PLATFORM THE VICTORY PLATFORM
	// =========================================================

	public void SetAsVictoryPlatform()
	{
		if (_isVictoryPlatform || Engine.IsEditorHint())
			return;

		_isVictoryPlatform = true;

		AddToGroup("victory_platform");

		MeshInstance3D platformMesh =
			GetNode<MeshInstance3D>("Mesh");

		// Bright emissive overlay while preserving the original material.
		StandardMaterial3D glowMaterial = new StandardMaterial3D();

		glowMaterial.ShadingMode =
			BaseMaterial3D.ShadingModeEnum.Unshaded;

		glowMaterial.Transparency =
			BaseMaterial3D.TransparencyEnum.Alpha;

		glowMaterial.AlbedoColor =
			new Color(VictoryColor.R, VictoryColor.G, VictoryColor.B, 0.30f);

		glowMaterial.EmissionEnabled = true;
		glowMaterial.Emission = VictoryColor;
		glowMaterial.EmissionEnergyMultiplier = 2.5f;

		platformMesh.MaterialOverlay = glowMaterial;

		// -----------------------------------------------------
		// VERTICAL LIGHT BEAM
		// -----------------------------------------------------

		CylinderMesh beamMesh = new CylinderMesh();

		beamMesh.TopRadius = 0.08f;
		beamMesh.BottomRadius = 0.30f;
		beamMesh.Height = BeamHeight;
		beamMesh.RadialSegments = 16;

		StandardMaterial3D beamMaterial = new StandardMaterial3D();

		beamMaterial.ShadingMode =
			BaseMaterial3D.ShadingModeEnum.Unshaded;

		beamMaterial.Transparency =
			BaseMaterial3D.TransparencyEnum.Alpha;

		beamMaterial.AlbedoColor =
			new Color(VictoryColor.R, VictoryColor.G, VictoryColor.B, 0.20f);

		beamMaterial.EmissionEnabled = true;
		beamMaterial.Emission = VictoryColor;
		beamMaterial.EmissionEnergyMultiplier = 4.0f;

		MeshInstance3D beam = new MeshInstance3D();

		beam.Name = "VictoryBeam";
		beam.Mesh = beamMesh;
		beam.MaterialOverride = beamMaterial;
		beam.Position = new Vector3(0, BeamHeight / 2.0f, 0);

		AddChild(beam);

		// -----------------------------------------------------
		// GLOWING RING
		// -----------------------------------------------------

		float outerRadius = Mathf.Max(_size.X, _size.Z) * 0.48f;

		TorusMesh ringMesh = new TorusMesh();

		ringMesh.InnerRadius = outerRadius - 0.12f;
		ringMesh.OuterRadius = outerRadius;
		ringMesh.RingSegments = 48;
		ringMesh.Rings = 12;

		StandardMaterial3D ringMaterial = new StandardMaterial3D();

		ringMaterial.ShadingMode =
			BaseMaterial3D.ShadingModeEnum.Unshaded;

		ringMaterial.AlbedoColor = VictoryColor;
		ringMaterial.EmissionEnabled = true;
		ringMaterial.Emission = VictoryColor;
		ringMaterial.EmissionEnergyMultiplier = 5.0f;

		_victoryRing = new MeshInstance3D();

		_victoryRing.Name = "VictoryRing";
		_victoryRing.Mesh = ringMesh;
		_victoryRing.MaterialOverride = ringMaterial;
		_victoryRing.Position = new Vector3(0, 0.12f, 0);

		AddChild(_victoryRing);

		// -----------------------------------------------------
		// LIGHT ILLUMINATION
		// -----------------------------------------------------

		_victoryLight = new OmniLight3D();

		_victoryLight.Name = "VictoryLight";
		_victoryLight.LightColor = VictoryColor;
		_victoryLight.LightEnergy = 3.0f;
		_victoryLight.OmniRange = LightRange;
		_victoryLight.Position = new Vector3(0, 2.0f, 0);

		AddChild(_victoryLight);

		// -----------------------------------------------------
		// PLAYER DETECTION AREA
		// -----------------------------------------------------

		Area3D victoryArea = new Area3D();

		victoryArea.Name = "VictoryArea";
		victoryArea.CollisionLayer = 0;
		victoryArea.CollisionMask = uint.MaxValue;
		victoryArea.Monitoring = true;

		CollisionShape3D areaCollision = new CollisionShape3D();

		BoxShape3D triggerShape = new BoxShape3D();

		triggerShape.Size = new Vector3(
			Mathf.Max(_size.X * 0.85f, 1.0f),
			3.0f,
			Mathf.Max(_size.Z * 0.85f, 1.0f)
		);

		areaCollision.Shape = triggerShape;
		areaCollision.Position = new Vector3(0, 1.5f, 0);

		victoryArea.AddChild(areaCollision);
		AddChild(victoryArea);

		victoryArea.BodyEntered += OnVictoryAreaBodyEntered;

		GD.Print("Victory platform activated!");
	}

	// =========================================================
	// VICTORY DETECTION
	// =========================================================

	private bool _victoryTriggered = false;

	private void OnVictoryAreaBodyEntered(Node3D body)
	{
		if (!_isVictoryPlatform || _victoryTriggered)
			return;

		if (!body.IsInGroup("player"))
			return;

		if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
			return;

		if (GameOver.Instance != null && GameOver.Instance.IsGameOverActive)
			return;

		_victoryTriggered = true;

		GD.Print("VICTORY! Player reached the escape platform.");

		if (GameManager.Instance != null)
		{
			GameManager.Instance.TriggerVictory();
			return;
		}

		GameOver gameOver =
			GetTree().GetFirstNodeInGroup("game_over_ui") as GameOver;

		if (gameOver != null)
		{
			gameOver.ShowVictory();
		}
		else
		{
			GD.PushError(
                "Victory platform: Could not find GameOver UI in game_over_ui group."
			);
		}
	}
}
