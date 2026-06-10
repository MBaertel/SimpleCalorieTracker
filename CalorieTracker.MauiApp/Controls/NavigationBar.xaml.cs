using CalorieTracker.Application.Common;
using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.Utils;
using Microsoft.Maui.Controls;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace App.Controls;

public partial class NavigationBar : ContentView
{
    public static readonly BindableProperty TabTemplateProperty =
        BindableProperty.Create(
            nameof(TabTemplate),
            typeof(DataTemplate),
            typeof(NavigationBar),
            null);

    public static readonly BindableProperty FabIndexProperty =
        BindableProperty.Create(
            nameof(FabIndex),
            typeof(int?),
            typeof(NavigationBar),
            null);

    public static readonly BindableProperty TabsProperty =
        BindableProperty.Create(
            nameof(Tabs),
            typeof(IEnumerable<ITabPage>),
            typeof(NavigationBar),
            new List<ITabPage>(),
            propertyChanged: OnNavStructureChanged);

    public static readonly BindableProperty SelectedTabProperty =
        BindableProperty.Create(
            nameof(SelectedTab),
            typeof(ITabPage),
            typeof(NavigationBar),
            null);

    public DataTemplate TabTemplate
    {
        get => (DataTemplate)GetValue(TabTemplateProperty);
        set => SetValue(TabTemplateProperty, value);
    }

    public int? FabIndex
    {
        get => (int?)GetValue(FabIndexProperty);
        set => SetValue(FabIndexProperty, value);
    }

    public IEnumerable<ITabPage> Tabs
    {
        get => (IEnumerable<ITabPage>)GetValue(TabsProperty);
        set => SetValue(TabsProperty, value);
    }

    public ITabPage SelectedTab
    {
        get => (ITabPage)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty,value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand ActionButtonCommand { get; }

    public event EventHandler ActionButtonClicked;

    public ObservableCollection<PageInformation> TabsLeft { get; set; } = new();
    public ObservableCollection<PageInformation> TabsRight { get; set; } = new();

    public NavigationBar()
	{
        ActionButtonCommand = new RelayCommand(x =>
        {
            ActionButtonClicked?.Invoke(this, new EventArgs());
        });

        NavigateCommand = new RelayCommand(x =>
        {
            if(x is PageInformation info)
            {
                var tab = Tabs.First(x => x.Info.Title == info.Title);
                SelectedTab = tab;
            }
        });

		InitializeComponent();
        BuildTabLayout();
	}

    private void BuildTabLayout()
    {
        TabsLeft.Clear();
        TabsRight.Clear();

        var count = Tabs.Count();

        var finalFabIndex = FabIndex.HasValue
            ? FabIndex.Value
            : Math.Max(count / 2,0);

        var left = Tabs.Take(finalFabIndex);
        var right = Tabs.Skip(finalFabIndex)
            .Take(count - finalFabIndex);

        TabsLeft.AddRange(left.Select(x => x.Info));
        TabsRight.AddRange(right.Select(x => x.Info));
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();

        TabTemplate = TabTemplate ?? (DataTemplate)Resources["DefaultTabTemplate"];
    }

    private static void OnNavStructureChanged(BindableObject bindable,object oldValue, object newValue)
    {
        var control = (NavigationBar)bindable;
        control.BuildTabLayout();
    }
}