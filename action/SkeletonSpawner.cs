using Godot;
using System.Collections.Generic;

public partial class SkeletonSpawner : Node2D
{
	[Export]
	public PackedScene SkeletonScene; // Εδώ θα σύρεις το Skeleton.tscn

	[Export]
	public int SkeletonsPerDoor = 3; // 3 σκελετοί ανά πόρτα (3 x 3 = 9 συνολικά)

	private List<Marker2D> _doors = new();
	private List<int> _spawnedPerDoor = new();
	private Timer _timer;
	private Label _killsLabel;
	private Control _winPanel;
	private int _totalToSpawn;
	private int _kills;

	public override void _Ready()
	{
		// Βρίσκει αυτόματα τις 3 πόρτες (Marker2D) και μηδενίζει τον μετρητή της καθεμιάς
		foreach (Node child in GetChildren())
		{
			if (child is Marker2D door)
			{
				_doors.Add(door);
				_spawnedPerDoor.Add(0);
			}
		}

		_totalToSpawn = _doors.Count * SkeletonsPerDoor;
		_killsLabel = GetTree().Root.FindChild("KillsLabel", true, false) as Label;
		_winPanel = GetTree().Root.FindChild("WinPanel", true, false) as Control;

		if (GetTree().Root.FindChild("PlayAgainButton", true, false) is Button playAgain)
			playAgain.Pressed += () => GetTree().ReloadCurrentScene();

		if (GetTree().Root.FindChild("MainMenuButton", true, false) is Button mainMenu)
			mainMenu.Pressed += () => GetTree().ChangeSceneToFile("res://title_screen.tscn");

		UpdateKillsUI();

		_timer = GetNode<Timer>("Timer");
		_timer.Timeout += OnSpawnTimerTimeout;
	}

	private void OnSpawnTimerTimeout()
	{
		if (SkeletonScene == null || _doors.Count == 0)
			return;

		// Μαζεύει μόνο όσες πόρτες έχουν βγάλει λιγότερους από 3 σκελετούς
		List<int> availableDoorIndices = new();
		for (int i = 0; i < _doors.Count; i++)
		{
			if (_spawnedPerDoor[i] < SkeletonsPerDoor)
			{
				availableDoorIndices.Add(i);
			}
		}

		// Αν και οι 3 πόρτες έβγαλαν από 3 σκελετούς (σύνολο 9), σταματάει το Timer
		if (availableDoorIndices.Count == 0)
		{
			_timer.Stop();
			return;
		}

		// Διαλέγει τυχαία μία από τις διαθέσιμες πόρτες και αυξάνει τον μετρητή της
		int randomPick = GD.RandRange(0, availableDoorIndices.Count - 1);
		int chosenDoorIndex = availableDoorIndices[randomPick];
		_spawnedPerDoor[chosenDoorIndex]++;

		// Δημιουργεί τον σκελετό στη θέση της πόρτας
		Node2D skeleton = SkeletonScene.Instantiate<Node2D>();
		skeleton.GlobalPosition = _doors[chosenDoorIndex].GlobalPosition;

		if (skeleton is Skeleton skel)
			skel.Died += OnSkeletonDied;

		GetParent().AddChild(skeleton);
	}

	private void OnSkeletonDied()
	{
		_kills++;
		UpdateKillsUI();

		if (_kills >= _totalToSpawn)
		{
			SoundEffects.PlayWin(this);
			Input.MouseMode = Input.MouseModeEnum.Visible;
			if (_winPanel != null)
				_winPanel.Visible = true;
		}
	}

	private void UpdateKillsUI()
	{
		if (_killsLabel != null)
			_killsLabel.Text = $"Skeletons: {_kills} / {_totalToSpawn}";
	}
}
