using Godot;
using System.Collections.Generic;
using System.Globalization;

public partial class HudController : CanvasLayer
{
	private readonly List<LootItem> _items = new();
	private LootItem _equippedWeapon;
	private LootItem _equippedHelmet;
	private LootItem _equippedArmor;
	private LootItem _equippedBoots;
	private LootItem _equippedGloves;

	private Button _slotQ;
	private Button _slotR;
	private Button _slotI;
	private Button _slotC;

	private Control _inventoryPanel;
	private Label _emptyInventoryLabel;
	private GridContainer _itemsGrid;
	private Button _closeInventoryButton;

	private Control _characterPanel;
	private TextureRect _heroWeaponPreview;
	private Label _equippedWeaponLabel;
	private Button _unequipButton;
	private VBoxContainer _availableWeaponsList;
	private Label _noWeaponsLabel;
	private Button _closeCharacterButton;

	private Control _chestPanel;
	private HBoxContainer _chestCardsHBox;
	private ChestDrop _activeChest;

	private Control _winPanel;
	private Player _player;
	private int _potions = 1;
	private double _dashCooldownRemaining = 0.0;
	private const double DashCooldown = 3.0;

	public bool IsPanelOpen =>
		(_inventoryPanel != null && _inventoryPanel.Visible) ||
		(_characterPanel != null && _characterPanel.Visible) ||
		(_chestPanel != null && _chestPanel.Visible);

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_winPanel = GetNodeOrNull<Control>("WinPanel");

		_slotQ = GetNode<Button>("BottomBar/HBoxContainer/SlotQ");
		_slotR = GetNode<Button>("BottomBar/HBoxContainer/SlotR");
		_slotI = GetNode<Button>("BottomBar/HBoxContainer/SlotI");
		_slotC = GetNode<Button>("BottomBar/HBoxContainer/SlotC");

		_inventoryPanel = GetNode<Control>("InventoryPanel");
		_emptyInventoryLabel = GetNode<Label>("InventoryPanel/VBoxContainer/EmptyLabel");
		_itemsGrid = GetNode<GridContainer>("InventoryPanel/VBoxContainer/ItemsGrid");
		_closeInventoryButton = GetNode<Button>("InventoryPanel/VBoxContainer/Header/CloseInventoryButton");

		_characterPanel = GetNode<Control>("CharacterPanel");
		_heroWeaponPreview = GetNode<TextureRect>("CharacterPanel/VBoxContainer/ContentHBox/HeroBox/HeroCenter/HeroWeaponPreview");
		_equippedWeaponLabel = GetNode<Label>("CharacterPanel/VBoxContainer/ContentHBox/EquipBox/EquippedLabel");
		_unequipButton = GetNode<Button>("CharacterPanel/VBoxContainer/ContentHBox/EquipBox/UnequipButton");
		_availableWeaponsList = GetNode<VBoxContainer>("CharacterPanel/VBoxContainer/ContentHBox/EquipBox/AvailableWeaponsList");
		_noWeaponsLabel = GetNode<Label>("CharacterPanel/VBoxContainer/ContentHBox/EquipBox/NoWeaponsLabel");
		_closeCharacterButton = GetNode<Button>("CharacterPanel/VBoxContainer/Header/CloseCharacterButton");

		_chestPanel = GetNode<Control>("ChestPanel");
		_chestCardsHBox = GetNode<HBoxContainer>("ChestPanel/VBoxContainer/CardsHBox");

		_slotQ.Pressed += UsePotion;
		_slotR.Pressed += UseDash;
		_slotI.Pressed += ToggleInventory;
		_slotC.Pressed += ToggleCharacter;
		_closeInventoryButton.Pressed += CloseAllPanels;
		_closeCharacterButton.Pressed += CloseAllPanels;
		_unequipButton.Pressed += UnequipCurrentWeapon;

		UpdateActionBarButtons();
		RefreshInventoryUI();
		RefreshCharacterUI();
	}

	public override void _Process(double delta)
	{
		if (_dashCooldownRemaining > 0.0 && !GetTree().Paused)
		{
			_dashCooldownRemaining = Mathf.Max(0.0, _dashCooldownRemaining - delta);
			UpdateActionBarButtons();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if ((_winPanel != null && _winPanel.Visible) || (_chestPanel != null && _chestPanel.Visible))
				return;

			if (keyEvent.Keycode == Key.Q && !IsPanelOpen)
			{
				UsePotion();
				GetViewport().SetInputAsHandled();
			}
			else if (keyEvent.Keycode == Key.R && !IsPanelOpen)
			{
				UseDash();
				GetViewport().SetInputAsHandled();
			}
			else if (keyEvent.Keycode == Key.I)
			{
				ToggleInventory();
				GetViewport().SetInputAsHandled();
			}
			else if (keyEvent.Keycode == Key.C)
			{
				ToggleCharacter();
				GetViewport().SetInputAsHandled();
			}
			else if (keyEvent.Keycode == Key.Escape && IsPanelOpen)
			{
				CloseAllPanels();
				GetViewport().SetInputAsHandled();
			}
		}
	}

	public void OpenChestChoices(ChestDrop chest)
	{
		_activeChest = chest;
		_inventoryPanel.Visible = false;
		_characterPanel.Visible = false;
		_chestPanel.Visible = true;

		GetTree().Paused = true;
		UpdateCursorState();

		foreach (Node child in _chestCardsHBox.GetChildren())
			child.QueueFree();

		RewardKind[] armorKinds = { RewardKind.Helmet, RewardKind.Armor, RewardKind.Boots, RewardKind.Gloves };
		RewardKind slot2Kind = armorKinds[GD.RandRange(0, armorKinds.Length - 1)];

		var choices = new[]
		{
			LootItem.CreateRandomReward(RewardKind.Weapon),
			LootItem.CreateRandomReward(slot2Kind),
			LootItem.CreateRandomReward(GD.RandRange(0, 1) == 0 ? RewardKind.ExtraHealth : RewardKind.Weapon)
		};

		foreach (LootItem choice in choices)
		{
			_chestCardsHBox.AddChild(BuildChestCard(choice));
		}
	}

	private Control BuildChestCard(LootItem item)
	{
		Color rarityColor = item.GetRarityColor();
		var cardStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.09f, 0.07f, 0.06f, 0.98f),
			BorderColor = rarityColor,
			BorderWidthLeft = 3,
			BorderWidthTop = 3,
			BorderWidthRight = 3,
			BorderWidthBottom = 3,
			ContentMarginLeft = 10,
			ContentMarginTop = 10,
			ContentMarginRight = 10,
			ContentMarginBottom = 10
		};

		var card = new PanelContainer
		{
			CustomMinimumSize = new Vector2(175, 235)
		};
		card.AddThemeStyleboxOverride("panel", cardStyle);

		var vbox = new VBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		vbox.AddThemeConstantOverride("separation", 8);
		card.AddChild(vbox);

		var rarityLabel = new Label
		{
			Text = $"[{item.Rarity}]",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		rarityLabel.AddThemeColorOverride("font_color", rarityColor);
		rarityLabel.AddThemeFontSizeOverride("font_size", 15);
		vbox.AddChild(rarityLabel);

		var icon = new TextureRect
		{
			Texture = item.Texture,
			CustomMinimumSize = new Vector2(72, 72),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
		};
		vbox.AddChild(icon);

		var nameLabel = new Label
		{
			Text = item.Name,
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.Word
		};
		nameLabel.AddThemeFontSizeOverride("font_size", 15);
		vbox.AddChild(nameLabel);

		var descLabel = new Label
		{
			Text = item.GetDescription(),
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.Word
		};
		descLabel.AddThemeColorOverride("font_color", new Color(0.8f, 0.76f, 0.68f, 1.0f));
		descLabel.AddThemeFontSizeOverride("font_size", 12);
		vbox.AddChild(descLabel);

		var pickBtn = new Button
		{
			Text = "Take"
		};
		pickBtn.Pressed += () => OnChestRewardChosen(item);
		vbox.AddChild(pickBtn);

		return card;
	}

	private void OnChestRewardChosen(LootItem item)
	{
		if (item.Kind == RewardKind.ExtraHealth)
		{
			_player?.AddMaxHealthAndHeal(item.BonusValue);
		}
		else
		{
			bool slotEmpty = item.Slot switch
			{
				EquipmentSlot.Weapon => _equippedWeapon == null,
				EquipmentSlot.Helmet => _equippedHelmet == null,
				EquipmentSlot.Armor => _equippedArmor == null,
				EquipmentSlot.Boots => _equippedBoots == null,
				EquipmentSlot.Gloves => _equippedGloves == null,
				_ => false
			};

			if (slotEmpty)
			{
				EquipLootItem(item);
			}
			else
			{
				_items.Add(item);
			}
		}

		_chestPanel.Visible = false;
		GetTree().Paused = false;
		UpdateCursorState();

		RefreshInventoryUI();
		RefreshCharacterUI();

		if (_activeChest != null && IsInstanceValid(_activeChest))
		{
			_activeChest.CompleteAndRemove();
			_activeChest = null;
		}
	}

	public void AddPotion(int count = 1)
	{
		_potions += count;
		UpdateActionBarButtons();
	}

	public void RestoreGameplayCursor()
	{
		_inventoryPanel.Visible = false;
		_characterPanel.Visible = false;
		_chestPanel.Visible = false;
		UpdateCursorState();
	}

	private void UsePotion()
	{
		if (_potions <= 0 || _player == null || GetTree().Paused)
			return;

		_potions--;
		_player.Heal(35);
		SoundEffects.PlayPickup(this);
		UpdateActionBarButtons();
	}

	private void UseDash()
	{
		if (_dashCooldownRemaining > 0.0 || _player == null || GetTree().Paused)
			return;

		_dashCooldownRemaining = DashCooldown;
		_player.TriggerDash();
		UpdateActionBarButtons();
	}

	private void UpdateActionBarButtons()
	{
		_slotQ.Text = $"[Q]\nPotion ({_potions})";
		_slotQ.Disabled = _potions <= 0;

		if (_dashCooldownRemaining > 0.0)
		{
			_slotR.Text = $"[R]\n{_dashCooldownRemaining:0.0}s";
			_slotR.Disabled = true;
		}
		else
		{
			_slotR.Text = "[R]\nDash";
			_slotR.Disabled = false;
		}
	}

	public void AddItem(string rawName, Texture2D texture)
	{
		if (texture == null)
			return;

		string displayName = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(rawName ?? "Weapon");
		_items.Add(new LootItem
		{
			Name = displayName,
			RawWeaponKey = rawName,
			Kind = RewardKind.Weapon,
			Slot = EquipmentSlot.Weapon,
			Rarity = ItemRarity.Common,
			Power = MagicalPower.None,
			BonusValue = 2,
			Texture = texture
		});
		RefreshInventoryUI();
		RefreshCharacterUI();
	}

	public void ToggleInventory()
	{
		if ((_winPanel != null && _winPanel.Visible) || (_chestPanel != null && _chestPanel.Visible))
			return;

		bool nextState = !_inventoryPanel.Visible;
		_inventoryPanel.Visible = nextState;
		if (nextState)
			_characterPanel.Visible = false;

		UpdateCursorState();
	}

	public void ToggleCharacter()
	{
		if ((_winPanel != null && _winPanel.Visible) || (_chestPanel != null && _chestPanel.Visible))
			return;

		bool nextState = !_characterPanel.Visible;
		_characterPanel.Visible = nextState;
		if (nextState)
			_inventoryPanel.Visible = false;

		UpdateCursorState();
	}

	public void CloseAllPanels()
	{
		_inventoryPanel.Visible = false;
		_characterPanel.Visible = false;
		UpdateCursorState();
	}

	private void EquipLootItem(LootItem item)
	{
		_items.Remove(item);

		switch (item.Slot)
		{
			case EquipmentSlot.Weapon:
				if (_equippedWeapon != null)
					_items.Add(_equippedWeapon);
				_equippedWeapon = item;
				_player?.EquipWeapon(item.RawWeaponKey ?? item.Name, item.Texture, item.Power, item.BonusValue);
				break;

			case EquipmentSlot.Helmet:
				if (_equippedHelmet != null)
					_items.Add(_equippedHelmet);
				_equippedHelmet = item;
				ApplyPlayerGearStats();
				break;

			case EquipmentSlot.Armor:
				if (_equippedArmor != null)
					_items.Add(_equippedArmor);
				_equippedArmor = item;
				ApplyPlayerGearStats();
				break;

			case EquipmentSlot.Boots:
				if (_equippedBoots != null)
					_items.Add(_equippedBoots);
				_equippedBoots = item;
				ApplyPlayerGearStats();
				break;

			case EquipmentSlot.Gloves:
				if (_equippedGloves != null)
					_items.Add(_equippedGloves);
				_equippedGloves = item;
				ApplyPlayerGearStats();
				break;
		}

		SoundEffects.PlayPickup(this);
		RefreshInventoryUI();
		RefreshCharacterUI();
	}

	private void UnequipCurrentWeapon()
	{
		if (_equippedWeapon != null)
		{
			_items.Add(_equippedWeapon);
			_equippedWeapon = null;
			_player?.UnequipWeapon();
		}
		RefreshInventoryUI();
		RefreshCharacterUI();
	}

	private void ApplyPlayerGearStats()
	{
		int totalArmor = (_equippedHelmet?.BonusValue ?? 0) + (_equippedArmor?.BonusValue ?? 0) + (_equippedGloves?.BonusValue ?? 0);
		int speedBonusPercent = _equippedBoots?.BonusValue ?? 0;
		_player?.SetArmor(totalArmor);
		_player?.SetSpeedBonusPercent(speedBonusPercent);
	}

	private void UpdateCursorState()
	{
		bool uiVisible = IsPanelOpen || (_winPanel != null && _winPanel.Visible);
		Input.MouseMode = uiVisible ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
		_player?.SetCrosshairVisible(!uiVisible);
	}

	private void RefreshInventoryUI()
	{
		foreach (Node child in _itemsGrid.GetChildren())
			child.QueueFree();

		_emptyInventoryLabel.Visible = _items.Count == 0;
		_itemsGrid.Visible = _items.Count > 0;

		foreach (LootItem item in _items)
		{
			var cardStyle = new StyleBoxFlat
			{
				BgColor = new Color(0.09f, 0.07f, 0.06f, 0.96f),
				BorderColor = item.GetRarityColor(),
				BorderWidthLeft = 2,
				BorderWidthTop = 2,
				BorderWidthRight = 2,
				BorderWidthBottom = 2,
				ContentMarginLeft = 6,
				ContentMarginTop = 6,
				ContentMarginRight = 6,
				ContentMarginBottom = 6
			};

			var card = new PanelContainer
			{
				CustomMinimumSize = new Vector2(102, 112)
			};
			card.AddThemeStyleboxOverride("panel", cardStyle);

			var vbox = new VBoxContainer
			{
				Alignment = BoxContainer.AlignmentMode.Center
			};
			vbox.AddThemeConstantOverride("separation", 4);
			card.AddChild(vbox);

			var icon = new TextureRect
			{
				Texture = item.Texture,
				CustomMinimumSize = new Vector2(52, 52),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
			};
			vbox.AddChild(icon);

			var nameLabel = new Label
			{
				Text = item.Name,
				HorizontalAlignment = HorizontalAlignment.Center,
				AutowrapMode = TextServer.AutowrapMode.Word
			};
			nameLabel.AddThemeFontSizeOverride("font_size", 12);
			vbox.AddChild(nameLabel);

			string cmpText = GetComparisonText(item, out Color cmpColor);
			if (!string.IsNullOrEmpty(cmpText))
			{
				var cmpLabel = new Label
				{
					Text = cmpText,
					HorizontalAlignment = HorizontalAlignment.Center
				};
				cmpLabel.AddThemeColorOverride("font_color", cmpColor);
				cmpLabel.AddThemeFontSizeOverride("font_size", 12);
				vbox.AddChild(cmpLabel);
			}

			_itemsGrid.AddChild(card);
		}
	}

	private string GetComparisonText(LootItem item, out Color color)
	{
		LootItem current = item.Slot switch
		{
			EquipmentSlot.Weapon => _equippedWeapon,
			EquipmentSlot.Helmet => _equippedHelmet,
			EquipmentSlot.Armor => _equippedArmor,
			EquipmentSlot.Boots => _equippedBoots,
			EquipmentSlot.Gloves => _equippedGloves,
			_ => null
		};

		if (current == null)
		{
			color = new Color(0.95f, 0.78f, 0.35f, 1.0f);
			return "[New]";
		}

		int diff = item.BonusValue - current.BonusValue;
		if (diff > 0)
		{
			color = new Color(0.35f, 0.88f, 0.4f, 1.0f);
			return $"(+{diff})";
		}
		if (diff < 0)
		{
			color = new Color(0.9f, 0.35f, 0.35f, 1.0f);
			return $"({diff})";
		}

		color = new Color(0.65f, 0.62f, 0.58f, 1.0f);
		return "(=)";
	}

	private void RefreshCharacterUI()
	{
		foreach (Node child in _availableWeaponsList.GetChildren())
			child.QueueFree();

		string weaponTxt = _equippedWeapon != null ? _equippedWeapon.Name : "None";
		string helmTxt = _equippedHelmet != null ? _equippedHelmet.Name : "None";
		string armorTxt = _equippedArmor != null ? _equippedArmor.Name : "None";
		string bootsTxt = _equippedBoots != null ? _equippedBoots.Name : "None";
		string glovesTxt = _equippedGloves != null ? _equippedGloves.Name : "None";
		_equippedWeaponLabel.Text = $"Weapon: {weaponTxt}\nHelmet: {helmTxt}\nArmor: {armorTxt}\nBoots: {bootsTxt}\nGloves: {glovesTxt}";

		if (_equippedWeapon != null)
		{
			_heroWeaponPreview.Texture = _equippedWeapon.Texture;
			_heroWeaponPreview.Visible = true;
			_unequipButton.Visible = true;
		}
		else
		{
			_heroWeaponPreview.Texture = null;
			_heroWeaponPreview.Visible = false;
			_unequipButton.Visible = false;
		}

		_noWeaponsLabel.Visible = _items.Count == 0;

		foreach (LootItem item in _items)
		{
			if (item.Slot == EquipmentSlot.None)
				continue;

			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 8);

			var icon = new TextureRect
			{
				Texture = item.Texture,
				CustomMinimumSize = new Vector2(28, 28),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
			};
			row.AddChild(icon);

			string cmpText = GetComparisonText(item, out Color cmpColor);
			var label = new Label
			{
				Text = string.IsNullOrEmpty(cmpText) ? item.Name : $"{item.Name} {cmpText}",
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
			};
			label.AddThemeColorOverride("font_color", cmpColor);
			row.AddChild(label);

			var equipBtn = new Button
			{
				Text = "Equip"
			};
			equipBtn.Pressed += () => EquipLootItem(item);
			row.AddChild(equipBtn);

			_availableWeaponsList.AddChild(row);
		}
	}
}
