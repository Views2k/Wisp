using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Wisp.App;

/// <summary>
/// Runtime UI language layer. English is the source language: XAML and code strings stay
/// English and only the displayed text changes. Simplified Chinese is applied to static
/// labels when it is selected; English remains a no-op.
/// </summary>
internal static class AppLocalization
{
    private const string ResourceName = "Wisp.Localization.zh-CN.json";
    internal const string English = "en";
    internal const string Chinese = "zh-CN";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Translations =
        new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    // One English source per element and property. Keeping the property in the key is what
    // stops a label from becoming its own tooltip.
    private static readonly ConditionalWeakTable<DependencyObject, ElementSources> Sources = new();
    private static readonly ConditionalWeakTable<DependencyObject, HookedProperties> Hooks = new();
    private static readonly List<WeakReference<DependencyObject>> Tracked = new();
    private static readonly object Gate = new();

    private static readonly Dictionary<DependencyProperty, DependencyPropertyDescriptor?> Descriptors = new()
    {
        [TextBlock.TextProperty] = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)),
        [Run.TextProperty] = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)),
        [ContentControl.ContentProperty] = DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(ContentControl)),
        [HeaderedContentControl.HeaderProperty] = DependencyPropertyDescriptor.FromProperty(HeaderedContentControl.HeaderProperty, typeof(HeaderedContentControl)),
        [MenuItem.HeaderProperty] = DependencyPropertyDescriptor.FromProperty(MenuItem.HeaderProperty, typeof(MenuItem)),
        [FrameworkElement.ToolTipProperty] = DependencyPropertyDescriptor.FromProperty(FrameworkElement.ToolTipProperty, typeof(FrameworkElement)),
        [Window.TitleProperty] = DependencyPropertyDescriptor.FromProperty(Window.TitleProperty, typeof(Window))
    };

    private static string _language = English;
    private static bool _installed;
    private static bool _applying;

    private sealed class ElementSources
    {
        internal readonly Dictionary<DependencyProperty, string> Values = new();
    }

    private sealed class HookedProperties
    {
        internal readonly HashSet<DependencyProperty> Values = new();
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

    /// <summary>Sets the language and updates the open windows. English is a no-op at startup.</summary>
    internal static void SetLanguage(string? language)
    {
        var normalized = Normalize(language);
        if (string.Equals(_language, normalized, StringComparison.Ordinal))
        {
            return;
        }

        _language = normalized;
        if (IsChinese)
        {
            Install();
            ApplyToOpenWindows();
        }
        else
        {
            // Restoring the remembered sources is not an application text change; without this
            // guard SourceFor would treat the Chinese value it is replacing as the new source.
            var previous = _applying;
            _applying = true;
            try
            {
                ApplyToTracked();
            }
            finally
            {
                _applying = previous;
            }
        }
    }

    /// <summary>Registers the load handlers. It does nothing unless Chinese is selected.</summary>
    internal static void Install()
    {
        if (_installed || !IsChinese)
        {
            return;
        }

        _installed = true;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded), true);
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnElementUnloaded), true);
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnTextBlockLoaded), true);
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnElementUnloaded), true);
        EventManager.RegisterClassHandler(typeof(Run), FrameworkContentElement.LoadedEvent,
            new RoutedEventHandler(OnRunLoaded));
        EventManager.RegisterClassHandler(typeof(Run), FrameworkContentElement.UnloadedEvent,
            new RoutedEventHandler(OnElementUnloaded));
        EventManager.RegisterClassHandler(typeof(ContentControl), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnContentControlLoaded), true);
        EventManager.RegisterClassHandler(typeof(ContentControl), FrameworkElement.UnloadedEvent,
            new RoutedEventHandler(OnElementUnloaded), true);
        EventManager.RegisterClassHandler(typeof(HeaderedContentControl), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnHeaderedContentControlLoaded), true);
        EventManager.RegisterClassHandler(typeof(MenuItem), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnMenuItemLoaded), true);
        EventManager.RegisterClassHandler(typeof(ToolTip), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnToolTipLoaded), true);
        EventManager.RegisterClassHandler(typeof(TabControl), Selector.SelectionChangedEvent,
            new SelectionChangedEventHandler(OnSelectorSelectionChanged), true);
    }

    /// <summary>Re-renders every open window in the current language once.</summary>
    internal static void ApplyToOpenWindows()
    {
        if (Application.Current is not { } application)
        {
            return;
        }

        foreach (Window window in application.Windows)
        {
            ApplyTree(window);
            ApplyLogicalTree(window);
        }

        ApplyToTracked();
    }

    private static void ApplyToTracked()
    {
        DependencyObject[] elements;
        lock (Gate)
        {
            for (var index = Tracked.Count - 1; index >= 0; index--)
            {
                if (!Tracked[index].TryGetTarget(out _))
                {
                    Tracked.RemoveAt(index);
                }
            }

            elements = new DependencyObject[Tracked.Count];
            for (var index = 0; index < Tracked.Count; index++)
            {
                _ = Tracked[index].TryGetTarget(out var target);
                elements[index] = target!;
            }
        }

        foreach (var element in elements)
        {
            if (element is null)
            {
                continue;
            }

            try
            {
                ApplyElement(element);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
            }
        }
    }

    private static void ApplyTree(DependencyObject root)
    {
        try
        {
            ApplyElement(root);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
        }

        int children;
        try
        {
            children = VisualTreeHelper.GetChildrenCount(root);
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
                child = VisualTreeHelper.GetChild(root, index);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                continue;
            }

            ApplyTree(child);
        }
    }

    private static void ApplyLogicalTree(DependencyObject root)
    {
        try
        {
            ApplyElement(root);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
        }

        DependencyObject[] children;
        try
        {
            children = LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().ToArray();
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            return;
        }

        foreach (var child in children)
        {
            ApplyLogicalTree(child);
        }
    }

    private static void ApplyElement(DependencyObject element)
    {
        switch (element)
        {
            case TextBlock block:
                ApplyString(block, TextBlock.TextProperty, block.Text,
                    value => block.SetCurrentValue(TextBlock.TextProperty, value));
                break;
            case Run run:
                ApplyString(run, Run.TextProperty, run.Text,
                    value => run.SetCurrentValue(Run.TextProperty, value));
                break;
            case Window window:
                ApplyString(window, Window.TitleProperty, window.Title,
                    value => window.SetCurrentValue(Window.TitleProperty, value));
                break;
            case MenuItem item when item.Header is string header:
                ApplyString(item, MenuItem.HeaderProperty, header,
                    value => item.SetCurrentValue(MenuItem.HeaderProperty, value));
                break;
            case HeaderedContentControl headered when headered.Header is string header:
                ApplyString(headered, HeaderedContentControl.HeaderProperty, header,
                    value => headered.SetCurrentValue(HeaderedContentControl.HeaderProperty, value));
                if (headered.Content is string headerContent)
                {
                    ApplyString(headered, ContentControl.ContentProperty, headerContent,
                        value => headered.SetCurrentValue(ContentControl.ContentProperty, value));
                }

                break;
            case ContentControl control when control.Content is string content:
                ApplyString(control, ContentControl.ContentProperty, content,
                    value => control.SetCurrentValue(ContentControl.ContentProperty, value));
                break;
        }

        if (element is FrameworkElement { ToolTip: string toolTip } frameworkElement)
        {
            ApplyString(frameworkElement, FrameworkElement.ToolTipProperty, toolTip,
                value => frameworkElement.SetCurrentValue(FrameworkElement.ToolTipProperty, value));
        }
    }

    private static void ApplyString(DependencyObject element, DependencyProperty property, string current,
        Action<string> set)
    {
        // English is a no-op unless this element already carries a source from a previous
        // Chinese selection, in which case the source is restored.
        if (!IsChinese && !Sources.TryGetValue(element, out _))
        {
            return;
        }

        if (string.IsNullOrEmpty(current) || IsUserDataBinding(element, property))
        {
            return;
        }

        var source = SourceFor(element, property, current);
        var desired = IsChinese ? Translate(source) : source;
        if (string.Equals(desired, current, StringComparison.Ordinal))
        {
            return;
        }

        var previous = _applying;
        _applying = true;
        try
        {
            set(desired);
        }
        finally
        {
            _applying = previous;
        }
    }

    private static string SourceFor(DependencyObject element, DependencyProperty property, string current)
    {
        var sources = Sources.GetOrCreateValue(element);
        if (!sources.Values.TryGetValue(property, out var source))
        {
            source = current;
            sources.Values[property] = source;
            lock (Gate)
            {
                Tracked.Add(new WeakReference<DependencyObject>(element));
            }

            return source;
        }

        // A change made by the application replaces the remembered source. A change this class
        // wrote is ignored because it equals the translation of the current source.
        if (!_applying && !string.Equals(current, Translate(source), StringComparison.Ordinal))
        {
            sources.Values[property] = current;
            source = current;
        }

        return source;
    }

    // Bound labels are still UI text, but values bound to a user-owned name, title or note are
    // data and must never be translated (a profile called "Drift" stays "Drift").
    private static bool IsUserDataBinding(DependencyObject element, DependencyProperty property)
    {
        try
        {
            if (BindingOperations.GetBindingBase(element, property) is not Binding { Path.Path: { Length: > 0 } path })
            {
                return false;
            }

            var leaf = path[(path.LastIndexOf('.') + 1)..];
            return leaf is "Name" or "Title" or "Description" or "Notes"
                or "ProfileName" or "CarName" or "PlayerName" or "FileName" or "ClipName" or "RunName" or "TuneName";
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private static void Hook(DependencyObject element, params DependencyProperty[] properties)
    {
        var hooks = Hooks.GetOrCreateValue(element);
        foreach (var property in properties)
        {
            if (!Descriptors.TryGetValue(property, out var descriptor) || descriptor is null
                || !hooks.Values.Add(property))
            {
                continue;
            }

            descriptor.AddValueChanged(element, OnValueChanged);
        }
    }

    private static void Unhook(DependencyObject element)
    {
        if (!Hooks.TryGetValue(element, out var hooks))
        {
            return;
        }

        foreach (var property in hooks.Values)
        {
            if (Descriptors.TryGetValue(property, out var descriptor) && descriptor is not null)
            {
                descriptor.RemoveValueChanged(element, OnValueChanged);
            }
        }

        hooks.Values.Clear();
    }

    private static void OnValueChanged(object? sender, EventArgs e)
    {
        if (!_applying && sender is DependencyObject element)
        {
            ApplyElement(element);
        }
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window)
        {
            return;
        }

        ApplyTree(window);
        ApplyLogicalTree(window);
        window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            ApplyTree(window);
            ApplyLogicalTree(window);
        }));
        Hook(window, Window.TitleProperty);
    }

    private static void OnTextBlockLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBlock block)
        {
            return;
        }

        ApplyElement(block);
        Hook(block, TextBlock.TextProperty, FrameworkElement.ToolTipProperty);
    }

    private static void OnRunLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Run run)
        {
            return;
        }

        ApplyElement(run);
        Hook(run, Run.TextProperty);
    }

    private static void OnContentControlLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ContentControl control)
        {
            return;
        }

        ApplyElement(control);
        Hook(control, ContentControl.ContentProperty, FrameworkElement.ToolTipProperty);
    }

    private static void OnHeaderedContentControlLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not HeaderedContentControl control)
        {
            return;
        }

        ApplyElement(control);
        Hook(control, HeaderedContentControl.HeaderProperty, ContentControl.ContentProperty,
            FrameworkElement.ToolTipProperty);
    }

    private static void OnMenuItemLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item)
        {
            return;
        }

        ApplyElement(item);
        Hook(item, MenuItem.HeaderProperty, FrameworkElement.ToolTipProperty);
    }

    private static void OnToolTipLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ToolTip tip)
        {
            return;
        }

        ApplyElement(tip);
        Hook(tip, ContentControl.ContentProperty);
    }

    private static void OnSelectorSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsChinese || sender is not TabControl tab || tab.SelectedContent is not DependencyObject page)
        {
            return;
        }

        tab.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            ApplyTree(page);
            ApplyLogicalTree(page);
        }));
    }

    private static void OnElementUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is DependencyObject element)
        {
            Unhook(element);
        }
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


