using LocalWhiteboard.Editor.Ports;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LocalWhiteboard.App.Adapters;

/// <summary>
/// The window's dialogs, in its light or dark theme. Only one can be open at a time: asking while one is open shows nothing,
/// and the answer is the safe one (Cancel).
/// </summary>
/// <param name="root">The window's root element, whose theme the dialogs take.</param>
internal sealed class Dialogs(FrameworkElement root) : IDialogs
{
    private static readonly Dictionary<ContentDialogResult, CloseAnswer> _closeAnswers = new()
    {
        [ContentDialogResult.Primary] = CloseAnswer.Save,
        [ContentDialogResult.Secondary] = CloseAnswer.DontSave,
        [ContentDialogResult.None] = CloseAnswer.Cancel,
    };

    private bool _oneIsOpen;

    /// <summary>Gets a value indicating whether the window can show a dialog yet.</summary>
    public bool CanShow => root.XamlRoot is not null;

    /// <inheritdoc/>
    public async Task<bool> ConfirmAsync(Question question, string actionText)
    {
        ArgumentNullException.ThrowIfNull(question);
        var answer = await ShowAsync(new ContentDialog
        {
            Title = question.Title,
            Content = question.Message,
            PrimaryButtonText = actionText,
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        });
        return answer == ContentDialogResult.Primary;
    }

    /// <inheritdoc/>
    public async Task<CloseAnswer> AskBeforeClosingAsync(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var answer = await ShowAsync(new ContentDialog
        {
            Title = question.Title,
            Content = question.Message,
            PrimaryButtonText = "Save",
            SecondaryButtonText = "Don't save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
        });
        return _closeAnswers[answer];
    }

    /// <summary>Tells the person something failed.</summary>
    /// <param name="notice">What failed, and why.</param>
    /// <returns>A task that completes when the dialog is closed, or at once when it cannot be shown.</returns>
    public Task ShowErrorAsync(ErrorNotice notice) => ShowAsync(new ContentDialog
    {
        Title = notice.Title,
        Content = notice.Detail,
        CloseButtonText = "OK",
    });

    /// <summary>Shows the About box. While any dialog is open, including another About box, it shows nothing.</summary>
    /// <returns>A task that completes when the box is closed, or at once when it cannot be shown.</returns>
    public Task ShowAboutAsync() => ShowAsync(new ContentDialog
    {
        Content = new About.AboutDialog(),
        CloseButtonText = "Close",
        DefaultButton = ContentDialogButton.Close,
    });

    private async Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
        if (_oneIsOpen || CanShow == false)
        {
            return ContentDialogResult.None;
        }

        dialog.XamlRoot = root.XamlRoot;
        dialog.RequestedTheme = root.RequestedTheme;
        _oneIsOpen = true;
        try
        {
            return await dialog.ShowAsync();
        }
        finally
        {
            _oneIsOpen = false;
        }
    }
}
