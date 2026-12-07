using Microsoft.AspNetCore.Components;
using Recall.Services;

namespace Recall.Components;

/// <summary>Base class for pages: gives access to the library and re-renders whenever it changes.</summary>
public abstract class RecallPage : ComponentBase, IDisposable
{
    [Inject] protected RecallState State { get; set; } = default!;
    [Inject] protected ToastService Toasts { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

    protected DateOnly Today => State.Today;

    protected override void OnInitialized() => State.Changed += OnStateChanged;

    private void OnStateChanged() => InvokeAsync(StateHasChanged);

    public virtual void Dispose()
    {
        State.Changed -= OnStateChanged;
        GC.SuppressFinalize(this);
    }
}
