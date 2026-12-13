using Domain.Health;
using Domain.Tracking;
using Presentation.Services;
using Presentation.Utils;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    [TestClass]
    public class PlanSetupViewModelTests : UiTest
    {
        // Step numbers (only the ones the approach needs are shown).
        private const int Goals = 0, Approach = 1, Body = 2, Activity = 3, WeightGoal = 4, Training = 5,
            Equipment = 6, Schedule = 7, Progression = 8, ExercisesStep = 9, Review = 10;

        private static async Task<PlanSetupViewModel> Open(UiApp app)
        {
            var vm = app.Get<PlanSetupViewModel>();
            vm.Start();
            await vm.ActivateAsync();
            return vm;
        }

        private static async Task Next(PlanSetupViewModel vm, int expectedStep)
        {
            await vm.NextCommand.RunAsync();
            Assert.AreEqual(expectedStep, vm.Step, vm.Error);
        }

        private static void Toggle(PlanSetupViewModel vm, string label) =>
            vm.ToggleChipCommand.Execute(vm.GoalChips.Concat(vm.ApproachChips).Concat(vm.FocusChips).Concat(vm.EquipmentChips)
                .Concat(vm.LimitationChips).Single(x => x.Label == label));

        private static bool IsOn(PlanSetupViewModel vm, string label) =>
            vm.GoalChips.Concat(vm.ApproachChips).Single(x => x.Label == label).IsSelected;

        /// <summary>Answers the survey with the given goals and the approach they suggest.</summary>
        private static async Task Survey(PlanSetupViewModel vm, params string[] goals)
        {
            foreach (var goal in goals) Toggle(vm, goal);
            await Next(vm, Approach);
            await vm.NextCommand.RunAsync();
        }

        private static void FillBody(PlanSetupViewModel vm)
        {
            vm.SexIndex = (int)Sex.Male;
            vm.BirthDate = UiApp.DefaultNow.Date.AddYears(-35);
            vm.Height = "180";
            vm.Weight = "90";
        }

        [TestMethod]
        public async Task The_survey_comes_first_and_suggests_an_approach()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Assert.AreEqual("Your goals", vm.StepTitle);
            Assert.AreEqual("Step 1 of 3", vm.StepCaption); // goals, approach, review until an approach is chosen
            Assert.IsTrue(vm.IsGoalsStep);

            await Next(vm, Goals);
            Assert.AreEqual("Pick at least one goal.", vm.Error);

            // Losing and gaining weight exclude each other.
            Toggle(vm, "Lose weight");
            Toggle(vm, "Gain weight");
            Assert.IsFalse(IsOn(vm, "Lose weight"));
            Toggle(vm, "Lose weight");
            Assert.IsFalse(IsOn(vm, "Gain weight"));
            Toggle(vm, "Build muscle");
            Assert.AreEqual(HealthGoals.LoseWeight | HealthGoals.BuildMuscle, vm.HealthGoals);

            await Next(vm, Approach);
            Assert.AreEqual("Your approach", vm.StepTitle);
            Assert.AreEqual(PlanParts.CalorieTarget | PlanParts.ExercisePlan, vm.Parts);
            StringAssert.Contains(vm.ApproachHint, "calorie & macro targets and exercise plan");
            Assert.AreEqual("Step 2 of 11", vm.StepCaption); // every step: the calorie target needs the activity step too

            // "Just track" and the plan parts exclude each other.
            Toggle(vm, "Just track");
            Assert.AreEqual(PlanParts.None, vm.Parts);
            Assert.AreEqual("Continue", vm.NextText);
            Assert.AreEqual("Step 2 of 3", vm.StepCaption);
            Toggle(vm, "Daily movement");
            Assert.IsFalse(IsOn(vm, "Just track"));
            Toggle(vm, "Daily movement");
            await Next(vm, Approach);
            StringAssert.StartsWith(vm.Error, "Pick at least one way");

            // Once chosen, going back to the goals doesn't override the approach.
            Toggle(vm, "Exercise plan");
            await vm.BackCommand.RunAsync();
            Assert.AreEqual(Goals, vm.Step);
            Toggle(vm, "Improve fitness");
            await Next(vm, Approach);
            Assert.AreEqual(PlanParts.ExercisePlan, vm.Parts);
            await Next(vm, Body);
        }

        [TestMethod]
        public async Task A_full_plan_asks_for_everything()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Toggle(vm, "Lose weight");
            Toggle(vm, "Build muscle");
            await Next(vm, Approach);
            Toggle(vm, "Daily movement");
            Assert.AreEqual(PlanParts.All, vm.Parts);
            await Next(vm, Body);

            Assert.AreEqual("About you", vm.StepTitle);
            Assert.AreEqual("Step 3 of 11", vm.StepCaption);
            Assert.IsTrue(vm.NeedsBodyDetails);
            Assert.AreEqual(string.Empty, vm.Weight); // nothing logged yet

            // Typed text that isn't a number.
            vm.Height = "tall";
            await Next(vm, Body);
            Assert.AreEqual("Height should be a number in cm.", vm.Error);
            vm.Height = "180";
            vm.Weight = "heavy";
            await Next(vm, Body);
            Assert.AreEqual("Weight should be a number in kg.", vm.Error);
            vm.Weight = "";
            vm.BodyFat = "lean";
            await Next(vm, Body);
            Assert.AreEqual("Body fat should be a number in %.", vm.Error);
            vm.BodyFat = "";

            // Missing inputs come from the plan service.
            await Next(vm, Body);
            StringAssert.StartsWith(vm.Error, "Which sex");
            Assert.IsTrue(vm.HasError);
            FillBody(vm);
            await Next(vm, Activity);
            Assert.IsNull(vm.Error);
            Assert.IsTrue(vm.ShowsKnownNumbers);

            await Next(vm, Activity);
            StringAssert.StartsWith(vm.Error, "How active are you");
            vm.SelectOptionCommand.Execute(vm.Activities[2]);
            Assert.AreEqual(1, vm.Activities.Count(x => x.IsSelected));
            Assert.IsTrue(vm.Activities[2].HasDetail);
            await Next(vm, WeightGoal);

            vm.TargetWeight = "light";
            await Next(vm, WeightGoal);
            Assert.AreEqual("Target weight should be a number in kg.", vm.Error);
            vm.TargetWeight = "";
            vm.TargetBodyFat = "x";
            await Next(vm, WeightGoal);
            Assert.AreEqual("Target body fat should be a number in %.", vm.Error);
            vm.TargetBodyFat = "";
            await Next(vm, WeightGoal);
            StringAssert.StartsWith(vm.Error, "What weight would you like to reach");
            vm.TargetWeight = "95";
            await Next(vm, WeightGoal);
            StringAssert.StartsWith(vm.Error, "To lose weight, the target should be below");

            vm.TargetWeight = "82";
            StringAssert.StartsWith(vm.RateHint, "About 0.45 kg less per week");
            Assert.IsTrue(vm.HasRateHint);
            vm.RateIndex = (int)ChangeRate.Slow;
            StringAssert.StartsWith(vm.RateHint, "About 0.22 kg less per week");
            await Next(vm, Training);

            Assert.AreEqual("Training", vm.StepTitle);
            foreach (var option in vm.ExperienceOptions) option.IsSelected = false;
            await Next(vm, Training);
            Assert.AreEqual("How experienced are you with training?", vm.Error);
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[0]);
            Toggle(vm, "Legs");
            await Next(vm, Equipment);

            vm.EquipmentPreset = 2; // bodyweight
            Assert.IsFalse(vm.EquipmentChips.Any(x => x.IsSelected));
            vm.EquipmentPreset = 1; // home
            Assert.AreEqual(2, vm.EquipmentChips.Count(x => x.IsSelected));
            vm.EquipmentPreset = 0; // gym
            Toggle(vm, "Pool");
            Assert.AreEqual(0, vm.EquipmentPreset); // gym plus pool is still a gym
            Toggle(vm, "Barbell & rack");
            Assert.AreEqual(3, vm.EquipmentPreset); // custom
            vm.EquipmentPreset = 3; // custom leaves the chips alone
            Toggle(vm, "Knees");
            await Next(vm, Schedule);

            vm.IncreaseSessionsCommand.Execute(null);
            Assert.AreEqual("4 sessions a week", vm.SessionsText);
            for (var i = 0; i < 9; i++) vm.DecreaseSessionsCommand.Execute(null);
            Assert.AreEqual(0, vm.SessionsPerWeek);
            vm.IncreaseSessionsCommand.Execute(null);
            Assert.AreEqual("1 session a week", vm.SessionsText);
            vm.SessionsPerWeek = 3;
            vm.ToggleDayCommand.Execute(vm.Days[1]);
            vm.ToggleDayCommand.Execute(vm.Days[3]);
            vm.ToggleDayCommand.Execute(vm.Days[5]);
            vm.MinutesIndex = 2;
            vm.StyleIndex = 0;
            StringAssert.StartsWith(vm.StyleHint, "Longer, even-paced");
            vm.StyleIndex = 2;
            StringAssert.StartsWith(vm.StyleHint, "Interval cardio");
            vm.StyleIndex = 1;
            StringAssert.StartsWith(vm.StyleHint, "Cardio alternates");
            vm.IncludeCoolDown = false;
            await Next(vm, Progression);

            // By feedback (the default): check-ins, and the example is what "just right" every time gives.
            Assert.IsTrue(vm.ShowsCheckIns);
            Assert.AreEqual("Step size", vm.ProgressionStepTitle);
            StringAssert.StartsWith(vm.ProgressionDescription, "Rate each session");
            StringAssert.StartsWith(vm.ProgressionExample, "If every session feels just right:\nStrength: week 1 2 × 10");
            vm.SelectOptionCommand.Execute(vm.ProgressionOptions[0]);
            Assert.IsFalse(vm.HasProgressionExample);
            Assert.IsFalse(vm.ShowsCheckIns);
            // On a fixed schedule: no check-ins.
            vm.SelectOptionCommand.Execute(vm.ProgressionModeOptions[1]);
            vm.SelectOptionCommand.Execute(vm.ProgressionOptions[2]);
            Assert.IsFalse(vm.ShowsCheckIns);
            Assert.AreEqual("How quickly", vm.ProgressionStepTitle);
            StringAssert.StartsWith(vm.ProgressionExample, "Strength: week 1 2 × 10");
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[2]);
            StringAssert.StartsWith(vm.ProgressionExample, "Strength: week 1 4 × 10");
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[0]);
            Assert.IsFalse(string.IsNullOrEmpty(vm.ProgressionDescription));
            await Next(vm, ExercisesStep);

            Assert.AreEqual("Build my plan", vm.NextText);
            Assert.AreEqual(0, vm.ExerciseFilter);
            Assert.IsTrue(vm.Exercises.All(x => x.Exercise.Category == ExerciseCategory.Strength));
            // Barbell exercises aren't offered without a barbell, and knee-heavy ones are spared.
            Assert.IsFalse(vm.Exercises.Any(x => x.Exercise.Id == BuiltInExercises.Squat));
            Assert.IsTrue(vm.HasHiddenText);
            StringAssert.Contains(vm.HiddenText, "aren't shown");
            vm.ExerciseFilter = 1;
            Assert.IsTrue(vm.Exercises.All(x => x.Exercise.Category == ExerciseCategory.Cardio));
            vm.ExerciseFilter = 0;

            var pick = vm.Exercises[0];
            await vm.CycleExerciseCommand.RunAsync(pick);
            Assert.AreEqual("Favourite", pick.StateText);
            Assert.IsTrue(pick.HasState);
            Assert.IsTrue((await app.Backend.Library.GetAsync(pick.Exercise.Id))!.IsFavourite);
            var skip = vm.Exercises[1];
            await vm.CycleExerciseCommand.RunAsync(skip);
            await vm.CycleExerciseCommand.RunAsync(skip);
            Assert.AreEqual("Excluded", skip.StateText);
            Assert.IsFalse((await app.Backend.Library.GetAsync(skip.Exercise.Id))!.IsFavourite);
            var undone = vm.Exercises[2];
            await vm.CycleExerciseCommand.RunAsync(undone);
            await vm.CycleExerciseCommand.RunAsync(undone);
            await vm.CycleExerciseCommand.RunAsync(undone);
            Assert.AreEqual(string.Empty, undone.StateText);
            Assert.IsFalse(string.IsNullOrEmpty(pick.Detail));

            await vm.AddExerciseCommand.RunAsync();
            Assert.AreEqual(ExerciseCategory.Strength, PlanSetupText.CategoryAt(app.Navigation.Pushed<ExerciseEditorViewModel>().Category));

            await Next(vm, Review);
            Assert.IsTrue(vm.IsReviewStep);
            Assert.AreEqual("Your plan", vm.StepTitle);
            Assert.IsTrue(vm.HasCalorieTarget);
            Assert.IsFalse(string.IsNullOrEmpty(vm.KcalText));
            StringAssert.StartsWith(vm.MacroText, "Protein ");
            StringAssert.Contains(vm.EnergyText, "BMI");
            StringAssert.Contains(vm.EnergyText, "→");
            Assert.AreEqual(UserGoals.Each.Count, vm.Targets.Count);
            Assert.IsTrue(vm.Targets.All(x => x.Proposed != null));
            Assert.IsTrue(vm.HasSessions);
            Assert.IsTrue(vm.HasNotes);
            Assert.IsFalse(vm.Sessions.Any(x => x.Name == skip.Name));
            Assert.IsTrue(vm.Sessions.Any(x => x.HasProgression));

            // Own value for calories: the macros follow it. Then back to the plan's value.
            var calories = vm.Targets.Single(x => x.Target == GoalTargets.Calories);
            var carbs = vm.Targets.Single(x => x.Target == GoalTargets.Carbs);
            var planCarbs = carbs.Proposed;
            Assert.IsFalse(calories.IsManual);
            Assert.AreEqual("Plan's value", calories.ProposedText);
            Assert.AreEqual(Format.Number(calories.Proposed!.Value), calories.Placeholder);
            calories.Text = "2222.4";
            Assert.AreEqual(2222m, calories.Manual);
            Assert.AreEqual("2,222 kcal", calories.ValueText);
            Assert.AreEqual("2,222", vm.KcalText);
            StringAssert.StartsWith(calories.ProposedText, "Yours · plan suggests ");
            Assert.AreNotEqual(planCarbs, carbs.Proposed);
            StringAssert.Contains(vm.MacroText, $"Carbs {Format.Number(carbs.Proposed!.Value)} g");
            calories.Text = "";
            Assert.IsFalse(calories.IsManual);
            Assert.AreEqual(planCarbs, carbs.Proposed);

            var protein = vm.Targets.Single(x => x.Target == GoalTargets.Protein);
            protein.Text = "lots";
            Assert.IsTrue(protein.IsInvalid);
            await vm.ApplyCommand.RunAsync();
            StringAssert.StartsWith(vm.Error, "Protein should be a number in g");
            Assert.AreEqual(0, app.Navigation.Pops);
            protein.Text = "190";

            await vm.ApplyCommand.RunAsync();

            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(190m, goals.ProteinGrams);
            Assert.IsTrue(goals.IsLocked(GoalTargets.Protein));
            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories));
            Assert.AreEqual(GoalTargets.None, goals.WithoutTarget);
            Assert.AreEqual(90m, await app.Backend.HealthPlan.GetCurrentWeightAsync()); // the typed weight became a weigh-in
            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(HealthGoals.LoseWeight | HealthGoals.BuildMuscle, profile.Goals);
            Assert.AreEqual(PlanParts.All, profile.Parts);
            Assert.AreEqual(TrainingGoals.MuscleMass | TrainingGoals.BodyComposition, profile.TrainingGoals);
            Assert.AreEqual(82m, profile.TargetWeightKg);
            Assert.AreEqual(ExperienceLevel.Beginner, profile.Experience);
            Assert.AreEqual(60, profile.MinutesPerSession);
            Assert.IsFalse(profile.IncludeCoolDown);
            CollectionAssert.Contains(profile.ExcludedExerciseIds.ToList(), skip.Exercise.Id);
            Assert.IsTrue((await app.Backend.Plan.GetPlanAsync()).Count > 0);
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Just_tracking_goes_straight_to_the_review_and_sets_no_targets()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Toggle(vm, "Stay healthy");
            await Next(vm, Approach);
            Toggle(vm, "Daily movement"); // the suggestion, switched off
            Toggle(vm, "Just track");
            await Next(vm, Review);

            Assert.IsFalse(vm.HasCalorieTarget);
            Assert.IsTrue(vm.TracksCaloriesOnly);
            Assert.IsFalse(vm.HasSessions);
            Assert.IsFalse(vm.HasEnergyText);
            Assert.IsTrue(vm.Targets.All(x => x.Proposed == null && x.ValueText == "No target" && x.Placeholder == "None"));
            StringAssert.StartsWith(vm.Targets[0].ProposedText, "No target");

            // An own calorie target is still possible; without a weight there are no macros to work out.
            var calories = vm.Targets.Single(x => x.Target == GoalTargets.Calories);
            calories.Text = "2000";
            Assert.IsTrue(vm.HasCalorieTarget);
            Assert.AreEqual("Yours", calories.ProposedText);
            Assert.AreEqual("Protein no target · Carbs no target · Fat no target", vm.MacroText);
            calories.Text = "";

            await vm.ApplyCommand.RunAsync();
            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(GoalTargets.All, goals.WithoutTarget);
            Assert.AreEqual(GoalTargets.None, goals.LockedTargets);
            Assert.IsTrue(await app.Backend.HealthPlan.HasPlanAsync());
            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(PlanParts.None, profile.Parts);
            Assert.IsNull(await app.Backend.HealthPlan.GetCurrentWeightAsync());

            // Home counts calories without a limit.
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.AreEqual("kcal eaten · no target", home.RemainingCaption);
            Assert.AreEqual("None", home.GoalText);
            Assert.AreEqual("No calorie target", home.BudgetText);
            Assert.IsFalse(home.ShowPlanSetup);
        }

        [TestMethod]
        public async Task Training_goals_start_from_the_survey_and_can_be_changed()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Toggle(vm, "Improve fitness");
            await Next(vm, Approach);
            Toggle(vm, "Daily movement");
            await Next(vm, Body);
            vm.Weight = "80";
            await Next(vm, Training);

            // Improving fitness suggests stamina.
            CollectionAssert.AreEqual(new[] { "Stamina" }, vm.TrainingGoalChips.Where(x => x.IsSelected).Select(x => x.Label).ToArray());
            Assert.IsFalse(vm.ShowsFlexibilityAreas);
            Assert.AreEqual("Focus on (optional)", vm.FocusTitle);

            ChipItem Chip(string label) => vm.TrainingGoalChips.Concat(vm.FlexibilityChips).Concat(vm.FocusChips).Single(x => x.Label == label);
            vm.ToggleChipCommand.Execute(Chip("Stamina"));
            await Next(vm, Training);
            Assert.AreEqual("Pick at least one thing to train for.", vm.Error);

            vm.ToggleChipCommand.Execute(Chip("Flexibility & mobility"));
            vm.ToggleChipCommand.Execute(Chip("Body shape"));
            Assert.IsTrue(vm.ShowsFlexibilityAreas);
            Assert.AreEqual("Areas to shape", vm.FocusTitle);
            StringAssert.Contains(vm.FocusHint, "12–15 reps");
            vm.ToggleChipCommand.Execute(Chip("Hips"));
            vm.ToggleChipCommand.Execute(Chip("Glutes"));
            await Next(vm, Equipment);
            await Next(vm, Schedule);
            await Next(vm, Progression);
            vm.SelectOptionCommand.Execute(vm.CheckInOptions[0]);
            Assert.IsTrue(vm.CheckInReminder);
            Assert.AreEqual(TimeSpan.FromHours(9), vm.ReminderTime);
            vm.ReminderTime = new TimeSpan(18, 30, 0);
            await Next(vm, ExercisesStep);
            await Next(vm, Review);
            Assert.IsTrue(vm.Notes.Any(x => x.Message.StartsWith("Shaping glutes")));

            // Going back to the survey doesn't undo the user's own choice.
            await vm.ApplyCommand.RunAsync();
            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(TrainingGoals.Flexibility | TrainingGoals.Toning, profile.TrainingGoals);
            Assert.AreEqual(MobilityAreas.Hips, profile.FlexibilityAreas);
            Assert.AreEqual(MuscleGroups.Glutes, profile.FocusAreas);
            Assert.AreEqual(ProgressionMode.Feedback, profile.ProgressionMode);
            Assert.AreEqual(1, profile.CheckInWeeks);
            Assert.IsTrue(profile.CheckInReminder);
            Assert.AreEqual(new TimeSpan(18, 30, 0), profile.CheckInReminderTime);

            var again = await Open(app);
            Assert.IsTrue(again.TrainingGoalChips.Single(x => x.Label == "Body shape").IsSelected);
            Assert.IsTrue(again.FlexibilityChips.Single(x => x.Label == "Hips").IsSelected);
            Assert.IsTrue(again.CheckInOptions[0].IsSelected);
            Assert.AreEqual(new TimeSpan(18, 30, 0), again.ReminderTime);
            await Next(again, Approach);
            Assert.IsFalse(again.TrainingGoalChips.Single(x => x.Label == "Stamina").IsSelected);
        }

        [TestMethod]
        public async Task An_exercise_plan_alone_asks_only_for_the_weight_and_the_training()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Toggle(vm, "Improve fitness");
            await Next(vm, Approach);
            Assert.AreEqual(PlanParts.ExercisePlan | PlanParts.ActivityTargets, vm.Parts);
            Toggle(vm, "Daily movement");
            await Next(vm, Body);

            Assert.IsFalse(vm.NeedsBodyDetails);
            StringAssert.StartsWith(vm.BodyCaption, "Your weight");
            vm.Height = "not checked"; // hidden, so not in the way
            await Next(vm, Body);
            StringAssert.StartsWith(vm.Error, "What do you weigh");
            vm.Weight = "80";
            await Next(vm, Training); // no activity or weight-goal step
            await Next(vm, Equipment);
            await Next(vm, Schedule);
            await Next(vm, Progression);
            await Next(vm, ExercisesStep);
            await Next(vm, Review);

            Assert.IsTrue(vm.HasSessions);
            Assert.IsFalse(vm.HasCalorieTarget);
            Assert.IsNull(vm.Targets.Single(x => x.Target == GoalTargets.Steps).Proposed);

            // With a weight, an own calorie target gets macros.
            vm.Targets.Single(x => x.Target == GoalTargets.Calories).Text = "2400";
            Assert.IsNotNull(vm.Targets.Single(x => x.Target == GoalTargets.Protein).Proposed);

            await vm.BackCommand.RunAsync();
            Assert.AreEqual(ExercisesStep, vm.Step);
            await Next(vm, Review);
            await vm.ApplyCommand.RunAsync();

            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(2400m, goals.CaloriesPerDay);
            Assert.IsTrue(goals.HasTarget(GoalTargets.Calories) && goals.HasTarget(GoalTargets.Protein));
            Assert.AreEqual(GoalTargets.Activity, goals.WithoutTarget);
            Assert.IsTrue((await app.Backend.Plan.GetPlanAsync()).Count > 0);
            Assert.AreEqual(TrainingGoals.Stamina, (await app.Backend.HealthPlan.GetProfileAsync())!.TrainingGoals);
        }

        [TestMethod]
        public async Task A_calorie_target_that_keeps_the_weight_skips_the_weight_goal()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Toggle(vm, "Stay healthy");
            await Next(vm, Approach);
            Toggle(vm, "Daily movement");
            Toggle(vm, "Calorie & macro targets");
            await Next(vm, Body);
            FillBody(vm);
            await Next(vm, Activity);
            vm.SelectOptionCommand.Execute(vm.Activities[0]);
            vm.TargetWeight = "70"; // left over, and ignored
            Assert.AreEqual("Build my plan", vm.NextText);
            await Next(vm, Review);

            StringAssert.StartsWith(vm.RateText, "Keep your weight");
            await vm.ApplyCommand.RunAsync();
            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.IsNull(profile.TargetWeightKg);
            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(GoalTargets.Activity, goals.WithoutTarget);
        }

        [TestMethod]
        public async Task Rebuilding_starts_from_the_saved_plan_and_keeps_manual_targets()
        {
            var app = new UiApp();
            var first = await Open(app);
            Toggle(first, "Lose weight");
            Toggle(first, "Improve fitness");
            await Next(first, Approach);
            Assert.AreEqual(PlanParts.All, first.Parts); // what these goals suggest
            await Next(first, Body);
            FillBody(first);
            first.BodyFat = "25";
            await Next(first, Activity);
            first.SelectOptionCommand.Execute(first.Activities[1]);
            await Next(first, WeightGoal);
            first.TargetBodyFat = "15";
            Assert.IsTrue(first.CanSuggestTargetWeight);
            first.SuggestTargetWeightCommand.Execute(null);
            Assert.AreEqual("79.4", first.TargetWeight);
            for (var i = 0; i < 6; i++) await first.NextCommand.RunAsync();
            Assert.IsTrue(first.IsReviewStep, first.Error);
            await first.ApplyCommand.RunAsync();
            await app.Backend.Goals.OverrideAsync(GoalTargets.Steps, 12000);

            var vm = await Open(app);
            Assert.IsTrue(IsOn(vm, "Lose weight") && IsOn(vm, "Improve fitness") && !IsOn(vm, "Build muscle"));
            Assert.AreEqual(PlanParts.All, vm.Parts);
            Assert.AreEqual((int)Sex.Male, vm.SexIndex);
            Assert.AreEqual("180", vm.Height);
            Assert.AreEqual("90", vm.Weight);
            Assert.AreEqual("25", vm.BodyFat);
            Assert.IsTrue(vm.Activities[1].IsSelected);
            Assert.AreEqual("79.4", vm.TargetWeight);
            Assert.AreEqual(0, vm.EquipmentPreset); // defaults to a full gym

            // Back walks the steps, and leaves the builder from the first one.
            await vm.NextCommand.RunAsync();
            await vm.BackCommand.RunAsync();
            Assert.AreEqual(Goals, vm.Step);
            await vm.BackCommand.RunAsync();
            Assert.AreEqual(2, app.Navigation.Pops); // the first builder's apply, then this one's back

            for (var i = 0; i < 10; i++) await vm.NextCommand.RunAsync();
            Assert.IsTrue(vm.IsReviewStep, vm.Error);
            var steps = vm.Targets.Single(x => x.Target == GoalTargets.Steps);
            Assert.AreEqual(12000m, steps.Manual); // locked in the saved goals

            Assert.AreEqual("12000", steps.Text);
            steps.Text = ""; // back to the plan
            await vm.ApplyCommand.RunAsync();
            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.IsFalse(goals.IsLocked(GoalTargets.Steps));
            Assert.AreNotEqual(12000m, goals.Get(GoalTargets.Steps));
        }

        [TestMethod]
        public async Task A_plan_from_before_the_survey_starts_from_the_answers_it_implies()
        {
            var app = new UiApp();
            await app.Backend.Tracking.AddWeightEntry(90);
            var old = new HealthProfile
            {
                Sex = Sex.Male, BirthDate = new DateTime(1990, 1, 1), HeightCm = 180, ActivityLevel = ActivityLevel.Moderate,
                TargetWeightKg = 82, TrainingGoals = TrainingGoals.MuscleMass,
            };
            Assert.AreEqual(HealthGoals.None, old.Goals);
            await app.Backend.HealthPlan.ApplyAsync(await app.Backend.HealthPlan.PreviewAsync(old));

            var vm = await Open(app);

            Assert.AreEqual(HealthGoals.LoseWeight | HealthGoals.BuildMuscle, vm.HealthGoals);
            Assert.AreEqual(PlanParts.All, vm.Parts);
        }

        [TestMethod]
        public async Task Suggesting_a_weight_needs_the_current_weight_and_apply_needs_a_plan()
        {
            var app = new UiApp();
            var vm = await Open(app);
            vm.BodyFat = "25";
            vm.TargetBodyFat = "15";
            vm.SuggestTargetWeightCommand.Execute(null);
            Assert.AreEqual("Enter your current weight first.", vm.Error);

            await vm.ApplyCommand.RunAsync(); // nothing to apply before the review
            Assert.IsNull(await app.Backend.HealthPlan.GetProfileAsync());
            Assert.AreEqual(0, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task The_builder_opens_by_itself_on_the_first_start_and_can_be_skipped()
        {
            var app = new UiApp();
            var onboarding = app.Get<Onboarding>();

            Assert.IsTrue(await onboarding.ShowPlanBuilderIfNewAsync());
            var vm = app.Navigation.Pushed<PlanSetupViewModel>();
            Assert.IsTrue(vm.IsFirstRun);
            Assert.IsFalse(await onboarding.ShowPlanBuilderIfNewAsync()); // once per run
            await vm.ActivateAsync();
            Assert.IsTrue(vm.IsGoalsStep);

            // Skipping keeps what was entered as a draft, without the date the picker merely showed.
            Toggle(vm, "Lose weight");
            vm.Height = "172";
            await vm.SkipCommand.RunAsync();
            Assert.AreEqual(1, app.Navigation.Pops);
            var draft = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(172m, draft.HeightCm);
            Assert.AreEqual(HealthGoals.LoseWeight, draft.Goals);
            Assert.IsNull(draft.BirthDate);
            Assert.IsFalse(await app.Backend.HealthPlan.HasPlanAsync());

            // Skipping creates no targets: calories are counted without a goal.
            Assert.AreEqual(GoalTargets.All, (await app.Backend.Goals.GetGoalsAsync()).WithoutTarget);
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.AreEqual("kcal eaten · no target", home.RemainingCaption);
            Assert.AreEqual("No calorie target", home.BudgetText);
            Assert.IsTrue(home.ShowPlanSetup); // the builder stays on offer

            // With a profile saved, the next start goes straight to the app.
            var nextStart = new Onboarding(app.Backend.HealthPlan, app.Navigation);
            Assert.IsFalse(await nextStart.ShowPlanBuilderIfNewAsync());

            // Opened from Home it isn't a first run; the draft's answers are back.
            var again = await Open(app);
            Assert.IsFalse(again.IsFirstRun);
            Assert.AreEqual("172", again.Height);
            Assert.AreEqual(HealthGoals.LoseWeight, again.HealthGoals);
        }

        [TestMethod]
        public async Task Back_on_the_first_step_of_the_first_start_skips()
        {
            var app = new UiApp();
            var vm = app.Get<PlanSetupViewModel>();
            vm.StartFirstRun();
            await vm.ActivateAsync();
            vm.BirthDate = UiApp.DefaultNow.Date.AddYears(-40);

            await vm.BackCommand.RunAsync();

            Assert.AreEqual(1, app.Navigation.Pops);
            Assert.AreEqual(UiApp.DefaultNow.Date.AddYears(-40), (await app.Backend.HealthPlan.GetProfileAsync())!.BirthDate);
        }

        [TestMethod]
        public async Task Own_figures_can_be_entered_in_the_builder()
        {
            var app = new UiApp();
            var vm = await Open(app);
            await Survey(vm, "Lose weight", "Build muscle");
            Assert.AreEqual(Body, vm.Step, vm.Error);
            FillBody(vm);
            await Next(vm, Activity);

            // Known energy figures; maintenance makes the activity level optional.
            StringAssert.StartsWith(vm.ActivityCaption, "How active");
            vm.KnownBmr = "lots";
            await Next(vm, Activity);
            Assert.AreEqual("BMR should be a number in kcal.", vm.Error);
            vm.KnownBmr = "";
            vm.KnownMaintenance = "x";
            await Next(vm, Activity);
            Assert.AreEqual("Maintenance calories should be a number in kcal.", vm.Error);
            vm.KnownMaintenance = "300";
            await Next(vm, Activity);
            StringAssert.StartsWith(vm.Error, "Maintenance calories should be between");
            vm.KnownMaintenance = "2600";
            StringAssert.StartsWith(vm.ActivityCaption, "Optional");
            vm.KnownBmr = "1750";
            await Next(vm, WeightGoal);

            // Own pace.
            vm.TargetWeight = "82";
            vm.RateIndex = 3;
            Assert.IsTrue(vm.IsOwnPace);
            await Next(vm, WeightGoal);
            StringAssert.StartsWith(vm.Error, "Enter your pace");
            vm.OwnPaceText = "fast";
            await Next(vm, WeightGoal);
            Assert.AreEqual("Pace should be a number in kg per week.", vm.Error);
            vm.OwnPaceText = "3";
            await Next(vm, WeightGoal);
            StringAssert.StartsWith(vm.Error, "A pace should be between");
            vm.OwnPaceText = "0.5";
            StringAssert.StartsWith(vm.RateHint, "About 0.5 kg less per week · 2,050 kcal a day"); // 2 600 − 550
            await Next(vm, Training);
            await Next(vm, Equipment);
            await Next(vm, Schedule);

            // Own session length.
            vm.MinutesIndex = 4;
            Assert.IsTrue(vm.IsOwnMinutes);
            await Next(vm, Schedule);
            Assert.AreEqual("Session length should be a whole number of minutes.", vm.Error);
            vm.OwnMinutesText = "5";
            await Next(vm, Schedule);
            StringAssert.StartsWith(vm.Error, "How long can a session be");
            vm.OwnMinutesText = "50";
            await Next(vm, Progression);
            await Next(vm, ExercisesStep);
            await Next(vm, Review);

            StringAssert.Contains(vm.EnergyText, "BMR 1,750 · daily use 2,600 kcal");
            Assert.AreEqual("2,050", vm.KcalText);
            await vm.ApplyCommand.RunAsync();

            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.IsNull(profile.ActivityLevel);
            Assert.AreEqual(2600m, profile.MaintenanceKcal);
            Assert.AreEqual(1750m, profile.MeasuredBmrKcal);
            Assert.AreEqual(0.5m, profile.WeeklyChangeKg);
            Assert.AreEqual(50, profile.MinutesPerSession);
            Assert.AreEqual(2050m, (await app.Backend.Goals.GetGoalsAsync()).CaloriesPerDay);

            // Reopening shows them again; picking a preset pace drops the own one.
            var reopened = await Open(app);
            Assert.AreEqual("2600", reopened.KnownMaintenance);
            Assert.AreEqual("1750", reopened.KnownBmr);
            Assert.AreEqual(3, reopened.RateIndex);
            Assert.AreEqual("0.5", reopened.OwnPaceText);
            Assert.AreEqual(4, reopened.MinutesIndex);
            Assert.AreEqual("50", reopened.OwnMinutesText);
            reopened.RateIndex = (int)ChangeRate.Slow;
            for (var i = 0; i < 10; i++) await reopened.NextCommand.RunAsync();
            Assert.IsTrue(reopened.IsReviewStep, reopened.Error);
            await reopened.ApplyCommand.RunAsync();
            var updated = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.IsNull(updated.WeeklyChangeKg);
            Assert.AreEqual(ChangeRate.Slow, updated.Rate);
        }

        [TestMethod]
        public void Review_text_helpers()
        {
            Assert.AreEqual("—", PlanSetupText.Groups(MuscleGroups.None));
            Assert.AreEqual("Legs, Full body", PlanSetupText.Groups(MuscleGroups.Legs | MuscleGroups.FullBody));
            Assert.AreEqual(ExerciseCategory.Mobility, PlanSetupText.CategoryAt(99));
            Assert.AreEqual(ExerciseCategory.Strength, PlanSetupText.CategoryAt(-1));
            foreach (var target in UserGoals.Each)
                Assert.IsFalse(string.IsNullOrEmpty(PlanSetupText.Describe(target).Title));
            Assert.AreEqual(("Active time per week", "min"), PlanSetupText.Describe(GoalTargets.ActiveMinutesPerWeek));

            var custom = new ExerciseDefinition(Guid.NewGuid(), "Sled push", ExerciseCategory.Strength, MuscleGroups.Legs, 8) { IsIntervals = true };
            Assert.AreEqual("Legs · no equipment · intervals · yours", new ExerciseChoiceItem(custom, false).Detail);
            Assert.IsTrue(new ProposedSessionItem("Run", "", "", "Gets longer", false).HasProgression);
        }
    }
}
