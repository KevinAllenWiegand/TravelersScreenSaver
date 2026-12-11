using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Travelers
// Colors:  S2 E4 12:10
{
    internal class TravelersScreenSaver : Game
    {
        private double _StartupGraceSeconds = 0.5;
        private HashSet<Keys> _InitialKeysHeld;

        internal const int AlphabetItemWidth = 67;
        internal const int AlphabetItemHeight = 83;
        internal const int AlphabetCharacterCount = 26;

        internal static Texture2D TravelersAlphabetOrange;
        internal static Texture2D TravelersAlphabetRed;
        internal static Texture2D TravelersAlphabetYellow;
        internal static Random Random = new Random();

        private static SpriteFont _TitleFont;
        private static SpriteFont _MainFont;
        private static Color _TextColor = new Color(250, 110, 30);

        private const int _InvisibleChance = 3;
        private const int _MinimumCascadeTime = 10000;
        private const int _MaximumCascadeTime = 15000;
        private const float _TitleFadeInSpeed = 0.025f;
        private const float _TitleFadeOutSpeed = 0.05f;
        private const int _TitleFadeInterval = 100;
        private const string _WelcomeText = "Welcome to the 21st";

        private GraphicsDeviceManager _Graphics;
        private int _ScreenWidth;
        private int _ScreenHeight;
        private SpriteBatch _SpriteBatch;
        private IList<SpriteItem> _SpriteItems = new List<SpriteItem>();
        private Stage _Stage;
        private DateTime _NextCascade;
        private const int _MultiMonitorMouseMoveExitThreshold = 5;
        private int _MouseXExitThreshold;
        private int _MouseYExitThreshold;
        private int _LastMouseX;
        private int _LastMouseY;
        private bool _HasLastMousePosition;

        // TODO:  Most of the following stuff really should be in wrapped objects...but I'm too lazy to do that right now.
        private DateTime _LastAlphaUpdate;
        private float _TitleAlpha = 0;
        private bool _TitleFadedIn = false;
        private bool _TitleFadedOut = false;
        private Vector2 _WelcomeTextUnscaledSize;
        private Vector2 _TravelerTextUnscaledSize;
        private string _TravelerText = $"Traveler {Random.Next(1000, 10000)}";
        private float _WelcomeTextScale;
        private float _TravelerTextScale;
        private Vector2 _WelcomeTextScaledSize;
        private Vector2 _TravelerTextScaledSize;
        private Vector2 _WelcomeTextPosition;
        private Vector2 _TravelerTextPosition;
        private bool _UseMultipleMonitors;
        private System.Windows.Forms.Screen _PrimaryScreen;
        private System.Windows.Forms.Screen _SelectedScreen;
        private System.Drawing.Rectangle _VirtualScreenBounds;
        private int _HeightOffsetFromMultipleMonitorNegativeBounds;

        public TravelersScreenSaver(int? overrideMonitorIndex = null)
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            _PrimaryScreen = System.Windows.Forms.Screen.PrimaryScreen;

            // 1. Pick the exact screen for this window
            if (overrideMonitorIndex.HasValue && overrideMonitorIndex.Value < screens.Length)
            {
                _SelectedScreen = screens[overrideMonitorIndex.Value];
            }
            else
            {
                var monitorSetting = AppSettings.GetIntSetting(AppSettings.MonitorSetting);
                if (monitorSetting > 0 && (monitorSetting - 1) < screens.Length)
                {
                    _SelectedScreen = screens[monitorSetting - 1];
                }
                else
                {
                    _SelectedScreen = _PrimaryScreen;
                }
            }

            // 2. Use Bounds (full monitor including taskbar), NOT WorkingArea
            _ScreenWidth = _SelectedScreen.Bounds.Width;
            _ScreenHeight = _SelectedScreen.Bounds.Height;

            // 3. Standard single-monitor 10% mouse exit threshold
            _MouseXExitThreshold = (_ScreenWidth / 100) * 10;
            _MouseYExitThreshold = (_ScreenHeight / 100) * 10;

            _Graphics = new GraphicsDeviceManager(this);
            _Graphics.PreferredBackBufferWidth = _ScreenWidth;
            _Graphics.PreferredBackBufferHeight = _ScreenHeight;
            _Graphics.HardwareModeSwitch = false;
            _Graphics.GraphicsProfile = GraphicsProfile.HiDef;

            Window.IsBorderless = true;
            _Graphics.ApplyChanges();

            // 4. Set Window.Position AFTER ApplyChanges() so negative X/Y coordinates stick
            Window.Position = new Point(_SelectedScreen.Bounds.X, _SelectedScreen.Bounds.Y);

            Content.RootDirectory = "Content";
        }

        protected override void Initialize()
        {
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _SpriteBatch = new SpriteBatch(GraphicsDevice);

            TravelersAlphabetOrange = Content.Load<Texture2D>("TravelersAlphabetOrange");
            TravelersAlphabetRed = Content.Load<Texture2D>("TravelersAlphabetRed");
            TravelersAlphabetYellow = Content.Load<Texture2D>("TravelersAlphabetYellow");
            _TitleFont = Content.Load<SpriteFont>("TitleFont");
            _MainFont = Content.Load<SpriteFont>("MainFont");

            SetSprites();

            if (_SelectedScreen.Primary)
            {
                // TODO: Might need to adjust the scale depending on screen size.
                _WelcomeTextScale = 2.0f;
                _TravelerTextScale = 1.0f;

                _WelcomeTextUnscaledSize = _TitleFont.MeasureString(_WelcomeText);
                _TravelerTextUnscaledSize = _MainFont.MeasureString(_TravelerText);
                _WelcomeTextScaledSize = _WelcomeTextUnscaledSize * _WelcomeTextScale;
                _TravelerTextScaledSize = _TravelerTextUnscaledSize * _TravelerTextScale;

                _WelcomeTextPosition = new Vector2(
                    (_ScreenWidth - _WelcomeTextScaledSize.X) / 2,
                    (_ScreenHeight - _WelcomeTextScaledSize.Y) / 2);
                _TravelerTextPosition = new Vector2(
                    _ScreenWidth - _TravelerTextScaledSize.X - 5,
                    _ScreenHeight - _TravelerTextScaledSize.Y - 5);

                _Stage = Stage.Title;
            }
            else
            {
                // Secondary monitors skip the title fade and start directly in the alphabet stage
                _NextCascade = DateTime.Now.AddMilliseconds(Random.Next(_MinimumCascadeTime, _MaximumCascadeTime));
                _Stage = Stage.Alphabet;
            }
        }

        protected override void Update(GameTime gameTime)
        {
            var mouseState = Mouse.GetState(Window);
            var keyboardState = Keyboard.GetState();

            // Record any keys already held down when launching (e.g. Enter from CMD or F5 in VS)
            if (_InitialKeysHeld == null)
            {
                _InitialKeysHeld = new HashSet<Keys>(keyboardState.GetPressedKeys());
            }

            // Wait briefly for the borderless/multi-monitor window to finish positioning before arming exit triggers
            if (_StartupGraceSeconds > 0)
            {
                _StartupGraceSeconds -= gameTime.ElapsedGameTime.TotalSeconds;
                _LastMouseX = mouseState.X;
                _LastMouseY = mouseState.Y;
                _HasLastMousePosition = true;
            }
            else
            {
                // In multi-monitor mode, use a small fixed movement threshold. A percentage
                // of the combined desktop becomes enormous on wide monitor arrangements.
                if ((_HasLastMousePosition &&
                    (Math.Abs(mouseState.X - _LastMouseX) > _MouseXExitThreshold ||
                     Math.Abs(mouseState.Y - _LastMouseY) > _MouseYExitThreshold)) ||
                    mouseState.LeftButton == ButtonState.Pressed ||
                    mouseState.RightButton == ButtonState.Pressed ||
                    mouseState.MiddleButton == ButtonState.Pressed)
                {
                    Exit();
                }

                // Screensavers turn off on any newly pressed key.
                foreach (var key in keyboardState.GetPressedKeys())
                {
                    if (!_InitialKeysHeld.Contains(key))
                    {
                        Exit();
                        break;
                    }
                }

                // Clear released keys from _InitialKeysHeld so pressing them again later WILL exit
                _InitialKeysHeld.IntersectWith(keyboardState.GetPressedKeys());

                _LastMouseX = mouseState.X;
                _LastMouseY = mouseState.Y;
                _HasLastMousePosition = true;
            }

            switch (_Stage)
            {
                case Stage.Title:
                    if (DateTime.Now.Subtract(_LastAlphaUpdate).TotalMilliseconds > _TitleFadeInterval)
                    {
                        _LastAlphaUpdate = DateTime.Now;

                        if (!_TitleFadedIn)
                        {
                            _TitleAlpha += _TitleFadeInSpeed;

                            if (_TitleAlpha > 1.0f)
                            {
                                _TitleAlpha = 1.0f;
                                _TitleFadedIn = true;
                            }
                        }
                        else if (!_TitleFadedOut)
                        {
                            _TitleAlpha -= _TitleFadeOutSpeed;

                            if (_TitleAlpha < 0)
                            {
                                _TitleAlpha = 0;
                                _TitleFadedOut = true;
                            }
                        }
                    }

                    break;
                case Stage.Alphabet:
                    foreach (var spriteItem in _SpriteItems)
                    {
                        spriteItem.Update();
                    }

                    if (DateTime.Now >= _NextCascade)
                    {
                        _Stage = Stage.Cascade;
                    }

                    break;
                case Stage.Cascade:
                    var hasOffScreenTopItem = false;

                    foreach (var spriteItem in _SpriteItems)
                    {
                        var percentTimeElapsed = gameTime.ElapsedGameTime.TotalMilliseconds / 10;
                        var moveAmount = (int)(15 * percentTimeElapsed);

                        spriteItem.Update(moveAmount);
                        hasOffScreenTopItem = hasOffScreenTopItem || spriteItem.IsPartiallyOffscreenTop();
                    }

                    if (!hasOffScreenTopItem)
                    {
                        var remove = new List<SpriteItem>();

                        foreach (var spriteItem in _SpriteItems)
                        {
                            if (spriteItem.IsOffscreenBottom(_ScreenHeight))
                            {
                                remove.Add(spriteItem);
                            }
                        }

                        foreach (var spriteItem in remove)
                        {
                            _SpriteItems.Remove(spriteItem);
                        }

                        AddSprites(-(int)Math.Ceiling((double)_ScreenHeight / AlphabetItemHeight), 0);

                        _NextCascade = DateTime.Now.AddMilliseconds(Random.Next(_MinimumCascadeTime, _MaximumCascadeTime));
                        _Stage = Stage.Alphabet;
                    }

                    break;
            }

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            _SpriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);

            switch (_Stage)
            {
                case Stage.Title:
                    if (_TitleFadedOut)
                    {
                        _Stage = Stage.Alphabet;
                        _NextCascade = DateTime.Now.AddMilliseconds(Random.Next(_MinimumCascadeTime, _MaximumCascadeTime));
                    }
                    else
                    {
                        _SpriteBatch.DrawString(_TitleFont, _WelcomeText, _WelcomeTextPosition, _TextColor * _TitleAlpha, 0f, new Vector2(0, 0), _WelcomeTextScale, SpriteEffects.None, 0f);
                        _SpriteBatch.DrawString(_MainFont, _TravelerText, _TravelerTextPosition, _TextColor * _TitleAlpha, 0f, new Vector2(0, 0), _TravelerTextScale, SpriteEffects.None, 0f);
                    }

                    break;
                case Stage.Alphabet:
                case Stage.Cascade:
                    foreach (var spriteItem in _SpriteItems)
                    {
                        spriteItem.Draw(_SpriteBatch, _ScreenHeight);
                    }

                    break;
            }

            _SpriteBatch.End();

            base.Draw(gameTime);
        }

        private void SetSprites()
        {
            _SpriteItems.Clear();

            AddSprites(0, (int)Math.Ceiling((double)_ScreenHeight / AlphabetItemHeight));
            AddSprites(-(int)Math.Ceiling((double)_ScreenHeight / AlphabetItemHeight), 0);
        }

        private void AddSprites(int startingRow, int endingRow)
        {
            var invisibleChance = false;
            var invisibleCount = 0;

            for (var y = startingRow; y < endingRow; y++)
            {
                for (var x = 0; x < (int)Math.Ceiling((double)_ScreenWidth / AlphabetItemWidth); x++)
                {
                    if (!invisibleChance)
                    {
                        var invisibleRandom = Random.Next(100);

                        invisibleChance = (invisibleRandom > 20) && (invisibleRandom < 21 + _InvisibleChance);
                        invisibleCount = 0;

                        if (invisibleChance)
                        {
                            invisibleCount = Random.Next(1, 5);
                        }
                    }

                    var invisible = invisibleCount > 0;

                    _SpriteItems.Add(new SpriteItem(AlphabetItemWidth * x, AlphabetItemHeight * y, invisible));

                    if (invisibleCount > 0)
                    {
                        invisibleCount--;
                    }
                    else
                    {
                        invisibleChance = false;
                    }
                }
            }
        }
    }
}