using Godot;

/// <summary>
/// Detects when the player falls into the dangerous water and triggers Game Over.
/// Uses global coordinates and accounts for the actual water surface position.
/// Ensures players standing on platforms are safe, while falling into water triggers Game Over.
/// </summary>
public partial class WaterDeathDetector : Node
{
	[Export] public float WaterSurfaceY { get; set; } = 0.0f;
	[Export] public float DeathThresholdBelowSurface { get; set; } = 0.35f;
	[Export] public NodePath PlayerPath { get; set; }

	private PlayerController _player;
	private bool _isDead = false;

	public override void _Ready()
	{
		if (PlayerPath != null && !PlayerPath.IsEmpty)
			_player = GetNodeOrNull<PlayerController>(PlayerPath);

		if (_player == null)
		{
			foreach (Node n in GetTree().GetNodesInGroup("player"))
			{
				if (n is PlayerController pc)
				{
					_player = pc;
					break;
				}
			}
		}

		if (_player == null)
		{
			GD.PushWarning("WaterDeathDetector: PlayerController not found yet. Will search in PhysicsProcess.");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_isDead)
			return;

		if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
			return;

		if (GameOver.Instance != null && GameOver.Instance.IsGameOverActive)
			return;

		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			foreach (Node n in GetTree().GetNodesInGroup("player"))
			{
				if (n is PlayerController pc)
				{
					_player = pc;
					break;
				}
			}

			if (_player == null)
				return;
		}

		// Calculate death threshold below the water surface in global coordinates
		float deathY = WaterSurfaceY - DeathThresholdBelowSurface;

		// The player's origin in CharacterBody3D is at their feet
		if (_player.GlobalPosition.Y < deathY)
		{
			_isDead = true;
			TriggerWaterDeath();
		}
	}

	private void TriggerWaterDeath()
	{
		GD.Print("WaterDeathDetector: Player fell into water — triggering Game Over.");

		if (GameManager.Instance != null)
		{
			GameManager.Instance.TriggerGameOver();
			return;
		}

		GameOver gameOver = GameOver.Instance ?? GetTree()?.GetFirstNodeInGroup("game_over_ui") as GameOver;
		if (gameOver != null)
		{
			gameOver.ShowGameOver();
		}
		else
		{
			GD.PushError("WaterDeathDetector: Neither GameManager nor GameOver UI found.");
		}
	}

	public void Reset() => _isDead = false;
}
