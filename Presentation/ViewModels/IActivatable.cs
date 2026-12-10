namespace Presentation.ViewModels
{
    /// <summary>
    /// View models whose view becomes visible on demand (tabs, the Add sheet, pushed pages).
    /// Called every time the view is shown, so data stays fresh without reloading in constructors.
    /// </summary>
    public interface IActivatable
    {
        Task ActivateAsync();
    }
}
