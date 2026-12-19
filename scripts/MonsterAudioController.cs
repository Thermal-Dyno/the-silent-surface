
using Godot;

public partial class MonsterAudioController : Node3D
{
	[ExportGroup("Idle Roar")]
	[Export] public float RoarIntervalMin { get; set; } = 9.0f;
	[Export] public float RoarIntervalMax { get; set; } = 16.0f;

	[ExportGroup("Chase Audio")]
	[Export] public float ChaseDuration { get; set; } = 5.0f;

	[ExportGroup("Monster Footsteps")]
	[Export] public float FootstepRadius { get; set; } = 12.0f;
	[Export] public float FootstepMaxDistance { get; set; } = 16.0f;
	[Export] public float FootstepInterval { get; set; } = 0.55f;
	[Export] public float MovementThreshold { get; set; } = 0.5f;

	[ExportGroup("Audio Distances")]
	[Export] public float RoarMaxDistance { get; set; } = 20.0f;
	[Export] public float ChaseMaxDistance { get; set; } = 35.0f;
	[Export] public float HitMaxDistance { get; set; } = 25.0f;

	private MonsterAI _monster;

	private AudioStreamPlayer3D _idleRoar;
	private AudioStreamPlayer3D _chase;
	private AudioStreamPlayer3D _footsteps;
	private AudioStreamPlayer3D _hit;

	private readonly RandomNumberGenerator _rng = new();

	private float _roarTimer;
	private float _footstepTimer;
	private float _chaseTimer;

	private bool _wasInWater;
	private bool _wasCaught;
	private bool _wasFinalHit;

	public override void _Ready()
	{
		_rng.Randomize();

		_monster = GetParent() as MonsterAI;

		if (_monster == null)
		{
			GD.PushError(
                "MonsterAudioController must be attached to a child of MonsterAI."
			);

			SetProcess(false);
			return;
		}

		_idleRoar = GetNode<AudioStreamPlayer3D>("IdleRoarAudio");
		_chase = GetNode<AudioStreamPlayer3D>("ChaseAudio");
		_footsteps = GetNode<AudioStreamPlayer3D>("FootstepAudio");
		_hit = GetNode<AudioStreamPlayer3D>("HitAudio");

		ConfigureAudio();

		_roarTimer = GetNextRoarTime();

		_wasInWater = _monster.PlayerIsInWater;
		_wasCaught = false;
		_wasFinalHit = false;

		_idleRoar.Stop();
		_chase.Stop();
		_footsteps.Stop();
		_hit.Stop();
	}

	private void ConfigureAudio()
	{
		_idleRoar.MaxDistance = RoarMaxDistance;
		_chase.MaxDistance = ChaseMaxDistance;
		_footsteps.MaxDistance = FootstepMaxDistance;
		_hit.MaxDistance = HitMaxDistance;
	}

	public override void _Process(double delta)
	{
		if (_monster == null || !GodotObject.IsInstanceValid(_monster))
			return;

		float dt = (float)delta;

		bool inWater = _monster.PlayerIsInWater;
		bool caught = _monster.IsCaught;
		bool finalHit = _monster.IsPlayingFinalHit;

		// Stop ordinary audio when the player is caught.
		if (caught && !_wasCaught)
			StopOtherSounds();

		// Play hit.mp3 when the final Hit animation begins.
		if (finalHit && !_wasFinalHit)
		{
			_hit.Stop();
			_hit.Play();
		}

		_wasCaught = caught;
		_wasFinalHit = finalHit;

		if (caught)
			return;

		// Play chase.mp3 when the player enters the water.
		if (inWater && !_wasInWater)
		{
			_chase.Stop();
			_chase.Play();

			_chaseTimer = ChaseDuration;
		}

		_wasInWater = inWater;

		// Stop chase sound after five seconds.
		if (_chaseTimer > 0.0f)
		{
			_chaseTimer -= dt;

			if (_chaseTimer <= 0.0f)
			{
				_chaseTimer = 0.0f;
				_chase.Stop();
			}
		}

		// Idle roar only when the player is not in water.
		if (!inWater)
			UpdateIdleRoar(dt);
		else
			_idleRoar.Stop();

		UpdateFootsteps(dt);
	}

	private void UpdateIdleRoar(float delta)
	{
		_roarTimer -= delta;

		if (_roarTimer > 0.0f)
			return;

		if (!_idleRoar.Playing)
			_idleRoar.Play();

		_roarTimer = GetNextRoarTime();
	}

	private void UpdateFootsteps(float delta)
	{
		float distance = _monster.PlayerDistance;

		bool nearby = distance <= FootstepRadius;
		bool moving = _monster.IsMoving &&
					  _monster.Velocity.Length() > MovementThreshold;

		if (!nearby || !moving)
		{
			_footsteps.Stop();
			_footstepTimer = 0.0f;
			return;
		}

		_footstepTimer -= delta;

		if (_footstepTimer <= 0.0f)
		{
			// Play a new footstep only if the previous one has finished.
			if (!_footsteps.Playing)
				_footsteps.Play();

			_footstepTimer = FootstepInterval;
		}
	}

	private float GetNextRoarTime()
	{
		return _rng.RandfRange(
			RoarIntervalMin,
			RoarIntervalMax
		);
	}

	private void StopOtherSounds()
	{
		_idleRoar.Stop();
		_chase.Stop();
		_footsteps.Stop();
	}

	public override void _ExitTree()
	{
		if (_idleRoar != null && GodotObject.IsInstanceValid(_idleRoar))
			_idleRoar.Stop();

		if (_chase != null && GodotObject.IsInstanceValid(_chase))
			_chase.Stop();

		if (_footsteps != null && GodotObject.IsInstanceValid(_footsteps))
			_footsteps.Stop();

		if (_hit != null && GodotObject.IsInstanceValid(_hit))
			_hit.Stop();
	}
}
