using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TheLastHerbalist;

public class Game1 : Game
{
    // Внутреннее «пиксельное» разрешение игры
    public const int VirtualWidth = 320;
    public const int VirtualHeight = 180;

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _renderTarget;
    private Texture2D _pixel;

    private World _world;
    private Farm _farm;
    private Player _player;
    private Camera _camera;

    private Tool _selectedTool = Tool.Hoe;
    private float _fade; // затемнение экрана после сна, от 1 до 0

    private KeyboardState _keyboard;
    private KeyboardState _prevKeyboard;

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

        _world = new World(60, 40);
        _farm = new Farm(_world);
        _player = new Player(_world.PlayerStart);
        _camera = new Camera();
        _camera.Snap(_player.Center, _world);
    }

    // Нажата именно в этом кадре (а не зажата)
    private bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && _prevKeyboard.IsKeyUp(key);

    protected override void Update(GameTime gameTime)
    {
        _keyboard = Keyboard.GetState();
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (_keyboard.IsKeyDown(Keys.Escape))
            Exit();

        // Выбор инструмента
        if (Pressed(Keys.D1) || Pressed(Keys.NumPad1)) _selectedTool = Tool.Hoe;
        if (Pressed(Keys.D2) || Pressed(Keys.NumPad2)) _selectedTool = Tool.Seeds;
        if (Pressed(Keys.D3) || Pressed(Keys.NumPad3)) _selectedTool = Tool.WateringCan;

        _player.Update(gameTime, _keyboard, _world);

        // Применить инструмент к клетке перед собой
        if (Pressed(Keys.Space) || Pressed(Keys.E))
            _farm.UseTool(_selectedTool, _player.TargetTile);

        // Лечь спать — следующий день
        if (Pressed(Keys.N))
        {
            _farm.NextDay();
            _fade = 1f;
        }

        _fade = MathF.Max(0f, _fade - dt * 1.5f);
        _camera.Follow(_player.Center, _world, dt);

        _prevKeyboard = _keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        // Шаг 1: мир, сдвинутый камерой
        GraphicsDevice.SetRenderTarget(_renderTarget);
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera.Transform);
        _world.Draw(_spriteBatch, _pixel, _camera);
        _farm.Draw(_spriteBatch, _pixel, _camera);
        DrawTargetHighlight();
        _player.Draw(_spriteBatch, _pixel);
        _spriteBatch.End();

        // Шаг 2: интерфейс поверх, без камеры
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        if (_fade > 0f)
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, VirtualWidth, VirtualHeight), Color.Black * _fade);
        Hud.Draw(_spriteBatch, _pixel, _farm, _selectedTool);
        _spriteBatch.End();

        // Шаг 3: растягиваем на окно
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_renderTarget, GetScreenRect(), Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    // Рамка вокруг клетки, с которой взаимодействует персонаж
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
