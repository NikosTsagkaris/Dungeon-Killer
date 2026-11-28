using Godot;
using System;

public partial class OptionsBtn : Button
{
	public override void _Ready() {
		
		Pressed += () => GetTree().ChangeSceneToFile("res://user_interface/SettingsMenu/settings.tscn");
		
	}
}
