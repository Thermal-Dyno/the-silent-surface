using Godot;
using System;
using System.Collections.Generic;

public partial class MonsterAI : CharacterBody3D
{
	[Signal]
	public delegate void PlayerCaughtEventHandler();

	// =========================================================
	// PLAYER
	// =========================================================

	[ExportGroup("Player")]
	[Export] public NodePath PlayerPath { get; set; } = new NodePath("../Player");

	// =========================================================
	// FORMATION
	// =========================================================

	[ExportGroup("Formation")]
	[Export] public float FormationRadius { get; set; } = 15.0f;
	[Export] public float FormationAngleDegrees { get; set; } = -1.0f;

	// =========================================================
	// MODEL ORIENTATION
	// =========================================================

	[ExportGroup("Model Orientation")]
	[Export] public float ModelYawCorrectionDegrees { get; set; } = 180.0f;

	// =========================================================
	// WATER POSITION
	// =========================================================

	[ExportGroup("Water Position")]
	[Export] public float WaterSurfaceY { get; set; } = 0.0f;
	[Export] public float FeetSubmergeDepth { get; set; } = 0.35f;

	// =========================================================
	// PATROL
	// =========================================================

	[ExportGroup("Patrol")]
	[Export] public float PatrolMinimumRadius { get; set; } = 12.0f;
	[Export] public float PatrolMaximumRadius { get; set; } = 18.0f;
	[Export] public float PatrolSpeed { get; set; } = 3.5f;
	[Export] public float PatrolAcceleration { get; set; } = 12.0f;
	[Export] public float OrbitSpeed { get; set; } = 0.30f;

	// =========================================================
	// RANDOM MOVEMENT
	// =========================================================

	[ExportGroup("Random Movement")]
	[Export] public float RandomMovementIntervalMin { get; set; } = 2.5f;
	[Export] public float RandomMovementIntervalMax { get; set; } = 5.0f;
	[Export] public float PatrolRadiusVariation { get; set; } = 2.0f;
	[Export] public float RandomSpeedVariation { get; set; } = 1.0f;

	// =========================================================
	// MONSTER SEPARATION
	// =========================================================

	[ExportGroup("Monster Separation")]
	[Export] public float MinimumMonsterDistance { get; set; } = 2.0f;
	[Export] public float SeparationStrength { get; set; } = 2.5f;
	[Export] public float SeparationRadius { get; set; } = 3.0f;

	// =========================================================
	// WATER HUNTING
	// =========================================================

	[ExportGroup("Water Hunting")]
	[Export] public float ChaseSpeed { get; set; } = 10.0f;
	[Export] public float ChaseAcceleration { get; set; } = 20.0f;
	[Export] public float AttackDistance { get; set; } = 1.15f;
	[Export] public float ApproachRingRadius { get; set; } = 3.0f;
	[Export] public float AttackCooldown { get; set; } = 2.0f;

	// =========================================================
	// DETECTION
	// =========================================================

	[ExportGroup("Detection")]
	[Export] public float PlayerFeetOffset { get; set; } = 0.875f;
	[Export] public float WaterDetectionHeight { get; set; } = 0.4f;
	[Export] public float MonsterHeadHeight { get; set; } = 1.65f;
	[Export] public float GroundRayLength { get; set; } = 6.0f;
	[Export] public string SafeSurfaceGroup { get; set; } = "safe_surface";

	// =========================================================
	// ANIMATIONS
	// =========================================================

	[ExportGroup("Animations")]
	[Export] public string WalkAnimation { get; set; } =
		"zoonamaly_monster8_Monster8_skeleton|walk";

	[Export] public string IdleAnimation { get; set; } =
		"zoonamaly_monster8_Monster8_skeleton|Idle";

	[Export] public string JumpscareAnimation { get; set; } =
		"zoonamaly_monster8_Monster8_skeleton|Jumpscare";

	[Export] public string HitAnimation { get; set; } =
		"zoonamaly_monster8_Monster8_skeleton|Hit";

	[Export] public float PatrolAnimationSpeed { get; set; } = 1.0f;
	[Export] public float ChaseAnimationSpeed { get; set; } = 2.0f;
	[Export] public float JumpscareAnimationSpeed { get; set; } = 1.0f;
	[Export] public float HitAnimationSpeed { get; set; } = 1.0f;

	// =========================================================
	// RANDOM JUMPSCARE
	// =========================================================

	[ExportGroup("Random Jumpscare")]
	[Export] public bool EnableRandomJumpscares { get; set; } = true;
	[Export] public float JumpscareChance { get; set; } = 0.15f;
	[Export] public float JumpscareIntervalMin { get; set; } = 8.0f;
	[Export] public float JumpscareIntervalMax { get; set; } = 16.0f;
	[Export] public float JumpscareMaximumDistance { get; set; } = 12.0f;
	[Export] public float PlayerLookDotThreshold { get; set; } = 0.65f;

	// =========================================================
	// RANDOM BEHAVIOUR
	// =========================================================

	[ExportGroup("Random Behaviour")]
	[Export] public float RandomIdleChance { get; set; } = 0.25f;
	[Export] public float RandomIdleDurationMin { get; set; } = 0.7f;
	[Export] public float RandomIdleDurationMax { get; set; } = 1.5f;
	[Export] public float RandomIdleIntervalMin { get; set; } = 4.0f;
	[Export] public float RandomIdleIntervalMax { get; set; } = 8.0f;

	// =========================================================
	// DEATH SEQUENCE
	// =========================================================

	[ExportGroup("Death Sequence")]
	[Export] public float DeathAnimationFallbackDuration { get; set; } = 0.8f;
	[Export] public float DeathGameOverDelay { get; set; } = 0.5f;

	// =========================================================
	// STATIC MONSTER STATE
	// =========================================================

	private static readonly List<MonsterAI> Monsters = new();

	private static MonsterAI ActiveAttacker;
	private static MonsterAI DeathSequenceOwner;
	private static MonsterAI ActiveJumpscare;

	// =========================================================
	// INTERNAL STATE
	// =========================================================

	private readonly HashSet<ulong> _ignoredPlatformIds = new();
	private readonly HashSet<ulong> _ignoredMonsterIds = new();
	private readonly RandomNumberGenerator _rng = new();

	private Node3D _player;
	private Node3D _playerHead;
	private Node3D _visualModel;
	private AnimationPlayer _animationPlayer;

	private float _randomMovementTimer;
	private float _randomRadius;
	private float _randomSpeed;
	private float _idleTimer;
	private float _nextIdleCheck;
	private float _nextJumpscareCheck;
	private float _jumpscareTimer;
	private float _attackTimer;

	private bool _playingAmbientIdle;
	private bool _isJumpscaring;
	private bool _isAttacking;

	private string _currentAnimation = "";

	// =========================================================
	// READY
	// =========================================================

	public override void _Ready()
	{
		_rng.Randomize();

		if (!Monsters.Contains(this))
			Monsters.Add(this);

		FindPlayer();

		_visualModel = FindVisualModel(this);
		_animationPlayer = FindAnimationPlayer(this);

		ApplyModelOrientation();

		RandomizeMovement();
		ResetIdleTimer();
		ResetJumpscareTimer();

		IgnoreSafePlatformCollisions();
		IgnoreOtherMonsterCollisions();

		if (_player == null)
			GD.PushWarning($"{Name}: Player not found. Check PlayerPath.");

		if (_animationPlayer == null)
		{
			GD.PushWarning($"{Name}: AnimationPlayer not found.");
		}
		else
		{
			GD.Print($"{Name}: Available animations:");

			foreach (string animationName in _animationPlayer.GetAnimationList())
				GD.Print(" - ", animationName);
		}
	}

	// =========================================================
	// FIND PLAYER
	// =========================================================

	private void FindPlayer()
	{
		if (!PlayerPath.IsEmpty)
			_player = GetNodeOrNull<Node3D>(PlayerPath);

		if (_player == null)
		{
			var players = GetTree().GetNodesInGroup("player");

			if (players.Count > 0)
				_player = players[0] as Node3D;
		}

		if (_player != null)
		{
			_playerHead = _player.GetNodeOrNull<Node3D>("Head");

			if (_playerHead == null)
				GD.PushWarning("Player Head node not found. Jumpscare view detection needs it.");
		}
	}

	// =========================================================
	// MODEL ORIENTATION
	// =========================================================

	private void ApplyModelOrientation()
	{
		if (_visualModel == null)
			return;

		Vector3 rotation = _visualModel.RotationDegrees;
		rotation.Y += ModelYawCorrectionDegrees;
		_visualModel.RotationDegrees = rotation;
	}

	private Node3D FindVisualModel(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child.Name == "Sketchfab_Scene" && child is Node3D visual)
				return visual;

			Node3D found = FindVisualModel(child);

			if (found != null)
				return found;
		}

		return null;
	}

	// =========================================================
	// PHYSICS PROCESS
	// =========================================================

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			FindPlayer();

			if (_player == null)
				return;
		}

		if (DeathSequenceOwner != null)
		{
			if (!GodotObject.IsInstanceValid(DeathSequenceOwner))
			{
				DeathSequenceOwner = null;
			}
			else
			{
				Velocity = Vector3.Zero;
				MoveAndSlide();
				return;
			}
		}

		_attackTimer = Mathf.Max(0.0f, _attackTimer - dt);

		if (_isJumpscaring)
		{
			_jumpscareTimer -= dt;

			Velocity = Vector3.Zero;
			MoveAndSlide();

			if (_jumpscareTimer <= 0.0f)
			{
				_isJumpscaring = false;

				if (ActiveJumpscare == this)
					ActiveJumpscare = null;

				PlayAnimation(IdleAnimation, 1.0f);
			}

			return;
		}

		Vector3 position = GlobalPosition;
		position.Y = WaterSurfaceY - FeetSubmergeDepth;
		GlobalPosition = position;

		IgnoreSafePlatformCollisions();
		IgnoreOtherMonsterCollisions();

		if (IsPlayerInWater())
		{
			HuntPlayer(dt);
		}
		else
		{
			if (ActiveAttacker != null &&
				GodotObject.IsInstanceValid(ActiveAttacker))
			{
				ActiveAttacker = null;
			}

			PatrolAroundPlayer(dt);
		}

		Velocity = new Vector3(Velocity.X, 0.0f, Velocity.Z);
		MoveAndSlide();
	}

	// =========================================================
	// IGNORE SAFE PLATFORM COLLISIONS
	// =========================================================

	private void IgnoreSafePlatformCollisions()
	{
		foreach (Node node in GetTree().GetNodesInGroup(SafeSurfaceGroup))
		{
			if (node is not StaticBody3D platform)
				continue;

			if (!GodotObject.IsInstanceValid(platform))
				continue;

			ulong id = platform.GetInstanceId();

			if (_ignoredPlatformIds.Contains(id))
				continue;

			AddCollisionExceptionWith(platform);
			_ignoredPlatformIds.Add(id);
		}
	}

	// =========================================================
	// IGNORE OTHER MONSTER COLLISIONS
	// =========================================================

	private void IgnoreOtherMonsterCollisions()
	{
		foreach (MonsterAI other in Monsters)
		{
			if (other == null ||
				other == this ||
				!GodotObject.IsInstanceValid(other) ||
				!other.IsInsideTree())
			{
				continue;
			}

			ulong id = other.GetInstanceId();

			if (!_ignoredMonsterIds.Contains(id))
			{
				AddCollisionExceptionWith(other);
				_ignoredMonsterIds.Add(id);
			}

			other.AddCollisionExceptionWith(this);
			other._ignoredMonsterIds.Add(GetInstanceId());
		}
	}

	// =========================================================
	// FORMATION SLOT
	// =========================================================

	private float GetFormationSlotAngle()
	{
		List<MonsterAI> activeMonsters = new();

		foreach (MonsterAI monster in Monsters)
		{
			if (monster != null &&
				GodotObject.IsInstanceValid(monster) &&
				monster.IsInsideTree())
			{
				activeMonsters.Add(monster);
			}
		}

		activeMonsters.Sort(
			(a, b) => a.GetInstanceId().CompareTo(b.GetInstanceId())
		);

		int index = activeMonsters.IndexOf(this);
		int count = activeMonsters.Count;

		if (index < 0 || count == 0)
			return 0.0f;

		float baseAngle = FormationAngleDegrees >= 0.0f
			? Mathf.DegToRad(FormationAngleDegrees)
			: 0.0f;

		return baseAngle + index * Mathf.Tau / count;
	}

	// =========================================================
	// RANDOMIZE MOVEMENT
	// =========================================================

	private void RandomizeMovement()
	{
		_randomMovementTimer = _rng.RandfRange(
			RandomMovementIntervalMin,
			RandomMovementIntervalMax
		);

		float minRadius = Mathf.Max(
			1.0f,
			PatrolMinimumRadius - PatrolRadiusVariation
		);

		float maxRadius = Mathf.Max(
			minRadius,
			PatrolMaximumRadius + PatrolRadiusVariation
		);

		_randomRadius = _rng.RandfRange(minRadius, maxRadius);

		_randomSpeed = _rng.RandfRange(
			Mathf.Max(0.5f, PatrolSpeed - RandomSpeedVariation),
			PatrolSpeed + RandomSpeedVariation
		);
	}

	// =========================================================
	// MONSTER SEPARATION
	// =========================================================

	private Vector3 GetSeparationDirection()
	{
		Vector3 separation = Vector3.Zero;

		foreach (MonsterAI other in Monsters)
		{
			if (other == null ||
				other == this ||
				!GodotObject.IsInstanceValid(other) ||
				!other.IsInsideTree())
			{
				continue;
			}

			Vector3 difference = GlobalPosition - other.GlobalPosition;
			difference.Y = 0.0f;

			float distance = difference.Length();

			if (distance < 0.001f)
			{
				float angle = (float)(GetInstanceId() % 360) *
							  Mathf.Pi / 180.0f;

				difference = new Vector3(
					Mathf.Cos(angle),
					0.0f,
					Mathf.Sin(angle)
				);

				distance = 0.1f;
			}

			if (distance >= SeparationRadius)
				continue;

			float strength = 1.0f -
				Mathf.Clamp(distance / SeparationRadius, 0.0f, 1.0f);

			separation += difference.Normalized() * strength;
		}

		return separation.LengthSquared() > 0.001f
			? separation.Normalized()
			: Vector3.Zero;
	}

	// =========================================================
	// DETECT WHETHER PLAYER IS IN WATER
	// =========================================================

	private bool IsPlayerInWater()
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player))
			return false;

		Vector3 rayStart = _player.GlobalPosition + Vector3.Up * 0.5f;
		Vector3 rayEnd = rayStart - Vector3.Up * GroundRayLength;

		var query = PhysicsRayQueryParameters3D.Create(rayStart, rayEnd);

		if (_player is CollisionObject3D playerCollision)
		{
			query.Exclude = new Godot.Collections.Array<Rid>
			{
				playerCollision.GetRid()
			};
		}

		var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);

		if (hit.Count > 0 &&
			hit["collider"].AsGodotObject() is Node hitNode)
		{
			Node current = hitNode;

			while (current != null)
			{
				if (current.IsInGroup(SafeSurfaceGroup))
					return false;

				current = current.GetParent();
			}
		}

		float feetY = _player.GlobalPosition.Y - PlayerFeetOffset;

		return feetY <= WaterSurfaceY + WaterDetectionHeight;
	}

	// =========================================================
	// PATROL AROUND PLAYER
	// =========================================================

	private void PatrolAroundPlayer(float delta)
	{
		_randomMovementTimer -= delta;

		if (_randomMovementTimer <= 0.0f)
			RandomizeMovement();

		float phase = (float)Time.GetTicksMsec() / 1000.0f * OrbitSpeed;
		float targetAngle = GetFormationSlotAngle() + phase;
		Vector3 target = GetOrbitPosition(targetAngle, _randomRadius);

		if (TryRandomJumpscare())
			return;

		UpdateRandomIdle(delta);

		MoveTowards(
			target,
			_randomSpeed,
			PatrolAcceleration,
			false,
			delta
		);
	}

	// =========================================================
	// PLAYER LOOK DETECTION
	// =========================================================

	private bool IsPlayerLookingAtMonster()
	{
		if (_playerHead == null ||
			!GodotObject.IsInstanceValid(_playerHead))
		{
			return false;
		}

		Vector3 toMonster = GlobalPosition - _playerHead.GlobalPosition;

		if (toMonster.LengthSquared() < 0.001f)
			return true;

		toMonster = toMonster.Normalized();

		Vector3 playerForward =
			-_playerHead.GlobalTransform.Basis.Z.Normalized();

		float dot = playerForward.Dot(toMonster);

		return dot >= PlayerLookDotThreshold;
	}

	// =========================================================
	// RANDOM JUMPSCARE
	// =========================================================

	private bool TryRandomJumpscare()
	{
		if (!EnableRandomJumpscares ||
			_isAttacking ||
			_isJumpscaring ||
			_playingAmbientIdle ||
			DeathSequenceOwner != null ||
			ActiveJumpscare != null)
		{
			return false;
		}

		_nextJumpscareCheck -= (float)GetPhysicsProcessDeltaTime();

		if (_nextJumpscareCheck > 0.0f)
			return false;

		ResetJumpscareTimer();

		float distance = HorizontalDistance(
			GlobalPosition,
			_player.GlobalPosition
		);

		if (distance > JumpscareMaximumDistance)
			return false;

		if (IsPlayerLookingAtMonster())
			return false;

		if (_rng.Randf() > JumpscareChance)
			return false;

		string animationName = FindAnimationName(JumpscareAnimation);

		if (string.IsNullOrEmpty(animationName))
			return false;

		ActiveJumpscare = this;
		_isJumpscaring = true;

		Velocity = Vector3.Zero;
		FaceTarget(_player.GlobalPosition);

		Animation animation =
			_animationPlayer.GetAnimation(animationName);

		animation.LoopMode = Animation.LoopModeEnum.None;

		_currentAnimation = animationName;
		_animationPlayer.SpeedScale = JumpscareAnimationSpeed;
		_animationPlayer.Play(animationName);

		_jumpscareTimer = (float)Math.Max(
			animation.Length / Math.Max(JumpscareAnimationSpeed, 0.01f),
			0.1
		);

		GD.Print($"{Name}: Random jumpscare!");

		return true;
	}

	private void ResetJumpscareTimer()
	{
		_nextJumpscareCheck = _rng.RandfRange(
			JumpscareIntervalMin,
			JumpscareIntervalMax
		);
	}

	// =========================================================
	// HUNT PLAYER
	// =========================================================

	private void HuntPlayer(float delta)
	{
		MonsterAI closest = GetClosestMonster();

		if (ActiveAttacker == null ||
			!GodotObject.IsInstanceValid(ActiveAttacker) ||
			!Monsters.Contains(ActiveAttacker))
		{
			ActiveAttacker = closest;
		}

		if (ActiveAttacker == null)
			return;

		if (ActiveAttacker == this)
		{
			float headDistance = GetHeadToHeadDistance();

			if (headDistance > AttackDistance)
			{
				MoveTowards(
					_player.GlobalPosition,
					ChaseSpeed,
					ChaseAcceleration,
					true,
					delta
				);
			}
			else
			{
				StopHorizontalMovement(delta);
				FaceTarget(GetPlayerHeadPosition());
				TryAttack();
			}
		}
		else
		{
			float phase = (float)Time.GetTicksMsec() / 1000.0f * OrbitSpeed;
			float targetAngle = GetFormationSlotAngle() + phase;

			Vector3 target = GetOrbitPosition(
				targetAngle,
				ApproachRingRadius
			);

			MoveTowards(
				target,
				_randomSpeed,
				PatrolAcceleration,
				false,
				delta
			);
		}
	}

	// =========================================================
	// HEAD-TO-HEAD CATCH DETECTION
	// =========================================================

	private Vector3 GetPlayerHeadPosition()
	{
		if (_playerHead != null &&
			GodotObject.IsInstanceValid(_playerHead))
		{
			return _playerHead.GlobalPosition;
		}

		return _player.GlobalPosition + Vector3.Up * PlayerFeetOffset;
	}

	private Vector3 GetMonsterHeadPosition()
	{
		return GlobalPosition + Vector3.Up * MonsterHeadHeight;
	}

	private float GetHeadToHeadDistance()
	{
		return GetMonsterHeadPosition().DistanceTo(
			GetPlayerHeadPosition()
		);
	}

	// =========================================================
	// FIND CLOSEST MONSTER
	// =========================================================

	private MonsterAI GetClosestMonster()
	{
		MonsterAI closest = null;
		float closestDistance = float.MaxValue;

		foreach (MonsterAI monster in Monsters)
		{
			if (monster == null ||
				!GodotObject.IsInstanceValid(monster) ||
				!monster.IsInsideTree())
			{
				continue;
			}

			float distance = HorizontalDistance(
				monster.GlobalPosition,
				_player.GlobalPosition
			);

			if (distance < closestDistance)
			{
				closestDistance = distance;
				closest = monster;
			}
		}

		return closest;
	}

	// =========================================================
	// ATTACK PLAYER
	// =========================================================

	private void TryAttack()
	{
		if (_attackTimer > 0.0f ||
			_isAttacking ||
			DeathSequenceOwner != null)
		{
			return;
		}

		DeathSequenceOwner = this;
		_isAttacking = true;

		Velocity = Vector3.Zero;

		FaceTarget(_player.GlobalPosition);

		EmitSignal(SignalName.PlayerCaught);

		RunDeathSequence();
	}

	// =========================================================
	// DEATH SEQUENCE
	// =========================================================

	private async void RunDeathSequence()
	{
		if (_player is PlayerController playerController)
		{
			playerController.BeginDeathSequence(this);

			await ToSignal(
				playerController,
				PlayerController.SignalName.DeathLookCompleted
			);
		}
		else
		{
			GD.PushWarning("PlayerController not found. Skipping camera turn.");

			await ToSignal(
				GetTree().CreateTimer(0.8, true),
				SceneTreeTimer.SignalName.Timeout
			);
		}

		if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
			return;

		string hitName = FindAnimationName(HitAnimation);
		double hitDuration = DeathAnimationFallbackDuration;

		if (!string.IsNullOrEmpty(hitName))
		{
			Animation animation = _animationPlayer.GetAnimation(hitName);
			animation.LoopMode = Animation.LoopModeEnum.None;

			_currentAnimation = hitName;
			_animationPlayer.SpeedScale = HitAnimationSpeed;
			_animationPlayer.Play(hitName);

			hitDuration = Math.Max(
				animation.Length / Math.Max(HitAnimationSpeed, 0.01f),
				0.1
			);

			GD.Print($"{Name}: Playing final Hit animation: {hitName}");
		}
		else
		{
			GD.PushWarning(
				$"{Name}: Hit animation not found. Check HitAnimation."
			);
		}

		await ToSignal(
			GetTree().CreateTimer(hitDuration, true),
			SceneTreeTimer.SignalName.Timeout
		);

		if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
			return;

		if (DeathGameOverDelay > 0.0f)
		{
			await ToSignal(
				GetTree().CreateTimer(DeathGameOverDelay, true),
				SceneTreeTimer.SignalName.Timeout
			);
		}

		if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
			return;

		GD.Print("Death sequence complete. Showing Game Over.");

		GetTree().CallGroup("game_over_ui", "ShowGameOver");
	}

	// =========================================================
	// MOVEMENT
	// =========================================================

	private void MoveTowards(
		Vector3 target,
		float speed,
		float acceleration,
		bool sprinting,
		float delta)
	{
		if (_isAttacking || _isJumpscaring || _playingAmbientIdle)
		{
			StopHorizontalMovement(delta);
			return;
		}

		Vector3 direction = target - GlobalPosition;
		direction.Y = 0.0f;

		if (direction.LengthSquared() < 0.01f)
		{
			StopHorizontalMovement(delta);
			return;
		}

		direction = direction.Normalized();

		Vector3 separation = GetSeparationDirection();

		direction = (
			direction +
			separation * SeparationStrength / Mathf.Max(speed, 1.0f)
		).Normalized();

		Vector3 desiredVelocity = direction * speed;

		Velocity = new Vector3(
			Mathf.MoveToward(
				Velocity.X,
				desiredVelocity.X,
				acceleration * delta
			),
			0.0f,
			Mathf.MoveToward(
				Velocity.Z,
				desiredVelocity.Z,
				acceleration * delta
			)
		);

		FaceTarget(GlobalPosition + direction);

		if (sprinting)
			PlayAnimation(WalkAnimation, ChaseAnimationSpeed);
		else
			PlayAnimation(WalkAnimation, PatrolAnimationSpeed);
	}

	// =========================================================
	// STOP MOVEMENT
	// =========================================================

	private void StopHorizontalMovement(float delta)
	{
		Velocity = new Vector3(
			Mathf.MoveToward(Velocity.X, 0.0f, PatrolAcceleration * delta),
			0.0f,
			Mathf.MoveToward(Velocity.Z, 0.0f, PatrolAcceleration * delta)
		);
	}

	// =========================================================
	// FACE TARGET
	// =========================================================

	private void FaceTarget(Vector3 target)
	{
		Vector3 flatTarget = new Vector3(
			target.X,
			GlobalPosition.Y,
			target.Z
		);

		if (GlobalPosition.DistanceSquaredTo(flatTarget) > 0.01f)
			LookAt(flatTarget, Vector3.Up);
	}

	// =========================================================
	// ORBIT POSITION
	// =========================================================

	private Vector3 GetOrbitPosition(float angle, float radius)
	{
		Vector3 center = _player.GlobalPosition;

		return new Vector3(
			center.X + Mathf.Cos(angle) * radius,
			WaterSurfaceY - FeetSubmergeDepth,
			center.Z + Mathf.Sin(angle) * radius
		);
	}

	// =========================================================
	// HORIZONTAL DISTANCE
	// =========================================================

	private static float HorizontalDistance(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X;
		float dz = a.Z - b.Z;

		return Mathf.Sqrt(dx * dx + dz * dz);
	}

	// =========================================================
	// RANDOM IDLE
	// =========================================================

	private void ResetIdleTimer()
	{
		_nextIdleCheck = _rng.RandfRange(
			RandomIdleIntervalMin,
			RandomIdleIntervalMax
		);
	}

	private void UpdateRandomIdle(float delta)
	{
		if (_playingAmbientIdle)
		{
			_idleTimer -= delta;

			if (_idleTimer <= 0.0f)
			{
				_playingAmbientIdle = false;
				PlayAnimation(WalkAnimation, PatrolAnimationSpeed);
			}

			return;
		}

		_nextIdleCheck -= delta;

		if (_nextIdleCheck <= 0.0f)
		{
			ResetIdleTimer();

			if (_rng.Randf() <= RandomIdleChance)
			{
				_playingAmbientIdle = true;

				_idleTimer = _rng.RandfRange(
					RandomIdleDurationMin,
					RandomIdleDurationMax
				);

				StopHorizontalMovement(delta);
				PlayAnimation(IdleAnimation, 1.0f);
			}
		}
	}

	// =========================================================
	// PLAY ANIMATION
	// =========================================================

	private void PlayAnimation(string requestedName, float speed)
	{
		if (_animationPlayer == null ||
			string.IsNullOrWhiteSpace(requestedName))
		{
			return;
		}

		string animationName = FindAnimationName(requestedName);

		if (string.IsNullOrEmpty(animationName))
			return;

		Animation animation = _animationPlayer.GetAnimation(animationName);
		string lowerName = animationName.ToLowerInvariant();

		if (lowerName.Contains("walk") ||
			lowerName.Contains("idle"))
		{
			animation.LoopMode = Animation.LoopModeEnum.Linear;
		}

		_animationPlayer.SpeedScale = speed;

		if (_currentAnimation == animationName &&
			_animationPlayer.IsPlaying())
		{
			return;
		}

		_currentAnimation = animationName;
		_animationPlayer.Play(animationName);
	}

	// =========================================================
	// FIND ANIMATION NAME
	// =========================================================

	private string FindAnimationName(string requestedName)
	{
		if (_animationPlayer == null ||
			string.IsNullOrWhiteSpace(requestedName))
		{
			return "";
		}

		string[] names = _animationPlayer.GetAnimationList();

		foreach (string name in names)
		{
			if (string.Equals(
				name,
				requestedName,
				StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}

		foreach (string name in names)
		{
			if (name.Contains(
				requestedName,
				StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}

		return "";
	}

	// =========================================================
	// FIND ANIMATION PLAYER
	// =========================================================

	private AnimationPlayer FindAnimationPlayer(Node node)
	{
		if (node is AnimationPlayer player)
			return player;

		foreach (Node child in node.GetChildren())
		{
			AnimationPlayer found = FindAnimationPlayer(child);

			if (found != null)
				return found;
		}

		return null;
	}

	// =========================================================
	// CLEANUP
	// =========================================================

	public override void _ExitTree()
	{
		Monsters.Remove(this);

		if (ActiveAttacker == this)
			ActiveAttacker = null;

		if (DeathSequenceOwner == this)
			DeathSequenceOwner = null;

		if (ActiveJumpscare == this)
			ActiveJumpscare = null;

		_ignoredPlatformIds.Clear();
		_ignoredMonsterIds.Clear();
	}
}
