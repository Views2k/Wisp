using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Wisp.App;
using Xunit;

namespace Wisp.App.Tests;

public sealed class LocalizationBehaviorTests
{
    [Fact]
    public void LabelAndTooltipKeepSeparateSourcesAndEnglishRestoresBoth() => OnSta(() =>
    {
        var block = new TextBlock
        {
            Text = "Dashboard",
            ToolTip = "Dashboard for a second monitor (F11)"
        };
        var window = new Window
        {
            Content = block,
            ShowActivated = false,
            ShowInTaskbar = false,
            Width = 320,
            Height = 200
        };

        try
        {
            AppLocalization.SetLanguage(AppLocalization.Chinese);
            window.Show();
            Drain(window.Dispatcher);

            Assert.NotEqual("Dashboard", block.Text);
            Assert.NotEqual("Dashboard for a second monitor (F11)", block.ToolTip);
            Assert.NotEqual(block.Text, block.ToolTip);

            AppLocalization.SetLanguage(AppLocalization.English);

            Assert.Equal("Dashboard", block.Text);
            Assert.Equal("Dashboard for a second monitor (F11)", block.ToolTip);
        }
        finally
        {
            AppLocalization.SetLanguage(AppLocalization.English);
            window.Close();
        }
    });

    [Fact]
    public void AProfileNameBoundToTextIsNotTranslated() => OnSta(() =>
    {
        var block = new TextBlock();
        block.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(Profile.Name)) { Source = new Profile { Name = "Drift" } });
        var window = new Window
        {
            Content = block,
            ShowActivated = false,
            ShowInTaskbar = false,
            Width = 320,
            Height = 200
        };

        try
        {
            AppLocalization.SetLanguage(AppLocalization.Chinese);
            window.Show();
            Drain(window.Dispatcher);

            Assert.Equal("Drift", block.Text);
        }
        finally
        {
            AppLocalization.SetLanguage(AppLocalization.English);
            window.Close();
        }
    });

    private static void Drain(Dispatcher dispatcher) =>
        dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static void OnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                error = exception;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(15)), "Localization STA check timed out.");
        if (error is not null)
        {
            throw new InvalidOperationException("Localization check failed.", error);
        }
    }

    private sealed class Profile
    {
        public string Name { get; init; } = string.Empty;
    }
}
