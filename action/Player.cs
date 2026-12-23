using Godot;

public partial class Player : CharacterBody2D
{
	[Export]
	public float Speed = 200.0f;

	[Export]
	public int MaxHealth = 100;

	[Export]
	public float AttackCooldown = 0.22f;

	private int _currentHealth;
	private Sprite2D _sprite;
	private Sprite2D _crosshair;
	private Node2D _weaponPivot;
	private Sprite2D _equippedWeaponSprite;
	private Area2D _attackArea;
	private Polygon2D _slashVisual;
	private Area2D _hurtbox;
	private ProgressBar _healthBar;

	private Texture2D _idleTexture;
	private Texture2D _walkTexture;
	private static readonly Vector2 WalkScale = new(64.0f / 154.0f, 64.0f / 154.0f);
	private static readonly Vector2 WalkOffset = new(-2.0f, 10.5f);

	private double _walkTime = 0.0;
	private bool _canTakeDamage = true;
	private bool _canAttack = true;

	public override void _Ready()
	{
		_currentHealth = MaxHealth;
		_sprite = GetNode<Sprite2D>("Sprite2D");
		_idleTexture = _sprite.Texture ?? GD.Load<Texture2D>("res://action/sprite.png");
		_walkTexture = GD.Load<Texture2D>("res://action/moving.png");
		_hurtbox = GetNode<Area2D>("Hurtbox");
		_weaponPivot = GetNode<Node2D>("WeaponPivot");
		_attackArea = GetNode<Area2D>("WeaponPivot/AttackArea");
		if (HasNode("WeaponPivot/SlashVisual"))
			_slashVisual = GetNode<Polygon2D>("WeaponPivot/SlashVisual");

		// Αν έχεις βάλει το Crosshair node
		if (HasNode("Crosshair"))
		{
			_crosshair = GetNode<Sprite2D>("Crosshair");
			Input.MouseMode = Input.MouseModeEnum.Hidden;
		}

		// Βρίσκει το HealthBar μέσα από το UI CanvasLayer της σκηνής
		_healthBar = GetTree().Root.FindChild("HealthBar", true, false) as ProgressBar;
		if (_healthBar != null)
		{
			_healthBar.MaxValue = MaxHealth;
			_healthBar.Value = _currentHealth;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Κίνηση WASD
		Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		Velocity = direction * Speed;
		MoveAndSlide();

		// Κίνηση Crosshair & στροφή προς το ποντίκι
		Vector2 mousePos = GetGlobalMousePosition();
		if (_crosshair != null)
			_crosshair.GlobalPosition = mousePos;

		// Στροφή sprite ανάλογα με την κατεύθυνση κίνησης
		if (direction.X != 0)
			_sprite.FlipH = direction.X < 0;

		_weaponPivot.Rotation = (mousePos - GlobalPosition).Angle();

		if (_canAttack && Input.IsActionJustPressed("attack"))
		{
			PerformAttack();
		}

		// Animation περπατήματος (εναλλαγή sprite χωρίς κλίση αριστερά-δεξιά)
		_sprite.Rotation = 0.0f;
		if (direction != Vector2.Zero)
		{
			_walkTime += delta;
			bool useWalkFrame = ((int)(_walkTime / 0.14)) % 2 == 1;
			if (useWalkFrame && _walkTexture != null)
			{
				_sprite.Texture = _walkTexture;
				_sprite.Scale = WalkScale;
				_sprite.Position = new Vector2(_sprite.FlipH ? -WalkOffset.X : WalkOffset.X, WalkOffset.Y - 2.0f);
			}
			else
			{
				_sprite.Texture = _idleTexture;
				_sprite.Scale = Vector2.One;
				_sprite.Position = Vector2.Zero;
			}
		}
		else
		{
			_walkTime = 0.0;
			_sprite.Texture = _idleTexture;
			_sprite.Scale = Vector2.One;
			_sprite.Position = Vector2.Zero;
		}

		// Έλεγχος αν κάποιος σκελετός ακουμπάει τον Player
		if (_canTakeDamage)
		{
			foreach (Node2D body in _hurtbox.GetOverlappingBodies())
			{
				if (body.IsInGroup("enemies"))
				{
					TakeDamage(20); // Κόβει 20 HP (5 χτυπήματα μέχρι το 0)
					break;
				}
			}
		}
	}

	public override void _ExitTree()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	public void EquipWeapon(string weaponName, Texture2D texture)
	{
		if (_weaponPivot == null || texture == null)
			return;

		if (_equippedWeaponSprite == null)
		{
			_equippedWeaponSprite = new Sprite2D
			{
				Position = new Vector2(22, 0)
			};
			_weaponPivot.AddChild(_equippedWeaponSprite);
		}

		_equippedWeaponSprite.Texture = texture;
		float maxDim = Mathf.Max(texture.GetWidth(), texture.GetHeight());
		float scale = 30.0f / Mathf.Max(1.0f, maxDim);
		_equippedWeaponSprite.Scale = new Vector2(scale, scale);
	}

	private async void PerformAttack()
	{
		_canAttack = false;
		SoundEffects.PlaySwing(this);

		if (_slashVisual != null)
			_slashVisual.Visible = true;

		foreach (Node2D body in _attackArea.GetOverlappingBodies())
		{
			if (body is Skeleton skeleton)
			{
				skeleton.TakeHit();
			}
		}

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this) && _slashVisual != null)
			_slashVisual.Visible = false;

		double remainingCooldown = Mathf.Max(0.01, AttackCooldown - 0.1);
		await ToSignal(GetTree().CreateTimer(remainingCooldown), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_canAttack = true;
	}

	private async void TakeDamage(int amount)
	{
		_canTakeDamage = false;
		_currentHealth = Mathf.Max(0, _currentHealth - amount);
		SoundEffects.PlayHurt(this);

		if (_healthBar != null)
			_healthBar.Value = _currentHealth;

		// Αναβοσβήνει κόκκινος ο παίκτης για 1 δευτερόλεπτο
		_sprite.Modulate = new Color(1.0f, 0.3f, 0.3f);
		await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);

		if (!IsInstanceValid(this))
			return;

		_sprite.Modulate = Colors.White;
		_canTakeDamage = true;

		// Αν μηδενιστεί η ζωή, κάνει restart την πίστα
		if (_currentHealth <= 0)
		{
			GetTree().ReloadCurrentScene();
		}
	}
}
