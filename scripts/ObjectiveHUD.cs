using Godot;

/// <summary>
/// Objective HUD for THE SILENT SURFACE.
/// Displays initial atmospheric objective notification with smooth animations,
/// followed by a minimal persistent objective indicator and "EXIT IS NEAR" proximity alert.
/// Automatically hides when Victory or Game Over activates.
/// </summary>
public partial class ObjectiveHUD : CanvasLayer
{
	[Export] public float NotificationHoldDuration { get; set; } = 5.5f;
	[Export] public float FadeInDuration { get; set; } = 0.8f;
	[Export] public float FadeOutDuration { get; set; } = 1.0f;
	[Export] public float NearExitDistance { get; set; } = 22.0f;

	// UI Elements
	private PanelContainer _notificationCard;
	private PanelContainer _persistentBar;
	private Label _persistentLabel;
	private Label _nearExitLabel;

	// Sound
	private AudioStreamPlayer _notifAudio;

	// State
	private bool _initialSequenceStarted = false;
	private bool _initialSequenceDone = false;
	private bool _nearExitShown = false;
	private bool _hudSuppressed = false;

	// References
	private PlayerController _player;
	private Node3D _victoryPlatform;

	public override void _Ready()
	{
		Layer = 10; // Overlay above game world, below full-screen GameOver layer (100)

		BuildAudioPlayer();
		BuildNotificationCard();
		BuildPersistentBar();
		BuildNearExitLabel();

		_notificationCard.Hide();
		_persistentBar.Hide();
		_nearExitLabel.Hide();

		// Delay start slightly to allow scene and lighting to initialize
		GetTree().CreateTimer(0.3f).Timeout += StartObjectiveSequence;
	}

	public override void _Process(double delta)
	{
		// Suppress HUD completely during GameOver or Victory
		bool gameEnded = (GameManager.Instance != null && GameManager.Instance.IsGameEnded) ||
						 (GameOver.Instance != null && GameOver.Instance.IsGameOverActive);

		if (gameEnded)
		{
			if (!_hudSuppressed)
			{
				_hudSuppressed = true;
				HideAll();
			}
			return;
		}

		if (!_initialSequenceDone)
			return;

		// Find player reference if not cached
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
		}

		// Find victory platform if not cached
		if (_victoryPlatform == null || !GodotObject.IsInstanceValid(_victoryPlatform))
		{
			foreach (Node n in GetTree().GetNodesInGroup("victory_platform"))
			{
				if (n is Node3D vp)
				{
					_victoryPlatform = vp;
					break;
				}
			}
		}

		// Proximity check for "THE EXIT IS NEAR..."
		if (_player != null && _victoryPlatform != null && !_nearExitShown)
		{
			Vector3 playerPos = _player.GlobalPosition;
			Vector3 exitPos = _victoryPlatform.GlobalPosition;
			playerPos.Y = 0;
			exitPos.Y = 0;

			float distance = playerPos.DistanceTo(exitPos);

			if (distance <= NearExitDistance)
			{
				_nearExitShown = true;
				ShowNearExitAlert();
			}
		}
	}

	// =========================================================
	// UI BUILDERS
	// =========================================================

	private void BuildAudioPlayer()
	{
		_notifAudio = new AudioStreamPlayer();
		_notifAudio.Name = "NotifAudio";
		_notifAudio.VolumeDb = -6.0f;

		if (ResourceLoader.Exists("res://assets/audio/PlayerAudio/flash.ogg"))
		{
			_notifAudio.Stream = GD.Load<AudioStream>("res://assets/audio/PlayerAudio/flash.ogg");
		}

		AddChild(_notifAudio);
	}

	private void BuildNotificationCard()
	{
		_notificationCard = new PanelContainer();
		_notificationCard.Name = "NotificationCard";
		_notificationCard.MouseFilter = Control.MouseFilterEnum.Ignore;

		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.03f, 0.05f, 0.07f, 0.88f);
		style.SetCornerRadiusAll(4);
		style.ContentMarginLeft = 36;
		style.ContentMarginRight = 36;
		style.ContentMarginTop = 24;
		style.ContentMarginBottom = 24;
		style.BorderColor = new Color(0.25f, 0.65f, 0.80f, 0.45f);
		style.BorderWidthLeft = 2;
		style.BorderWidthTop = 2;
		style.BorderWidthRight = 2;
		style.BorderWidthBottom = 2;
		_notificationCard.AddThemeStyleboxOverride("panel", style);

		// Anchor at upper-center
		_notificationCard.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
		_notificationCard.AnchorLeft = 0.5f;
		_notificationCard.AnchorRight = 0.5f;
		_notificationCard.AnchorTop = 0.0f;
		_notificationCard.AnchorBottom = 0.0f;
		_notificationCard.GrowHorizontal = Control.GrowDirection.Both;
		_notificationCard.GrowVertical = Control.GrowDirection.End;
		_notificationCard.OffsetTop = 50.0f;

		var vbox = new VBoxContainer();
		vbox.MouseFilter = Control.MouseFilterEnum.Ignore;
		vbox.AddThemeConstantOverride("separation", 10);
		vbox.Alignment = BoxContainer.AlignmentMode.Center;

		var header = new Label();
		header.Text = "OBJECTIVE";
		header.HorizontalAlignment = HorizontalAlignment.Center;
		header.AddThemeColorOverride("font_color", new Color(0.40f, 0.82f, 0.95f, 1.0f));
		header.AddThemeFontSizeOverride("font_size", 14);
		header.MouseFilter = Control.MouseFilterEnum.Ignore;

		var title = new Label();
		title.Text = "FIND THE MYSTERY PLATFORM";
		title.HorizontalAlignment = HorizontalAlignment.Center;
		title.AddThemeColorOverride("font_color", new Color(0.96f, 0.96f, 0.96f, 1.0f));
		title.AddThemeFontSizeOverride("font_size", 26);
		title.MouseFilter = Control.MouseFilterEnum.Ignore;

		var separator = new Control();
		separator.CustomMinimumSize = new Vector2(0, 4);
		separator.MouseFilter = Control.MouseFilterEnum.Ignore;

		var supportText = new Label();
		supportText.Text = "Somewhere across this endless ocean lies a mysterious platform.\nFind it to escape this world. Stay out of the water.";
		supportText.HorizontalAlignment = HorizontalAlignment.Center;
		supportText.AddThemeColorOverride("font_color", new Color(0.68f, 0.72f, 0.76f, 1.0f));
		supportText.AddThemeFontSizeOverride("font_size", 15);
		supportText.AutowrapMode = TextServer.AutowrapMode.Word;
		supportText.MouseFilter = Control.MouseFilterEnum.Ignore;

		vbox.AddChild(header);
		vbox.AddChild(title);
		vbox.AddChild(separator);
		vbox.AddChild(supportText);

		_notificationCard.AddChild(vbox);
		AddChild(_notificationCard);
	}

	private void BuildPersistentBar()
	{
		_persistentBar = new PanelContainer();
		_persistentBar.Name = "PersistentBar";
		_persistentBar.MouseFilter = Control.MouseFilterEnum.Ignore;

		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.04f, 0.06f, 0.08f, 0.78f);
		style.SetCornerRadiusAll(3);
		style.ContentMarginLeft = 14;
		style.ContentMarginRight = 14;
		style.ContentMarginTop = 8;
		style.ContentMarginBottom = 8;
		style.BorderColor = new Color(0.20f, 0.50f, 0.65f, 0.35f);
		style.BorderWidthLeft = 1;
		style.BorderWidthTop = 1;
		style.BorderWidthRight = 1;
		style.BorderWidthBottom = 1;
		_persistentBar.AddThemeStyleboxOverride("panel", style);

		// Anchor top-left
		_persistentBar.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
		_persistentBar.Position = new Vector2(24, 24);

		_persistentLabel = new Label();
		_persistentLabel.Text = "OBJECTIVE: Find the Mystery Platform";
		_persistentLabel.AddThemeColorOverride("font_color", new Color(0.78f, 0.88f, 0.94f, 1.0f));
		_persistentLabel.AddThemeFontSizeOverride("font_size", 14);
		_persistentLabel.MouseFilter = Control.MouseFilterEnum.Ignore;

		_persistentBar.AddChild(_persistentLabel);
		AddChild(_persistentBar);
	}

	private void BuildNearExitLabel()
	{
		_nearExitLabel = new Label();
		_nearExitLabel.Name = "NearExitLabel";
		_nearExitLabel.Text = "THE EXIT IS NEAR...";
		_nearExitLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
		_nearExitLabel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
		_nearExitLabel.Position = new Vector2(24, 62);
		_nearExitLabel.AddThemeColorOverride("font_color", new Color(0.35f, 0.92f, 1.0f, 1.0f));
		_nearExitLabel.AddThemeFontSizeOverride("font_size", 15);
		AddChild(_nearExitLabel);
	}

	// =========================================================
	// ANIMATIONS & SEQUENCING
	// =========================================================

	private async void StartObjectiveSequence()
	{
		if (_initialSequenceStarted || _hudSuppressed)
			return;

		_initialSequenceStarted = true;

		// Play subtle audio cue
		if (_notifAudio != null && _notifAudio.Stream != null)
		{
			_notifAudio.Play();
		}

		_notificationCard.Modulate = new Color(1, 1, 1, 0);
		_notificationCard.Show();

		// Entrance animation: slight downward glide + fade-in
		Vector2 initialPos = _notificationCard.Position;
		_notificationCard.Position = initialPos - new Vector2(0, 15);

		Tween inTween = CreateTween().SetParallel(true);
		inTween.TweenProperty(_notificationCard, "modulate:a", 1.0f, FadeInDuration)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		inTween.TweenProperty(_notificationCard, "position", initialPos, FadeInDuration)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);

		await ToSignal(inTween, Tween.SignalName.Finished);

		if (_hudSuppressed)
			return;

		// Hold notification on screen
		await ToSignal(GetTree().CreateTimer(NotificationHoldDuration), SceneTreeTimer.SignalName.Timeout);

		if (_hudSuppressed)
			return;

		// Fade-out animation
		Tween outTween = CreateTween();
		outTween.TweenProperty(_notificationCard, "modulate:a", 0.0f, FadeOutDuration)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);

		await ToSignal(outTween, Tween.SignalName.Finished);

		_notificationCard.Hide();
		_initialSequenceDone = true;

		if (_hudSuppressed)
			return;

		// Transition to persistent indicator
		ShowPersistentBar();
	}

	private void ShowPersistentBar()
	{
		if (_hudSuppressed)
			return;

		_persistentBar.Modulate = new Color(1, 1, 1, 0);
		_persistentBar.Show();

		Tween tween = CreateTween();
		tween.TweenProperty(_persistentBar, "modulate:a", 1.0f, 0.5f)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
	}

	private void ShowNearExitAlert()
	{
		if (_hudSuppressed)
			return;

		_nearExitLabel.Modulate = new Color(1, 1, 1, 0);
		_nearExitLabel.Show();

		Tween tween = CreateTween();
		tween.TweenProperty(_nearExitLabel, "modulate:a", 1.0f, 0.6f)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
	}

	private void HideAll()
	{
		if (_notificationCard != null)
			_notificationCard.Hide();

		if (_persistentBar != null)
			_persistentBar.Hide();

		if (_nearExitLabel != null)
			_nearExitLabel.Hide();
	}
}
