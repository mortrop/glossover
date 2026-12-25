using System.Windows;
using System.Windows.Controls;
using Glossover.App.Services;

namespace Glossover.App.Controls;

/// <summary>
/// The languages to read. The list opens at the chosen one, so the detection, which comes first,
/// would be out of sight. That is why it stays above the part that scrolls.
/// </summary>
public sealed class SourceLanguageList : ComboBox
{
    public SourceLanguageList()
    {
        SetResourceReference(StyleProperty, typeof(ComboBox));
        DisplayMemberPath = nameof(LanguageOption.Name);
        ItemsSource = LanguageOption.Sources;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ((TextBlock)GetTemplateChild("PinnedName")).Text = Strings.DetectTitle;
        ((TextBlock)GetTemplateChild("PinnedHelp")).Text = Strings.DetectHelp;
        ((UIElement)GetTemplateChild("Pinned")).Visibility = Visibility.Visible;
        ((Button)GetTemplateChild("PinnedButton")).Click += (_, _) =>
        {
            SelectedIndex = 0;
            IsDropDownOpen = false;
        };
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        // Not collapsed, because the list could not find its place then and would open at the end
        if (item is LanguageOption { Code: TranslationService.Detect }) ((FrameworkElement)element).Height = 0;
    }
}
