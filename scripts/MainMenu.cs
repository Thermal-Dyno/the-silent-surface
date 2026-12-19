using Godot;

/// <summary>
/// Main Menu controller for THE SILENT SURFACE.
/// Provides PLAY and QUIT actions with atmospheric UI styling and button hover effects.
/// </summary>
public partial class MainMenu : Control
{
	private Button _playButton;
	private Button _quitButton;
	private VideoStreamPlayer _video;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;

		_video = GetNodeOrNull<VideoStreamPlayer>("BackgroundVideo");
		if (_video != null)
		{
			_video.Play();
		}

		_playButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/PlayButton");
		_quitButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/QuitButton");

		if (_playButton != null)
		{
			_playButton.Pressed += OnPlayPressed;
			AddHoverEffect(_playButton);
		}

		if (_quitButton != null)
		{
			_quitButton.Pressed += OnQuitPressed;
			AddHoverEffect(_quitButton);
		}
	}

	private void OnPlayPressed()
	{
		Input.MouseMode = Input.MouseModeEnum.Captured;
		GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}

	private void AddHoverEffect(Button button)
	{
		button.MouseEntered += () => AnimateButton(button, 1.06f);
		button.MouseExited += () => AnimateButton(button, 1.0f);
	}

	private void AnimateButton(Button button, float scale)
	{
		button.PivotOffset = button.Size / 2.0f;

		Tween tween = CreateTween();
		tween.TweenProperty(
			button,
			"scale",
			new Vector2(scale, scale),
			0.15f
		)
		.SetTrans(Tween.TransitionType.Sine)
		.SetEase(Tween.EaseType.Out);
	}
}
