namespace OmniFlow.Ui.Services;

/// <summary>
/// Simple toast notification service for showing messages to users.
/// </summary>
public class ToastService
{
    public event Action<ToastMessage>? OnShow;

    public void ShowSuccess(string message, string? title = null)
        => Show(new ToastMessage(message, title, ToastType.Success));

    public void ShowError(string message, string? title = null)
        => Show(new ToastMessage(message, title, ToastType.Error));

    public void ShowWarning(string message, string? title = null)
        => Show(new ToastMessage(message, title, ToastType.Warning));

    public void ShowInfo(string message, string? title = null)
        => Show(new ToastMessage(message, title, ToastType.Info));

    private void Show(ToastMessage message) => OnShow?.Invoke(message);
}

public record ToastMessage(string Message, string? Title, ToastType Type);

public enum ToastType
{
    Success,
    Error,
    Warning,
    Info
}
