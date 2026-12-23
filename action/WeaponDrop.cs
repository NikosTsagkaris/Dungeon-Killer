using Godot;
using System.IO;

public partial class WeaponDrop : Area2D
{
	private static readonly string[] WeaponPaths =
	{
		"res://assets/weapons/axe.png",
		"res://assets/weapons/bow.png",
		"res://assets/weapons/club.png",
		"res://assets/weapons/crossbow.png",
		"res://assets/weapons/dagger.png",
		"res://assets/weapons/katana.png",
		"res://assets/weapons/morning star.png",
		"res://assets/weapons/revolver.png",
		"res://assets/weapons/shield.png",
		"res://assets/weapons/sword.png"
	};

	private Sprite2D _sprite;
	private Texture2D _weaponTexture;
	private string _weaponName;
	private double _bobTime = 0.0;

	public Texture2D WeaponTexture => _weaponTexture;
	public string WeaponName => _weaponName;

	public static WeaponDrop CreateRandom(Vector2 worldPos)
	{
		int pick = GD.RandRange(0, WeaponPaths.Length - 1);
		string path = WeaponPaths[pick];
		var drop = new WeaponDrop
		{
			GlobalPosition = worldPos,
			_weaponTexture = GD.Load<Texture2D>(path),
			_weaponName = Path.GetFileNameWithoutExtension(path)
		};
		return drop;
	}

	public override void _Ready()
	{
		_sprite = new Sprite2D
		{
			Texture = _weaponTexture
		};

		if (_weaponTexture != null)
		{
			float maxDim = Mathf.Max(_weaponTexture.GetWidth(), _weaponTexture.GetHeight());
			float scale = 64.0f / Mathf.Max(1.0f, maxDim);
			_sprite.Scale = new Vector2(scale, scale);
		}

		AddChild(_sprite);

		var collision = new CollisionShape2D
		{
			Shape = new CircleShape2D { Radius = 34.0f }
		};
		AddChild(collision);

		BodyEntered += OnBodyEntered;
	}

	public override void _Process(double delta)
	{
		_bobTime += delta * 4.0;
		if (_sprite != null)
			_sprite.Position = new Vector2(0, Mathf.Sin((float)_bobTime) * 4.0f);
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player player && _weaponTexture != null)
		{
			player.CollectWeapon(_weaponName, _weaponTexture);
			SoundEffects.PlayPickup(this);
			QueueFree();
		}
	}
}
