using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Wisp.App;

/// <summary>
/// Runtime UI language layer. English is the source language: XAML and code strings stay
/// English and only the displayed text changes. Choosing Simplified Chinese swaps the shown
/// text through the bundled dictionary; choosing English restores the original text. The
/// choice can change while Wisp is running, and English is the default.
/// </summary>
internal static class AppLocalization
{
    private const string ResourceName = "Wisp.Localization.zh-CN.json";
    internal const string English = "en";
    internal const string Chinese = "zh-CN";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Translations = new(Load);
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Reverse = new(CreateReverse);
    private static readonly ConditionalWeakTable<DependencyObject, Source> Sources = new();
    private static readonly ConditionalWeakTable<DependencyObject, object> Hooked = new();
    // Every element the localizer has seen, including pages a content control keeps alive but
    // detaches from the visual tree, so a language switch can reach them too.
    private static readonly List<WeakReference<DependencyObject>> Tracked = new();
    private static readonly object TrackGate = new();
    private static readonly DependencyPropertyDescriptor? TextBlockText =
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
    private static readonly DependencyPropertyDescriptor? RunText =
        DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
    private static readonly DependencyPropertyDescriptor? WindowTitle =
        DependencyPropertyDescriptor.FromProperty(Window.TitleProperty, typeof(Window));
    private static readonly DependencyPropertyDescriptor? ContentControlContent =
        DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(ContentControl));
    private static string _language = English;
    private static bool _installed;
    private static bool _applying;
    private static int _version;

    private sealed class Source
    {
        internal string Text = string.Empty;
    }

    internal static string CurrentLanguage => _language;

    internal static bool IsChinese => _language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    internal static string Normalize(string? language) =>
        language is { Length: > 0 } && language.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese : English;

    internal static string Translate(string? text)
    {
        if (!IsChinese || text is not { Length: > 0 })
        {
            return text ?? string.Empty;
        }

        if (Translations.Value.TryGetValue(text, out var translated))
        {
            return translated;
        }

        // Labels carrying padding ("Peak ", "Top ") match their trimmed entry; the padding is
        // put back so spacing stays as authored.
        var trimmed = text.Trim();
        if (trimmed.Length != text.Length && Translations.Value.TryGetValue(trimmed, out var trimmedTranslation))
        {
            var start = text.Length - text.TrimStart().Length;
            return string.Concat(text.AsSpan(0, start), trimmedTranslation, text.AsSpan(start + trimmed.Length));
        }

        return text;
    }

    /// <summary>Sets the language without touching the UI; call <see cref="ApplyToOpenWindows"/> after.</summary>
    internal static void SetLanguage(string? language) => _language = Normalize(language);

    internal static void Install()
    {
        if (_installed)
        {
            return;
        }

        _installed = true;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded), true);
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnWindowUnloaded), true);
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnTextBlockLoaded), true);
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnTextBlockUnloaded), true);
        EventManager.RegisterClassHandler(typeof(Run), FrameworkContentElement.LoadedEvent,
            new RoutedEventHandler(OnRunLoaded));
        EventManager.RegisterClassHandler(typeof(Run), FrameworkContentElement.UnloadedEvent,
            new RoutedEventHandler(OnRunUnloaded));
        EventManager.RegisterClassHandler(typeof(ContentControl), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnContentControlLoaded), true);
        EventManager.RegisterClassHandler(typeof(ContentControl), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnContentControlUnloaded), true);
        EventManager.RegisterClassHandler(typeof(ToolTip), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnToolTipLoaded), true);
        EventManager.RegisterClassHandler(typeof(TabControl), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnSelectorLoaded), true);
        EventManager.RegisterClassHandler(typeof(ListBox), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnSelectorLoaded), true);
    }

    /// <summary>
    /// Re-renders every open window in the current language. The walk is isolated per element,
    /// reaches pages that are cached but detached, and repeats after the layout pass so text that
    /// is rebuilt by templates is translated as well.
    /// </summary>
    internal static void ApplyToOpenWindows()
    {
        if (Application.Current is not { } application)
        {
            return;
        }

        var version = ++_version;
        foreach (Window window in application.Windows)
        {
            ApplyWindow(window, version);
        }

        ApplyTracked();
    }

    private static void ApplyWindow(Window window, int version)
    {
        if (window.Dispatcher is not { } dispatcher)
        {
            return;
        }

        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => ApplyWindow(window, version)));
            return;
        }

        ApplyTree(window);
        ScheduleFollowUp(window, version, TimeSpan.FromMilliseconds(120));
    }

    private static void ScheduleFollowUp(Window window, int version, TimeSpan delay)
    {
        var timer = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher) { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (version == _version)
            {
                ApplyTree(window);
                ApplyTracked();
            }
        };
        timer.Start();
    }

    // Pages are realised by their content control only when shown, so a switch cannot reach a page
    // that is off screen. Every selector that changes the visible page runs one more pass once the
    // new page exists.
    private static void OnSelectorLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Selector selector && !Hooked.TryGetValue(selector, out _))
        {
            selector.SelectionChanged += OnSelectorSelectionChanged;
            Hooked.Add(selector, new object());
        }
    }

    private static void OnSelectorSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not Selector selector || Window.GetWindow(selector) is not { } window)
        {
            return;
        }

        // Headers feed the page title through a binding. Translating them synchronously, before the
        // selection finishes rendering, keeps the title from showing the previous language for a frame.
        var previous = _applying;
        _applying = true;
        try
        {
            ApplyElement(selector);
            foreach (var item in selector.Items.OfType<DependencyObject>())
            {
                ApplyElement(item);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
        }
        finally
        {
            _applying = previous;
        }

        selector.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            ApplyTree(window);
            ApplyTracked();
        }));
    }

    private static void ApplyTracked()
    {
        DependencyObject[] elements;
        lock (TrackGate)
        {
            for (var index = Tracked.Count - 1; index >= 0; index--)
            {
                if (!Tracked[index].TryGetTarget(out _))
                {
                    Tracked.RemoveAt(index);
                }
            }

            elements = Tracked
                .Select(reference => reference.TryGetTarget(out var target) ? target : null)
                .Where(target => target is not null)
                .Select(target => target!)
                .ToArray();
        }

        var previous = _applying;
        _applying = true;
        try
        {
            foreach (var element in elements)
            {
                try
                {
                    ApplyElement(element);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                }
            }
        }
        finally
        {
            _applying = previous;
        }
    }

    private static void ApplyTree(DependencyObject root)
    {
        var previous = _applying;
        _applying = true;
        try
        {
            Walk(root);
        }
        finally
        {
            _applying = previous;
        }
    }

    private static void Walk(DependencyObject node)
    {
        try
        {
            ApplyElement(node);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
        }

        int children;
        try
        {
            children = VisualTreeHelper.GetChildrenCount(node);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            return;
        }

        for (var index = 0; index < children; index++)
        {
            DependencyObject child;
            try
            {
                child = VisualTreeHelper.GetChild(node, index);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                continue;
            }

            Walk(child);
        }
    }

    private static void ApplyElement(DependencyObject element)
    {
        switch (element)
        {
            case TextBlock block:
                ApplyTextBlock(block);
                break;
            case Run run:
                ApplyRun(run);
                break;
            case Window window:
                ApplyTitle(window);
                break;
            case HeaderedContentControl headered when headered.Header is string:
                ApplyHeader(headered);
                if (headered.Content is string)
                {
                    ApplyContent(headered);
                }

                break;
            case ContentControl control:
                ApplyContent(control);
                break;
        }

        if (element is FrameworkElement { ToolTip: string } frameworkElement)
        {
            ApplyToolTip(frameworkElement);
        }
    }

    private static void ApplyHeader(HeaderedContentControl control)
    {
        if (control.Header is not string text)
        {
            return;
        }

        var source = SourceFor(control, text);
        var desired = Translate(source);
        if (!string.Equals(desired, text, StringComparison.Ordinal))
        {
            SetWithGuard(() => control.SetCurrentValue(HeaderedContentControl.HeaderProperty, desired));
        }
    }

    private static void ApplyTextBlock(TextBlock block)
    {
        var desired = Translate(SourceFor(block, block.Text));
        if (!string.Equals(desired, block.Text, StringComparison.Ordinal))
        {
            SetWithGuard(() => block.SetCurrentValue(TextBlock.TextProperty, desired));
        }
    }

    private static void ApplyRun(Run run)
    {
        var desired = Translate(SourceFor(run, run.Text));
        if (!string.Equals(desired, run.Text, StringComparison.Ordinal))
        {
            SetWithGuard(() => run.SetCurrentValue(Run.TextProperty, desired));
        }
    }

    private static void ApplyContent(ContentControl control)
    {
        if (control.Content is not string text)
        {
            return;
        }

        var desired = Translate(SourceFor(control, text));
        if (!string.Equals(desired, text, StringComparison.Ordinal))
        {
            SetWithGuard(() => control.SetCurrentValue(ContentControl.ContentProperty, desired));
        }
    }

    private static void ApplyToolTip(FrameworkElement element)
    {
        if (element.ToolTip is not string text)
        {
            return;
        }

        var desired = Translate(SourceFor(element, text));
        if (!string.Equals(desired, text, StringComparison.Ordinal))
        {
            SetWithGuard(() => element.SetCurrentValue(FrameworkElement.ToolTipProperty, desired));
        }
    }

    private static void ApplyTitle(Window window)
    {
        var desired = Translate(SourceFor(window, window.Title));
        if (!string.Equals(desired, window.Title, StringComparison.Ordinal))
        {
            SetWithGuard(() => window.SetCurrentValue(Window.TitleProperty, desired));
        }
    }

    private static void SetWithGuard(Action set)
    {
        var previous = _applying;
        _applying = true;
        try
        {
            set();
        }
        finally
        {
            _applying = previous;
        }
    }

    /// <summary>
    /// Records the text an element carried before localization saw it. Changes made by the
    /// application replace the remembered source; changes this class writes are ignored so the
    /// source never becomes the translation.
    /// </summary>
    private static string SourceFor(DependencyObject element, string current)
    {
        if (!Sources.TryGetValue(element, out var source))
        {
            source = new Source { Text = NormalizeSource(current) };
            Sources.Add(element, source);
            lock (TrackGate)
            {
                Tracked.Add(new WeakReference<DependencyObject>(element));
            }

            return source.Text;
        }

        if (!_applying)
        {
            source.Text = NormalizeSource(current);
        }

        return source.Text;
    }

    /// <summary>
    /// Returns the English source for a displayed string. A value that is already a translation
    /// (for example text a template copied from translated content) is mapped back, so switching
    /// languages never shows the previous language for a frame.
    /// </summary>
    private static string NormalizeSource(string text)
    {
        if (Translations.Value.ContainsKey(text))
        {
            return text;
        }

        return Reverse.Value.TryGetValue(text, out var english) ? english : text;
    }

    private static void Hook(DependencyObject element, DependencyPropertyDescriptor? descriptor, EventHandler handler)
    {
        if (descriptor is null || Hooked.TryGetValue(element, out _))
        {
            return;
        }

        descriptor.AddValueChanged(element, handler);
        Hooked.Add(element, new object());
    }

    private static void Unhook(DependencyObject element, DependencyPropertyDescriptor? descriptor, EventHandler handler)
    {
        if (descriptor is null || !Hooked.TryGetValue(element, out _))
        {
            return;
        }

        descriptor.RemoveValueChanged(element, handler);
        Hooked.Remove(element);
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window)
        {
            return;
        }

        ApplyTree(window);
        Hook(window, WindowTitle, OnWindowTitleChanged);
    }

    private static void OnWindowUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is Window window)
        {
            Unhook(window, WindowTitle, OnWindowTitleChanged);
        }
    }

    private static void OnWindowTitleChanged(object? sender, EventArgs e)
    {
        if (!_applying && sender is Window window)
        {
            ApplyTitle(window);
        }
    }

    private static void OnTextBlockLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBlock block)
        {
            return;
        }

        ApplyTextBlock(block);
        Hook(block, TextBlockText, OnTextBlockTextChanged);
    }

    private static void OnTextBlockUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBlock block)
        {
            Unhook(block, TextBlockText, OnTextBlockTextChanged);
        }
    }

    private static void OnTextBlockTextChanged(object? sender, EventArgs e)
    {
        if (!_applying && sender is TextBlock block)
        {
            ApplyTextBlock(block);
        }
    }

    private static void OnRunLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Run run)
        {
            return;
        }

        ApplyRun(run);
        Hook(run, RunText, OnRunTextChanged);
    }

    private static void OnRunUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is Run run)
        {
            Unhook(run, RunText, OnRunTextChanged);
        }
    }

    private static void OnRunTextChanged(object? sender, EventArgs e)
    {
        if (!_applying && sender is Run run)
        {
            ApplyRun(run);
        }
    }

    private static void OnContentControlLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ContentControl control)
        {
            return;
        }

        ApplyContent(control);
        Hook(control, ContentControlContent, OnContentChanged);
    }

    private static void OnContentControlUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is ContentControl control)
        {
            Unhook(control, ContentControlContent, OnContentChanged);
        }
    }

    private static void OnContentChanged(object? sender, EventArgs e)
    {
        if (!_applying && sender is ContentControl control)
        {
            ApplyContent(control);
        }
    }

    private static void OnToolTipLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is ToolTip { Content: string } tip)
        {
            ApplyContent(tip);
        }
    }

    private static IReadOnlyDictionary<string, string> CreateReverse()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in Translations.Value)
        {
            map.TryAdd(pair.Value, pair.Key);
        }

        return map;
    }

    private static IReadOnlyDictionary<string, string> Load()
    {
        try
        {
            using var stream = typeof(AppLocalization).Assembly.GetManifestResourceStream(ResourceName);
            if (stream is null)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            var entries = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            return entries is null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(entries, StringComparer.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or JsonException or NotSupportedException)
        {
            // A missing or malformed UI dictionary must never prevent Wisp from starting.
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}

/// <summary>MessageBox with the framework behavior, translated in place.</summary>
internal static class LocalizedMessageBox
{
    internal static MessageBoxResult Show(string messageBoxText) =>
        MessageBox.Show(AppLocalization.Translate(messageBoxText));

    internal static MessageBoxResult Show(string messageBoxText, string caption) =>
        MessageBox.Show(AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption));

    internal static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button,
        MessageBoxImage icon) =>
        MessageBox.Show(AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption), button, icon);

    internal static MessageBoxResult Show(Window? owner, string messageBoxText, string caption,
        MessageBoxButton button, MessageBoxImage icon) =>
        owner is null
            ? MessageBox.Show(AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption), button, icon)
            : MessageBox.Show(owner, AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption), button, icon);

    internal static MessageBoxResult Show(Window? owner, string messageBoxText, string caption,
        MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult) =>
        owner is null
            ? MessageBox.Show(AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption), button,
                icon, defaultResult)
            : MessageBox.Show(owner, AppLocalization.Translate(messageBoxText), AppLocalization.Translate(caption), button,
                icon, defaultResult);
}
