using Domain.Health;
using Domain.Tracking;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    [TestClass]
    public class PlanSetupViewModelTests : UiTest
    {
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

        private static void FillBody(PlanSetupViewModel vm)
        {
            vm.SexIndex = (int)Sex.Male;
            vm.BirthDate = UiApp.DefaultNow.Date.AddYears(-35);
            vm.Height = "180";
            vm.Weight = "90";
        }

        [TestMethod]
        public async Task Each_step_asks_for_what_it_needs()
        {
            var app = new UiApp();
            var vm = await Open(app);
            Assert.AreEqual("About you", vm.StepTitle);
            Assert.AreEqual("Step 1 of 9", vm.StepCaption);
            Assert.IsTrue(vm.IsBodyStep && vm.IsNotReviewStep);
            Assert.AreEqual(string.Empty, vm.Weight); // nothing logged yet

            // Typed text that isn't a number.
            vm.Height = "tall";
            await Next(vm, 0);
            Assert.AreEqual("Height should be a number in cm.", vm.Error);
            vm.Height = "180";
            vm.Weight = "heavy";
            await Next(vm, 0);
            Assert.AreEqual("Weight should be a number in kg.", vm.Error);
            vm.Weight = "";
            vm.BodyFat = "lean";
            await Next(vm, 0);
            Assert.AreEqual("Body fat should be a number in %.", vm.Error);
            vm.BodyFat = "";

            // Missing inputs come from the plan service.
            await Next(vm, 0);
            StringAssert.StartsWith(vm.Error, "Which sex");
            Assert.IsTrue(vm.HasError);
            FillBody(vm);
            await Next(vm, 1);
            Assert.IsNull(vm.Error);
            Assert.IsTrue(vm.IsActivityStep);

            await Next(vm, 1);
            StringAssert.StartsWith(vm.Error, "How active are you");
            vm.SelectOptionCommand.Execute(vm.Activities[2]);
            Assert.AreEqual(1, vm.Activities.Count(x => x.IsSelected));
            Assert.IsTrue(vm.Activities[2].HasDetail);
            await Next(vm, 2);

            vm.TargetWeight = "light";
            await Next(vm, 2);
            Assert.AreEqual("Target weight should be a number in kg.", vm.Error);
            vm.TargetWeight = "";
            vm.TargetBodyFat = "x";
            await Next(vm, 2);
            Assert.AreEqual("Target body fat should be a number in %.", vm.Error);
            vm.TargetBodyFat = "";
            await Next(vm, 2);
            StringAssert.StartsWith(vm.Error, "What weight would you like to reach");

            vm.TargetWeight = "82";
            StringAssert.StartsWith(vm.RateHint, "About 0.45 kg less per week");
            Assert.IsTrue(vm.HasRateHint);
            vm.RateIndex = (int)ChangeRate.Slow;
            StringAssert.StartsWith(vm.RateHint, "About 0.22 kg less per week");
            vm.TargetWeight = "95";
            StringAssert.StartsWith(vm.RateHint, "About ");
            StringAssert.Contains(vm.RateHint, "more per week");
            vm.TargetWeight = "90";
            StringAssert.StartsWith(vm.RateHint, "Keep your weight");
            vm.TargetWeight = "82";
            await Next(vm, 3);

            Assert.AreEqual("What to train for", vm.StepTitle);
            Assert.IsTrue(vm.TrainingGoalChips.Single(x => x.Label == "Body composition").IsSelected); // the default
            vm.ToggleChipCommand.Execute(vm.TrainingGoalChips.Single(x => x.Label == "Body composition"));
            await Next(vm, 3);
            Assert.AreEqual("Pick at least one thing to train for.", vm.Error);
            vm.ToggleChipCommand.Execute(vm.TrainingGoalChips.Single(x => x.Label == "Muscle mass"));
            foreach (var option in vm.ExperienceOptions) option.IsSelected = false;
            await Next(vm, 3);
            Assert.AreEqual("How experienced are you with training?", vm.Error);
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[0]);
            vm.ToggleChipCommand.Execute(vm.FocusChips.Single(x => x.Label == "Legs"));
            await Next(vm, 4);

            Assert.IsTrue(vm.IsEquipmentStep);
            vm.EquipmentPreset = 2; // bodyweight
            Assert.IsFalse(vm.EquipmentChips.Any(x => x.IsSelected));
            vm.EquipmentPreset = 1; // home
            Assert.AreEqual(2, vm.EquipmentChips.Count(x => x.IsSelected));
            vm.EquipmentPreset = 0; // gym
            vm.ToggleChipCommand.Execute(vm.EquipmentChips.Single(x => x.Label == "Pool"));
            Assert.AreEqual(0, vm.EquipmentPreset); // gym plus pool is still a gym
            vm.ToggleChipCommand.Execute(vm.EquipmentChips.Single(x => x.Label == "Barbell & rack"));
            Assert.AreEqual(3, vm.EquipmentPreset); // custom
            vm.EquipmentPreset = 3; // custom leaves the chips alone
            vm.ToggleChipCommand.Execute(vm.LimitationChips.Single(x => x.Label == "Knees"));
            await Next(vm, 5);

            Assert.IsTrue(vm.IsScheduleStep);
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
            await Next(vm, 6);

            Assert.IsTrue(vm.IsProgressionStep);
            vm.SelectOptionCommand.Execute(vm.ProgressionOptions[0]);
            Assert.IsFalse(vm.HasProgressionExample);
            vm.SelectOptionCommand.Execute(vm.ProgressionOptions[2]);
            StringAssert.StartsWith(vm.ProgressionExample, "Strength: week 1 2 × 10");
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[2]);
            StringAssert.StartsWith(vm.ProgressionExample, "Strength: week 1 4 × 10");
            vm.SelectOptionCommand.Execute(vm.ExperienceOptions[0]);
            Assert.IsFalse(string.IsNullOrEmpty(vm.ProgressionDescription));
            await Next(vm, 7);

            Assert.IsTrue(vm.IsExercisesStep);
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

            await Next(vm, 8);
            Assert.IsTrue(vm.IsReviewStep);
            Assert.AreEqual("Your plan", vm.StepTitle);
            Assert.IsFalse(string.IsNullOrEmpty(vm.KcalText));
            StringAssert.StartsWith(vm.MacroText, "Protein ");
            StringAssert.Contains(vm.EnergyText, "BMI");
            StringAssert.Contains(vm.EnergyText, "→");
            Assert.AreEqual(UserGoals.Each.Count, vm.Targets.Count);
            Assert.IsTrue(vm.HasSessions);
            Assert.IsTrue(vm.Notes.Count > 0);
            Assert.IsFalse(vm.Sessions.Any(x => x.Name == skip.Name));
            Assert.IsTrue(vm.Sessions.Any(x => x.HasProgression));

            // Own value for calories, then back to the plan's value for it.
            var calories = vm.Targets.Single(x => x.Target == GoalTargets.Calories);
            await vm.EditTargetCommand.RunAsync(calories); // prompt cancelled
            Assert.IsFalse(calories.IsManual);
            app.Dialogs.Numbers.Enqueue(2222.4m);
            await vm.EditTargetCommand.RunAsync(calories);
            Assert.AreEqual(2222m, calories.Manual);
            Assert.AreEqual("2,222 kcal", calories.ValueText);
            StringAssert.StartsWith(calories.ProposedText, "Plan suggests ");
            await vm.EditTargetCommand.RunAsync(calories); // choice cancelled
            Assert.IsTrue(calories.IsManual);
            app.Dialogs.Choices.Enqueue("Use the plan's value");
            await vm.EditTargetCommand.RunAsync(calories);
            Assert.IsFalse(calories.IsManual);
            Assert.AreEqual(string.Empty, calories.ProposedText);

            var protein = vm.Targets.Single(x => x.Target == GoalTargets.Protein);
            app.Dialogs.Numbers.Enqueue(200);
            await vm.EditTargetCommand.RunAsync(protein);
            app.Dialogs.Choices.Enqueue("Set my own value");
            app.Dialogs.Numbers.Enqueue(190);
            await vm.EditTargetCommand.RunAsync(protein);

            await vm.ApplyCommand.RunAsync();

            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(190m, goals.ProteinGrams);
            Assert.IsTrue(goals.IsLocked(GoalTargets.Protein));
            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories));
            Assert.AreEqual(90m, await app.Backend.HealthPlan.GetCurrentWeightAsync()); // the typed weight became a weigh-in
            var profile = (await app.Backend.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(82m, profile.TargetWeightKg);
            Assert.AreEqual(ExperienceLevel.Beginner, profile.Experience);
            Assert.AreEqual(60, profile.MinutesPerSession);
            Assert.IsFalse(profile.IncludeCoolDown);
            CollectionAssert.Contains(profile.ExcludedExerciseIds.ToList(), skip.Exercise.Id);
            Assert.IsTrue((await app.Backend.Plan.GetPlanAsync()).Count > 0);
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Rebuilding_starts_from_the_saved_plan_and_keeps_manual_targets()
        {
            var app = new UiApp();
            var first = await Open(app);
            FillBody(first);
            first.BodyFat = "25";
            first.SelectOptionCommand.Execute(first.Activities[1]);
            first.TargetBodyFat = "15";
            Assert.IsTrue(first.CanSuggestTargetWeight);
            first.SuggestTargetWeightCommand.Execute(null);
            Assert.AreEqual("79.4", first.TargetWeight);
            first.ToggleChipCommand.Execute(first.TrainingGoalChips[0]); // stamina, plus the default body composition
            for (var i = 0; i < 8; i++) await first.NextCommand.RunAsync();
            Assert.IsTrue(first.IsReviewStep, first.Error);
            await first.ApplyCommand.RunAsync();
            await app.Backend.Goals.OverrideAsync(GoalTargets.Steps, 12000);

            var vm = await Open(app);
            Assert.AreEqual((int)Sex.Male, vm.SexIndex);
            Assert.AreEqual("180", vm.Height);
            Assert.AreEqual("90", vm.Weight);
            Assert.AreEqual("25", vm.BodyFat);
            Assert.IsTrue(vm.Activities[1].IsSelected);
            Assert.AreEqual("79.4", vm.TargetWeight);
            Assert.IsTrue(vm.TrainingGoalChips[0].IsSelected);
            Assert.AreEqual(0, vm.EquipmentPreset); // defaults to a full gym

            // Back walks the steps, and leaves the wizard from the first one.
            await vm.NextCommand.RunAsync();
            await vm.BackCommand.RunAsync();
            Assert.AreEqual(0, vm.Step);
            await vm.BackCommand.RunAsync();
            Assert.AreEqual(2, app.Navigation.Pops); // the first wizard's apply, then this one's back

            for (var i = 0; i < 8; i++) await vm.NextCommand.RunAsync();
            Assert.IsTrue(vm.IsReviewStep, vm.Error);
            var steps = vm.Targets.Single(x => x.Target == GoalTargets.Steps);
            Assert.AreEqual(12000m, steps.Manual); // locked in the saved goals

            app.Dialogs.Choices.Enqueue("Use the plan's value");
            await vm.EditTargetCommand.RunAsync(steps);
            await vm.ApplyCommand.RunAsync();
            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.IsFalse(goals.IsLocked(GoalTargets.Steps));
            Assert.AreNotEqual(12000m, goals.Get(GoalTargets.Steps));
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
