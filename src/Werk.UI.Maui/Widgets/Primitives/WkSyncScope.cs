namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Re-entrancy guard that sets a boolean flag to <see langword="true"/> for the scope lifetime and restores its prior value on disposal.
/// </summary>
public readonly ref partial struct WkSyncScope
{
    private readonly ref bool _flag;
    private readonly bool _wasActive;

    /// <summary>
    /// Initializes a new <see cref="WkSyncScope"/>, saving the current value of <paramref name="flag"/> and setting it to <see langword="true"/>.
    /// </summary>
    /// <param name="flag">Reference to the re-entrancy guard flag to manage.</param>
    public WkSyncScope(ref bool flag)
    {
        _flag = ref flag;
        _wasActive = flag;
        flag = true;
    }

    /// <summary>
    /// Restores the guarded flag to its value prior to entering the scope.
    /// </summary>
    public void Dispose()
    {
        _flag = _wasActive;
    }
}
