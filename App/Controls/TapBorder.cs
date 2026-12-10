using System.Windows.Input;

namespace App.Controls
{
    /// <summary>
    /// A Border that runs a command when tapped. Follows the command's CanExecute:
    /// it is disabled and dimmed while the command can't run.
    /// Used for cards, tiles and icon buttons that a plain Button can't express.
    /// </summary>
    public class TapBorder : Border
    {
        private const double DisabledOpacity = 0.45;

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(TapBorder), null,
            propertyChanged: (b, o, n) => ((TapBorder)b).OnCommandChanged((ICommand?)o, (ICommand?)n));

        public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
            nameof(CommandParameter), typeof(object), typeof(TapBorder), null,
            propertyChanged: (b, _, _) => ((TapBorder)b).UpdateEnabled());

        public TapBorder()
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (Command?.CanExecute(CommandParameter) == true)
                    Command.Execute(CommandParameter);
            };
            GestureRecognizers.Add(tap);
        }

        public ICommand? Command
        {
            get => (ICommand?)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        public object? CommandParameter
        {
            get => GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

        private void OnCommandChanged(ICommand? oldCommand, ICommand? newCommand)
        {
            if (oldCommand != null) oldCommand.CanExecuteChanged -= OnCanExecuteChanged;
            if (newCommand != null) newCommand.CanExecuteChanged += OnCanExecuteChanged;
            UpdateEnabled();
        }

        private void OnCanExecuteChanged(object? sender, EventArgs e) => UpdateEnabled();

        private void UpdateEnabled()
        {
            var enabled = Command?.CanExecute(CommandParameter) ?? true;
            IsEnabled = enabled;
            Opacity = enabled ? 1 : DisabledOpacity;
        }
    }
}
