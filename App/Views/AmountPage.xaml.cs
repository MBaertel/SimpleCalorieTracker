namespace App.Views;

/// <summary>
/// The amount popup: a card at the bottom over the dimmed page it was opened from (shown as a modal page with a
/// see-through background). The card slides in, and is never taller than most of the screen; its middle scrolls.
/// </summary>
public partial class AmountPage : ActivatingPage
{
    private const double MaxCardShare = 0.88;

    public AmountPage(AmountViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (height > 0) Card.MaximumHeightRequest = height * MaxCardShare;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var from = Height > 0 ? Height : 600;
        Card.TranslationY = from;
        await Card.TranslateToAsync(0, 0, 220, Easing.CubicOut);
    }
}
