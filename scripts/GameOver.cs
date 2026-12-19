using Godot;

/// <summary>
/// Central game-ending UI screen for THE SILENT SURFACE.
/// Handles both Defeat (water death / monster caught) and Victory (mystery platform exit).
/// Provides RESTART, MAIN MENU, PLAY AGAIN, and QUIT functionality with hover feedback.
/// Singleton: GameOver.Instance.
/// </summary>
public partial class GameOver : Control
{
	public enum EndingState
	{
		None,
		Defeat,
		Victory
	}

	public static GameOver Instance { get; private set; }
	public EndingState CurrentState { get; private set; } = EndingState.None;
	public bool IsGameOverActive => CurrentState != EndingState.None;

	private bool _endingShown = false;

	// Background and overlays
	private VideoStreamPlayer _video;
	private ColorRect _darkOverlay;

	// Defeat panel nodes
	private Control _defeatPanel;
	private Button _restartButton;
	private Button _mainMenuButtonDefeat;

	// Victory panel nodes
	private Control _victoryPanel;
	private Button _playAgainButton;
	private Button _mainMenuButtonVictory;
	private Button _quitButtonVictory;

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;
		AddToGroup("game_over_ui");

		_video = GetNodeOrNull<VideoStreamPlayer>("BackgroundVideo");
		_darkOverlay = GetNodeOrNull<ColorRect>("DarkOverlay");

		// Defeat panel
		_defeatPanel = GetNodeOrNull<Control>("DefeatPanel");
		_restartButton = GetNodeOrNull<Button>("DefeatPanel/DefeatCenter/DefeatVBox/RestartButton");
		_mainMenuButtonDefeat = GetNodeOrNull<Button>("DefeatPanel/DefeatCenter/DefeatVBox/MainMenuButton");

		// Victory panel
		_victoryPanel = GetNodeOrNull<Control>("VictoryPanel");
		_playAgainButton = GetNodeOrNull<Button>("VictoryPanel/VictoryCenter/VictoryVBox/PlayAgainButton");
		_mainMenuButtonVictory = GetNodeOrNull<Button>("VictoryPanel/VictoryCenter/VictoryVBox/MainMenuButton2");
		_quitButtonVictory = GetNodeOrNull<Button>("VictoryPanel/VictoryCenter/VictoryVBox/QuitButton");

		// Connect buttons
		if (_restartButton != null)
		{
			_restartButton.Pressed += OnRestartPressed;
			AddHoverEffect(_restartButton);
		}

		if (_mainMenuButtonDefeat != null)
		{
			_mainMenuButtonDefeat.Pressed += OnMainMenuPressed;
			AddHoverEffect(_mainMenuButtonDefeat);
		}

		if (_playAgainButton != null)
		{
			_playAgainButton.Pressed += OnRestartPressed;
			AddHoverEffect(_playAgainButton);
		}

		if (_mainMenuButtonVictory != null)
		{
			_mainMenuButtonVictory.Pressed += OnMainMenuPressed;
			AddHoverEffect(_mainMenuButtonVictory);
		}

		if (_quitButtonVictory != null)
		{
			_quitButtonVictory.Pressed += OnQuitPressed;
			AddHoverEffect(_quitButtonVictory);
		}

		if (_defeatPanel != null) _defeatPanel.Hide();
		if (_victoryPanel != null) _victoryPanel.Hide();
		Visible = false;
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	// =========================================================
	// SHOW DEFEAT (Water Death / Monster Caught)
	// =========================================================

	public void ShowGameOver()
	{
		if (_endingShown)
			return;

		_endingShown = true;
		CurrentState = EndingState.Defeat;

		DisablePlayerInput();

		if (_victoryPanel != null)
			_victoryPanel.Hide();

		DisplayUI(_defeatPanel);
	}

	// =========================================================
	// SHOW VICTORY (Mystery Platform Exit)
	// =========================================================

	public void ShowVictory()
	{
		if (_endingShown)
			return;

		_endingShown = true;
		CurrentState = EndingState.Victory;

		DisablePlayerInput();

		if (_defeatPanel != null)
			_defeatPanel.Hide();

		DisplayUI(_victoryPanel);
	}

	// =========================================================
	// COMMON DISPLAY & TRANSITION
	// =========================================================

	private void DisplayUI(Control panel)
	{
		// Hide pause menu if open
		PauseMenu pauseMenu = PauseMenu.Instance ?? GetTree()?.GetFirstNodeInGroup("pause_menu") as PauseMenu;
		if (pauseMenu != null)
		{
			pauseMenu.HideMenu();
		}

		Visible = true;

		if (_video != null)
		{
			_video.Play();
		}

		if (panel != null)
		{
			panel.Modulate = new Color(1, 1, 1, 0);
			panel.Show();

			Tween tween = CreateTween();
			tween.SetPauseMode(Tween.TweenPauseMode.Process);
			tween.TweenProperty(panel, "modulate", new Color(1, 1, 1, 1), 0.7f)
				.SetTrans(Tween.TransitionType.Sine)
				.SetEase(Tween.EaseType.InOut);
		}

		// Pause gameplay tree while keeping UI alive
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = true;
		}

		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	// =========================================================
	// DISABLE PLAYER INPUT
	// =========================================================

	private void DisablePlayerInput()
	{
		var players = GetTree().GetNodesInGroup("player");
		foreach (Node node in players)
		{
			if (node is PlayerController pc)
			{
				pc.DisableInput();
			}
		}
	}

	// =========================================================
	// BUTTON ACTIONS
	// =========================================================

	private void OnRestartPressed()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.RestartLevel();
			return;
		}

		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			Input.MouseMode = Input.MouseModeEnum.Captured;
			tree.ReloadCurrentScene();
		}
	}

	private void OnMainMenuPressed()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.ReturnToMainMenu();
			return;
		}

		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			if (ResourceLoader.Exists("res://scenes/MainMenu.tscn"))
			{
				Input.MouseMode = Input.MouseModeEnum.Visible;
				tree.ChangeSceneToFile("res://scenes/MainMenu.tscn");
			}
			else
			{
				Input.MouseMode = Input.MouseModeEnum.Captured;
				tree.ReloadCurrentScene();
			}
		}
	}

	private void OnQuitPressed()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.QuitGame();
			return;
		}

		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			tree.Quit();
		}
	}

	// =========================================================
	// HOVER ANIMATION
	// =========================================================

	private void AddHoverEffect(Button button)
	{
		button.MouseEntered += () => AnimateButton(button, 1.06f);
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
}
