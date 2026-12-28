using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MahApps.Metro.IconPacks;

namespace WPF_Premium.Controls;

public enum OverlayDirection
{
    Left,
    Top,
    Right,
    Bottom
}

public enum DialogChoiceVariant
{
    Primary,
    Secondary,
    Outline,
    Destructive,
    Ghost
}

public sealed record DialogChoice(string Id, string Text, DialogChoiceVariant Variant = DialogChoiceVariant.Outline);

public static class DialogService
{
    private static readonly SolidColorBrush BackdropBrush = CreateFrozenBrush(Color.FromArgb(128, 0, 0, 0));

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
    public static bool? ShowDialog(Window owner, string title, object content) =>
        ShowOverlay(owner, title, content, OverlayKind.Dialog, OverlayDirection.Right);

    public static bool? ShowDialog(
        Window owner,
        string title,
        object content,
        double? width,
        double? height = null,
        string? subtitle = null,
        bool closeOnBackdropClick = true,
        Func<bool>? canClose = null) =>
        ShowOverlay(
            owner,
            title,
            content,
            OverlayKind.Dialog,
            OverlayDirection.Right,
            width: width,
            height: height,
            subtitle: subtitle,
            closeOnBackdropClick: closeOnBackdropClick,
            canClose: canClose);

    public static bool? ShowAlertDialog(
        Window owner,
        string title,
        object content,
        string confirmText = "Tiếp tục",
        string cancelText = "Hủy") =>
        ShowOverlay(owner, title, content, OverlayKind.AlertDialog, OverlayDirection.Right, confirmText, cancelText);

    public static string? ShowChoiceDialog(
        Window owner,
        string title,
        object content,
        IReadOnlyList<DialogChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        if (choices.Count < 2)
        {
            throw new ArgumentException("At least two choices are required.", nameof(choices));
        }

        if (choices.Any(choice =>
                choice is null ||
                string.IsNullOrWhiteSpace(choice.Id) ||
                string.IsNullOrWhiteSpace(choice.Text) ||
                !Enum.IsDefined(choice.Variant)) ||
            choices.Select(choice => choice.Id).Distinct(StringComparer.Ordinal).Count() != choices.Count)
        {
            throw new ArgumentException("Choices must have unique IDs, non-empty text, and a supported variant.", nameof(choices));
        }

        var choiceContent = new ChoiceDialogContent(content, choices);
        ShowDialog(owner, title, choiceContent);
        return choiceContent.SelectedChoice;
    }

    public static bool? ShowDrawer(
        Window owner,
        string title,
        object content,
        OverlayDirection direction = OverlayDirection.Right) =>
        ShowOverlay(owner, title, content, OverlayKind.Drawer, direction);

    public static bool? ShowSheet(
        Window owner,
        string title,
        object content,
        OverlayDirection direction = OverlayDirection.Bottom) =>
        ShowOverlay(owner, title, content, OverlayKind.Sheet, direction);

    private static bool? ShowOverlay(
        Window owner,
        string title,
        object content,
        OverlayKind kind,
        OverlayDirection direction,
        string? confirmText = null,
        string? cancelText = null,
        double? width = null,
        double? height = null,
        string? subtitle = null,
        bool closeOnBackdropClick = true,
        Func<bool>? canClose = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        if ((kind is OverlayKind.Drawer or OverlayKind.Sheet) &&
            !Enum.IsDefined(typeof(OverlayDirection), direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction));
        }

        if (!owner.IsVisible || owner.ActualWidth <= 0 || owner.ActualHeight <= 0)
        {
            throw new InvalidOperationException("The owner window must be visible before opening an overlay.");
        }

        var overlay = new Window
        {
            Owner = owner,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = true,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = owner.Left,
            Top = owner.Top,
            Width = owner.ActualWidth,
            Height = owner.ActualHeight
        };
        overlay.SetResourceReference(Control.ForegroundProperty, "ForegroundBrush");
        overlay.SetResourceReference(Control.FontFamilyProperty, "WpfPremium.FontFamily");
        overlay.SetResourceReference(Control.FontSizeProperty, "WpfPremium.FontSize");
        Action dismiss = kind == OverlayKind.AlertDialog
            ? () => overlay.DialogResult = false
            : () =>
            {
                if (canClose is null || canClose())
                {
                    overlay.Close();
                }
            };
        overlay.Content = CreateOverlayContent(
            owner,
            title,
            content,
            kind,
            direction,
            confirmText,
            cancelText,
            width,
            height,
            subtitle,
            closeOnBackdropClick,
            dismiss);

        var alertDialog = kind == OverlayKind.AlertDialog;
        overlay.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                if (alertDialog)
                {
                    overlay.DialogResult = false;
                }
                else
                {
                    dismiss();
                }
            }
        };

        void SyncBounds(object? sender, EventArgs e)
        {
            overlay.Left = owner.Left;
            overlay.Top = owner.Top;
            overlay.Width = owner.ActualWidth;
            overlay.Height = owner.ActualHeight;
        }

        owner.LocationChanged += SyncBounds;
        owner.SizeChanged += SyncBounds;
        overlay.Closed += (_, _) =>
        {
            owner.LocationChanged -= SyncBounds;
            owner.SizeChanged -= SyncBounds;
        };

        return overlay.ShowDialog();
    }

    private static UIElement CreateOverlayContent(
        Window owner,
        string title,
        object content,
        OverlayKind kind,
        OverlayDirection direction,
        string? confirmText,
        string? cancelText,
        double? width,
        double? height,
        string? subtitle,
        bool closeOnBackdropClick,
        Action close)
    {
        var root = new Grid { Background = BackdropBrush };
        var isEdgeOverlay = kind is OverlayKind.Drawer or OverlayKind.Sheet;
        var isSideOverlay = direction is OverlayDirection.Left or OverlayDirection.Right;
        var cornerRadius = owner.TryFindResource("WpfPremium.SurfaceCornerRadius") is CornerRadius surfaceRadius
            ? surfaceRadius.TopLeft
            : 10;
        var maxDialogWidth = Math.Max(320, owner.ActualWidth - 48);
        var maxDialogHeight = Math.Max(200, owner.ActualHeight - 48);
        var dialogWidth = width.HasValue
            ? Math.Min(width.Value, maxDialogWidth)
            : Math.Min(440, maxDialogWidth);
        var dialogHeight = height.HasValue
            ? Math.Min(height.Value, maxDialogHeight)
            : double.NaN;
        var panel = new Border
        {
            Width = !isEdgeOverlay ? dialogWidth : isSideOverlay ? Math.Min(width ?? 400, owner.ActualWidth) : double.NaN,
            Height = isEdgeOverlay && !isSideOverlay ? owner.ActualHeight * 0.9 : !isEdgeOverlay ? dialogHeight : double.NaN,
            MaxWidth = isEdgeOverlay ? owner.ActualWidth : maxDialogWidth,
            MaxHeight = isEdgeOverlay ? owner.ActualHeight : maxDialogHeight,
            HorizontalAlignment = !isEdgeOverlay
                ? HorizontalAlignment.Center
                : isSideOverlay
                    ? direction == OverlayDirection.Left ? HorizontalAlignment.Left : HorizontalAlignment.Right
                    : HorizontalAlignment.Stretch,
            VerticalAlignment = !isEdgeOverlay
                ? VerticalAlignment.Center
                : isSideOverlay
                    ? VerticalAlignment.Stretch
                    : direction == OverlayDirection.Top ? VerticalAlignment.Top : VerticalAlignment.Bottom,
            CornerRadius = !isEdgeOverlay
                ? new CornerRadius(cornerRadius)
                : direction switch
                {
                    OverlayDirection.Left => new CornerRadius(0, cornerRadius, cornerRadius, 0),
                    OverlayDirection.Top => new CornerRadius(0, 0, cornerRadius, cornerRadius),
                    OverlayDirection.Right => new CornerRadius(cornerRadius, 0, 0, cornerRadius),
                    OverlayDirection.Bottom => new CornerRadius(cornerRadius, cornerRadius, 0, 0),
                    _ => new CornerRadius(cornerRadius)
                }
        };
        var styleKey = kind switch
        {
            OverlayKind.Drawer => "DrawerPanel",
            OverlayKind.Sheet => "SheetPanel",
            _ => "DialogPanel"
        };
        panel.SetResourceReference(FrameworkElement.StyleProperty, styleKey);

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        if (kind == OverlayKind.AlertDialog)
        {
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        var heading = new DockPanel { Margin = new Thickness(18, 12, 12, 10), LastChildFill = true };
        var closeButton = CreateButton(new PackIconMaterial
        {
            Kind = PackIconMaterialKind.Close,
            Width = 14,
            Height = 14
        }, "ButtonGhost");
        closeButton.Width = 30;
        closeButton.MinHeight = 30;
        closeButton.Padding = new Thickness(0);
        closeButton.ToolTip = "Đóng";
        closeButton.Click += (_, _) => close();
        AutomationProperties.SetName(closeButton, "Đóng");
        DockPanel.SetDock(closeButton, Dock.Right);
        heading.Children.Add(closeButton);

        var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var subtitleBlock = new TextBlock
            {
                Text = subtitle,
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            subtitleBlock.SetResourceReference(TextBlock.ForegroundProperty, "MutedForegroundBrush");
            titleStack.Children.Add(subtitleBlock);
        }

        heading.Children.Add(titleStack);

        var headerBorder = new Border
        {
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = heading
        };
        headerBorder.SetResourceReference(Border.BackgroundProperty, "ToolbarBrush");
        headerBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        layout.Children.Add(headerBorder);

        var resolvedContent = content is string textContent
            ? new TextBlock
            {
                Text = textContent,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            }
            : content;

        var body = new ContentControl
        {
            Content = resolvedContent,
            Margin = new Thickness(
                width is > 500 ? 0 : 18,
                width is > 500 ? 0 : 12,
                width is > 500 ? 0 : 18,
                width is > 500 ? 0 : (kind == OverlayKind.AlertDialog ? 12 : 16)),
            VerticalContentAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        Grid.SetRow(body, 1);
        layout.Children.Add(body);

        if (kind == OverlayKind.AlertDialog)
        {
            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            var cancel = CreateButton(cancelText ?? "Hủy", "ButtonOutline");
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += (_, _) => Window.GetWindow(panel)!.DialogResult = false;
            var confirm = CreateButton(confirmText ?? "Tiếp tục", "ButtonDestructive");
            confirm.Click += (_, _) => Window.GetWindow(panel)!.DialogResult = true;
            actions.Children.Add(cancel);
            actions.Children.Add(confirm);
            var footerBorder = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 12, 16, 12),
                Child = actions
            };
            footerBorder.SetResourceReference(Border.BackgroundProperty, "MenuBarBrush");
            footerBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            Grid.SetRow(footerBorder, 2);
            layout.Children.Add(footerBorder);
        }

        panel.Child = layout;
        root.Children.Add(panel);
        root.MouseDown += (_, e) =>
        {
            if (closeOnBackdropClick && ReferenceEquals(e.OriginalSource, root))
            {
                close();
            }
        };
        return root;
    }

    private static Button CreateButton(object content, string styleKey)
    {
        var button = new Button { Content = content };
        button.SetResourceReference(FrameworkElement.StyleProperty, styleKey);
        return button;
    }

    private sealed class ChoiceDialogContent : UserControl
    {
        public ChoiceDialogContent(object content, IReadOnlyList<DialogChoice> choices)
        {
            ArgumentNullException.ThrowIfNull(content);
            var layout = new DockPanel();
            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };

            foreach (var choice in choices)
            {
                var button = CreateButton(choice.Text, choice.Variant switch
                {
                    DialogChoiceVariant.Primary => "ButtonPrimary",
                    DialogChoiceVariant.Secondary => "ButtonSecondary",
                    DialogChoiceVariant.Destructive => "ButtonDestructive",
                    DialogChoiceVariant.Ghost => "ButtonGhost",
                    _ => "ButtonOutline"
                });
                button.MinWidth = 84;
                button.Margin = new Thickness(8, 0, 0, 0);
                button.Click += (_, _) =>
                {
                    SelectedChoice = choice.Id;
                    Window.GetWindow(this)?.Close();
                };
                actions.Children.Add(button);
            }

            DockPanel.SetDock(actions, Dock.Bottom);
            layout.Children.Add(actions);
            layout.Children.Add(new ContentControl { Content = content });
            Content = layout;
        }

        public string? SelectedChoice { get; private set; }
    }

    private enum OverlayKind
    {
        Dialog,
        AlertDialog,
        Drawer,
        Sheet
    }
}
