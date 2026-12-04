using System.ComponentModel.DataAnnotations;
using FitTrack.Core.Enums;

namespace FitTrack.Application.DTOs;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password,
    [Required, MaxLength(150)] string FullName);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FullName,
    bool IsOnboarded);

public record UpsertProfileRequest(
    [Required] Gender? Gender,
    [Range(14, 100)] int Age,
    [Range(100, 250)] decimal HeightCm,
    [Range(30, 300)] decimal WeightKg,
    [Required] ActivityLevel? ActivityLevel,
    [Required] FitnessGoal? Goal,
    [Range(2, 6)] int WeeklyWorkoutDays);

public record ProfileResponse(
    Guid UserId,
    Gender Gender,
    int Age,
    decimal HeightCm,
    decimal WeightKg,
    ActivityLevel ActivityLevel,
    FitnessGoal Goal,
    int WeeklyWorkoutDays,
    decimal? Bmr,
    decimal? Tdee,
    decimal? TargetCalories,
    decimal? TargetProteinG,
    decimal? TargetCarbsG,
    decimal? TargetFatG);

