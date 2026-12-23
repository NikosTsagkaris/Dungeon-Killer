using Godot;
using System;
using System.Globalization;

public enum ItemRarity
{
	Common,
	Uncommon,
	Rare,
	Epic,
	Legendary
}

public enum RewardKind
{
	Weapon,
	Helmet,
	Armor,
	Boots,
	Gloves,
	ExtraHealth
}

public enum EquipmentSlot
{
	None,
	Weapon,
	Helmet,
	Armor,
	Boots,
	Gloves
}

public enum MagicalPower
{
	None,
	Flame,
	Frost,
	Vampiric,
	Swiftness,
	Crushing
}

public sealed class LootItem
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

	public string Name { get; init; }
	public string RawWeaponKey { get; init; }
	public RewardKind Kind { get; init; }
	public EquipmentSlot Slot { get; init; }
	public ItemRarity Rarity { get; init; }
	public MagicalPower Power { get; init; }
	public int BonusValue { get; init; }
	public Texture2D Texture { get; init; }

	public Color GetRarityColor() => Rarity switch
	{
		ItemRarity.Common => new Color(0.72f, 0.69f, 0.62f, 1.0f),
		ItemRarity.Uncommon => new Color(0.32f, 0.78f, 0.36f, 1.0f),
		ItemRarity.Rare => new Color(0.28f, 0.56f, 0.95f, 1.0f),
		ItemRarity.Epic => new Color(0.68f, 0.35f, 0.92f, 1.0f),
		ItemRarity.Legendary => new Color(0.95f, 0.66f, 0.16f, 1.0f),
		_ => Colors.White
	};

	public string GetDescription()
	{
		return Kind switch
		{
			RewardKind.Weapon => Power == MagicalPower.None
				? $"Rarity: {Rarity}\n+{BonusValue} Weapon Power"
				: $"Rarity: {Rarity}\n+{BonusValue} Power | Magic: {Power}",
			RewardKind.Helmet => $"Rarity: {Rarity}\n+{BonusValue} Armor (Head)",
			RewardKind.Armor => $"Rarity: {Rarity}\n+{BonusValue} Armor (Body)",
			RewardKind.Boots => $"Rarity: {Rarity}\n+{BonusValue}% Move Speed (Feet)",
			RewardKind.Gloves => $"Rarity: {Rarity}\n+{BonusValue} Armor (Hands)",
			RewardKind.ExtraHealth => $"Rarity: {Rarity}\n+{BonusValue} Max HP & Heal",
			_ => Rarity.ToString()
		};
	}

	public static ItemRarity RollRarity()
	{
		int roll = GD.RandRange(1, 100);
		if (roll <= 40) return ItemRarity.Common;
		if (roll <= 70) return ItemRarity.Uncommon;
		if (roll <= 88) return ItemRarity.Rare;
		if (roll <= 97) return ItemRarity.Epic;
		return ItemRarity.Legendary;
	}

	public static int RarityMultiplier(ItemRarity rarity) => rarity switch
	{
		ItemRarity.Common => 1,
		ItemRarity.Uncommon => 2,
		ItemRarity.Rare => 3,
		ItemRarity.Epic => 4,
		ItemRarity.Legendary => 6,
		_ => 1
	};

	public static LootItem CreateRandomReward(RewardKind kind)
	{
		ItemRarity rarity = RollRarity();
		int mult = RarityMultiplier(rarity);

		switch (kind)
		{
			case RewardKind.Weapon:
			{
				string path = WeaponPaths[GD.RandRange(0, WeaponPaths.Length - 1)];
				string key = System.IO.Path.GetFileNameWithoutExtension(path);
				string baseName = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key);
				MagicalPower power = rarity >= ItemRarity.Uncommon
					? (MagicalPower)GD.RandRange(1, Enum.GetValues<MagicalPower>().Length - 1)
					: MagicalPower.None;

				string prefix = power == MagicalPower.None ? $"{rarity}" : $"{rarity} {power}";
				return new LootItem
				{
					Name = $"{prefix} {baseName}",
					RawWeaponKey = key,
					Kind = RewardKind.Weapon,
					Slot = EquipmentSlot.Weapon,
					Rarity = rarity,
					Power = power,
					BonusValue = mult * 2,
					Texture = GD.Load<Texture2D>(path)
				};
			}
			case RewardKind.Helmet:
				return new LootItem
				{
					Name = $"{rarity} Iron Helm",
					Kind = RewardKind.Helmet,
					Slot = EquipmentSlot.Helmet,
					Rarity = rarity,
					Power = MagicalPower.None,
					BonusValue = mult * 2,
					Texture = GD.Load<Texture2D>("res://assets/armor/helmet.png")
				};
			case RewardKind.Armor:
				return new LootItem
				{
					Name = $"{rarity} Dungeon Plate",
					Kind = RewardKind.Armor,
					Slot = EquipmentSlot.Armor,
					Rarity = rarity,
					Power = MagicalPower.None,
					BonusValue = mult * 3,
					Texture = GD.Load<Texture2D>("res://assets/armor/armor.png")
				};
			case RewardKind.Boots:
				return new LootItem
				{
					Name = $"{rarity} Dungeon Boots",
					Kind = RewardKind.Boots,
					Slot = EquipmentSlot.Boots,
					Rarity = rarity,
					Power = MagicalPower.None,
					BonusValue = mult * 8,
					Texture = GD.Load<Texture2D>("res://assets/armor/boots.png")
				};
			case RewardKind.Gloves:
				return new LootItem
				{
					Name = $"{rarity} Iron Gauntlets",
					Kind = RewardKind.Gloves,
					Slot = EquipmentSlot.Gloves,
					Rarity = rarity,
					Power = MagicalPower.None,
					BonusValue = mult * 2,
					Texture = GD.Load<Texture2D>("res://assets/armor/gloves.png")
				};
			default:
				return new LootItem
				{
					Name = $"{rarity} Vitality Vial",
					Kind = RewardKind.ExtraHealth,
					Slot = EquipmentSlot.None,
					Rarity = rarity,
					Power = MagicalPower.None,
					BonusValue = mult * 15,
					Texture = CreateBadgeTexture(new Color(0.82f, 0.22f, 0.26f, 1.0f))
				};
		}
	}

	private static Texture2D CreateBadgeTexture(Color fill)
	{
		var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
		img.Fill(Colors.Transparent);
		for (int y = 4; y < 28; y++)
		{
			for (int x = 4; x < 28; x++)
			{
				bool border = x == 4 || x == 27 || y == 4 || y == 27;
				img.SetPixel(x, y, border ? new Color(0.85f, 0.72f, 0.35f, 1.0f) : fill);
			}
		}
		return ImageTexture.CreateFromImage(img);
	}
}
