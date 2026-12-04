using FitTrack.Core.Enums;

namespace FitTrack.Core.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class User : BaseEntity
{
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public bool IsOnboarded { get; set; }

    public UserProfile? Profile { get; set; }
    public ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
    public ICollection<FoodLogEntry> FoodLogs { get; set; } = new List<FoodLogEntry>();
}

public class UserProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    public Gender Gender { get; set; }
    public int Age { get; set; }
    public decimal HeightCm { get; set; }
    public decimal WeightKg { get; set; }
    public ActivityLevel ActivityLevel { get; set; }
    public FitnessGoal Goal { get; set; }
    public int WeeklyWorkoutDays { get; set; } // 2-6

    // Faz 3'te Nutrition Engine tarafından hesaplanıp kaydedilir
    public decimal? Bmr { get; set; }
    public decimal? Tdee { get; set; }
    public decimal? TargetCalories { get; set; }
    public decimal? TargetProteinG { get; set; }
    public decimal? TargetCarbsG { get; set; }
    public decimal? TargetFatG { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class WorkoutPlan : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string SplitType { get; set; } = default!; // FullBody, UpperLower, PPL ...
    public bool IsActive { get; set; } = true;
    public string? GeneratedBy { get; set; } // "Gemini", "Wger+Rules"
    public ICollection<WorkoutDay> Days { get; set; } = new List<WorkoutDay>();
}

public class WorkoutDay : BaseEntity
{
    public Guid WorkoutPlanId { get; set; }
    public WorkoutPlan WorkoutPlan { get; set; } = default!;
    public int DayIndex { get; set; }
    public string Title { get; set; } = default!; // "Push", "Upper A" ...
    public ICollection<WorkoutExercise> Exercises { get; set; } = new List<WorkoutExercise>();
}

public class WorkoutExercise : BaseEntity
{
    public Guid WorkoutDayId { get; set; }
    public WorkoutDay WorkoutDay { get; set; } = default!;
    public int Order { get; set; }
    public string Name { get; set; } = default!;
    public string? NameTr { get; set; } // Türkçe karşılık (wger tr çevirisi veya Gemini)
    public string? MuscleGroup { get; set; }
    public int Sets { get; set; }
    public int RepsMin { get; set; }
    public int RepsMax { get; set; }
    public int RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int? WgerExerciseId { get; set; }
}

public class FoodLogEntry : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public DateOnly Date { get; set; }
    public MealType MealType { get; set; }
    public MealSource Source { get; set; }
    public string FoodName { get; set; } = default!;
    public string? Brand { get; set; }
    public string? Barcode { get; set; }
    public decimal Grams { get; set; }
    public decimal Calories { get; set; }
    public decimal ProteinG { get; set; }
    public decimal CarbsG { get; set; }
    public decimal FatG { get; set; }
}

