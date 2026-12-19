
using Godot;

/// <summary>
/// First-person player controller for THE SILENT SURFACE.
/// Includes WASD movement, sprint stamina, jumping, mouse look,
/// continuous movement audio, exhaustion breathing,
/// and cinematic positioning when caught by a monster.
/// </summary>
[GlobalClass]
public partial class PlayerController : CharacterBody3D
{
	[Signal]
	public delegate void DeathLookCompletedEventHandler();

	// =========================================================
	// MOVEMENT
	// =========================================================

	[ExportGroup("Movement")]
	[Export] public float WalkSpeed { get; set; } = 3.0f;
	[Export] public float SprintSpeed { get; set; } = 6.0f;
	[Export] public float Acceleration { get; set; } = 12.0f;
	[Export] public float Deceleration { get; set; } = 16.0f;
	[Export] public float Gravity { get; set; } = 9.8f;
	[Export] public float JumpVelocity { get; set; } = 5.5f;
	[Export] public float MouseSensitivity { get; set; } = 0.0025f;
	[Export] public float EyeHeight { get; set; } = 1.6f;

	// =========================================================
	// SPRINT STAMINA
	// =========================================================

	[ExportGroup("Sprint")]
	[Export] public float MaxStamina { get; set; } = 3.0f;
	[Export] public float StaminaDrain { get; set; } = 1.0f;
	[Export] public float StaminaRegenDelay { get; set; } = 0.25f;
	[Export] public float StaminaRegenRate { get; set; } = 2.0f;

	// =========================================================
	// DEATH CINEMATIC CAMERA AND POSITION
	// =========================================================

	[ExportGroup("Death Camera")]

	[Export] public float DeathPositionDistance { get; set; } = 3.0f;
	[Export] public float DeathPositionHeightOffset { get; set; } = 0.0f;
	[Export] public float DeathLookDuration { get; set; } = 1.2f;

	[Export] public float CameraBackwardOffset { get; set; } = 3.0f;
	[Export] public float CameraBackwardMoveDuration { get; set; } = 0.3f;

	[Export] public float MonsterLookTargetHeight { get; set; } = 2.75f;

	[Export] public float DeathCameraUpwardAngle { get; set; } = 30.0f;

	// =========================================================
	// AUDIO SETTINGS
	// =========================================================

	[ExportGroup("Player Audio")]

	[Export] public float FootstepMinimumSpeed { get; set; } = 0.2f;

	[Export] public float BreathingVolumeAtExhaustion { get; set; } = 0.0f;

	[Export] public float BreathingVolumeAtRecovery { get; set; } = -30.0f;

	// =========================================================
	// PUBLIC STATE
	// =========================================================

	public float Stamina { get; private set; }

	public bool IsSprinting { get; private set; }

	public bool PlayerIsOnFloor => IsOnFloor();

	// =========================================================
	// INTERNAL STATE
	// =========================================================

	private Node3D _head;
	private Camera3D _camera;

	private AudioStreamPlayer _footstepAudio;
	private AudioStreamPlayer _breathingAudio;

	private float _pitch;
	private float _regenTimer;

	private bool _inputEnabled = true;
	private bool _deathSequenceStarted = false;

	// =========================================================
	// READY
	// =========================================================

	public override void _Ready()
	{
		Stamina = MaxStamina;

		AddToGroup("player");

		_head = GetNodeOrNull<Node3D>("Head");
		_camera = GetNodeOrNull<Camera3D>("Head/Camera3D");

		if (_camera != null)
		{
			_camera.MakeCurrent();
		}
		else
		{
			GD.PushError(
                "PlayerController: Camera3D not found at Head/Camera3D!"
			);
		}

		if (_head != null)
		{
			_head.Position = new Vector3(0, EyeHeight, 0);
			_pitch = _head.Rotation.X;
		}
		else
		{
			GD.PushWarning(
                "PlayerController: Head node not found. Check the Player hierarchy."
			);
		}

		// Find footstep audio.
		_footstepAudio = GetNodeOrNull<AudioStreamPlayer>(
            "PlayerAudio/FootstepAudio"
		);

		if (_footstepAudio == null)
		{
			GD.PushWarning(
                "PlayerController: FootstepAudio node not found."
			);
		}

		// Find breathing audio.
		_breathingAudio = GetNodeOrNull<AudioStreamPlayer>(
            "PlayerAudio/BreathingAudio"
		);

		if (_breathingAudio == null)
		{
			GD.PushWarning(
                "PlayerController: BreathingAudio node not found."
			);
		}

		// Ensure audio does not autoplay.
		StopFootsteps();
		StopBreathingAudio();

		EnsurePauseMenu();

		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void EnsurePauseMenu()
	{
		if (PauseMenu.Instance != null && GodotObject.IsInstanceValid(PauseMenu.Instance))
			return;

		if (GetTree().GetFirstNodeInGroup("pause_menu") != null)
			return;

		PackedScene pauseScene = GD.Load<PackedScene>("res://scenes/PauseMenu.tscn");
		if (pauseScene != null)
		{
			PauseMenu pauseMenu = pauseScene.Instantiate<PauseMenu>();
			Node scene = GetTree().CurrentScene ?? GetTree().Root;
			scene.CallDeferred(Node.MethodName.AddChild, pauseMenu);
		}
		else
		{
			GD.PushError("PlayerController: Could not load PauseMenu scene at res://scenes/PauseMenu.tscn");
		}
	}

	// =========================================================
	// INPUT
	// =========================================================

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_inputEnabled)
			return;

		if (@event is InputEventMouseMotion motion)
		{
			if (Input.MouseMode != Input.MouseModeEnum.Captured)
				return;

			HandleMouseLook(motion.Relative);
			GetViewport().SetInputAsHandled();
		}
		else if (@event is InputEventMouseButton btn &&
				 btn.Pressed &&
				 Input.MouseMode != Input.MouseModeEnum.Captured)
		{
			if (GetTree().Paused || (GameOver.Instance != null && GameOver.Instance.IsGameOverActive))
				return;

			Input.MouseMode = Input.MouseModeEnum.Captured;
			GetViewport().SetInputAsHandled();
		}
		else if (@event is InputEventKey key &&
				 key.Pressed &&
				 !key.Echo &&
				 key.Keycode == Key.Escape)
		{
			if (GameOver.Instance != null && GameOver.Instance.IsGameOverActive)
				return;

			StopFootsteps();

			if (PauseMenu.Instance != null && GodotObject.IsInstanceValid(PauseMenu.Instance))
			{
				PauseMenu.Instance.TogglePause();
			}

			GetViewport().SetInputAsHandled();
		}
	}

	// =========================================================
	// PHYSICS
	// =========================================================

	public override void _PhysicsProcess(double delta)
	{
		if (!_inputEnabled)
		{
			Velocity = Vector3.Zero;

			StopFootsteps();
			StopBreathingAudio();

			return;
		}

		float dt = (float)delta;

		ApplyGravity(dt);
		HandleJump();
		HandleSprint(dt);

		// Update breathing based on current stamina.
		UpdateBreathingAudio();

		HandleMovement(dt);

		MoveAndSlide();

		// Update footsteps using actual movement and floor state.
		UpdateFootstepAudio();
	}

	// =========================================================
	// MOUSE LOOK
	// =========================================================

	private void HandleMouseLook(Vector2 relative)
	{
		RotateY(-relative.X * MouseSensitivity);

		_pitch = Mathf.Clamp(
			_pitch - relative.Y * MouseSensitivity,
			Mathf.DegToRad(-85.0f),
			Mathf.DegToRad(85.0f)
		);

		if (_head != null)
		{
			_head.Rotation = new Vector3(
				_pitch,
				0.0f,
				0.0f
			);
		}
	}

	// =========================================================
	// FOOTSTEP AUDIO
	// =========================================================

	private void UpdateFootstepAudio()
	{
		if (_footstepAudio == null)
			return;

		if (_footstepAudio.Stream == null)
			return;

		// Do not play footsteps while airborne.
		if (!IsOnFloor())
		{
			StopFootsteps();
			return;
		}

		// Calculate actual horizontal movement speed.
		Vector3 horizontalVelocity = new Vector3(
			Velocity.X,
			0.0f,
			Velocity.Z
		);

		bool isMoving =
			horizontalVelocity.Length() > FootstepMinimumSpeed;

		if (isMoving)
		{
			// Start the looping footstep sound.
			if (!_footstepAudio.Playing)
			{
				_footstepAudio.Play();
			}
		}
		else
		{
			// Stop immediately when movement stops.
			StopFootsteps();
		}
	}

	private void StopFootsteps()
	{
		if (_footstepAudio != null && _footstepAudio.Playing)
		{
			_footstepAudio.Stop();
		}
	}

	// =========================================================
	// BREATHING AUDIO
	// =========================================================

	private void UpdateBreathingAudio()
	{
		// Safely skip if no breathing audio is assigned.
		if (_breathingAudio == null ||
			_breathingAudio.Stream == null)
		{
			return;
		}

		// Start breathing only when stamina is exhausted.
		if (Stamina <= 0.01f)
		{
			if (!_breathingAudio.Playing)
			{
				_breathingAudio.VolumeDb =
					BreathingVolumeAtExhaustion;

				_breathingAudio.Play();
			}
		}

		// Fade breathing as stamina regenerates.
		if (_breathingAudio.Playing)
		{
			float recovery = MaxStamina > 0.0f
				? Stamina / MaxStamina
				: 1.0f;

			recovery = Mathf.Clamp(recovery, 0.0f, 1.0f);

			float exhaustion = 1.0f - recovery;

			_breathingAudio.VolumeDb = Mathf.Lerp(
				BreathingVolumeAtRecovery,
				BreathingVolumeAtExhaustion,
				exhaustion
			);

			// Stop breathing when stamina is completely restored.
			if (Stamina >= MaxStamina)
			{
				StopBreathingAudio();
			}
		}
	}

	private void StopBreathingAudio()
	{
		if (_breathingAudio != null &&
			_breathingAudio.Playing)
		{
			_breathingAudio.Stop();
		}
	}

	// =========================================================
	// DEATH CINEMATIC
	// =========================================================

	public async void BeginDeathSequence(MonsterAI monster)
	{
		if (_deathSequenceStarted)
			return;

		_deathSequenceStarted = true;
		_inputEnabled = false;

		// Stop all player audio immediately.
		StopFootsteps();
		StopBreathingAudio();

		Velocity = Vector3.Zero;
		IsSprinting = false;

		Input.MouseMode = Input.MouseModeEnum.Visible;

		if (monster == null ||
			!GodotObject.IsInstanceValid(monster) ||
			_camera == null)
		{
			GD.PushError(
                "Death cinematic: Monster or Camera3D is missing."
			);

			EmitSignal(SignalName.DeathLookCompleted);
			return;
		}

		_camera.MakeCurrent();

		// PHASE 1: Turn monster toward the player's current position.
		Vector3 playerPosition = GlobalPosition;

		Vector3 monsterLookPosition = new Vector3(
			playerPosition.X,
			monster.GlobalPosition.Y,
			playerPosition.Z
		);

		monster.LookAt(monsterLookPosition, Vector3.Up);

		// Monster's forward direction points from monster toward player.
		Vector3 monsterForward =
			-monster.GlobalTransform.Basis.Z.Normalized();

		monsterForward.Y = 0.0f;

		if (monsterForward.LengthSquared() < 0.001f)
		{
			monsterForward = -GlobalTransform.Basis.Z;
			monsterForward.Y = 0.0f;
		}

		monsterForward = monsterForward.Normalized();

		// PHASE 2: Place player in front of monster.
		Vector3 newPlayerPosition =
			monster.GlobalPosition +
			monsterForward * DeathPositionDistance;

		newPlayerPosition.Y =
			GlobalPosition.Y + DeathPositionHeightOffset;

		GlobalPosition = newPlayerPosition;
		Velocity = Vector3.Zero;

		GD.Print(
			$"Death cinematic: Player repositioned to {newPlayerPosition}"
		);

		// PHASE 3: Move camera away from monster's head.
		Vector3 monsterHeadPosition =
			monster.GlobalPosition +
			Vector3.Up * MonsterLookTargetHeight;

		Vector3 directionAwayFromHead =
			_camera.GlobalPosition - monsterHeadPosition;

		if (directionAwayFromHead.LengthSquared() < 0.001f)
		{
			directionAwayFromHead = monsterForward;
		}

		directionAwayFromHead =
			directionAwayFromHead.Normalized();

		Vector3 backwardCameraPosition =
			_camera.GlobalPosition +
			directionAwayFromHead * CameraBackwardOffset;

		Tween positionTween = CreateTween();

		positionTween.TweenProperty(
			_camera,
			"global_position",
			backwardCameraPosition,
			CameraBackwardMoveDuration
		)
		.SetTrans(Tween.TransitionType.Sine)
		.SetEase(Tween.EaseType.InOut);

		await ToSignal(positionTween, Tween.SignalName.Finished);

		if (!GodotObject.IsInstanceValid(this) ||
			!GodotObject.IsInstanceValid(monster) ||
			!GodotObject.IsInstanceValid(_camera))
		{
			EmitSignal(SignalName.DeathLookCompleted);
			return;
		}

		// PHASE 4: Calculate direction toward monster's head.
		monsterHeadPosition =
			monster.GlobalPosition +
			Vector3.Up * MonsterLookTargetHeight;

		Vector3 direction =
			monsterHeadPosition - _camera.GlobalPosition;

		if (direction.LengthSquared() < 0.001f)
		{
			EmitSignal(SignalName.DeathLookCompleted);
			return;
		}

		direction = direction.Normalized();

		// PHASE 5: Increase camera elevation.
		Vector3 horizontalDirection = new Vector3(
			direction.X,
			0.0f,
			direction.Z
		);

		float horizontalDistance = horizontalDirection.Length();

		if (horizontalDistance < 0.001f)
		{
			horizontalDirection = new Vector3(
				-monsterForward.X,
				0.0f,
				-monsterForward.Z
			);

			horizontalDistance = horizontalDirection.Length();
		}

		horizontalDirection = horizontalDirection.Normalized();

		float currentElevation = Mathf.Atan2(
			direction.Y,
			horizontalDistance
		);

		float upwardOffset = Mathf.DegToRad(
			DeathCameraUpwardAngle
		);

		float finalElevation = Mathf.Clamp(
			currentElevation + upwardOffset,
			Mathf.DegToRad(-85.0f),
			Mathf.DegToRad(85.0f)
		);

		Vector3 adjustedDirection = new Vector3(
			horizontalDirection.X * Mathf.Cos(finalElevation),
			Mathf.Sin(finalElevation),
			horizontalDirection.Z * Mathf.Cos(finalElevation)
		).Normalized();

		Vector3 targetRotation =
			Basis.LookingAt(
				adjustedDirection,
				Vector3.Up
			).GetEuler();

		// PHASE 6: Smoothly rotate actual Camera3D.
		Tween rotationTween = CreateTween();

		rotationTween.TweenProperty(
			_camera,
			"global_rotation",
			targetRotation,
			DeathLookDuration
		)
		.SetTrans(Tween.TransitionType.Sine)
		.SetEase(Tween.EaseType.InOut);

		await ToSignal(rotationTween, Tween.SignalName.Finished);

		if (GodotObject.IsInstanceValid(_camera))
		{
			_camera.MakeCurrent();
		}

		GD.Print(
            "Death cinematic: Camera moved away from monster head and aimed upward."
		);

		EmitSignal(SignalName.DeathLookCompleted);
	}

	// =========================================================
	// GRAVITY
	// =========================================================

	private void ApplyGravity(float dt)
	{
		if (!IsOnFloor())
		{
			Vector3 velocity = Velocity;
			velocity.Y -= Gravity * dt;
			Velocity = velocity;
		}
	}

	// =========================================================
	// JUMP
	// =========================================================

	private void HandleJump()
	{
		if (Input.IsActionJustPressed("jump") && IsOnFloor())
		{
			Vector3 velocity = Velocity;
			velocity.Y = JumpVelocity;
			Velocity = velocity;
		}
	}

	// =========================================================
	// SPRINT STAMINA
	// =========================================================

	private void HandleSprint(float dt)
	{
		bool wantsToSprint = Input.IsActionPressed("sprint");

		bool isMoving =
			GetMovementInput().LengthSquared() > 0.01f;

		if (wantsToSprint &&
			isMoving &&
			Stamina > 0.0f &&
			IsOnFloor())
		{
			IsSprinting = true;

			Stamina = Mathf.Max(
				0.0f,
				Stamina - StaminaDrain * dt
			);

			_regenTimer = StaminaRegenDelay;
		}
		else
		{
			IsSprinting = false;

			if (_regenTimer > 0.0f)
			{
				_regenTimer -= dt;
			}
			else
			{
				Stamina = Mathf.Min(
					MaxStamina,
					Stamina + StaminaRegenRate * dt
				);
			}
		}
	}

	// =========================================================
	// WASD MOVEMENT
	// =========================================================

	private void HandleMovement(float dt)
	{
		Vector2 input = GetMovementInput();

		float speed = IsSprinting
			? SprintSpeed
			: WalkSpeed;

		Vector3 forward = -GlobalTransform.Basis.Z;
		Vector3 right = GlobalTransform.Basis.X;

		Vector3 wishDirection =
			(forward * input.Y + right * input.X).Normalized();

		Vector3 current = Velocity;

		Vector3 horizontalVelocity =
			new Vector3(current.X, 0.0f, current.Z);

		float acceleration =
			wishDirection.LengthSquared() > 0.01f
				? Acceleration
				: Deceleration;

		horizontalVelocity = horizontalVelocity.Lerp(
			wishDirection * speed,
			acceleration * dt
		);

		Velocity = new Vector3(
			horizontalVelocity.X,
			current.Y,
			horizontalVelocity.Z
		);
	}

	// =========================================================
	// MOVEMENT INPUT
	// =========================================================

	private static Vector2 GetMovementInput()
	{
		float x =
			Input.GetActionStrength("move_right") -
			Input.GetActionStrength("move_left");

		float y =
			Input.GetActionStrength("move_forward") -
			Input.GetActionStrength("move_backward");

		Vector2 value = new Vector2(x, y);

		return value.LengthSquared() > 1.0f
			? value.Normalized()
			: value;
	}

	// =========================================================
	// INPUT CONTROL (called by GameOver and VictoryUI)
	// =========================================================

	public void DisableInput() => _inputEnabled = false;
	public void EnableInput() => _inputEnabled = true;
}
