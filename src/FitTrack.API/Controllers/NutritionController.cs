using FitTrack.API.Security;
using FitTrack.Application;
using FitTrack.Application.DTOs;
using FitTrack.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.API.Controllers;

[ApiController]
[Authorize]
[Route("api/nutrition")]
public class NutritionController(INutritionService nutrition) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    /// <summary>Hedef makrolar, alternatif makro stilleri ve öğün dağılımı (3-5 öğün).</summary>
    [HttpGet("plan")]
    public async Task<ActionResult<NutritionPlanResponse>> GetPlan(
        [FromQuery] int mealsPerDay = 4, [FromQuery] MacroStyle style = MacroStyle.Balanced, CancellationToken ct = default)
        => Ok(await nutrition.GetPlanAsync(UserId, mealsPerDay, style, ct));

    /// <summary>Kayıtlı profil verisinden hedefleri yeniden hesaplayıp profile kaydeder.</summary>
    [HttpPost("recalculate")]
    public async Task<ActionResult<NutritionPlanResponse>> Recalculate(CancellationToken ct)
        => Ok(await nutrition.RecalculateAsync(UserId, ct));
}
