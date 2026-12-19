
using Godot;
using System;
using System.Collections.Generic;

[Tool]
public partial class PlatformField : Node3D
{
	[ExportGroup("Platform Scene")]
	[Export] public PackedScene PlatformScene { get; set; }

	[ExportGroup("Player Dimensions")]
	[Export] public float PlayerHeight { get; set; } = 1.8f;
	[Export] public float JumpHeight { get; set; } = 1.2f;

	[ExportGroup("Water Dimensions")]
	[Export] public float WaterSurfaceY { get; set; } = 0.0f;

	public float WaterDepth => PlayerHeight * 0.5f;

	[ExportGroup("Platform Distribution")]
	[Export] public int PlatformCount { get; set; } = 35;
	[Export] public Vector2 AreaSize { get; set; } = new(100, 100);

	[Export] public Vector2 MinPlatformSize { get; set; } = new(4, 4);
	[Export] public Vector2 MaxPlatformSize { get; set; } = new(9, 9);

	[Export] public float MinimumGap { get; set; } = 1.5f;
	[Export] public float MaximumGap { get; set; } = 4.0f;

	[Export] public float PlatformTopOffset { get; set; } = 0.25f;

	[ExportGroup("Randomization")]
	[Export] public int RandomSeed { get; set; } = 12345;

	[ExportGroup("Victory Platform")]
	[Export(PropertyHint.Range, "0.05,0.5,0.01")]
	public float PeripheralSelectionPercentage { get; set; } = 0.15f;

	[Export]
	public string ConfiguredVictoryPlatformName { get; set; } = "";

	[Export]
	public bool Generate
	{
		get => false;
		set
		{
			if (value && Engine.IsEditorHint())
				GeneratePlatforms();
		}
	}

	// =========================================================
	// RUNTIME INITIALIZATION
	// =========================================================

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;

		SelectVictoryPlatform();
	}

	// =========================================================
	// GENERATE PLATFORMS
	// =========================================================

	private void GeneratePlatforms()
	{
		if (PlatformScene == null)
		{
			GD.PushError("Assign Platform.tscn to PlatformScene.");
			return;
		}

		if (PlayerHeight <= 0 || JumpHeight <= 0 ||
			AreaSize.X <= 0 || AreaSize.Y <= 0 ||
			PlatformCount <= 0 ||
			MinPlatformSize.X <= 0 || MinPlatformSize.Y <= 0 ||
			MaxPlatformSize.X < MinPlatformSize.X ||
			MaxPlatformSize.Y < MinPlatformSize.Y ||
			MinimumGap < 0 || MaximumGap < MinimumGap)
		{
			GD.PushError("PlatformField: Check the generator dimensions and ranges.");
			return;
		}

		// Remove previously generated platforms.
		foreach (Node child in GetChildren())
		{
			if (child.Name.ToString().StartsWith("GeneratedPlatform_"))
			{
				RemoveChild(child);
				child.QueueFree();
			}
		}

		Random random = new(RandomSeed);

		float minThickness = JumpHeight * 0.4f;
		float maxThickness = JumpHeight * 0.75f;

		float platformTop = WaterSurfaceY + PlatformTopOffset;

		int created = 0;
		int attempts = 0;
		int maxAttempts = PlatformCount * 250;

		while (created < PlatformCount && attempts < maxAttempts)
		{
			attempts++;

			float width = RandomRange(
				random, MinPlatformSize.X, MaxPlatformSize.X);

			float depth = RandomRange(
				random, MinPlatformSize.Y, MaxPlatformSize.Y);

			float thickness = RandomRange(
				random, minThickness, maxThickness);

			float x = RandomRange(
				random,
				-AreaSize.X / 2 + width / 2,
				AreaSize.X / 2 - width / 2);

			float z = RandomRange(
				random,
				-AreaSize.Y / 2 + depth / 2,
				AreaSize.Y / 2 - depth / 2);

			float rotation = RandomRange(random, 0, Mathf.Tau);

			Vector2 candidate = new(x, z);
			Vector2 candidateHalfSize = new(width / 2, depth / 2);

			bool overlaps = false;

			foreach (Node child in GetChildren())
			{
				if (child is not Node3D existing ||
					!child.Name.ToString().StartsWith("GeneratedPlatform_"))
					continue;

				Vector2 existingPosition =
					new(existing.Position.X, existing.Position.Z);

				Vector2 existingSize =
					existing.GetMeta("platform_size", Vector2.Zero).AsVector2();

				float requiredDistance =
					candidateHalfSize.Length() +
					existingSize.Length() / 2 +
					MinimumGap;

				if (candidate.DistanceTo(existingPosition) < requiredDistance)
				{
					overlaps = true;
					break;
				}
			}

			if (overlaps)
				continue;

			Node3D platform = PlatformScene.Instantiate<Node3D>();

			if (platform is not Platform platformScript)
			{
				GD.PushError("Platform scene root must use Platform.cs.");
				platform.QueueFree();
				break;
			}

			platform.Name = $"GeneratedPlatform_{created + 1}";

			platformScript.Size = new Vector3(width, thickness, depth);

			platform.Position = new Vector3(x, platformTop, z);
			platform.Rotation = new Vector3(0, rotation, 0);

			platform.SetMeta("platform_size", new Vector2(width, depth));

			AddChild(platform);
			platform.Owner = GetTree().EditedSceneRoot;

			created++;
		}

		GD.Print(
			$"Generated {created}/{PlatformCount} platforms. " +
			$"Water depth: {WaterDepth:F2}m.");
	}

	// =========================================================
	// SELECT RANDOM PERIPHERAL PLATFORM
	// =========================================================

	private void SelectVictoryPlatform()
	{
		List<Platform> platforms = new List<Platform>();

		foreach (Node child in GetChildren())
		{
			if (child is Platform platform &&
				child.Name.ToString().StartsWith("GeneratedPlatform_"))
			{
				platforms.Add(platform);
			}
		}

		if (platforms.Count == 0)
		{
			GD.PushError(
				"PlatformField: No generated platforms found. " +
                "Generate and save the platforms in the editor first."
			);

			return;
		}

		if (!string.IsNullOrEmpty(ConfiguredVictoryPlatformName))
		{
			Platform configured = platforms.Find(p => p.Name == ConfiguredVictoryPlatformName);
			if (configured != null)
			{
				configured.SetAsVictoryPlatform();
				GD.Print($"VICTORY PLATFORM: Configured exit {configured.Name} at {configured.GlobalPosition}.");
				return;
			}
			else
			{
				GD.PushWarning($"PlatformField: Configured exit platform '{ConfiguredVictoryPlatformName}' not found. Falling back to peripheral selection.");
			}
		}

		Vector3 fieldCentre = GlobalPosition;

		// Sort platforms from farthest to nearest.
		platforms.Sort((a, b) =>
		{
			float distanceA = GetHorizontalDistance(a, fieldCentre);
			float distanceB = GetHorizontalDistance(b, fieldCentre);

			return distanceB.CompareTo(distanceA);
		});

		// Select randomly from the outermost percentage.
		int peripheralCount = Mathf.Max(
			1,
			Mathf.CeilToInt(
				platforms.Count * PeripheralSelectionPercentage
			)
		);

		peripheralCount = Mathf.Min(
			peripheralCount,
			platforms.Count
		);

		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();

		int selectedIndex = rng.RandiRange(0, peripheralCount - 1);

		Platform victoryPlatform = platforms[selectedIndex];

		victoryPlatform.SetAsVictoryPlatform();

		GD.Print(
			$"VICTORY PLATFORM: {victoryPlatform.Name}. " +
			$"Selected from the outermost {peripheralCount} platforms " +
			$"out of {platforms.Count}."
		);
	}

	private float GetHorizontalDistance(
		Platform platform,
		Vector3 centre)
	{
		Vector3 difference = platform.GlobalPosition - centre;

		difference.Y = 0;

		return difference.Length();
	}

	private static float RandomRange(
		Random random,
		float min,
		float max)
	{
		return min + (float)random.NextDouble() * (max - min);
	}
}
