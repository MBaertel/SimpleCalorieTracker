using ApplicationLibrary.Navigation;
using ApplicationLibrary.Utils;
using ApplicationServices.Utils;
using BindableGenerators;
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
            typeof(IList<NavTab>),
            typeof(NavigationBar),
            new List<NavTab>(),
            propertyChanged: OnNavStructureChanged);

    public static readonly BindableProperty SelectedTabProperty =
        BindableProperty.Create(
            nameof(Tabs),
            typeof(NavTab),
            typeof(NavigationBar),
            null,
            propertyChanged: OnSelectedTabChanged);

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

    public IList<NavTab> Tabs
    {
        get => (IList<NavTab>)GetValue(TabsProperty);
        set => SetValue(TabsProperty, value);
    }

    public NavTab SelectedTab
    {
        get => (NavTab)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty,value);
    }

    public ICommand NavigateCommand { get; }

    public event EventHandler<NavTab> SelectedTabChanged;

    public ObservableCollection<NavTab> TabsLeft { get; set; } = new();
    public ObservableCollection<NavTab> TabsRight { get; set; } = new();

    public NavigationBar()
	{
        this.Resources.AddConverter<double, double>("BarHeightConverter", x => x * 0.7);

        NavigateCommand = new RelayCommand(x =>
        {
            SelectedTab = (NavTab)x;
        });

		InitializeComponent();
        BuildTabLayout();
	}

    private void BuildTabLayout()
    {
        TabsLeft.Clear();
        TabsRight.Clear();

        var finalFabIndex = FabIndex.HasValue
            ? FabIndex.Value
            : Math.Max(Tabs.Count / 2,0);

        var left = Tabs.Take(finalFabIndex);
        var right = Tabs.Skip(finalFabIndex)
            .Take(Tabs.Count - finalFabIndex);

        TabsLeft.AddRange(left);
        TabsRight.AddRange(right);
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

    private static void OnSelectedTabChanged(BindableObject bindable,object oldValue,object newValue)
    {
        var control = (NavigationBar)bindable;
        control.SelectedTabChanged?.Invoke(control, (NavTab)newValue);
    }
}