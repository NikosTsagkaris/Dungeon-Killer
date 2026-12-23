using Godot;

public partial class Player : CharacterBody2D
{
	[Export]
	public float Speed = 200.0f;

	[Export]
	public int MaxHealth = 100;

	[Export]
	public float AttackCooldown = 0.22f;

	[Export]
	public float RangedCooldown = 1.0f;

	private int _currentHealth;
	private int _armor = 0;
	private float _speedMultiplier = 1.0f;
	private Sprite2D _sprite;
	private Sprite2D _crosshair;
	private Node2D _weaponPivot;
	private Sprite2D _equippedWeaponSprite;
	private Area2D _attackArea;
	private CollisionShape2D _attackCollision;
	private Polygon2D _slashVisual;
	private Polygon2D _fistVisual;
	private Area2D _hurtbox;
	private ProgressBar _healthBar;
	private HudController _hud;

	private string _equippedWeaponName;
	private MagicalPower _equippedPower = MagicalPower.None;
	private int _equippedWeaponDamage = 1;
	private Vector2 _lastMoveDirection = Vector2.Right;
	private bool _isDashing = false;
	private Vector2 _dashVelocity = Vector2.Zero;
	private static readonly Vector2 UnarmedReachPos = new(28, 0);
	private static readonly Vector2 UnarmedReachSize = new(40, 44);
	private static readonly Vector2 MeleeReachPos = new(34, 0);
	private static readonly Vector2 MeleeReachSize = new(52, 52);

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
		_attackCollision = GetNode<CollisionShape2D>("WeaponPivot/AttackArea/CollisionShape2D");
		if (HasNode("WeaponPivot/SlashVisual"))
			_slashVisual = GetNode<Polygon2D>("WeaponPivot/SlashVisual");

		_fistVisual = new Polygon2D
		{
			Visible = false,
			Color = new Color(0.95f, 0.72f, 0.55f, 1.0f),
			Polygon = new[]
			{
				new Vector2(-6, -6),
				new Vector2(8, -7),
				new Vector2(10, 0),
				new Vector2(8, 7),
				new Vector2(-6, 6)
			}
		};
		_weaponPivot.AddChild(_fistVisual);

		// Αν έχεις βάλει το Crosshair node
		if (HasNode("Crosshair"))
		{
			_crosshair = GetNode<Sprite2D>("Crosshair");
			Input.MouseMode = Input.MouseModeEnum.Hidden;
		}

		// Βρίσκει το HealthBar & HUD μέσα από το UI CanvasLayer της σκηνής
		_hud = GetTree().Root.FindChild("UI", true, false) as HudController;
		_healthBar = GetTree().Root.FindChild("HealthBar", true, false) as ProgressBar;
		if (_healthBar != null)
		{
			_healthBar.MaxValue = MaxHealth;
			_healthBar.Value = _currentHealth;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Κίνηση WASD (ή Dash)
		Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		if (direction != Vector2.Zero)
			_lastMoveDirection = direction.Normalized();

		Velocity = _isDashing ? _dashVelocity : direction * (Speed * _speedMultiplier);
		MoveAndSlide();

		// Κίνηση Crosshair & στροφή προς το ποντίκι
		Vector2 mousePos = GetGlobalMousePosition();
		if (_crosshair != null)
			_crosshair.GlobalPosition = mousePos;

		// Στροφή sprite ανάλογα με την κατεύθυνση κίνησης
		if (direction.X != 0)
			_sprite.FlipH = direction.X < 0;

		_weaponPivot.Rotation = (mousePos - GlobalPosition).Angle();

		if (_canAttack && (_hud == null || !_hud.IsPanelOpen) && Input.IsActionJustPressed("attack"))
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

	public void SetArmor(int armor)
	{
		_armor = Mathf.Max(0, armor);
	}

	public void SetSpeedBonusPercent(int percent)
	{
		_speedMultiplier = 1.0f + Mathf.Max(0, percent) / 100.0f;
	}

	public void Heal(int amount)
	{
		_currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
		if (_healthBar != null)
			_healthBar.Value = _currentHealth;
	}

	public async void TriggerDash()
	{
		if (_isDashing)
			return;

		_isDashing = true;
		Vector2 dashDir = _lastMoveDirection != Vector2.Zero
			? _lastMoveDirection
			: (GetGlobalMousePosition() - GlobalPosition).Normalized();
		_dashVelocity = dashDir * (Speed * 3.2f);
		SoundEffects.PlaySwing(this);

		await ToSignal(GetTree().CreateTimer(0.16), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isDashing = false;
	}

	public void AddMaxHealthAndHeal(int amount)
	{
		MaxHealth += amount;
		_currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
		if (_healthBar != null)
		{
			_healthBar.MaxValue = MaxHealth;
			_healthBar.Value = _currentHealth;
		}
	}

	public void CollectWeapon(string weaponName, Texture2D texture)
	{
		_hud?.AddItem(weaponName, texture);
	}

	public void SetCrosshairVisible(bool visible)
	{
		if (_crosshair != null)
			_crosshair.Visible = visible;
	}

	public void EquipWeapon(string weaponName, Texture2D texture, MagicalPower power = MagicalPower.None, int bonusValue = 0)
	{
		if (_weaponPivot == null || texture == null)
			return;

		_equippedWeaponName = weaponName;
		_equippedPower = power;
		_equippedWeaponDamage = 1 + (bonusValue / 4);

		if (_equippedWeaponSprite == null)
		{
			_equippedWeaponSprite = new Sprite2D
			{
				Position = new Vector2(22, 0)
			};
			_weaponPivot.AddChild(_equippedWeaponSprite);
		}

		_equippedWeaponSprite.Visible = true;
		_equippedWeaponSprite.Texture = texture;
		_equippedWeaponSprite.Rotation = 0.0f;
		float maxDim = Mathf.Max(texture.GetWidth(), texture.GetHeight());
		float scale = 30.0f / Mathf.Max(1.0f, maxDim);
		_equippedWeaponSprite.Scale = new Vector2(scale, scale);

		UpdateAttackReach();
	}

	public void UnequipWeapon()
	{
		_equippedWeaponName = null;
		_equippedPower = MagicalPower.None;
		_equippedWeaponDamage = 1;
		if (_equippedWeaponSprite != null)
		{
			_equippedWeaponSprite.Texture = null;
			_equippedWeaponSprite.Visible = false;
			_equippedWeaponSprite.Rotation = 0.0f;
		}

		UpdateAttackReach();
	}

	private bool IsRangedWeapon()
	{
		if (string.IsNullOrEmpty(_equippedWeaponName))
			return false;

		string lower = _equippedWeaponName.ToLowerInvariant();
		return lower == "bow" || lower == "crossbow" || lower == "revolver";
	}

	private void UpdateAttackReach()
	{
		if (_attackCollision?.Shape is RectangleShape2D rect)
		{
			bool hasMeleeWeapon = !string.IsNullOrEmpty(_equippedWeaponName) && !IsRangedWeapon();
			_attackCollision.Position = hasMeleeWeapon ? MeleeReachPos : UnarmedReachPos;
			rect.Size = hasMeleeWeapon ? MeleeReachSize : UnarmedReachSize;
		}
	}

	private async void PerformAttack()
	{
		_canAttack = false;
		float activeCooldown = _equippedPower == MagicalPower.Swiftness ? 0.13f : AttackCooldown;

		if (IsRangedWeapon())
		{
			SoundEffects.PlayShoot(this);
			Vector2 shootDir = (GetGlobalMousePosition() - GlobalPosition).Normalized();
			bool isBullet = _equippedWeaponName.ToLowerInvariant() == "revolver";
			float rangedCd = isBullet ? 0.45f : RangedCooldown;
			Projectile proj = Projectile.Create(GlobalPosition + shootDir * 24.0f, shootDir, isBullet, _equippedWeaponDamage, _equippedPower, this);
			GetParent().AddChild(proj);

			await ToSignal(GetTree().CreateTimer(rangedCd), SceneTreeTimer.SignalName.Timeout);
			if (IsInstanceValid(this))
				_canAttack = true;
			return;
		}

		SoundEffects.PlaySwing(this);

		bool hasWeapon = !string.IsNullOrEmpty(_equippedWeaponName);
		if (hasWeapon)
		{
			if (_slashVisual != null)
				_slashVisual.Visible = true;

			if (_equippedWeaponSprite != null)
			{
				_equippedWeaponSprite.Rotation = -0.9f;
				var tween = CreateTween();
				tween.TweenProperty(_equippedWeaponSprite, "rotation", 0.9f, 0.12f);
			}
		}
		else if (_fistVisual != null)
		{
			_fistVisual.Position = new Vector2(18, 0);
			_fistVisual.Visible = true;
			var tween = CreateTween();
			tween.TweenProperty(_fistVisual, "position", new Vector2(36, 0), 0.08f);
		}

		foreach (Node2D body in _attackArea.GetOverlappingBodies())
		{
			if (body is Skeleton skeleton)
			{
				skeleton.TakeHit(_equippedWeaponDamage, _equippedPower, this);
			}
		}

		await ToSignal(GetTree().CreateTimer(0.12), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
		{
			if (_slashVisual != null)
				_slashVisual.Visible = false;
			if (_fistVisual != null)
				_fistVisual.Visible = false;
			if (_equippedWeaponSprite != null)
				_equippedWeaponSprite.Rotation = 0.0f;
		}

		double remainingCooldown = Mathf.Max(0.01, activeCooldown - 0.12);
		await ToSignal(GetTree().CreateTimer(remainingCooldown), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_canAttack = true;
	}

	private async void TakeDamage(int amount)
	{
		_canTakeDamage = false;
		int finalDamage = Mathf.Max(5, amount - _armor);
		_currentHealth = Mathf.Max(0, _currentHealth - finalDamage);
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
