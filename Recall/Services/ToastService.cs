namespace Recall.Services;

/// <summary>Short messages in the corner of the screen ("Saved", "Couldn't reach LeetCode").</summary>
public sealed class ToastService
{
    public sealed record Toast(Guid Id, string Text, bool IsError);

    private readonly List<Toast> toasts = new();

    public IReadOnlyList<Toast> Items => toasts;

    public event Action? Changed;

    public void Show(string text) => Add(text, false);

    public void Error(string text) => Add(text, true);

    private void Add(string text, bool isError)
    {
        var toast = new Toast(Guid.NewGuid(), text, isError);
        lock (toasts) toasts.Add(toast);
        Changed?.Invoke();
        _ = RemoveLaterAsync(toast);
    }

    private async Task RemoveLaterAsync(Toast toast)
    {
        await Task.Delay(TimeSpan.FromSeconds(4.5));
        lock (toasts) toasts.Remove(toast);
        Changed?.Invoke();
    }
}
