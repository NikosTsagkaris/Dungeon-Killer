using Godot;

public partial class Skeleton : CharacterBody2D
{
	[Signal]
	public delegate void DiedEventHandler(Vector2 deathPosition, bool dropsWeapon);

	public bool DropsWeapon { get; set; } = false;

	[Export]
	public float Speed = 30.0f;

	[Export]
	public int MaxHits = 5;

	[Export]
	public float KnockbackStrength = 220.0f; // Πόσο πίσω πετάγεται στο χτύπημα

	[Export]
	public float KnockupHeight = 16.0f; // Πόσο ψηλά ανασηκώνεται (knockup)

	private int _currentHits;
	private Node2D _player;
	private Sprite2D _sprite;
	private double _wobbleTime = 0.0;
	private bool _isDying = false;
	private float _speedMultiplier = 1.0f;

	private Vector2 _knockbackVelocity = Vector2.Zero;
	private float _knockupOffset = 0.0f;

	public override void _Ready()
	{
		_currentHits = MaxHits;
		_sprite = GetNode<Sprite2D>("Sprite2D");
		_player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		_wobbleTime = GD.RandRange(0.0, 10.0);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player == null || !IsInstanceValid(_player))
			return;

		float distanceToPlayer = GlobalPosition.DistanceTo(_player.GlobalPosition);
		Vector2 direction = (_player.GlobalPosition - GlobalPosition).Normalized();

		// Αν έχει δεχτεί χτύπημα, υπερισχύει προσωρινά το knockback αντί για το περπάτημα
		if (_knockbackVelocity.Length() > 10.0f)
		{
			Velocity = _knockbackVelocity;
			_knockbackVelocity = _knockbackVelocity.Lerp(Vector2.Zero, (float)delta * 12.0f);
		}
		else
		{
			_knockbackVelocity = Vector2.Zero;
			Velocity = direction * (Speed * _speedMultiplier);
		}

		MoveAndSlide();

		if (direction.X != 0)
			_sprite.FlipH = direction.X < 0;

		// Επαναφέρει ομαλά το ύψος του knockup στο 0
		_knockupOffset = Mathf.Lerp(_knockupOffset, 0.0f, (float)delta * 10.0f);

		// Περπάτημα (χωρίς κλίση αριστερά-δεξιά, με ελαφρύ step & squash/stretch) + ύψος knockup
		_wobbleTime += delta * 9.0;
		_sprite.Rotation = 0.0f;
		float stepWave = Mathf.Abs(Mathf.Sin((float)_wobbleTime));
		float walkBounce = stepWave * 3.0f;
		float squash = (stepWave - 0.5f) * 0.04f;
		_sprite.Scale = new Vector2(0.5f - squash, 0.5f + squash);
		_sprite.Position = new Vector2(0, -(walkBounce + _knockupOffset));
	}

	public async void TakeHit(int damage = 1, MagicalPower power = MagicalPower.None, Player attacker = null)
	{
		if (_isDying)
			return;

		_currentHits -= Mathf.Max(1, damage);
		if (_currentHits <= 0)
			_isDying = true;

		SoundEffects.PlayHit(this);

		// Vampiric heals attacker on hit
		if (power == MagicalPower.Vampiric && attacker != null && IsInstanceValid(attacker))
		{
			attacker.Heal(4);
		}

		// Εφαρμόζει το Knockup (ανασήκωμα) και το Knockback (σπρώξιμο μακριά από τον Player)
		_knockupOffset = KnockupHeight;
		if (_player != null && IsInstanceValid(_player))
		{
			Vector2 pushDir = (GlobalPosition - _player.GlobalPosition).Normalized();
			float kb = power == MagicalPower.Crushing ? KnockbackStrength * 1.9f : KnockbackStrength;
			_knockbackVelocity = pushDir * kb;
		}

		_sprite.Modulate = power == MagicalPower.Frost
			? new Color(0.45f, 0.8f, 1.0f)
			: new Color(1.0f, 0.3f, 0.3f);

		if (power == MagicalPower.Frost)
			ApplyFrostSlow();

		if (power == MagicalPower.Flame && !_isDying)
			ApplyFlameBurn();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		if (!IsInstanceValid(this))
			return;

		_sprite.Modulate = _speedMultiplier < 1.0f ? new Color(0.65f, 0.85f, 1.0f) : Colors.White;

		if (_currentHits <= 0)
		{
			EmitSignal(SignalName.Died, GlobalPosition, DropsWeapon);
			QueueFree();
		}
	}

	private async void ApplyFrostSlow()
	{
		_speedMultiplier = 0.5f;
		await ToSignal(GetTree().CreateTimer(2.0), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
		{
			_speedMultiplier = 1.0f;
			_sprite.Modulate = Colors.White;
		}
	}

	private async void ApplyFlameBurn()
	{
		await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDying)
			return;

		TakeHit(1, MagicalPower.None, null);
	}
}
