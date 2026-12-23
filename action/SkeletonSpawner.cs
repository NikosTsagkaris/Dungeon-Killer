using Godot;
using System.Collections.Generic;
using System.Globalization;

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
	private Control _weaponCard;
	private TextureRect _weaponIcon;
	private Label _weaponNameLabel;
	private Texture2D _droppedWeaponTexture;
	private string _droppedWeaponName;
	private int _totalToSpawn;
	private int _totalSpawned;
	private int _dropSkeletonIndex;
	private int _kills;
	private int _wave = 1;
	private bool _hasUnopenedChest = false;
	private HudController _hud;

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
		_dropSkeletonIndex = _totalToSpawn > 0 ? GD.RandRange(0, _totalToSpawn - 1) : -1;
		_hud = GetTree().Root.FindChild("UI", true, false) as HudController;
		_killsLabel = GetTree().Root.FindChild("KillsLabel", true, false) as Label;
		_winPanel = GetTree().Root.FindChild("WinPanel", true, false) as Control;
		_weaponCard = GetTree().Root.FindChild("WeaponCard", true, false) as Control;
		_weaponIcon = GetTree().Root.FindChild("WeaponIcon", true, false) as TextureRect;
		_weaponNameLabel = GetTree().Root.FindChild("WeaponNameLabel", true, false) as Label;

		if (GetTree().Root.FindChild("NextWaveButton", true, false) is Button nextWave)
			nextWave.Pressed += StartNextWave;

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
		{
			skel.DropsWeapon = _totalSpawned == _dropSkeletonIndex;
			skel.Died += OnSkeletonDied;
		}
		_totalSpawned++;

		GetParent().AddChild(skeleton);
	}

	private void OnSkeletonDied(Vector2 deathPosition, bool dropsWeapon)
	{
		if (dropsWeapon)
		{
			_hasUnopenedChest = true;
			var chest = new ChestDrop
			{
				GlobalPosition = deathPosition
			};
			chest.ChestOpened += OnChestOpened;
			GetParent().CallDeferred(Node.MethodName.AddChild, chest);
		}

		_kills++;
		UpdateKillsUI();

		if (_kills >= _totalToSpawn && !_hasUnopenedChest)
		{
			TriggerVictory();
		}
	}

	private void OnChestOpened()
	{
		_hasUnopenedChest = false;
		if (_kills >= _totalToSpawn)
		{
			TriggerVictory();
		}
	}

	private void TriggerVictory()
	{
		SoundEffects.PlayWin(this);
		Input.MouseMode = Input.MouseModeEnum.Visible;
		ShowWeaponCard();
		if (_winPanel != null)
			_winPanel.Visible = true;
	}

	private void ShowWeaponCard()
	{
		if (_weaponCard == null || _droppedWeaponTexture == null)
			return;

		if (_weaponIcon != null)
			_weaponIcon.Texture = _droppedWeaponTexture;

		if (_weaponNameLabel != null && !string.IsNullOrEmpty(_droppedWeaponName))
			_weaponNameLabel.Text = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(_droppedWeaponName);

		_weaponCard.Visible = true;
	}

	private void UpdateKillsUI()
	{
		if (_killsLabel != null)
			_killsLabel.Text = $"Wave {_wave} | Skeletons: {_kills} / {_totalToSpawn}";
	}

	private void StartNextWave()
	{
		_wave++;
		SkeletonsPerDoor++;
		for (int i = 0; i < _spawnedPerDoor.Count; i++)
			_spawnedPerDoor[i] = 0;

		_totalToSpawn = _doors.Count * SkeletonsPerDoor;
		_totalSpawned = 0;
		_kills = 0;
		_hasUnopenedChest = false;
		_dropSkeletonIndex = _totalToSpawn > 0 ? GD.RandRange(0, _totalToSpawn - 1) : -1;

		if (_winPanel != null)
			_winPanel.Visible = false;

		_hud?.AddPotion(1);
		_hud?.RestoreGameplayCursor();
		UpdateKillsUI();
		_timer.Start();
	}
}
