using Godot;

public partial class Projectile : Area2D
{
	private Vector2 _direction;
	private float _speed;
	private bool _isBullet;
	private int _damage = 1;
	private MagicalPower _power = MagicalPower.None;
	private Player _owner;
	private double _lifetime = 2.0;

	public static Projectile Create(Vector2 startPos, Vector2 direction, bool isBullet = false, int damage = 1, MagicalPower power = MagicalPower.None, Player owner = null)
	{
		return new Projectile
		{
			GlobalPosition = startPos,
			_direction = direction.Normalized(),
			_speed = isBullet ? 700.0f : 520.0f,
			_isBullet = isBullet,
			_damage = Mathf.Max(1, damage),
			_power = power,
			_owner = owner,
			Rotation = direction.Angle()
		};
	}

	public override void _Ready()
	{
		if (_isBullet)
		{
			var bullet = new Polygon2D
			{
				Color = new Color(1.0f, 0.85f, 0.3f, 1.0f),
				Polygon = new[]
				{
					new Vector2(-5, -2),
					new Vector2(6, -2),
					new Vector2(8, 0),
					new Vector2(6, 2),
					new Vector2(-5, 2)
				}
			};
			AddChild(bullet);
		}
		else
		{
			// Arrow shaft + arrowhead + fletching
			var shaft = new Polygon2D
			{
				Color = new Color(0.62f, 0.42f, 0.22f, 1.0f),
				Polygon = new[]
				{
					new Vector2(-14, -1.5f),
					new Vector2(10, -1.5f),
					new Vector2(10, 1.5f),
					new Vector2(-14, 1.5f)
				}
			};
			AddChild(shaft);

			var head = new Polygon2D
			{
				Color = new Color(0.85f, 0.88f, 0.92f, 1.0f),
				Polygon = new[]
				{
					new Vector2(8, -4),
					new Vector2(18, 0),
					new Vector2(8, 4)
				}
			};
			AddChild(head);

			var fletching = new Polygon2D
			{
				Color = new Color(0.85f, 0.25f, 0.22f, 1.0f),
				Polygon = new[]
				{
					new Vector2(-16, -4),
					new Vector2(-10, -1.5f),
					new Vector2(-10, 1.5f),
					new Vector2(-16, 4)
				}
			};
			AddChild(fletching);
		}

		var collision = new CollisionShape2D
		{
			Shape = new CircleShape2D { Radius = 6.0f }
		};
		AddChild(collision);

		BodyEntered += OnBodyEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		GlobalPosition += _direction * _speed * (float)delta;
		_lifetime -= delta;
		if (_lifetime <= 0.0)
			QueueFree();
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player)
			return;

		if (body is Skeleton skeleton)
		{
			skeleton.TakeHit(_damage, _power, _owner);
			QueueFree();
		}
		else if (body is StaticBody2D)
		{
			QueueFree();
		}
	}
}
