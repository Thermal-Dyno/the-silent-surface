
using Godot;
using System.Collections.Generic;

public partial class InteractiveGameOverTitle : HBoxContainer
{
	[Export] public float MaximumScale { get; set; } = 1.25f;
	[Export] public float InteractionRadius { get; set; } = 150.0f;
	[Export] public float AnimationSpeed { get; set; } = 10.0f;

	private readonly List<Label> _letters = new();

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		foreach (Node child in GetChildren())
		{
			if (child is Label label)
			{
				_letters.Add(label);
				label.PivotOffset = label.Size / 2.0f;
			}
		}
	}

	public override void _Process(double delta)
	{
		Vector2 mouse = GetGlobalMousePosition();

		float weight = 1.0f - Mathf.Exp(
			-AnimationSpeed * (float)delta
		);

		foreach (Label letter in _letters)
		{
			Vector2 center =
				letter.GlobalPosition + letter.Size / 2.0f;

			float distance = center.DistanceTo(mouse);

			float influence = Mathf.Clamp(
				1.0f - distance / InteractionRadius,
				0.0f,
				1.0f
			);

			influence *= influence;

			float targetScale = Mathf.Lerp(
				1.0f,
				MaximumScale,
				influence
			);

			letter.Scale = letter.Scale.Lerp(
				new Vector2(targetScale, targetScale),
				weight
			);
		}
	}
}
