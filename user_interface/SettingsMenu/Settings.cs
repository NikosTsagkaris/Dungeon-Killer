using Godot;

public partial class Settings : Control
{
	private HSlider _volumeSlider;
	private Button _backButton;

	public override void _Ready()
	{
		_volumeSlider = GetNode<HSlider>("CenterContainer/VBoxContainer/Volume");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/BackButton");

		int masterBus = AudioServer.GetBusIndex("Master");
		_volumeSlider.Value = AudioServer.IsBusMute(masterBus)
			? 0.0
			: Mathf.DbToLinear(AudioServer.GetBusVolumeDb(masterBus));

		_volumeSlider.ValueChanged += OnVolumeChanged;
		_backButton.Pressed += () => GetTree().ChangeSceneToFile("res://title_screen.tscn");
	}

	private void OnVolumeChanged(double value)
	{
		int masterBus = AudioServer.GetBusIndex("Master");
		if (value <= 0.001)
		{
			AudioServer.SetBusMute(masterBus, true);
		}
		else
		{
			AudioServer.SetBusMute(masterBus, false);
			AudioServer.SetBusVolumeDb(masterBus, Mathf.LinearToDb((float)value));
		}
	}
}
