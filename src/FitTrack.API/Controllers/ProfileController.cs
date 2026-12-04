using FitTrack.API.Security;
using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.API.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController(IProfileService profiles) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    [HttpGet]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken ct)
        => Ok(await profiles.GetAsync(UserId, ct));

    /// <summary>Onboarding (ilk giriş) ve sonraki güncellemeler için.</summary>
    [HttpPut]
    public async Task<ActionResult<ProfileResponse>> Upsert(UpsertProfileRequest request, CancellationToken ct)
        => Ok(await profiles.UpsertAsync(UserId, request, ct));
}
