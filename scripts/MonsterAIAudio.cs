
using Godot;

public partial class MonsterAI
{
	// Expose existing MonsterAI state to the audio controller.

	public bool PlayerIsInWater => IsPlayerInWater();

	public bool IsCaught =>
		_isAttacking || DeathSequenceOwner == this;

	public bool IsPlayingFinalHit =>
		!string.IsNullOrEmpty(_currentAnimation) &&
		_currentAnimation == FindAnimationName(HitAnimation);

	public bool IsMoving =>
		new Vector2(Velocity.X, Velocity.Z).Length() > 0.5f;

	public float PlayerDistance
	{
		get
		{
			if (_player == null || !GodotObject.IsInstanceValid(_player))
				return float.MaxValue;

			return GlobalPosition.DistanceTo(_player.GlobalPosition);
		}
	}
}
