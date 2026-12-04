using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Core.Entities;
using FitTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Infrastructure.Services;

public class AuthService(AppDbContext db, IJwtTokenGenerator jwt) : IAuthService
{
    // Zamanlama saldırısıyla (timing attack) kayıtlı e-posta tespitini engellemek için sabit sahte BCrypt özeti
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("fittrack-constant-time-dummy", workFactor: 11);
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Bu e-posta adresi zaten kayıtlı.");

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11)
        };

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Eş zamanlı kayıtta unique index ihlali
            throw new ConflictException("Bu e-posta adresi zaten kayıtlı.");
        }

        return ToResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Kullanıcı yoksa da BCrypt doğrulaması yaparak sabit sürede aynı hatayı dön (timing-attack koruması)
        var hashToVerify = user?.PasswordHash ?? DummyHash;
        var passwordOk = BCrypt.Net.BCrypt.Verify(request.Password, hashToVerify);
        if (user is null || !passwordOk)
            throw new UnauthorizedAppException("E-posta veya şifre hatalı.");

        return ToResponse(user);
    }

    private AuthResponse ToResponse(User user)
    {
        var (token, exp) = jwt.Generate(user);
        return new AuthResponse(token, exp, user.Id, user.Email, user.FullName, user.IsOnboarded);
    }
}
