using FitTrack.Application.DTOs;
using FitTrack.Core.Entities;

namespace FitTrack.Application.Abstractions;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) Generate(User user);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public interface IProfileService
{
    Task<ProfileResponse> GetAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Onboarding: ilk kayıt veya güncelleme. Faz 3'te hedefler burada hesaplanacak.</summary>
    Task<ProfileResponse> UpsertAsync(Guid userId, UpsertProfileRequest request, CancellationToken ct = default);
}
