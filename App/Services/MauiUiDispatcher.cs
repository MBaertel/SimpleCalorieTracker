namespace App.Services
{
    /// <summary>Posts work to the MAUI main thread.</summary>
    public sealed class MauiUiDispatcher : IUiDispatcher
    {
        public void Post(Action action) => MainThread.BeginInvokeOnMainThread(action);
    }
}
