namespace Presentation.Services
{
    /// <summary>Runs work on the UI thread (events from the backend can arrive on any thread).</summary>
    public interface IUiDispatcher
    {
        void Post(Action action);
    }
}
