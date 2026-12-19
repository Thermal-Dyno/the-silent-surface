using Godot;

/// <summary>
/// Dedicated Victory UI controller for THE SILENT SURFACE.
/// Provides standalone interface or forwards to central GameOver/GameManager.
/// </summary>
public partial class VictoryUI : Control
{
	[Signal]
	public delegate void PlayAgainRequestedEventHandler();

	[Signal]
	public delegate void MainMenuRequestedEventHandler();

	[Signal]
	public delegate void QuitRequestedEventHandler();

	private Button _playAgainButton;
	private Button _mainMenuButton;
	private Button _quitButton;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		_playAgainButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/PlayAgainButton");
		_mainMenuButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/MainMenuButton");
		_quitButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/QuitButton");

		if (_playAgainButton != null)
		{
			_playAgainButton.Pressed += OnPlayAgainPressed;
		}

		if (_mainMenuButton != null)
		{
			_mainMenuButton.Pressed += OnMainMenuPressed;
		}

		if (_quitButton != null)
		{
			_quitButton.Pressed += OnQuitPressed;
		}
	}

	public void ShowVictory()
	{
		Visible = true;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private void OnPlayAgainPressed()
	{
		EmitSignal(SignalName.PlayAgainRequested);
		if (GameManager.Instance != null)
		{
			GameManager.Instance.RestartLevel();
		}
		else
		{
			GetTree().Paused = false;
			Input.MouseMode = Input.MouseModeEnum.Captured;
			GetTree().ReloadCurrentScene();
		}
	}

	private void OnMainMenuPressed()
	{
		EmitSignal(SignalName.MainMenuRequested);
		if (GameManager.Instance != null)
		{
			GameManager.Instance.ReturnToMainMenu();
		}
		else
		{
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}
	}

	private void OnQuitPressed()
	{
		EmitSignal(SignalName.QuitRequested);
		if (GameManager.Instance != null)
		{
			GameManager.Instance.QuitGame();
		}
		else
		{
			GetTree().Paused = false;
			GetTree().Quit();
		}
	}
}
