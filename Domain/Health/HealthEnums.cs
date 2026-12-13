namespace Domain.Health
{
    public enum Sex
    {
        Female,
        Male,
    }

    /// <summary>What the user wants to achieve: the builder's first question. Lose and gain exclude each other.</summary>
    [Flags]
    public enum HealthGoals
    {
        None = 0,
        LoseWeight = 1,
        GainWeight = 2,
        BuildMuscle = 4,
        ImproveFitness = 8,
        /// <summary>Keep the weight and stay healthy.</summary>
        StayHealthy = 16,
    }

    /// <summary>
    /// How the user wants to get there: the parts of a plan they want. Targets of the parts left out are
    /// tracked without a target; <see cref="None"/> means only tracking.
    /// </summary>
    [Flags]
    public enum PlanParts
    {
        None = 0,
        /// <summary>A daily calorie target with macros, worked out from body data and the weight goal.</summary>
        CalorieTarget = 1,
        /// <summary>A weekly exercise plan.</summary>
        ExercisePlan = 2,
        /// <summary>Daily steps and active-time targets.</summary>
        ActivityTargets = 4,
        All = CalorieTarget | ExercisePlan | ActivityTargets,
    }

    /// <summary>Everyday activity outside planned training; sets the TDEE multiplier.</summary>
    public enum ActivityLevel
    {
        /// <summary>Desk job, little walking (× 1.2).</summary>
        Sedentary,
        /// <summary>Light activity, e.g. walking 1–3 days a week (× 1.375).</summary>
        Light,
        /// <summary>Moderate activity 3–5 days a week (× 1.55).</summary>
        Moderate,
        /// <summary>Hard activity 6–7 days a week (× 1.725).</summary>
        Active,
        /// <summary>Physical job plus training (× 1.9).</summary>
        VeryActive,
    }

    /// <summary>How quickly to move towards the target weight.</summary>
    public enum ChangeRate
    {
        Slow,
        Medium,
        Fast,
    }

    /// <summary>What the exercise plan should work towards; the user picks any mix.</summary>
    [Flags]
    public enum TrainingGoals
    {
        None = 0,
        Stamina = 1,
        /// <summary>Muscle and strength.</summary>
        MuscleMass = 2,
        /// <summary>Fat loss: lose fat while keeping muscle (a strength and cardio mix).</summary>
        BodyComposition = 4,
        /// <summary>Flexibility and mobility: mobility sessions and stretches for the chosen areas.</summary>
        Flexibility = 8,
        /// <summary>Body shape / toning: more volume, in a higher rep range, for the focus areas.</summary>
        Toning = 16,
        /// <summary>Posture and core: upper-back, shoulder and core work.</summary>
        Posture = 32,
    }

    /// <summary>Areas to make more flexible; mobility exercises say which areas they stretch.</summary>
    [Flags]
    public enum MobilityAreas
    {
        None = 0,
        Hips = 1,
        Hamstrings = 2,
        Shoulders = 4,
        /// <summary>Upper back and spine.</summary>
        Spine = 8,
        AnklesCalves = 16,
        All = Hips | Hamstrings | Shoulders | Spine | AnklesCalves,
    }

    /// <summary>Body areas an exercise works, or the user wants to focus on.</summary>
    [Flags]
    public enum MuscleGroups
    {
        None = 0,
        Legs = 1,
        Glutes = 2,
        Back = 4,
        Chest = 8,
        Shoulders = 16,
        Arms = 32,
        Core = 64,
        FullBody = 128,
    }

    public enum ExerciseCategory
    {
        Cardio,
        Strength,
        Mobility,
    }

    /// <summary>Where the plan is heading, derived from current and target weight / body fat.</summary>
    public enum GoalDirection
    {
        Lose,
        Maintain,
        Gain,
        /// <summary>Keep the weight but lower body fat.</summary>
        Recomposition,
    }
}

namespace Domain.Health
{
    public enum ExperienceLevel
    {
        /// <summary>New to training or returning after a long break: fewer sets and exercises.</summary>
        Beginner,
        Intermediate,
        /// <summary>Trains regularly for years: more sets, more exercises per session.</summary>
        Advanced,
    }

    /// <summary>Equipment the user can use. An exercise needs all of its flags; None means bodyweight only.</summary>
    [Flags]
    public enum Equipment
    {
        None = 0,
        Dumbbells = 1,
        /// <summary>Barbell, plates, rack and bench.</summary>
        Barbell = 2,
        /// <summary>Cable stations and weight machines.</summary>
        Machines = 4,
        Kettlebell = 8,
        PullUpBar = 16,
        /// <summary>Exercise bike, treadmill, rower, elliptical.</summary>
        CardioMachines = 32,
        Pool = 64,
        FullGym = Dumbbells | Barbell | Machines | Kettlebell | PullUpBar | CardioMachines,
    }

    /// <summary>Body parts to spare (injuries, pain) and impact to avoid; exercises that stress them are left out.</summary>
    [Flags]
    public enum Limitations
    {
        None = 0,
        Knees = 1,
        LowerBack = 2,
        Shoulders = 4,
        Wrists = 8,
        /// <summary>No running or jumping.</summary>
        HighImpact = 16,
    }

    /// <summary>How sessions feel: long and steady, short and intense, or a mix.</summary>
    public enum SessionStyle
    {
        Steady,
        Mixed,
        Intense,
    }

    /// <summary>How quickly the plan gets harder, chosen by the user (the step size in either <see cref="ProgressionMode"/>).</summary>
    public enum ProgressionRate
    {
        Off,
        Gentle,
        Steady,
        Ambitious,
    }

    /// <summary>What makes the plan harder.</summary>
    public enum ProgressionMode
    {
        /// <summary>A fixed step every week since the plan started.</summary>
        Schedule,
        /// <summary>The user rates sessions; each check-in sets the next level from those ratings.</summary>
        Feedback,
    }

    /// <summary>How a session went, from the user.</summary>
    public enum SessionRating
    {
        TooEasy,
        JustRight,
        Hard,
        CouldNotFinish,
    }
}
