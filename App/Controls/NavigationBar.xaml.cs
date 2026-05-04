using App.Types;
using ApplicationLibrary.Utils;
using BindableGenerators;

namespace App.Controls;

public partial class NavigationBar : ContentView
{
    public static readonly BindableProperty TabTemplateProperty =
        BindableProperty.Create(
            nameof(TabTemplate),
            typeof(DataTemplate),
            typeof(NavigationBar),
            default(DataTemplate));

    public static readonly BindableProperty FabTemplateProperty =
        BindableProperty.Create(
            nameof(FabTemplate),
            typeof(DataTemplate),
            typeof(NavigationBar),
            default(DataTemplate));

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

    public static readonly BindableProperty FabProperty =
        BindableProperty.Create(
            nameof(Fab),
            typeof(NavFab),
            typeof(NavigationBar),
            default(NavFab),
            propertyChanged: OnNavStructureChanged);

    public DataTemplate TabTemplate
    {
        get => (DataTemplate)GetValue(TabTemplateProperty);
        set => SetValue(TabTemplateProperty, value);
    }

    public DataTemplate FabTemplate
    {
        get => (DataTemplate)GetValue(FabTemplateProperty);
        set => SetValue(FabTemplateProperty, value);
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

    public NavFab Fab
    {
        get => (NavFab)GetValue(FabProperty);
        set => SetValue(FabProperty, value);
    }

    [BindableProperty]
    public Color BackgroundColor { get; set; } = Color.FromArgb("#000000");

    public IEnumerable<NavItem> Items => BuildItems();


    public NavigationBar()
	{
        this.Resources.Add("TemplateSelector", new LambdaTemplateSelector((x,y) =>
        {
            if (x.GetType() == typeof(NavTab))
                return TabTemplate;
            else
                return FabTemplate;
        }));

		InitializeComponent();
	}

    protected override void OnParentSet()
    {
        base.OnParentSet();

        if (TabTemplate == null)
            TabTemplate = (DataTemplate)Resources["DefaultTabTemplate"];

        if (FabTemplate == null)
            FabTemplate = (DataTemplate)Resources["DefaultFabTemplate"];
    }

    private IEnumerable<NavItem> BuildItems()
    {
        var items = new List<NavItem>();
        if(Tabs != null)
            items.AddRange(Tabs);

        if (Fab != null)
            items.Insert(FabIndex ?? items.Count / 2, Fab);

        return items;
    }

    private static void OnNavStructureChanged(BindableObject bindable,object oldValue, object newValue)
    {
        var control = (NavigationBar)bindable;
        control.OnPropertyChanged(nameof(Items));
    }
}