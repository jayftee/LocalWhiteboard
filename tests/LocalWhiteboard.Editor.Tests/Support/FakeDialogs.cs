using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>Dialogs that give the answers a test lined up, and keep every question they were asked.</summary>
internal sealed class FakeDialogs : IDialogs
{
    public bool ConfirmAnswer { get; set; } = true;

    public CloseAnswer CloseAnswer { get; set; } = CloseAnswer.Cancel;

    public List<(Question Question, string ActionText)> Confirmations { get; } = [];

    public List<Question> CloseQuestions { get; } = [];

    public Task<bool> ConfirmAsync(Question question, string actionText)
    {
        Confirmations.Add((question, actionText));
        return Task.FromResult(ConfirmAnswer);
    }

    public Task<CloseAnswer> AskBeforeClosingAsync(Question question)
    {
        CloseQuestions.Add(question);
        return Task.FromResult(CloseAnswer);
    }
}
