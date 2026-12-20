using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Foods;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.Persistence.Consumables;
using ApplicationLibrary.Persistence.Supplements;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Services;
using Microsoft.Extensions.DependencyInjection;
using Presentation.Navigation;
using Presentation.Services;
using Presentation.Theming;
using Presentation.ViewModels;
using Tests.Application;

namespace Tests.Presentation
{
    /// <summary>Dialogs answered from queues; every prompt and alert is recorded.</summary>
    internal sealed class FakeDialogs : IDialogService
    {
        public Queue<decimal?> Numbers { get; } = new();
        public Queue<string?> Texts { get; } = new();
        public Queue<bool> Confirms { get; } = new();
        public Queue<string?> Choices { get; } = new();

        public List<string> Prompts { get; } = new();
        public List<(string Title, string Message)> Alerts { get; } = new();
        public List<string[]> ChoiceOptions { get; } = new();
        public InputKind? LastInputKind { get; private set; }

        public Task<decimal?> PromptNumberAsync(string title, string message, decimal? initialValue = null, string accept = "Add")
        {
            Prompts.Add(title);
            return Task.FromResult(Numbers.Count > 0 ? Numbers.Dequeue() : null);
        }

        public Task<string?> PromptTextAsync(string title, string message, string? initialValue = null, string accept = "OK", InputKind kind = InputKind.Text)
        {
            Prompts.Add(title);
            LastInputKind = kind;
            return Task.FromResult(Texts.Count > 0 ? Texts.Dequeue() : null);
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Cancel")
        {
            Prompts.Add(title);
            return Task.FromResult(Confirms.Count > 0 && Confirms.Dequeue());
        }

        public Task AlertAsync(string title, string message)
        {
            Alerts.Add((title, message));
            return Task.CompletedTask;
        }

        public Task<string?> ChooseAsync(string title, params string[] options)
        {
            Prompts.Add(title);
            ChoiceOptions.Add(options);
            return Task.FromResult(Choices.Count > 0 ? Choices.Dequeue() : null);
        }
    }

    /// <summary>Creates the pushed view model from the container (like the app does) and records the stack.</summary>
    internal sealed class FakeNavigation : INavigationService
    {
        private IServiceProvider? _services;

        public List<object> Stack { get; } = new();
        public int Pops { get; private set; }
        public object? Top => Stack.Count > 0 ? Stack[^1] : null;

        public void Attach(IServiceProvider services) => _services = services;

        public Task PushAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class
        {
            var viewModel = _services!.GetRequiredService<TViewModel>();
            configure?.Invoke(viewModel);
            Stack.Add(viewModel);
            return Task.CompletedTask;
        }

        public Task PopAsync()
        {
            Pops++;
            if (Stack.Count > 0) Stack.RemoveAt(Stack.Count - 1);
            return Task.CompletedTask;
        }

        /// <summary>Popups go on the same stack, so tests treat them like pushed pages.</summary>
        public Task ShowPopupAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : class => PushAsync(configure);

        public Task ClosePopupAsync() => PopAsync();

        public T Pushed<T>() where T : class => Stack.OfType<T>().LastOrDefault()
            ?? throw new AssertFailedException($"{typeof(T).Name} was not pushed. Stack: {string.Join(", ", Stack.Select(x => x.GetType().Name))}");
    }

    /// <summary>Runs posted work straight away, on the calling thread.</summary>
    internal sealed class ImmediateDispatcher : IUiDispatcher
    {
        public void Post(Action action) => action();
    }

    internal sealed class FakeThemes : IThemeService
    {
        public IReadOnlyList<ThemeSwatch> Themes { get; } = new[]
        {
            new ThemeSwatch("fresh", "Fresh", "#F4F4F0", "#FFFFFF", "#1E7A4F"),
            new ThemeSwatch("plum", "Plum", "#3B2440", "#4A2F50", "#2EE8C8"),
        };

        public string CurrentThemeId { get; private set; } = "fresh";
        public AppearanceMode Appearance { get; private set; }
        public event EventHandler? ThemeChanged;

        public void SetTheme(string themeId)
        {
            CurrentThemeId = themeId;
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetAppearance(AppearanceMode appearance)
        {
            Appearance = appearance;
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal sealed class FakeScanner : IBarcodeScanner
    {
        public Queue<string?> Codes { get; } = new();
        public Task<string?> ScanAsync() => Task.FromResult(Codes.Count > 0 ? Codes.Dequeue() : null);
    }

    /// <summary>A lookup whose online source can't be reached.</summary>
    internal sealed class UnreachableLookup : IFoodLookupService
    {
        public string OnlineSourceName => "Fake DB";
        public string? SourceName(global::Domain.Foods.FoodKind kind) => kind == global::Domain.Foods.FoodKind.Raw ? "Fake USDA" : "Fake DB";
        public Task<global::Domain.Foods.Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("offline");
        public Task<IReadOnlyList<global::Domain.Foods.Food>> SearchRecentAsync(string query, global::Domain.Foods.FoodKind kind = default,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<global::Domain.Foods.Food>>(Array.Empty<global::Domain.Foods.Food>());
        public Task<IReadOnlyList<global::Domain.Foods.Food>> SearchOnlineAsync(string query, global::Domain.Foods.FoodKind kind = default,
            CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("offline");
        public Task<global::Domain.Foods.Food> ImportAsync(global::Domain.Foods.Food food) => throw new HttpRequestException("offline");
    }

    /// <summary>
    /// The real application services (in-memory SQLite, fixed clock) plus fake platform services,
    /// in a container registered like the app's, so view models are created and navigate as in the app.
    /// </summary>
    internal sealed class UiApp
    {
        /// <summary>The default "now": a fixed Thursday at noon, so results don't depend on the day the tests run.</summary>
        public static readonly DateTime DefaultNow = TestApp.Now.Date.AddHours(12);

        /// <param name="now">Defaults to <see cref="DefaultNow"/>. View models and services share this clock.</param>
        /// <param name="configure">Runs last, so a test can replace a registration (e.g. a failing lookup).</param>
        public UiApp(DateTime? now = null, Action<IServiceCollection>? configure = null)
        {
            Backend = new TestApp(DateTime.SpecifyKind(now ?? DefaultNow, DateTimeKind.Unspecified));
            var services = new ServiceCollection();
            var b = Backend;
            services.AddSingleton<TimeProvider>(b.Clock);
            services.AddSingleton<IConsumableQueries>(b.ConsumableQueries);
            services.AddSingleton<IConsumableRepository>(b.Consumables);
            services.AddSingleton<ISupplementQueries>(b.SupplementQueries);
            services.AddSingleton<ISupplementRepository>(b.Supplements);
            services.AddSingleton<ITrackingQueries>(b.TrackingQueries);
            services.AddSingleton<ITrackingService>(b.Tracking);
            services.AddSingleton<IDailySummaryService>(b.Summaries);
            services.AddSingleton<IExercisePlanService>(b.Plan);
            services.AddSingleton<IGoalService>(b.Goals);
            services.AddSingleton<IHealthPlanService>(b.HealthPlan);
            services.AddSingleton<ITrainingCheckInService>(b.CheckIns);
            services.AddSingleton<IExerciseLibraryService>(b.Library);
            services.AddSingleton<IFoodLookupService>(b.Lookup);
            services.AddSingleton<IEventBus>(b.Bus);

            services.AddSingleton<IDialogService>(Dialogs);
            services.AddSingleton<INavigationService>(Navigation);
            services.AddSingleton<IUiDispatcher>(new ImmediateDispatcher());
            services.AddSingleton<IThemeService>(Themes);
            services.AddSingleton<IBarcodeScanner>(Scanner);
            services.AddSingleton<MealDraft>();
            services.AddSingleton<FoodActions>();
            services.AddSingleton<Onboarding>();

            // Same lifetimes as the app: tabs and the sheet live for the app's lifetime, pushed pages are fresh.
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<AddSheetViewModel>();
            services.AddSingleton<HomeViewModel>();
            services.AddSingleton<StatsViewModel>();
            services.AddSingleton<FoodViewModel>();
            services.AddSingleton<ProfileViewModel>();
            services.AddTransient<FoodSearchViewModel>();
            services.AddTransient<FoodEditorViewModel>();
            services.AddTransient<AmountViewModel>();
            services.AddSingleton<IFoodSourceSettings>(FoodSources);
            services.AddTransient<MealEditorViewModel>();
            services.AddTransient<LogExerciseViewModel>();
            services.AddTransient<PlannedExerciseEditorViewModel>();
            services.AddTransient<CheckInViewModel>();
            services.AddTransient<LogSessionViewModel>();
            services.AddTransient<SupplementEditorViewModel>();
            services.AddTransient<MicronutrientsViewModel>();
            services.AddTransient<PlanSetupViewModel>();
            services.AddTransient<ExerciseEditorViewModel>();

            configure?.Invoke(services);
            Services = services.BuildServiceProvider();
            Navigation.Attach(Services);
        }

        public TestApp Backend { get; }
        public FakeDialogs Dialogs { get; } = new();
        public FakeNavigation Navigation { get; } = new();
        public FakeThemes Themes { get; } = new();
        public FakeScanner Scanner { get; } = new();
        public InMemoryFoodSourceSettings FoodSources { get; } = new();
        public IServiceProvider Services { get; }

        /// <summary>Today by the app's clock; use it instead of DateTime.Today.</summary>
        public DateTime Today => Backend.Clock.GetLocalNow().Date;

        public T Get<T>() where T : notnull => Services.GetRequiredService<T>();

        /// <summary>The amount page on top of the stack.</summary>
        public AmountViewModel AmountPage => Navigation.Top as AmountViewModel
            ?? throw new AssertFailedException($"No amount page is open. Stack: {string.Join(", ", Navigation.Stack.Select(x => x.GetType().Name))}");

        /// <summary>Answers the open amount page: a quantity, in grams unless another unit is named.</summary>
        public async Task EnterAmountAsync(string quantity, string unit = "g")
        {
            var page = AmountPage;
            page.SelectUnitCommand.Execute(page.Portions.Concat(page.Units).Single(x => x.Name == unit));
            page.Quantity = quantity;
            await page.AcceptCommand.RunAsync();
            Assert.IsFalse(page.HasError, page.Error);
        }

        /// <summary>Leaves the open amount page without choosing.</summary>
        public Task CancelAmountAsync() => AmountPage.BackCommand.RunAsync();
    }

    /// <summary>Base for UI tests: a fixed culture so formatted text is predictable.</summary>
    public abstract class UiTest
    {
        private System.Globalization.CultureInfo? _culture, _uiCulture;

        [TestInitialize]
        public void UseEnglishCulture()
        {
            _culture = System.Globalization.CultureInfo.CurrentCulture;
            _uiCulture = System.Globalization.CultureInfo.CurrentUICulture;
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        }

        [TestCleanup]
        public void RestoreCulture()
        {
            System.Globalization.CultureInfo.CurrentCulture = _culture!;
            System.Globalization.CultureInfo.CurrentUICulture = _uiCulture!;
        }
    }

    internal static class SearchExtensions
    {
        /// <summary>Every result in the visible groups, in the order shown.</summary>
        public static List<ConsumableItem> AllItems(this FoodSearchViewModel search) =>
            search.Sections.Where(x => x.IsVisible).SelectMany(x => x.Items).ToList();
    }

    internal static class CommandExtensions
    {
        /// <summary>Waits for debounced work (e.g. search as you type) to show its result.</summary>
        public static async Task Eventually(Func<bool> condition, string because, int timeoutMs = 5000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!condition())
            {
                if (DateTime.UtcNow > until) throw new AssertFailedException($"Timed out waiting: {because}");
                await Task.Delay(20);
            }
        }

        /// <summary>Runs a command and waits for it when it is asynchronous.</summary>
        public static async Task RunAsync(this System.Windows.Input.ICommand command, object? parameter = null)
        {
            if (command is global::Presentation.Utils.AsyncRelayCommand async)
                await async.ExecuteAsync(parameter);
            else
                command.Execute(parameter);
        }
    }
}
