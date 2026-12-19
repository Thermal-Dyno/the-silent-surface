using Godot;

/// <summary>
/// Dedicated Game Over UI controller for THE SILENT SURFACE.
/// Provides standalone interface or forwards to central GameOver/GameManager.
/// </summary>
public partial class GameOverUI : Control
{
	[Signal]
	public delegate void RestartRequestedEventHandler();

	[Signal]
	public delegate void MainMenuRequestedEventHandler();

	private Button _restartButton;
	private Button _mainMenuButton;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		_restartButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/RestartButton");
		_mainMenuButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/MainMenuButton");

		if (_restartButton != null)
		{
			_restartButton.Pressed += OnRestartPressed;
		}

		if (_mainMenuButton != null)
		{
			_mainMenuButton.Pressed += OnMainMenuPressed;
		}
	}

	public void ShowDefeat()
	{
		Visible = true;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private void OnRestartPressed()
	{
		EmitSignal(SignalName.RestartRequested);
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
}
