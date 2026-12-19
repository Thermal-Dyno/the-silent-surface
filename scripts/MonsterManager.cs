
using Godot;
using System;

public partial class MonsterManager : Node3D
{
	[ExportGroup("References")]
	[Export] public PackedScene MonsterScene { get; set; }
	[Export] public NodePath PlayerPath { get; set; } = new();

	[ExportGroup("Monster Count")]
	[Export] public int GuaranteedMonsters { get; set; } = 3;
	[Export] public int MinimumOptionalMonsters { get; set; } = 0;
	[Export] public int MaximumOptionalMonsters { get; set; } = 2;

	[ExportGroup("Formation")]
	[Export] public float FormationRadius { get; set; } = 15.0f;
	[Export] public float SpawnHeightOffset { get; set; } = 0.0f;

	private Node3D _player;
	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		_rng.Randomize();

		_player = GetNodeOrNull<Node3D>(PlayerPath);

		if (_player == null)
		{
			GD.PushError("MonsterManager: PlayerPath is missing or invalid.");
			return;
		}

		if (MonsterScene == null)
		{
			GD.PushError("MonsterManager: Assign Monster.tscn to MonsterScene.");
			return;
		}

		SpawnMonsters();
	}

	private void SpawnMonsters()
	{
		int optionalCount = _rng.RandiRange(
			MinimumOptionalMonsters,
			MaximumOptionalMonsters
		);

		int totalMonsters = GuaranteedMonsters + optionalCount;

		GD.Print($"MonsterManager: Spawning {totalMonsters} monsters.");

		for (int i = 0; i < totalMonsters; i++)
		{
			float angleDegrees = i * (360.0f / totalMonsters);

			SpawnMonster(angleDegrees);
		}
	}

	private void SpawnMonster(float angleDegrees)
	{
		MonsterAI monster = MonsterScene.Instantiate<MonsterAI>();

		if (monster == null)
		{
			GD.PushError("MonsterManager: Monster scene root must have MonsterAI.cs.");
			return;
		}

		monster.FormationRadius = FormationRadius;

		// Give each monster the player's actual scene path.
		monster.PlayerPath = _player.GetPath();

		AddChild(monster);

		float angleRadians = Mathf.DegToRad(angleDegrees);

		Vector3 offset = new Vector3(
			Mathf.Cos(angleRadians) * FormationRadius,
			SpawnHeightOffset,
			Mathf.Sin(angleRadians) * FormationRadius
		);

		monster.GlobalPosition = _player.GlobalPosition + offset;

		GD.Print($"Spawned monster at formation angle {angleDegrees} degrees.");
	}
}
