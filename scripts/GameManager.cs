using Godot;

/// <summary>
/// Central game state manager for THE SILENT SURFACE.
/// Coordinates game states: Playing, Paused, GameOver, Victory.
/// Guarantees state exclusivity, idempotence, and clean transitions.
/// </summary>
public partial class GameManager : Node
{
	public enum GameState
	{
		Playing,
		Paused,
		GameOver,
		Victory
	}

	[Signal]
	public delegate void StateChangedEventHandler(int newState);

	[Signal]
	public delegate void GameOverTriggeredEventHandler();

	[Signal]
	public delegate void VictoryTriggeredEventHandler();

	public static GameManager Instance { get; private set; }

	public GameState CurrentState { get; private set; } = GameState.Playing;

	public bool IsPlaying => CurrentState == GameState.Playing;
	public bool IsPaused => CurrentState == GameState.Paused;
	public bool IsGameOver => CurrentState == GameState.GameOver;
	public bool IsVictory => CurrentState == GameState.Victory;
	public bool IsGameEnded => CurrentState == GameState.GameOver || CurrentState == GameState.Victory;

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;
		AddToGroup("game_manager");
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	// =========================================================
	// STATE TRANSITIONS
	// =========================================================

	/// <summary>
	/// Triggers the Defeat / Game Over sequence.
	/// Idempotent. Cannot override or be overridden by Victory.
	/// </summary>
	public void TriggerGameOver()
	{
		if (IsGameEnded)
			return;

		CurrentState = GameState.GameOver;
		GD.Print("GameManager: State changed to GameOver.");

		EmitSignal(SignalName.GameOverTriggered);
		EmitSignal(SignalName.StateChanged, (int)GameState.GameOver);

		DisablePlayerControls();

		// Notify GameOver UI
		GameOver gameOver = GameOver.Instance ?? GetTree()?.GetFirstNodeInGroup("game_over_ui") as GameOver;
		if (gameOver != null)
		{
			gameOver.ShowGameOver();
		}
	}

	/// <summary>
	/// Triggers the Victory sequence when reaching the Mystery Platform.
	/// Idempotent. Cannot override or be overridden by GameOver.
	/// </summary>
	public void TriggerVictory()
	{
		if (IsGameEnded)
			return;

		CurrentState = GameState.Victory;
		GD.Print("GameManager: State changed to Victory.");

		EmitSignal(SignalName.VictoryTriggered);
		EmitSignal(SignalName.StateChanged, (int)GameState.Victory);

		DisablePlayerControls();

		// Notify GameOver UI to show victory screen
		GameOver gameOver = GameOver.Instance ?? GetTree()?.GetFirstNodeInGroup("game_over_ui") as GameOver;
		if (gameOver != null)
		{
			gameOver.ShowVictory();
		}
	}

	/// <summary>
	/// Pauses gameplay. Cannot override GameOver or Victory.
	/// </summary>
	public void PauseGame()
	{
		if (IsGameEnded || CurrentState == GameState.Paused)
			return;

		CurrentState = GameState.Paused;
		SceneTree tree = GetTree();
		if (tree != null)
			tree.Paused = true;

		Input.MouseMode = Input.MouseModeEnum.Visible;
		EmitSignal(SignalName.StateChanged, (int)GameState.Paused);
	}

	/// <summary>
	/// Resumes gameplay from pause.
	/// </summary>
	public void ResumeGame()
	{
		if (CurrentState != GameState.Paused)
			return;

		CurrentState = GameState.Playing;
		SceneTree tree = GetTree();
		if (tree != null)
			tree.Paused = false;

		Input.MouseMode = Input.MouseModeEnum.Captured;
		EmitSignal(SignalName.StateChanged, (int)GameState.Playing);
	}

	/// <summary>
	/// Restarts the level and completely resets gameplay state.
	/// </summary>
	public void RestartLevel()
	{
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			Input.MouseMode = Input.MouseModeEnum.Captured;
			tree.ReloadCurrentScene();
		}
	}

	/// <summary>
	/// Navigates to the main menu or reloads if menu does not exist.
	/// </summary>
	public void ReturnToMainMenu()
	{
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

	/// <summary>
	/// Closes the application.
	/// </summary>
	public void QuitGame()
	{
		SceneTree tree = GetTree();
		if (tree != null)
		{
			tree.Paused = false;
			tree.Quit();
		}
	}

	// =========================================================
	// HELPER METHODS
	// =========================================================

	private void DisablePlayerControls()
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
}
