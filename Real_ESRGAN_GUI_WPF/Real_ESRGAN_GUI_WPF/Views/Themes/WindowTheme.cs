using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>窗口和控件的布局、字体由 XAML 定义。这里提供配色和交互模板，高对比度保留系统模板。</summary>
    internal static class WindowTheme
    {
        // Adwaita 浅色表面：蓝色只用于主操作、链接、进度和焦点。
        private static readonly Brush CanvasBrush = ColorBrush(0xFAFAFB);
        private static readonly Brush Ink = ColorBrush(0x242426);
        private static readonly Brush Muted = ColorBrush(0x5E5C64);
        private static readonly Brush Accent = ColorBrush(0x1C71D8);
        private static readonly Brush AccentHover = ColorBrush(0x185FB4);
        private static readonly Brush Line = ColorBrush(0xDEDDDF);
        private static readonly Brush Hover = ColorBrush(0xEFEFF1);
        private static readonly Brush Neutral = ColorBrush(0xE7E7EA);

        private static Brush ColorBrush(int rgb)
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            return brush;
        }

        private static void Base(Window window)
        {
            window.Foreground = Ink;
            if (!window.AllowsTransparency) window.Background = CanvasBrush;
        }

        internal static void Apply(MainWindow window)
        {
            var panel = (Grid)window.ScaleLabel.Parent;
            var open = window.OpenButton;
            var template = SystemParameters.HighContrast ? null : SelectorTemplate();
            var options = template == null ? null : OptionStyle();
            Field(window.ModelLabel, window.ModelComboBox, template, options);
            Field(window.ScaleLabel, window.ScaleComboBox, template, options);
            Field(window.ExtensionLabel, window.ExtensionComboBox, template, options);
            if (SystemParameters.HighContrast)
            {
                open.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ViewModels.MainViewModel.OpenDescription)));
                return;
            }
            Base(window);
            GroupRows(panel);
            window.ScaleComboBox.ItemStringFormat = "{0}×";
            window.ExtensionComboBox.ItemTemplate = FormatTemplate();
            if (ItemsControl.ItemsControlFromItemContainer(window.LanguageMenu) is Menu menu)
            {
                menu.Background = ColorBrush(0xF1F1F3);
                menu.Foreground = Muted;
            }
            ButtonSurface(open, Brushes.Transparent, Brushes.Transparent, Brushes.Transparent, 12);
        }

        private static void GroupRows(Grid panel)
        {
            // 底板与分隔线不参与命中测试，显示值和标签共用一行。
            var card = new Border
            {
                Background = Brushes.White, BorderBrush = Line, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), IsHitTestVisible = false,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                    { BlurRadius = 4, ShadowDepth = 1, Direction = 270, Opacity = 0.07 }
            };
            Grid.SetRow(card, 1);
            Grid.SetRowSpan(card, 5);
            Grid.SetColumnSpan(card, 2);
            Panel.SetZIndex(card, -1);
            panel.Children.Add(card);
            foreach (int row in new[] { 2, 4 })
            {
                var divider = new Border { Background = Line, Margin = new Thickness(14, 0, 14, 0), IsHitTestVisible = false };
                Grid.SetRow(divider, row);
                Grid.SetColumnSpan(divider, 2);
                panel.Children.Add(divider);
            }
        }

        private static void Field(TextBlock label, ComboBox box, ControlTemplate template, Style options)
        {
            AutomationProperties.SetLabeledBy(box, label);
            if (template == null) return;
            label.Foreground = Ink;
            box.Foreground = Muted;
            box.Template = template;
            box.ItemContainerStyle = options;
        }

        private static Style OptionStyle()
        {
            // 内层留出行间距，外层仍覆盖整行，圆角和空隙不截断鼠标命中。
            var row = new FrameworkElementFactory(typeof(Grid));
            row.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
            var surface = new FrameworkElementFactory(typeof(Border), "Surface");
            surface.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            surface.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            surface.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            surface.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            surface.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 1));
            surface.SetValue(FrameworkElement.MinHeightProperty, 32d);
            surface.SetValue(Border.PaddingProperty, new Thickness(10, 4, 34, 4));
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            surface.AppendChild(content);
            row.AppendChild(surface);

            var mark = new FrameworkElementFactory(typeof(Path), "SelectedMark");
            mark.SetValue(Path.DataProperty, Geometry.Parse("M1,6 L5,10 13,2"));
            mark.SetValue(Shape.StrokeProperty, Accent);
            mark.SetValue(Shape.StrokeThicknessProperty, 2d);
            mark.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
            mark.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            mark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            mark.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 12, 0));
            mark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            mark.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
            row.AppendChild(mark);

            var template = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = row };
            When(template, UIElement.IsMouseOverProperty, true, Border.BackgroundProperty, Hover);
            When(template, ComboBoxItem.IsHighlightedProperty, true, Border.BackgroundProperty, Hover);
            // 下拉展开时键盘焦点可能仍在 ComboBox，当前导航项以原生高亮为准。
            When(template, ComboBoxItem.IsHighlightedProperty, true, Border.BorderBrushProperty, Accent);
            When(template, UIElement.IsKeyboardFocusWithinProperty, true, Border.BorderBrushProperty, Accent);
            var selected = new Trigger { Property = ComboBoxItem.IsSelectedProperty, Value = true };
            selected.Setters.Add(new Setter(Border.BackgroundProperty, ColorBrush(0xE3EEFC), "Surface"));
            selected.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "SelectedMark"));
            template.Triggers.Add(selected);

            var style = new Style(typeof(ComboBoxItem));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
            style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        // 展示名只在模板中转换，SelectedItem 和写入配置的格式仍为原始小写值。
        private static DataTemplate FormatTemplate()
        {
            var text = new FrameworkElementFactory(typeof(TextBlock), "Format");
            text.SetBinding(TextBlock.TextProperty, new Binding());
            var template = new DataTemplate { VisualTree = text };
            foreach (string format in UpscaleOptions.Extensions)
            {
                var trigger = new DataTrigger { Binding = new Binding(), Value = format };
                string name = format == "webp" ? "WebP" : format.ToUpperInvariant();
                trigger.Setters.Add(new Setter(TextBlock.TextProperty, name, "Format"));
                template.Triggers.Add(trigger);
            }
            return template;
        }

        // 非编辑选择框：焦点、键盘、选择和弹层捕获仍由原生 ComboBox 负责。
        private static ControlTemplate SelectorTemplate()
        {
            var grid = new FrameworkElementFactory(typeof(Grid));
            var surface = new FrameworkElementFactory(typeof(Border), "Surface");
            surface.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            surface.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            surface.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            surface.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            surface.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            var value = new FrameworkElementFactory(typeof(ContentPresenter));
            value.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
            value.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
            value.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
            value.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            value.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            surface.AppendChild(value);
            grid.AppendChild(surface);

            var arrow = new FrameworkElementFactory(typeof(Path), "Chevron");
            arrow.SetValue(Path.DataProperty, Geometry.Parse("M0,0 L4,4 8,0"));
            arrow.SetValue(Shape.StrokeProperty, Muted);
            arrow.SetValue(Shape.StrokeThicknessProperty, 1.4);
            arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 12, 0));
            grid.AppendChild(arrow);

            var hitArea = new FrameworkElementFactory(typeof(Border));
            hitArea.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            var toggle = new FrameworkElementFactory(typeof(ToggleButton), "DropDownToggle");
            toggle.SetValue(Control.TemplateProperty, new ControlTemplate(typeof(ToggleButton)) { VisualTree = hitArea });
            toggle.SetValue(UIElement.FocusableProperty, false);
            toggle.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
            toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(ComboBox.IsDropDownOpen))
                { RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
            grid.AppendChild(toggle);

            var popup = new FrameworkElementFactory(typeof(Popup), "PART_Popup");
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetValue(Popup.IsOpenProperty, new TemplateBindingExtension(ComboBox.IsDropDownOpenProperty));
            var list = new FrameworkElementFactory(typeof(Border));
            list.SetBinding(FrameworkElement.MinWidthProperty, new Binding(nameof(FrameworkElement.ActualWidth))
                { RelativeSource = RelativeSource.TemplatedParent });
            list.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
            list.SetValue(Border.BackgroundProperty, Brushes.White);
            list.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            list.SetValue(Border.BorderBrushProperty, Line);
            list.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            list.SetValue(Border.PaddingProperty, new Thickness(5));
            var scroll = new FrameworkElementFactory(typeof(ScrollViewer));
            scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
            scroll.SetValue(ScrollViewer.CanContentScrollProperty, true);
            scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsPresenter"));
            list.AppendChild(scroll);
            popup.AppendChild(list);
            grid.AppendChild(popup);

            var template = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid };
            When(template, UIElement.IsMouseOverProperty, true, Border.BackgroundProperty, Hover);
            When(template, UIElement.IsKeyboardFocusWithinProperty, true, Border.BorderBrushProperty, Accent);
            When(template, ComboBox.IsDropDownOpenProperty, true, Border.BorderBrushProperty, Accent);
            var locked = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            locked.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent, "Surface"));
            locked.Setters.Add(new Setter(Path.DataProperty, Geometry.Parse("M1,5 H9 V11 H1 Z M2.5,5 V3 A2.5,2.5 0 0 1 7.5,3 V5"), "Chevron"));
            template.Triggers.Add(locked);
            return template;
        }

        internal static void Apply(AboutWindow window)
        {
            if (SystemParameters.HighContrast) return;
            Base(window);
            window.CopyrightLabel.Foreground = Muted;
            window.GithubHyperlink.Foreground = window.LicenseHyperlink.Foreground = Accent;
            window.ConfirmButton.IsDefault = window.ConfirmButton.IsCancel = true;
            ButtonStyle(window.ConfirmButton, true);
        }

        internal static void Apply(MessageWindow window)
        {
            if (SystemParameters.HighContrast) return;
            Dialog(window, window.WindowBorder);
            window.QuestionText.Foreground = Muted;
            if (window.CloseButton.Content is Path icon) CaptionIcon(icon);
            ButtonSurface(window.CloseButton, Neutral, Brushes.Transparent, Line, 13);
            ButtonStyle(window.ConfirmButton, true);
            ButtonStyle(window.CancelButton, false);
        }

        internal static void Apply(ProcessWindow window)
        {
            if (SystemParameters.HighContrast) return;
            Dialog(window, window.WindowBorder);
            window.PromptText.Foreground = Muted;
            window.ProcessBar.Background = Line;
            window.ProcessBar.Foreground = Accent;
            foreach (var target in new[] { window.MinimizeButton, window.CloseButton })
            {
                foreach (var child in target.Children) if (child is Path icon) CaptionIcon(icon);
                target.ClearValue(Panel.BackgroundProperty);
                var style = new Style(typeof(Grid));
                style.Setters.Add(new Setter(Panel.BackgroundProperty, Brushes.Transparent));
                foreach (var state in new[] { UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty })
                {
                    var active = new Trigger { Property = state, Value = true };
                    active.Setters.Add(new Setter(Panel.BackgroundProperty, Hover));
                    style.Triggers.Add(active);
                }
                var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
                disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
                style.Triggers.Add(disabled);
                target.Style = style;
            }
            ButtonStyle(window.CancelButton, false);
        }

        private static void CaptionIcon(Path icon)
        {
            icon.Stroke = Muted;
            icon.StrokeThickness = 1.4;
        }

        private static void Dialog(Window window, Border border)
        {
            Base(window);
            border.Background = CanvasBrush;
            border.CornerRadius = new CornerRadius(14);
            border.BorderBrush = Line;
        }

        private static void ButtonStyle(Button button, bool primary)
        {
            button.Foreground = primary ? Brushes.White : Ink;
            ButtonSurface(button, primary ? Accent : Neutral, Brushes.Transparent,
                primary ? AccentHover : Line, 16);
        }

        private static void ButtonSurface(Button button, Brush fill, Brush stroke, Brush hover, double radius)
        {
            // 只替换按钮表面；保留 Button 的默认键、焦点、自动化名称和 Click 事件。
            var border = new FrameworkElementFactory(typeof(Border), "Surface");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetValue(Border.BorderBrushProperty, stroke);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BackgroundProperty, fill);
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            When(template, UIElement.IsMouseOverProperty, true, Border.BackgroundProperty, hover);
            When(template, UIElement.IsKeyboardFocusedProperty, true, Border.BorderBrushProperty, ColorBrush(0x104788));
            When(template, ButtonBase.IsPressedProperty, true, UIElement.OpacityProperty, 0.76);
            When(template, UIElement.IsEnabledProperty, false, UIElement.OpacityProperty, 0.55);
            button.Template = template;
        }

        private static void When(ControlTemplate template, DependencyProperty property, bool state, DependencyProperty target, object value)
        {
            var trigger = new Trigger { Property = property, Value = state };
            trigger.Setters.Add(new Setter(target, value, "Surface"));
            template.Triggers.Add(trigger);
        }
    }
}
