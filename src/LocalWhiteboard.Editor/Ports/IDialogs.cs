namespace LocalWhiteboard.Editor.Ports;

/// <summary>The questions the window asks the person before a file action.</summary>
public interface IDialogs
{
    /// <summary>Asks whether to go ahead, with the action's button and Cancel, Cancel being the default.</summary>
    /// <param name="question">The title and message.</param>
    /// <param name="actionText">The words on the button that goes ahead, such as "Discard and open".</param>
    /// <returns>True when the person chose the action.</returns>
    Task<bool> ConfirmAsync(Question question, string actionText);

    /// <summary>Asks Save / Don't save / Cancel before the window closes, Save being the default.</summary>
    /// <param name="question">The title and message.</param>
    /// <returns>The answer; <see cref="CloseAnswer.Cancel"/> also when the question could not be shown.</returns>
    Task<CloseAnswer> AskBeforeClosingAsync(Question question);
}
