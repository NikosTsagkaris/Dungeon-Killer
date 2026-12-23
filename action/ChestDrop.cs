using Godot;

public partial class ChestDrop : Node2D
{
	[Signal]
	public delegate void ChestOpenedEventHandler();

	[Export]
	public float InteractRange = 95.0f;

	private Node2D _player;
	private Label _promptLabel;
	private double _bobTime = 0.0;
	private bool _opened = false;

	public override void _Ready()
	{
		_player = GetTree().GetFirstNodeInGroup("player") as Node2D;

		// Wooden chest base
		var body = new Polygon2D
		{
			Color = new Color(0.45f, 0.27f, 0.13f, 1.0f),
			Polygon = new[]
			{
				new Vector2(-20, -14),
				new Vector2(20, -14),
				new Vector2(20, 14),
				new Vector2(-20, 14)
			}
		};
		AddChild(body);

		// Iron trim
		var trim = new Polygon2D
		{
			Color = new Color(0.62f, 0.56f, 0.44f, 1.0f),
			Polygon = new[]
			{
				new Vector2(-20, -3),
				new Vector2(20, -3),
				new Vector2(20, 2),
				new Vector2(-20, 2)
			}
		};
		AddChild(trim);

		// Golden lock
		var lockPatch = new Polygon2D
		{
			Color = new Color(0.92f, 0.74f, 0.24f, 1.0f),
			Polygon = new[]
			{
				new Vector2(-4, -5),
				new Vector2(4, -5),
				new Vector2(4, 5),
				new Vector2(-4, 5)
			}
		};
		AddChild(lockPatch);

		_promptLabel = new Label
		{
			Text = "[Left Click] Open Chest",
			Visible = false,
			Position = new Vector2(-82, -42),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		_promptLabel.AddThemeFontSizeOverride("font_size", 14);
		_promptLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f, 1.0f));
		AddChild(_promptLabel);
	}

	public override void _Process(double delta)
	{
		if (_opened || _player == null || !IsInstanceValid(_player))
			return;

		_bobTime += delta * 3.0;
		Scale = new Vector2(1.0f, 1.0f + Mathf.Sin((float)_bobTime) * 0.04f);

		bool inRange = GlobalPosition.DistanceTo(_player.GlobalPosition) <= InteractRange;
		_promptLabel.Visible = inRange;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_opened || _player == null || !IsInstanceValid(_player))
			return;

		if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			bool playerNear = GlobalPosition.DistanceTo(_player.GlobalPosition) <= InteractRange;
			bool clickedChest = GetGlobalMousePosition().DistanceTo(GlobalPosition) <= 44.0f;
			if (playerNear && clickedChest)
			{
				OpenChest();
				GetViewport().SetInputAsHandled();
			}
		}
	}

	private void OpenChest()
	{
		_opened = true;
		SoundEffects.PlayPickup(this);

		if (GetTree().Root.FindChild("UI", true, false) is HudController hud)
		{
			hud.OpenChestChoices(this);
		}
	}

	public void CompleteAndRemove()
	{
		EmitSignal(SignalName.ChestOpened);
		QueueFree();
	}
}
