using Godot;

public partial class Settings : Control
{
	private HSlider _volumeSlider;
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	public override void _Ready()
	{
		_volumeSlider = GetNode<HSlider>("CenterContainer/VBoxContainer/Volume");
		_fullscreenToggle = GetNode<CheckButton>("CenterContainer/VBoxContainer/FullscreenToggle");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/BackButton");

		int masterBus = AudioServer.GetBusIndex("Master");
		_volumeSlider.Value = AudioServer.IsBusMute(masterBus)
			? 0.0
			: Mathf.DbToLinear(AudioServer.GetBusVolumeDb(masterBus));

		var mode = DisplayServer.WindowGetMode();
		_fullscreenToggle.ButtonPressed = mode == DisplayServer.WindowMode.Fullscreen || mode == DisplayServer.WindowMode.ExclusiveFullscreen;

		_volumeSlider.ValueChanged += OnVolumeChanged;
		_fullscreenToggle.Toggled += OnFullscreenToggled;
		_backButton.Pressed += () => GetTree().ChangeSceneToFile("res://title_screen.tscn");
	}

	private void OnFullscreenToggled(bool enabled)
	{
		DisplayServer.WindowSetMode(enabled ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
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
