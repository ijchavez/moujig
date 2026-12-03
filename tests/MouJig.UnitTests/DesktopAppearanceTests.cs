using System.Drawing;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Microsoft.Extensions.Time.Testing;
using MouJig.Application;
using MouJig.Core;
using MouJig.Desktop;
using MouJig.Infrastructure.Windows;
using Xunit;
using Appearance = MouJig.Desktop.Appearance;

namespace MouJig.UnitTests;

public sealed class DesktopAppearanceTests
{
    [Theory]
    [InlineData("System", SystemColorMode.System)]
    [InlineData("Light", SystemColorMode.Classic)]
    [InlineData("Dark", SystemColorMode.Dark)]
    public void AppearanceMapsToWinFormsBootstrap(string appearance, SystemColorMode expected) =>
        Assert.Equal(expected, DesktopTheme.ColorMode(Enum.Parse<Appearance>(appearance)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WindowsContrastThemeHasPriority(bool dark)
    {
        DesktopTheme theme = DesktopTheme.Resolve(dark, highContrast: true);
        Assert.True(theme.HighContrast);
        Assert.Equal(SystemColors.Window, theme.Background);
        Assert.Equal(SystemColors.Window, theme.ReadOnlySurface);
        Assert.Equal(SystemColors.WindowText, theme.Text);
        Assert.Equal(SystemColors.WindowText, theme.Accent);
        Assert.Equal(SystemColors.ControlText, theme.ActionText);
        Assert.Equal(SystemColors.WindowText, theme.StatusColor(SessionState.Faulted));
    }

    [Theory]
    [InlineData(false, 0xF4F6F8, 0xFFFFFF, 0x0F766E, 0x172033, 0x475569, 0x166534, 0x92400E, 0xB91C1C)]
    [InlineData(true, 0x141820, 0x232933, 0x5EEAD4, 0xF1F5F9, 0xCBD5E1, 0x86EFAC, 0xFCD34D, 0xFCA5A5)]
    public void PalettesRetainTheR1Tokens(bool dark, int background, int surface, int accent, int text,
        int stopped, int running, int transition, int faulted)
    {
        DesktopTheme theme = DesktopTheme.Resolve(dark, highContrast: false);
        Assert.Equal(background, Rgb(theme.Background));
        Assert.Equal(surface, Rgb(theme.Surface));
        Assert.Equal(accent, Rgb(theme.Accent));
        Assert.Equal(text, Rgb(theme.Text));
        Assert.Equal(stopped, Rgb(theme.StatusColor(SessionState.Stopped)));
        Assert.Equal(running, Rgb(theme.StatusColor(SessionState.Running)));
        Assert.Equal(transition, Rgb(theme.StatusColor(SessionState.Starting)));
        Assert.Equal(transition, Rgb(theme.StatusColor(SessionState.Stopping)));
        Assert.Equal(faulted, Rgb(theme.StatusColor(SessionState.Faulted)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OwnTextFocusAndControlBordersMeetContrastTargets(bool dark)
    {
        DesktopTheme theme = DesktopTheme.Resolve(dark, highContrast: false);
        foreach (Color background in new[] { theme.Background, theme.Surface, theme.ReadOnlySurface, theme.SecondaryHover })
        {
            AssertContrast(theme.Text, background, 4.5);
        }

        foreach (Color action in new[] { theme.Accent, theme.StartHover, theme.Faulted, theme.StopHover })
        {
            AssertContrast(theme.ActionText, action, 4.5);
            AssertContrast(action, theme.Background, 3);
        }

        foreach (SessionState state in Enum.GetValues<SessionState>())
        {
            AssertContrast(theme.StatusColor(state), theme.Surface, 4.5);
        }

        AssertContrast(theme.Accent, theme.Background, 4.5);
        AssertContrast(theme.Faulted, theme.Background, 4.5);
        AssertContrast(theme.Border, theme.Background, 3);
        AssertContrast(theme.Border, theme.Surface, 3);
    }

    [Fact]
    public void LockingAnOptionKeepsItsValueReadableAndRestoresTheSameEditor()
    {
        OnSta(() =>
        {
            using TableLayoutPanel layout = new();
            ComboBox editor = new()
            {
                Name = "ModeSelector",
                AccessibleName = "Mode",
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            editor.Items.AddRange(["Mouse Jiggler", "Keep Awake"]);
            editor.SelectedIndex = 1;
            layout.Controls.Add(editor, 0, 0);
            ReadOnlyOption option = new(editor, layout);
            TextBox value = Assert.IsType<TextBox>(Assert.Single(layout.Controls.Find("ModeSelectorValue", true)));

            option.Render(editable: false, editor.Text);
            Assert.False(editor.Enabled);
            Assert.False(editor.Visible);
            Assert.True(value.Visible);
            Assert.True(value.ReadOnly);
            Assert.Equal("Keep Awake", value.Text);
            Assert.Equal("Mode", value.AccessibleName);

            foreach (bool dark in new[] { false, true })
            {
                DesktopTheme theme = DesktopTheme.Resolve(dark, highContrast: false);
                option.ApplyTheme(theme);
                Assert.Equal(theme.ReadOnlySurface, value.BackColor);
                Assert.Equal(theme.Text, value.ForeColor);
                Assert.Equal(1, editor.SelectedIndex);
            }

            option.Render(editable: true, editor.Text);
            Assert.True(editor.Enabled);
            Assert.True(editor.Visible);
            Assert.False(value.Visible);
            Assert.Equal("Keep Awake", editor.Text);
        });
    }

    [Fact]
    public void ActionStylesFollowCommandsAndUseDistinctGlyphs()
    {
        OnSta(() =>
        {
            using Button button = new();
            DesktopTheme theme = DesktopTheme.Resolve(dark: true, highContrast: false);
            theme.StyleButton(button, SessionCommand.Start);
            Assert.Equal(theme.Accent, button.BackColor);
            theme.StyleButton(button, SessionCommand.Stop);
            Assert.Equal(theme.Faulted, button.BackColor);
            theme.StyleButton(button);
            Assert.Equal(theme.Surface, button.BackColor);

            using Bitmap start = DesktopGlyphs.CreateAction(SessionCommand.Start, theme.ActionText, 144);
            using Bitmap stop = DesktopGlyphs.CreateAction(SessionCommand.Stop, theme.ActionText, 144);
            Assert.Equal(new Size(24, 24), start.Size);
            Assert.Equal(start.Size, stop.Size);
            Assert.NotEqual(start.GetPixel(6, 6), stop.GetPixel(6, 6));
        });
    }

    [Fact]
    public void DialogEntryPointsRetainNativeActionsAndStableNames()
    {
        OnSta(() =>
        {
            using MainForm main = new();
            using AboutForm about = new();
            using SettingsForm settings = new(Preferences.Default, "", (_, _, _) => Task.FromResult<string?>(null));
            Assert.IsType<Button>(Assert.Single(main.Controls.Find("SettingsButton", true)));
            Assert.IsType<Button>(Assert.Single(main.Controls.Find("AboutButton", true)));
            Assert.Equal("AboutForm", about.Name);
            Assert.IsType<LinkLabel>(Assert.Single(about.Controls.Find("RepositoryLink", true)));
            Assert.Equal("AboutCloseButton", Assert.IsType<Button>(about.CancelButton).Name);
            Assert.Equal("SaveSettingsButton", Assert.IsType<Button>(settings.AcceptButton).Name);
            Assert.Equal("CancelSettingsButton", Assert.IsType<Button>(settings.CancelButton).Name);
        });
    }

    [Fact]
    public void SessionActionsAreBackedByADesignerFieldAndStayDocked()
    {
        OnSta(() =>
        {
            using MainForm main = new();
            TableLayoutPanel actions = Assert.IsType<TableLayoutPanel>(main.Controls["sessionActions"]);
            // The WinForms designer expects a field for controls initialized in InitializeComponent.
            FieldInfo? field = typeof(MainForm).GetField(actions.Name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            Assert.Same(actions, field.GetValue(main));
            Assert.Equal(DockStyle.Bottom, actions.Dock);
            Assert.IsType<Button>(actions.Controls["SessionActionButton"]);
        });
    }

    [Fact]
    public void HiddenRunningRefreshUpdatesElapsedTextWithoutRepeatedVisibilityChanges()
    {
        OnSta(() =>
        {
            FakeTimeProvider clock = new();
            SessionEngine engine = new(new Dictionary<SessionMode, ISessionStrategy>(), clock);
            DesktopSession session = new(engine, _ => new WaitingStrategy(), _ => new WaitingStrategy());
            string path = Path.Combine(Path.GetTempPath(), $"MouJig-Test-{Guid.NewGuid():N}", "settings.json");
            PreferencesCoordinator preferences = new(new PreferencesStore(path),
                new LoadedPreferences(Preferences.Default, SettingsFileState.Missing, null, null),
                new StartupRegistration(@"C:\MouJig.exe", () => new StartupRegistration.Entry(null),
                    (_, _) => Assert.Fail("Unexpected registry write.")));
            using MainForm main = new(session, preferences);
            Label elapsed = Assert.IsType<Label>(Assert.Single(main.Controls.Find("ElapsedTimeLabel", true)));
            _ = main.Handle;
            _ = elapsed.Handle;
            Assert.False(main.Visible);
            Assert.True(engine.StartAsync(SessionSettings.Default.CreateSessionOptions(), new WaitingStrategy())
                .WaitAsync(TimeSpan.FromSeconds(5))
                .GetAwaiter().GetResult());

            try
            {
                main.RenderSession();
                int visibilityChanges = 0;
                elapsed.VisibleChanged += (_, _) => visibilityChanges++;

                clock.Advance(TimeSpan.FromSeconds(1));
                main.RenderSession();
                clock.Advance(TimeSpan.FromSeconds(1));
                main.RenderSession();

                Assert.Equal("00:00:02", elapsed.Text);
                Assert.Equal("Elapsed time: 00:00:02", elapsed.AccessibleName);
                Assert.False(elapsed.Visible);
                Assert.Equal(0, visibilityChanges);
            }
            finally
            {
                engine.StopAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            }
        });
    }

    [Fact]
    public void EmbeddedIconsAreCompleteAndIndependentlyOwned()
    {
        string[] icons = ["app-obsidian", .. from palette in new[] { "dark", "light" }
            from kind in Enum.GetValues<TrayIconKind>()
            select $"tray-{palette}-{kind.ToString().ToLowerInvariant()}"];
        Assert.Equal(11, typeof(DesktopIcons).Assembly.GetManifestResourceNames().Count(name => name.EndsWith(".ico")));
        foreach (string name in icons)
        {
            using Icon first = DesktopIcons.Load(name, new Size(16, 16));
            using Icon second = DesktopIcons.Load(name, new Size(16, 16));
            Assert.NotSame(first, second);
            first.Dispose();
            using Bitmap bitmap = second.ToBitmap();
            Assert.Equal(new Size(16, 16), bitmap.Size);
        }
    }

    private static int Rgb(Color color) => color.ToArgb() & 0xFFFFFF;

    private sealed class WaitingStrategy : ISessionStrategy
    {
        public Task StartAsync(SessionOptions options, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task RunAsync(CancellationToken cancellationToken) =>
            Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        public Task StopAsync() => Task.CompletedTask;
    }

    private static void AssertContrast(Color a, Color b, double target)
    {
        double first = Luminance(a);
        double second = Luminance(b);
        double ratio = (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
        Assert.True(ratio >= target, $"{a} / {b}: {ratio:F2}:1, expected {target}:1.");
    }

    private static double Luminance(Color color) =>
        0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

    private static double Linear(byte channel)
    {
        double srgb = channel / 255.0;
        return srgb <= 0.04045 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
    }

    private static void OnSta(Action run)
    {
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                run();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
