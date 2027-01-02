using System.Windows.Input;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Extension members for safely invoking <see cref="ICommand"/> instances.
/// </summary>
public static partial class WkCommandExtensions
{
    extension(ICommand? @this)
    {
        /// <summary>
        /// Executes the command with <paramref name="parameter"/> if it is not <see langword="null"/> and <see cref="ICommand.CanExecute"/> returns <see langword="true"/>.
        /// </summary>
        /// <param name="parameter">Optional data passed to <see cref="ICommand.CanExecute"/> and <see cref="ICommand.Execute"/>.</param>
        public void TryExecute(object? parameter = null)
        {
            if (@this is not null && @this.CanExecute(parameter))
            {
                @this.Execute(parameter);
            }
        }
    }
}
