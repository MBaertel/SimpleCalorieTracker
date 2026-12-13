using E = Domain.Health.Equipment;
using L = Domain.Health.Limitations;
using M = Domain.Health.MobilityAreas;
using static Domain.Health.MuscleGroups;

namespace Domain.Health
{
    /// <summary>
    /// The exercises every user starts with. Ids are stable (the database is seeded from this list), and
    /// the order is the plan generator's preference when nothing else decides: compound gym lifts first,
    /// then home and bodyweight alternatives. MET values follow the Compendium of Physical Activities.
    /// </summary>
    public static class BuiltInExercises
    {
        private static Guid Id(int n) => new($"e0000000-0000-0000-0000-{n:D12}");

        public static readonly Guid Squat = Id(1);
        public static readonly Guid Running = Id(101);
        public static readonly Guid Cycling = Id(102);
        /// <summary>Added at the start of every training day when the user wants a warm-up.</summary>
        public static readonly Guid WarmUp = Id(204);
        /// <summary>Added at the end of every training day when the user wants a cool-down.</summary>
        public static readonly Guid CoolDown = Id(205);
        public static readonly Guid Yoga = Id(201);
        public static readonly Guid Pilates = Id(202);
        public static readonly Guid Stretching = Id(203);

        public static IReadOnlyList<ExerciseDefinition> Create() => new List<ExerciseDefinition>
        {
            // Strength: gym compound lifts first.
            Strength(1, "Squat", Legs | Glutes | Core, 5.0m, E.Barbell, L.Knees | L.LowerBack),
            Strength(2, "Deadlift", Back | Legs | Glutes, 6.0m, E.Barbell, L.LowerBack),
            Strength(3, "Bench press", Chest | Arms | Shoulders, 5.0m, E.Barbell, L.Shoulders | L.Wrists),
            Strength(4, "Barbell row", Back | Arms, 5.0m, E.Barbell, L.LowerBack),
            Strength(5, "Overhead press", Shoulders | Arms, 5.0m, E.Barbell, L.Shoulders | L.LowerBack),
            Strength(6, "Pull-up", Back | Arms, 8.0m, E.PullUpBar, L.Shoulders, reps: 8),
            Strength(7, "Push-up", Chest | Arms | Core, 3.8m, E.None, L.Wrists, reps: 12),
            Strength(8, "Lunge", Legs | Glutes, 4.0m, E.None, L.Knees),
            Strength(9, "Romanian deadlift", Legs | Glutes | Back, 5.0m, E.Barbell, L.LowerBack),
            Strength(10, "Hip thrust", Glutes | Legs, 4.0m, E.Barbell, L.None),
            Strength(11, "Leg press", Legs | Glutes, 5.0m, E.Machines, L.Knees),
            Strength(12, "Lat pulldown", Back | Arms, 4.0m, E.Machines, L.None),
            Strength(13, "Incline dumbbell press", Chest | Shoulders, 5.0m, E.Dumbbells, L.Shoulders),
            Strength(14, "Seated cable row", Back, 4.0m, E.Machines, L.None, posture: true),
            Strength(15, "Lateral raise", Shoulders, 3.5m, E.Dumbbells, L.None, reps: 15),
            Strength(16, "Face pull", Shoulders | Back, 3.5m, E.Machines, L.None, reps: 15, posture: true),
            Strength(17, "Biceps curl", Arms, 3.5m, E.Dumbbells, L.None),
            Strength(18, "Triceps dip", Arms | Chest, 3.8m, E.None, L.Shoulders | L.Wrists),
            Strength(19, "Calf raise", Legs, 3.5m, E.None, L.None, reps: 15),
            Strength(20, "Glute bridge", Glutes | Core, 3.5m, E.None, L.None, reps: 15),
            Strength(21, "Plank", Core, 3.8m, E.None, L.None, reps: null, minutes: 5, posture: true),
            Strength(22, "Hanging leg raise", Core, 4.0m, E.PullUpBar, L.Shoulders),
            Strength(23, "Russian twist", Core, 3.8m, E.None, L.LowerBack, reps: 20),
            Strength(24, "Kettlebell swing", FullBody | Glutes | Legs | Core, 8.0m, E.Kettlebell, L.LowerBack, reps: 15),

            // Strength: home and bodyweight alternatives, and joint-friendly options.
            Strength(25, "Goblet squat", Legs | Glutes | Core, 5.0m, E.Dumbbells, L.Knees),
            Strength(26, "Bodyweight squat", Legs | Glutes, 3.5m, E.None, L.Knees, reps: 15),
            Strength(27, "Dumbbell bench press", Chest | Arms | Shoulders, 5.0m, E.Dumbbells, L.Shoulders),
            Strength(28, "Dumbbell row", Back | Arms, 4.5m, E.Dumbbells, L.None),
            Strength(29, "Dumbbell shoulder press", Shoulders | Arms, 4.5m, E.Dumbbells, L.Shoulders),
            Strength(30, "Step-up", Legs | Glutes, 4.0m, E.None, L.Knees),
            Strength(31, "Dumbbell Romanian deadlift", Legs | Glutes | Back, 4.5m, E.Dumbbells, L.LowerBack),
            Strength(32, "Inverted row", Back | Arms, 4.0m, E.PullUpBar, L.None),
            Strength(33, "Leg curl", Legs, 4.0m, E.Machines, L.None),
            Strength(34, "Cable chest fly", Chest, 3.5m, E.Machines, L.Shoulders, reps: 12),
            Strength(35, "Triceps extension", Arms, 3.5m, E.Dumbbells, L.None),
            Strength(36, "Pike push-up", Shoulders | Arms, 4.0m, E.None, L.Shoulders | L.Wrists),
            Strength(37, "Dead bug", Core, 3.0m, E.None, L.None, reps: 12, posture: true),
            Strength(38, "Bird dog", Core | Back, 3.0m, E.None, L.None, reps: 12, posture: true),
            Strength(39, "Side plank", Core, 3.5m, E.None, L.None, reps: null, minutes: 4),
            Strength(40, "Superman", Back | Glutes, 3.0m, E.None, L.None, reps: 12, posture: true),

            // Strength: shaping (higher reps for one area) and posture work.
            Strength(41, "Prone Y-T-W raise", Shoulders | Back, 3.0m, E.None, L.None, reps: 12, posture: true),
            Strength(42, "Wall angel", Shoulders | Back, 2.8m, E.None, L.None, reps: 12, posture: true),
            Strength(43, "Reverse fly", Shoulders | Back, 3.5m, E.Dumbbells, L.None, reps: 15, posture: true),
            Strength(44, "Bulgarian split squat", Legs | Glutes, 5.0m, E.None, L.Knees),
            Strength(45, "Cable glute kickback", Glutes, 3.5m, E.Machines, L.None, reps: 15),
            Strength(46, "Clamshell", Glutes, 2.8m, E.None, L.None, reps: 15),
            Strength(47, "Side lunge", Legs | Glutes, 4.0m, E.None, L.Knees, reps: 12),
            Strength(48, "Bicycle crunch", Core, 3.8m, E.None, L.LowerBack, reps: 20),
            Strength(49, "Hammer curl", Arms, 3.5m, E.Dumbbells, L.None, reps: 12),
            Strength(50, "Arnold press", Shoulders | Arms, 4.0m, E.Dumbbells, L.Shoulders, reps: 12),

            // Cardio: steady formats first (the default rotation), then intervals.
            Cardio(101, "Running", Legs, 9.8m, E.None, L.Knees | L.HighImpact),
            Cardio(102, "Cycling", Legs, 7.5m, E.CardioMachines, L.None),
            Cardio(103, "Rowing machine", FullBody | Back | Legs, 7.0m, E.CardioMachines, L.LowerBack),
            Cardio(104, "Swimming", FullBody, 7.0m, E.Pool, L.None),
            Cardio(105, "Brisk walking", Legs, 4.3m, E.None, L.None),
            Cardio(106, "Elliptical trainer", Legs | FullBody, 5.0m, E.CardioMachines, L.None),
            Cardio(114, "Incline walking", Legs | Glutes, 6.0m, E.CardioMachines, L.None),
            Cardio(107, "Stair climbing", Legs | Glutes, 8.8m, E.None, L.Knees),
            Cardio(108, "Jump rope", FullBody | Legs, 11.0m, E.None, L.Knees | L.HighImpact, minutes: 15, intervals: true),
            Cardio(109, "HIIT", FullBody, 8.0m, E.None, L.Knees | L.HighImpact, minutes: 20, intervals: true),
            Cardio(110, "Burpees", FullBody, 8.0m, E.None, L.Knees | L.Wrists | L.HighImpact, minutes: 15, intervals: true),
            Cardio(111, "Bike intervals", Legs, 8.5m, E.CardioMachines, L.None, minutes: 25, intervals: true),
            Cardio(112, "Rowing intervals", FullBody | Back, 8.5m, E.CardioMachines, L.LowerBack, minutes: 20, intervals: true),
            Cardio(113, "Low-impact circuit", FullBody, 6.0m, E.None, L.None, minutes: 25, intervals: true),

            // Mobility
            // Mobility: whole sessions, then the warm-up and cool-down, then single stretches by area.
            Mobility(201, "Yoga", FullBody | Core, 2.5m, M.All),
            Mobility(202, "Pilates", Core, 3.0m, M.Spine | M.Hips, posture: true),
            Mobility(203, "Stretching", FullBody, 2.3m, M.All, minutes: 15),
            Mobility(204, "Warm-up", FullBody, 3.5m, M.None, minutes: 5),
            Mobility(205, "Cool-down stretch", FullBody, 2.3m, M.None, minutes: 5),
            Mobility(206, "Hip flexor stretch", Legs | Glutes, 2.3m, M.Hips, minutes: 5),
            Mobility(207, "Pigeon stretch", Glutes, 2.3m, M.Hips, minutes: 5, stresses: L.Knees),
            Mobility(208, "Hamstring stretch", Legs, 2.3m, M.Hamstrings, minutes: 5),
            Mobility(209, "Deep squat hold", Legs | Glutes, 2.5m, M.Hips | M.AnklesCalves, minutes: 5, stresses: L.Knees),
            Mobility(210, "Cat-cow", Back | Core, 2.3m, M.Spine, minutes: 5, posture: true),
            Mobility(211, "Thoracic rotation", Back, 2.3m, M.Spine | M.Shoulders, minutes: 5, posture: true),
            Mobility(212, "Doorway chest stretch", Chest | Shoulders, 2.3m, M.Shoulders, minutes: 5, posture: true),
            Mobility(213, "Shoulder pass-through", Shoulders, 2.5m, M.Shoulders, minutes: 5, stresses: L.Shoulders),
            Mobility(214, "Calf stretch", Legs, 2.3m, M.AnklesCalves, minutes: 5),
            Mobility(215, "Ankle mobility drill", Legs, 2.5m, M.AnklesCalves, minutes: 5),
            Mobility(216, "Child's pose", Back, 2.0m, M.Spine | M.Hips, minutes: 5, stresses: L.Knees),
            Mobility(217, "World's greatest stretch", FullBody, 2.8m, M.Hips | M.Hamstrings | M.Spine, minutes: 5),
            Mobility(218, "Seated forward fold", Legs | Back, 2.0m, M.Hamstrings | M.Spine, minutes: 5, stresses: L.LowerBack),
        };

        private static ExerciseDefinition Strength(int n, string name, MuscleGroups groups, decimal met, Equipment equipment,
            Limitations stresses, int? reps = 10, int? minutes = null, bool posture = false) =>
            new(Id(n), name, ExerciseCategory.Strength, groups, met, isBuiltIn: true)
            {
                DefaultSets = 3, DefaultReps = reps, DefaultMinutes = minutes, Equipment = equipment, Stresses = stresses,
                IsPosture = posture,
            };

        private static ExerciseDefinition Cardio(int n, string name, MuscleGroups groups, decimal met, Equipment equipment,
            Limitations stresses, int minutes = 30, bool intervals = false) =>
            new(Id(n), name, ExerciseCategory.Cardio, groups, met, isBuiltIn: true)
            {
                DefaultMinutes = minutes, Equipment = equipment, Stresses = stresses, IsIntervals = intervals,
            };

        private static ExerciseDefinition Mobility(int n, string name, MuscleGroups groups, decimal met, MobilityAreas stretches,
            int minutes = 30, Limitations stresses = Limitations.None, bool posture = false) =>
            new(Id(n), name, ExerciseCategory.Mobility, groups, met, isBuiltIn: true)
            {
                DefaultMinutes = minutes, Stretches = stretches, Stresses = stresses, IsPosture = posture,
            };
    }
}
