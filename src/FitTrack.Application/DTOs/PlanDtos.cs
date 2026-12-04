using FitTrack.Application.Nutrition;
using FitTrack.Core.Enums;

namespace FitTrack.Application.DTOs;

public record NutritionPlanResponse(
    FitnessGoal Goal,
    decimal Bmr,
    decimal Tdee,
    decimal CalorieAdjustmentPercent,
    decimal ProteinPerKg,
    string Method,
    MacroStyle SelectedStyle,
    MacroTargets Targets,
    IReadOnlyList<MacroOption> Alternatives,
    int MealsPerDay,
    IReadOnlyList<MealSlot> Meals);

public record WorkoutExerciseDto(Guid Id, int Order, string Name, string? NameTr, string? MuscleGroup, int Sets, int RepsMin,
    int RepsMax, int RestSeconds, string? Notes, int? WgerExerciseId);

public record WorkoutDayDto(Guid Id, int DayIndex, string Title, IReadOnlyList<WorkoutExerciseDto> Exercises);

public record WorkoutPlanDto(Guid Id, string Name, string SplitType, string? GeneratedBy, bool IsActive,
    DateTime CreatedAtUtc, IReadOnlyList<WorkoutDayDto> Days);

