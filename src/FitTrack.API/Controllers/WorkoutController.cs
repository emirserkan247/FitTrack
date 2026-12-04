using FitTrack.API.Security;
using FitTrack.Application;
using FitTrack.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FitTrack.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workout")]
public class WorkoutController(IWorkoutPlanService workouts) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    /// <summary>Programı ilk kez üretir veya günceller (profildeki gün sayısı/hedefe göre yeniden üretir).</summary>
    /// <param name="useAi">false ise Gemini kullanılmaz, sadece kurallar + wger.</param>
    [HttpPost("generate")]
    [EnableRateLimiting(RateLimitPolicies.AiWorkoutDaily)]
    public async Task<ActionResult<WorkoutPlanDto>> Generate([FromQuery] bool useAi = true, CancellationToken ct = default)
        => StatusCode(201, await workouts.GenerateAsync(UserId, useAi, ct));

    [HttpGet("plan")]
    public async Task<ActionResult<WorkoutPlanDto>> GetActive(CancellationToken ct)
        => Ok(await workouts.GetActiveAsync(UserId, ct));
}
