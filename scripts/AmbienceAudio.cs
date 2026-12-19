
using Godot;

public partial class AmbienceAudio : Node
{
	[Export] public float ThunderVolumeDb { get; set; } = -10.0f;

	private AudioStreamPlayer _ocean;
	private AudioStreamPlayer _wind;
	private AudioStreamPlayer _thunder;

	public override void _Ready()
	{
		_ocean = GetNode<AudioStreamPlayer>("OceanAudio");
		_wind = GetNode<AudioStreamPlayer>("WindAudio");
		_thunder = GetNode<AudioStreamPlayer>("ThunderAudio");

		_thunder.VolumeDb = ThunderVolumeDb;

		// Continuous global ambience.
		_ocean.Play();
		_wind.Play();
	}

	public void PlayThunder()
	{
		if (_thunder == null || _thunder.Stream == null)
			return;

		if (_thunder.Playing)
			_thunder.Stop();

		_thunder.PitchScale = 1.0f;
		_thunder.Play();
	}
}
