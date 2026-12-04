namespace FitTrack.Core.Enums;

public enum Gender { Male = 1, Female = 2 }

/// <summary>Aktivite çarpanları (TDEE) Faz 3'te servis içinde eşlenecek.</summary>
public enum ActivityLevel
{
    Sedentary = 1,       // Masa başı, egzersiz yok
    LightlyActive = 2,   // Haftada 1-3 gün hafif egzersiz
    ModeratelyActive = 3,// Haftada 3-5 gün orta egzersiz
    VeryActive = 4,      // Haftada 6-7 gün yoğun egzersiz
    ExtraActive = 5      // Fiziksel iş + günlük antrenman
}

public enum FitnessGoal
{
    FatLoss = 1,         // Yağ Yakımı
    MuscleGain = 2,      // Kas Kazanımı
    StrengthGain = 3,    // Güç Artışı
    Maintenance = 4      // Form Koruma
}

public enum MealSource { Manual = 1, BrandSearch = 2, PhotoAnalysis = 3 }

public enum MealType { Breakfast = 1, Lunch = 2, Dinner = 3, Snack = 4 }
