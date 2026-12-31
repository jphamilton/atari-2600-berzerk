using Berzerk.Core;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Berzerk.Game;

public sealed class BerzerkGame : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly Simulation _simulation = new();
    private readonly Color[] _pixels = new Color[FrameSnapshot.RasterWidth * FrameSnapshot.RasterHeight];
    private readonly TiaAudio _audio = new();
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _raster = null!;
    private bool _paused;
    private KeyboardState _previousKeyboard;

    public BerzerkGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 640,
            PreferredBackBufferHeight = 480,
            SynchronizeWithVerticalRetrace = true,
        };
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
        Window.Title = "Berzerk";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _raster = new Texture2D(GraphicsDevice, FrameSnapshot.RasterWidth, FrameSnapshot.RasterHeight);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape) && _previousKeyboard.IsKeyUp(Keys.Escape))
        {
            _paused = !_paused;
        }

        if (!_paused)
        {
            FrameSnapshot frame = _simulation.Tick(ReadInput(keyboard));
            Rasterizer.Draw(frame, _pixels);
            _raster.SetData(_pixels);
            _audio.Update(frame.AudC0, frame.AudF0, frame.AudV0, frame.AudC1, frame.AudF1, frame.AudV1);
        }

        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        Rectangle dest = DestinationRectangle(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_raster, dest, Color.White);
        _spriteBatch.End();
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _audio.Dispose();
            _raster?.Dispose();
            _spriteBatch?.Dispose();
        }

        base.Dispose(disposing);
    }

    // The 192 lines do not fill a television's height. With 12:7 pixels the raster is 10:7,
    // so it spans the width of a 4:3 frame and leaves black borders above and below.
    internal static Rectangle DestinationRectangle(int clientWidth, int clientHeight)
    {
        double frameWidth = Math.Min(clientWidth, clientHeight * 4.0 / 3.0);
        int renderWidth = (int)Math.Round(frameWidth);
        int renderHeight = (int)Math.Round(frameWidth * 7.0 / 10.0);
        int offsetX = (clientWidth - renderWidth) / 2;
        int offsetY = (clientHeight - renderHeight) / 2;
        return new Rectangle(offsetX, offsetY, renderWidth, renderHeight);
    }

    internal static FrameInput ReadInput(KeyboardState keyboard)
    {
        bool up = keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W);
        bool down = keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S);
        bool left = keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A);
        bool right = keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D);
        bool fire = keyboard.IsKeyDown(Keys.Space);
        bool select = keyboard.IsKeyDown(Keys.Tab);
        bool reset = keyboard.IsKeyDown(Keys.Enter);
        // A joystick cannot close opposite directions at once.
        return new FrameInput(up && !down, down && !up, left && !right, right && !left, fire, select, reset);
    }
}
