using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TheLastHerbalist;

public class Game1 : Game
{
    // Внутреннее «пиксельное» разрешение игры
    public const int VirtualWidth = 320;
    public const int VirtualHeight = 180;

    // Какие листы персонажей используем (имена файлов из Assets/Characters)
    private const string PlayerSkin = "Villager3";
    private const string GannaSkin = "OldWoman";

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _renderTarget;
    private Texture2D _pixel;
    private UiText _text;

    private World _world;
    private Farm _farm;
    private Player _player;
    private Camera _camera;
    private Inventory _inventory;
    private readonly List<Npc> _npcs = new();
    private readonly List<DrawItem> _drawItems = new();
    private readonly BrewingMenu _brewing = new();
    private readonly DialogueBox _dialogue = new();
    private readonly Journal _journal = new();

    private int _selectedSlot;
    private float _fade;      // затемнение после сна
    private float _time;      // общее время, для анимаций

    private string _message;
    private float _messageTimer;

    private KeyboardState _keyboard;
    private KeyboardState _prevKeyboard;
    private int _prevWheel;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        _graphics.ApplyChanges();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _renderTarget = new RenderTarget2D(GraphicsDevice, VirtualWidth, VirtualHeight);

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        // Шрифт ищем рядом с exe, а если нет — в папке проекта
        string fontPath = Path.Combine(AppContext.BaseDirectory, "Fonts", "main.ttf");
        if (!File.Exists(fontPath))
            fontPath = Path.Combine("Fonts", "main.ttf");
        _text = new UiText(fontPath);

        _world = new World(60, 40);
        _world.LoadContent(GraphicsDevice);
        _farm = new Farm(_world);
        _player = new Player(_world.PlayerStart);
        _player.Sprite = new CharacterSprite(Assets.Load(GraphicsDevice, $"Characters/{PlayerSkin}.png"));
        _camera = new Camera();
        _camera.Snap(_player.Center, _world);

        // Жители деревни
        _npcs.Add(Npc.CreateGanna(new Vector2(35 * World.TileSize, 24 * World.TileSize)));
        _npcs[0].Sprite = new CharacterSprite(Assets.Load(GraphicsDevice, $"Characters/{GannaSkin}.png"));

        // Стартовый инвентарь
        _inventory = new Inventory();
        _inventory.Add(Items.Hoe);
        _inventory.Add(Items.WateringCan);
        _inventory.Add(Items.ChamomileSeeds, 5);
        _inventory.Add(Items.MintSeeds, 5);
        _inventory.Add(Items.WormwoodSeeds, 3);

        _prevWheel = Mouse.GetState().ScrollWheelValue;

        // Если есть сохранение, продолжаем с него
        var save = SaveSystem.Load();
        if (save != null)
        {
            ApplySaveData(save);
            ShowMessage("Игра загружена");
        }
    }

    private bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && _prevKeyboard.IsKeyUp(key);

    private void ShowMessage(string text)
    {
        _message = text;
        _messageTimer = 2.5f;
    }

    protected override void Update(GameTime gameTime)
    {
        _keyboard = Keyboard.GetState();
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Диалог и котёл забирают управление на себя
        if (_dialogue.IsOpen)
        {
            UpdateDialogue();
            FinishUpdate(gameTime, dt);
            return;
        }

        if (_brewing.IsOpen)
        {
            UpdateBrewing();
            FinishUpdate(gameTime, dt);
            return;
        }

        if (_journal.IsOpen)
        {
            if (Pressed(Keys.Escape) || Pressed(Keys.J))
                _journal.Close();
            FinishUpdate(gameTime, dt);
            return;
        }

        if (Pressed(Keys.Escape))
            Exit();

        if (Pressed(Keys.J))
            _journal.Open();

        if (Pressed(Keys.F5))
            SaveGame("Игра сохранена");

        // Выбор слота: цифры 1–9 или колёсико мыши
        for (int i = 0; i < Inventory.Size; i++)
            if (Pressed(Keys.D1 + i) || Pressed(Keys.NumPad1 + i))
                _selectedSlot = i;

        int wheel = Mouse.GetState().ScrollWheelValue;
        if (wheel < _prevWheel) _selectedSlot = (_selectedSlot + 1) % Inventory.Size;
        if (wheel > _prevWheel) _selectedSlot = (_selectedSlot + Inventory.Size - 1) % Inventory.Size;
        _prevWheel = wheel;

        _player.Update(gameTime, _keyboard, _world, _npcs);
        foreach (var npc in _npcs)
            npc.Update(dt, _world, _player, _npcs);

        // Действие с тем, что перед персонажем: житель, котёл или огород
        if (Pressed(Keys.Space) || Pressed(Keys.E))
        {
            var npc = FindTargetNpc();
            if (npc != null)
            {
                Talk(npc);
            }
            else if (IsFacingCauldron())
            {
                _brewing.Open();
            }
            else
            {
                string msg = _farm.Interact(_player.TargetTile, _inventory, _selectedSlot);
                if (msg != null) ShowMessage(msg);
            }
        }

        // Лечь спать
        if (Pressed(Keys.N))
        {
            _farm.NextDay();
            _fade = 1f;
            SaveGame($"День {_farm.Day}. Игра сохранена");
        }

        FinishUpdate(gameTime, dt);
    }

    private void SaveGame(string message)
    {
        try
        {
            SaveSystem.Save(CreateSaveData());
            ShowMessage(message);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Ошибка сохранения: {e}");
            ShowMessage("Не удалось сохранить");
        }
    }

    private SaveData CreateSaveData()
    {
        var data = new SaveData
        {
            Day = _farm.Day,
            Coins = _inventory.Coins,
            PlayerX = _player.Position.X,
            PlayerY = _player.Position.Y,
            SelectedSlot = _selectedSlot,
            Soil = _farm.ExportSoil()
        };

        for (int i = 0; i < Inventory.Size; i++)
        {
            var stack = _inventory.Slots[i];
            if (stack != null)
                data.Slots.Add(new SlotSave { Index = i, ItemId = stack.Item.Id, Count = stack.Count });
        }

        foreach (var npc in _npcs)
            data.Quests[npc.Name] = (int)npc.State;

        return data;
    }

    private void ApplySaveData(SaveData data)
    {
        _inventory.Coins = data.Coins;

        for (int i = 0; i < Inventory.Size; i++)
            _inventory.Slots[i] = null;

        foreach (var s in data.Slots)
        {
            var item = Items.Find(s.ItemId);
            if (item != null && s.Index >= 0 && s.Index < Inventory.Size)
                _inventory.Slots[s.Index] = new ItemStack(item, s.Count);
        }

        _farm.ImportSoil(data.Soil, data.Day);

        _player.Position = new Vector2(data.PlayerX, data.PlayerY);
        _selectedSlot = Math.Clamp(data.SelectedSlot, 0, Inventory.Size - 1);

        foreach (var npc in _npcs)
            if (data.Quests.TryGetValue(npc.Name, out int state))
                npc.State = (QuestState)state;

        _camera.Snap(_player.Center, _world);
    }

    private void UpdateDialogue()
    {
        if (Pressed(Keys.Escape))
            _dialogue.Skip();
        else if (Pressed(Keys.Space) || Pressed(Keys.E) || Pressed(Keys.Enter))
            _dialogue.Advance();
    }

    private void UpdateBrewing()
    {
        if (Pressed(Keys.Escape) || Pressed(Keys.E))
        {
            _brewing.Close();
            return;
        }

        if (Pressed(Keys.W) || Pressed(Keys.Up)) _brewing.Move(-1);
        if (Pressed(Keys.S) || Pressed(Keys.Down)) _brewing.Move(1);

        if (Pressed(Keys.Space) || Pressed(Keys.Enter))
            ShowMessage(_brewing.Brew(_inventory));
    }

    // То, что происходит каждый кадр в любом режиме
    private void FinishUpdate(GameTime gameTime, float dt)
    {
        _time += dt;
        _fade = MathF.Max(0f, _fade - dt * 1.5f);
        _messageTimer = MathF.Max(0f, _messageTimer - dt);
        _camera.Follow(_player.Center, _world, dt);

        _prevKeyboard = _keyboard;
        base.Update(gameTime);
    }

    private void Talk(Npc npc)
    {
        npc.Talking = true;
        npc.FaceTowards(_player.Center);

        var result = npc.StartDialogue(_inventory);
        _dialogue.Open(npc.Name, result.Lines, () =>
        {
            string msg = result.OnFinish?.Invoke();
            npc.Talking = false;
            if (msg != null) ShowMessage(msg);
        });
    }

    // Житель, стоящий в клетке перед персонажем
    private Npc FindTargetNpc()
    {
        var t = _player.TargetTile;
        var area = new Rectangle(t.X * World.TileSize - 2, t.Y * World.TileSize - 2,
                                 World.TileSize + 4, World.TileSize + 4);

        foreach (var npc in _npcs)
            if (npc.BodyRect.Intersects(area))
                return npc;

        return null;
    }

    private bool IsFacingCauldron()
    {
        var t = _player.TargetTile;
        return _world.InBounds(t.X, t.Y) && _world.GetTile(t.X, t.Y) == TileType.Cauldron;
    }

    protected override void Draw(GameTime gameTime)
    {
        // Шаг 1: мир со сдвигом камеры
        GraphicsDevice.SetRenderTarget(_renderTarget);
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera.Transform);
        _world.DrawGround(_spriteBatch, _pixel, _camera);
        _farm.Draw(_spriteBatch, _pixel, _camera);
        DrawTargetHighlight();
        DrawObjects();
        _spriteBatch.End();

        // Шаг 2: пиксельная часть интерфейса
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        if (_fade > 0f)
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, VirtualWidth, VirtualHeight), Color.Black * _fade);
        Hud.DrawPixels(_spriteBatch, _pixel, _inventory, _selectedSlot);
        _brewing.DrawPixels(_spriteBatch, _pixel);
        _dialogue.DrawPixels(_spriteBatch, _pixel);
        _journal.DrawPixels(_spriteBatch, _pixel);
        _spriteBatch.End();

        // Шаг 3: растягиваем картинку на окно
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);

        var screenRect = GetScreenRect();
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_renderTarget, screenRect, Color.White);
        _spriteBatch.End();

        // Шаг 4: текст поверх, в полном разрешении
        _text.Scale = screenRect.Width / VirtualWidth;
        _text.Offset = screenRect.Location;

        _spriteBatch.Begin();
        Hud.DrawText(_spriteBatch, _text, _farm, _inventory, _selectedSlot,
            _message, MathHelper.Clamp(_messageTimer, 0f, 1f), GetHint());
        _brewing.DrawText(_spriteBatch, _text, _inventory);
        _dialogue.DrawText(_spriteBatch, _text);
        _journal.DrawText(_spriteBatch, _text, _npcs, _inventory);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    // Деревья, жители и персонаж рисуются вместе: кто ниже по экрану, тот поверх
    private void DrawObjects()
    {
        _drawItems.Clear();
        _world.CollectObjects(_camera, _drawItems);

        foreach (var npc in _npcs)
        {
            var n = npc;
            _drawItems.Add(new DrawItem(n.Position.Y + Npc.Height,
                sb => n.Draw(sb, _pixel, n.HasSomethingToSay(_inventory), _time)));
        }

        _drawItems.Add(new DrawItem(_player.Position.Y + Player.Height,
            sb => _player.Draw(sb, _pixel)));

        _drawItems.Sort((a, b) => a.SortY.CompareTo(b.SortY));

        foreach (var item in _drawItems)
            item.Draw(_spriteBatch);
    }

    private string GetHint()
    {
        if (_dialogue.IsOpen || _brewing.IsOpen || _journal.IsOpen) return null;

        var npc = FindTargetNpc();
        if (npc != null) return $"Пробел — поговорить: {npc.Name}";
        if (IsFacingCauldron()) return "Пробел — открыть котёл";
        return null;
    }

    private void DrawTargetHighlight()
    {
        var t = _player.TargetTile;
        if (!_world.InBounds(t.X, t.Y)) return;

        var rect = new Rectangle(t.X * World.TileSize, t.Y * World.TileSize, World.TileSize, World.TileSize);
        Hud.DrawBorder(_spriteBatch, _pixel, rect, Color.White * 0.5f);
    }

    private Rectangle GetScreenRect()
    {
        int screenW = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int screenH = GraphicsDevice.PresentationParameters.BackBufferHeight;

        int scale = Math.Max(1, Math.Min(screenW / VirtualWidth, screenH / VirtualHeight));
        int w = VirtualWidth * scale;
        int h = VirtualHeight * scale;

        return new Rectangle((screenW - w) / 2, (screenH - h) / 2, w, h);
    }
}
