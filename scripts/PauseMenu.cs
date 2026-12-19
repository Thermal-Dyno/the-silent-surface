using Godot;

/// <summary>
/// Pause Menu controller for THE SILENT SURFACE.
/// Provides pause toggle, continue, restart, and quit functionality.
/// Maintains ProcessMode = Always so it can process input while SceneTree is paused.
/// </summary>
public partial class PauseMenu : Control
{
	public static PauseMenu Instance { get; private set; }

	private ColorRect _backgroundOverlay;
	private Label _title;
	private Button _continueButton;
	private Button _restartButton;
	private Button _quitButton;

	public bool IsPaused => Visible;

	public override void _Ready()
	{
		Instance = this;

		// The pause interface must continue processing input and button interactions while paused.
		ProcessMode = ProcessModeEnum.Always;

		AddToGroup("pause_menu");

		_backgroundOverlay = GetNode<ColorRect>("BackgroundOverlay");
		_title = GetNode<Label>("BackgroundOverlay/CenterContainer/VBoxContainer/Title");
		_continueButton = GetNode<Button>("BackgroundOverlay/CenterContainer/VBoxContainer/ContinueButton");
		_restartButton = GetNode<Button>("BackgroundOverlay/CenterContainer/VBoxContainer/RestartButton");
		_quitButton = GetNode<Button>("BackgroundOverlay/CenterContainer/VBoxContainer/QuitButton");

		_continueButton.Pressed += OnContinuePressed;
		_restartButton.Pressed += OnRestartPressed;
		_quitButton.Pressed += OnQuitPressed;

		AddHoverEffect(_continueButton);
		AddHoverEffect(_restartButton);
		AddHoverEffect(_quitButton);

		// Default state is hidden.
		Visible = false;
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
		{
			// Critical integration requirement: ESC must not resume gameplay after Victory or Defeat.
			if (IsGameOverActive())
				return;

			// If paused, ESC closes pause menu and resumes gameplay.
			if (IsPaused)
			{
				ResumeGame();
				GetViewport().SetInputAsHandled();
			}
		}
	}

	// =========================================================
	// PAUSE CONTROLS
	// =========================================================

	public void TogglePause()
	{
		if (IsGameOverActive())
			return;

		if (IsPaused)
		{
			ResumeGame();
		}
		else
		{
			OpenPauseMenu();
		}
	}

	public void OpenPauseMenu()
	{
		// Pause menu must not appear over Victory or Defeat.
		if (IsGameOverActive())
			return;

		Visible = true;
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = true;
		}
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	public void ResumeGame()
	{
		if (IsGameOverActive())
			return;

		Visible = false;
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
		}
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public void HideMenu()
	{
		Visible = false;
	}

	// =========================================================
	// BUTTON ACTIONS
	// =========================================================

	private void OnContinuePressed()
	{
		ResumeGame();
	}

	private void OnRestartPressed()
	{
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			tree.ReloadCurrentScene();
		}
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void OnQuitPressed()
	{
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			tree.Quit();
		}
	}

	// =========================================================
	// BUTTON HOVER ANIMATION
	// =========================================================

	private void AddHoverEffect(Button button)
	{
		button.MouseEntered += () => AnimateButton(button, 1.05f);
		button.MouseExited += () => AnimateButton(button, 1.0f);
	}

	private void AnimateButton(Button button, float scale)
	{
		button.PivotOffset = button.Size / 2.0f;

		Tween tween = CreateTween();
		tween.SetPauseMode(Tween.TweenPauseMode.Process);

		tween.TweenProperty(
			button,
			"scale",
			new Vector2(scale, scale),
			0.15f
		)
		.SetTrans(Tween.TransitionType.Sine)
		.SetEase(Tween.EaseType.Out);
	}

	// =========================================================
	// STATE CHECK
	// =========================================================

	private bool IsGameOverActive()
	{
		if (GameOver.Instance != null && GodotObject.IsInstanceValid(GameOver.Instance))
		{
			return GameOver.Instance.IsGameOverActive;
		}

		GameOver gameOver = GetTree()?.GetFirstNodeInGroup("game_over_ui") as GameOver;
		return gameOver != null && gameOver.IsGameOverActive;
	}
}
