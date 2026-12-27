using System;
using System.Windows.Input;

namespace Real_ESRGAN_GUI_WPF.Infrastructure
{
    internal sealed class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;

        internal RelayCommand(Action execute, Func<bool> canExecute = null)
            : this(_ => execute(), _ => canExecute?.Invoke() ?? true) { }

        internal RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;
        public bool CanExecute(object parameter) => _canExecute?.Invoke(parameter) ?? true;
        public void Execute(object parameter)
        {
            if (CanExecute(parameter)) _execute(parameter);
        }

        internal void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
