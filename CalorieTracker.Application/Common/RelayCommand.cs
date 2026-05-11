using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace CalorieTracker.Application.Common
{
    public class RelayCommand : ICommand
    {
        private Action<object?> _func;
        private Func<object?, bool>? _canExecuteFunc;

        public RelayCommand(Action<object?> func, Func<object?, bool>? canExecuteFunc = null)
        {
            _func = func;
            _canExecuteFunc = canExecuteFunc;
        }   

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) =>
            _canExecuteFunc != null ? _canExecuteFunc(parameter) : true;

        public void Execute(object? parameter) =>
            _func(parameter);
    }
}
