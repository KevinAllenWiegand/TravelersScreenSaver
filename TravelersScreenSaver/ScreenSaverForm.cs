using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Travelers
{
    internal sealed class ScreenSaverForm : Form
    {
        internal const int AlphabetItemWidth = 67;
        internal const int AlphabetItemHeight = 83;
        private const int AlphabetCharacterCount = 26;
        private const int InvisibleChance = 3;
        private const int MinimumCascadeTime = 10000;
        private const int MaximumCascadeTime = 15000;
        private const float TitleFadeInSpeed = 0.025f;
        private const float TitleFadeOutSpeed = 0.05f;
        private const int TitleFadeInterval = 100;
        private const string WelcomeText = "Welcome to the 21st";
        private static readonly Color TextColor = Color.FromArgb(250, 110, 30);
        private static readonly Random Random = new Random();

        private readonly Action _exitScreensaver;
        private readonly List<SpriteItem> _spriteItems = new List<SpriteItem>();
        private readonly Bitmap _alphabetOrange;
        private readonly Bitmap _alphabetRed;
        private readonly Bitmap _alphabetYellow;
        private readonly ImageAttributes _redImageAttributes = CreateRedImageAttributes();
        private readonly Font _titleFont = new Font("Arial", 120, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _mainFont = new Font("Arial", 24, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Timer _timer = new Timer { Interval = 16 };
        private readonly bool _showTitle;
        private readonly string _travelerText = $"Traveler {Random.Next(1000, 10000)}";
        private Stage _stage;
        private DateTime _nextCascade;
        private DateTime _lastAlphaUpdate;
        private DateTime _startedAt;
        private float _titleAlpha;
        private bool _titleFadedIn;
        private bool _titleFadedOut;
        private Point _lastMousePosition;
        private bool _hasLastMousePosition;
        private bool _exitRequested;

        internal event EventHandler ExitRequested;

        internal ScreenSaverForm(Screen screen, Action exitScreensaver)
        {
            _exitScreensaver = exitScreensaver;
            _showTitle = screen.Primary;

            var contentPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content");
            _alphabetOrange = LoadSpriteSheet(Path.Combine(contentPath, "TravelersAlphabetOrange.png"));
            _alphabetRed = LoadSpriteSheet(Path.Combine(contentPath, "TravelersAlphabetRed.png"));
            _alphabetYellow = LoadSpriteSheet(Path.Combine(contentPath, "TravelersAlphabetYellow.png"));

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            BackColor = Color.Black;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;

            _timer.Tick += Timer_Tick;
            MouseMove += ScreenSaverForm_MouseMove;
            MouseDown += ScreenSaverForm_MouseDown;
            KeyDown += ScreenSaverForm_KeyDown;
            FormClosed += ScreenSaverForm_FormClosed;

            InitializeSprites();
            if (_showTitle)
            {
                _stage = Stage.Title;
            }
            else
            {
                BeginAlphabetStage();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _startedAt = DateTime.Now;
            _lastMousePosition = PointToClient(Cursor.Position);
            _hasLastMousePosition = true;
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.Black);
            e.Graphics.CompositingMode = CompositingMode.SourceOver;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;

            if (_stage == Stage.Title)
            {
                if (_titleFadedOut)
                {
                    BeginAlphabetStage();
                }
                else
                {
                    using (var brush = new SolidBrush(Color.FromArgb((int)(255 * _titleAlpha), TextColor)))
                    {
                        var welcomeSize = e.Graphics.MeasureString(WelcomeText, _titleFont);
                        var travelerSize = e.Graphics.MeasureString(_travelerText, _mainFont);
                        e.Graphics.DrawString(WelcomeText, _titleFont, brush,
                            (ClientSize.Width - welcomeSize.Width) / 2,
                            (ClientSize.Height - welcomeSize.Height) / 2);
                        e.Graphics.DrawString(_travelerText, _mainFont, brush,
                            ClientSize.Width - travelerSize.Width - 5,
                            ClientSize.Height - travelerSize.Height - 5);
                    }
                }
            }
            else
            {
                foreach (var spriteItem in _spriteItems)
                {
                    spriteItem.Draw(e.Graphics, _alphabetOrange, _alphabetRed, _alphabetYellow, _redImageAttributes, ClientSize.Height);
                }
            }

            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _alphabetOrange.Dispose();
                _alphabetRed.Dispose();
                _alphabetYellow.Dispose();
                _redImageAttributes.Dispose();
                _titleFont.Dispose();
                _mainFont.Dispose();
            }

            base.Dispose(disposing);
        }

        private static Bitmap LoadSpriteSheet(string path)
        {
            var bitmap = new Bitmap(path);
            bitmap.MakeTransparent(Color.Magenta);
            return bitmap;
        }

        private static ImageAttributes CreateRedImageAttributes()
        {
            var attributes = new ImageAttributes();
            attributes.SetColorMatrix(new ColorMatrix { Matrix33 = 0.25f }, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            return attributes;
        }

        private void InitializeSprites()
        {
            _spriteItems.Clear();
            var rows = (int)Math.Ceiling((double)ClientSize.Height / AlphabetItemHeight);
            AddSprites(0, rows);
            AddSprites(-rows, 0);
        }

        private void AddSprites(int startingRow, int endingRow)
        {
            var invisibleChance = false;
            var invisibleCount = 0;
            var columns = (int)Math.Ceiling((double)ClientSize.Width / AlphabetItemWidth);

            for (var y = startingRow; y < endingRow; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    if (!invisibleChance)
                    {
                        var invisibleRandom = Random.Next(100);
                        invisibleChance = invisibleRandom > 20 && invisibleRandom < 21 + InvisibleChance;
                        invisibleCount = invisibleChance ? Random.Next(1, 5) : 0;
                    }

                    _spriteItems.Add(new SpriteItem(AlphabetItemWidth * x, AlphabetItemHeight * y, invisibleCount > 0));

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

        private void BeginAlphabetStage()
        {
            _nextCascade = DateTime.Now.AddMilliseconds(Random.Next(MinimumCascadeTime, MaximumCascadeTime));
            _stage = Stage.Alphabet;
            Invalidate();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if ((DateTime.Now - _startedAt).TotalMilliseconds >= 500 && _stage != Stage.Title)
            {
                var mousePosition = PointToClient(Cursor.Position);
                if (_hasLastMousePosition &&
                    (Math.Abs(mousePosition.X - _lastMousePosition.X) > ClientSize.Width / 10 ||
                     Math.Abs(mousePosition.Y - _lastMousePosition.Y) > ClientSize.Height / 10))
                {
                    RequestExit();
                }

                _lastMousePosition = mousePosition;
                _hasLastMousePosition = true;
            }

            switch (_stage)
            {
                case Stage.Title:
                    UpdateTitle();
                    break;
                case Stage.Alphabet:
                    foreach (var spriteItem in _spriteItems)
                    {
                        spriteItem.Update();
                    }

                    if (DateTime.Now >= _nextCascade)
                    {
                        _stage = Stage.Cascade;
                    }

                    break;
                case Stage.Cascade:
                    UpdateCascade();
                    break;
            }

            Invalidate();
        }

        private void UpdateTitle()
        {
            if ((DateTime.Now - _lastAlphaUpdate).TotalMilliseconds <= TitleFadeInterval)
            {
                return;
            }

            _lastAlphaUpdate = DateTime.Now;
            if (!_titleFadedIn)
            {
                _titleAlpha += TitleFadeInSpeed;
                if (_titleAlpha > 1f)
                {
                    _titleAlpha = 1f;
                    _titleFadedIn = true;
                }
            }
            else if (!_titleFadedOut)
            {
                _titleAlpha -= TitleFadeOutSpeed;
                if (_titleAlpha < 0f)
                {
                    _titleAlpha = 0f;
                    _titleFadedOut = true;
                }
            }
        }

        private void UpdateCascade()
        {
            var moveAmount = (int)(15 * _timer.Interval / 10.0);
            var hasOffScreenTopItem = false;

            foreach (var spriteItem in _spriteItems)
            {
                spriteItem.Update(moveAmount);
                hasOffScreenTopItem |= spriteItem.IsPartiallyOffscreenTop();
            }

            if (hasOffScreenTopItem)
            {
                return;
            }

            _spriteItems.RemoveAll(spriteItem => spriteItem.IsOffscreenBottom(ClientSize.Height));
            AddSprites(-(int)Math.Ceiling((double)ClientSize.Height / AlphabetItemHeight), 0);
            _nextCascade = DateTime.Now.AddMilliseconds(Random.Next(MinimumCascadeTime, MaximumCascadeTime));
            _stage = Stage.Alphabet;
        }

        private void ScreenSaverForm_MouseMove(object sender, MouseEventArgs e)
        {
            if ((DateTime.Now - _startedAt).TotalMilliseconds < 500)
            {
                return;
            }

            if (_hasLastMousePosition &&
                (Math.Abs(e.X - _lastMousePosition.X) > ClientSize.Width / 10 ||
                 Math.Abs(e.Y - _lastMousePosition.Y) > ClientSize.Height / 10))
            {
                RequestExit();
            }

            _lastMousePosition = e.Location;
            _hasLastMousePosition = true;
        }

        private void ScreenSaverForm_MouseDown(object sender, MouseEventArgs e)
        {
            if ((DateTime.Now - _startedAt).TotalMilliseconds >= 500)
            {
                RequestExit();
            }
        }

        private void ScreenSaverForm_KeyDown(object sender, KeyEventArgs e)
        {
            if ((DateTime.Now - _startedAt).TotalMilliseconds >= 500)
            {
                RequestExit();
            }
        }

        private void ScreenSaverForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _timer.Stop();
            ExitRequested?.Invoke(this, EventArgs.Empty);
        }

        private void RequestExit()
        {
            if (_exitRequested)
            {
                return;
            }

            _exitRequested = true;
            _exitScreensaver();
        }

        private sealed class SpriteItem
        {
            private readonly int _interval = Random.Next(150, 251);
            private readonly bool _yellow = Random.Next(100) > 95;
            private readonly bool _invisible;
            private DateTime _lastUpdatedTime;
            private int _alphabetPosition = Random.Next(AlphabetCharacterCount);
            private int _yOffset;

            internal int X { get; }
            internal int Y { get; }

            internal SpriteItem(int x, int y, bool invisible)
            {
                X = x;
                Y = y;
                _invisible = invisible;
            }

            internal bool IsPartiallyOffscreenTop()
            {
                return Y + _yOffset < 0;
            }

            internal bool IsOffscreenBottom(int screenHeight)
            {
                return Y + _yOffset >= screenHeight;
            }

            internal void Update(int yOffsetChange = 0)
            {
                if ((DateTime.Now - _lastUpdatedTime).TotalMilliseconds > _interval)
                {
                    _lastUpdatedTime = DateTime.Now;
                    _alphabetPosition = Random.Next(AlphabetCharacterCount);
                }

                if (yOffsetChange > 0)
                {
                    _yOffset += yOffsetChange;
                }
            }

            internal void Draw(Graphics graphics, Bitmap orange, Bitmap red, Bitmap yellow, ImageAttributes redAttributes, int screenHeight)
            {
                var y = Y + _yOffset;
                if (_invisible || y + AlphabetItemHeight < 0 || y >= screenHeight)
                {
                    return;
                }

                var source = new Rectangle(AlphabetItemWidth * _alphabetPosition, 0, AlphabetItemWidth, AlphabetItemHeight);
                var glow = new Rectangle(X + 10, y + 5, AlphabetItemWidth, AlphabetItemHeight);
                graphics.DrawImage(red, glow, source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, redAttributes);
                graphics.DrawImage(_yellow ? yellow : orange,
                    new Rectangle(X, y, AlphabetItemWidth, AlphabetItemHeight), source, GraphicsUnit.Pixel);
            }
        }
    }

    internal sealed class ScreenSaverApplicationContext : ApplicationContext
    {
        private readonly List<ScreenSaverForm> _forms = new List<ScreenSaverForm>();
        private bool _isExiting;

        internal ScreenSaverApplicationContext(IEnumerable<Screen> screens)
        {
            foreach (var screen in screens)
            {
                var form = new ScreenSaverForm(screen, ExitScreensaver);
                form.ExitRequested += ScreenSaverForm_ExitRequested;
                _forms.Add(form);
            }

            foreach (var form in _forms)
            {
                form.Show();
            }
        }

        private void ScreenSaverForm_ExitRequested(object sender, EventArgs e)
        {
            ExitScreensaver();
        }

        private void ExitScreensaver()
        {
            if (_isExiting)
            {
                return;
            }

            _isExiting = true;
            foreach (var form in _forms)
            {
                if (!form.IsDisposed)
                {
                    form.Close();
                }
            }

            ExitThread();
        }
    }
}
