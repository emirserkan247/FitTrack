using FitTrack.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitTrack.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Email).IsRequired().HasMaxLength(256);
        b.HasIndex(x => x.Email).IsUnique();
        b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(512);
        b.Property(x => x.FullName).IsRequired().HasMaxLength(150);
        b.HasOne(x => x.Profile).WithOne(p => p.User)
            .HasForeignKey<UserProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> b)
    {
        b.ToTable("user_profiles");
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.UserId).IsUnique();
        b.Property(x => x.Gender).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.ActivityLevel).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Goal).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.HeightCm).HasPrecision(5, 1);
        b.Property(x => x.WeightKg).HasPrecision(5, 1);
        b.Property(x => x.Bmr).HasPrecision(7, 1);
        b.Property(x => x.Tdee).HasPrecision(7, 1);
        b.Property(x => x.TargetCalories).HasPrecision(7, 1);
        b.Property(x => x.TargetProteinG).HasPrecision(6, 1);
        b.Property(x => x.TargetCarbsG).HasPrecision(6, 1);
        b.Property(x => x.TargetFatG).HasPrecision(6, 1);
    }
}

public class WorkoutPlanConfiguration : IEntityTypeConfiguration<WorkoutPlan>
{
    public void Configure(EntityTypeBuilder<WorkoutPlan> b)
    {
        b.ToTable("workout_plans");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.Property(x => x.SplitType).IsRequired().HasMaxLength(50);
        b.Property(x => x.GeneratedBy).HasMaxLength(50);
        b.HasOne(x => x.User).WithMany(u => u.WorkoutPlans)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.UserId, x.IsActive });
    }
}

public class WorkoutDayConfiguration : IEntityTypeConfiguration<WorkoutDay>
{
    public void Configure(EntityTypeBuilder<WorkoutDay> b)
    {
        b.ToTable("workout_days");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).IsRequired().HasMaxLength(100);
        b.HasOne(x => x.WorkoutPlan).WithMany(p => p.Days)
            .HasForeignKey(x => x.WorkoutPlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkoutExerciseConfiguration : IEntityTypeConfiguration<WorkoutExercise>
{
    public void Configure(EntityTypeBuilder<WorkoutExercise> b)
    {
        b.ToTable("workout_exercises");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.NameTr).HasMaxLength(200);
        b.Property(x => x.MuscleGroup).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.WorkoutDay).WithMany(d => d.Exercises)
            .HasForeignKey(x => x.WorkoutDayId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class FoodLogEntryConfiguration : IEntityTypeConfiguration<FoodLogEntry>
{
    public void Configure(EntityTypeBuilder<FoodLogEntry> b)
    {
        b.ToTable("food_log_entries");
        b.HasKey(x => x.Id);
        b.Property(x => x.FoodName).IsRequired().HasMaxLength(250);
        b.Property(x => x.Brand).HasMaxLength(150);
        b.Property(x => x.Barcode).HasMaxLength(50);
        b.Property(x => x.MealType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Grams).HasPrecision(8, 1);
        b.Property(x => x.Calories).HasPrecision(8, 1);
        b.Property(x => x.ProteinG).HasPrecision(7, 1);
        b.Property(x => x.CarbsG).HasPrecision(7, 1);
        b.Property(x => x.FatG).HasPrecision(7, 1);
        b.HasOne(x => x.User).WithMany(u => u.FoodLogs)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.UserId, x.Date });
    }
}

