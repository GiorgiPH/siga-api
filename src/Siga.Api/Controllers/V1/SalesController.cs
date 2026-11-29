using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Siga.Api.Contracts;
using Siga.Api.Contracts.Sales;
using Siga.Api.Extensions;
using Siga.Application.Abstractions.Messaging;
using Siga.Application.Features.Auth;
using Siga.Application.Features.Sales.GetSalesDashboard;

namespace Siga.Api.Controllers.V1;

/// <summary>Indicadores de ventas para la aplicación móvil.</summary>
[Route("api/v1/sales")]
[Tags("Ventas")]
public sealed class SalesController : ApiControllerBase
{
    /// <summary>Tablero anual de ventas por mes y centro de costos.</summary>
    /// <remarks>
    /// Suma facturas y remisiones (excepto canceladas) e ingresos bancarios del año indicado y del anterior,
    /// agrupados por mes y centro de costos. Lo que no tiene centro se devuelve en <c>unassigned</c>.
    /// </remarks>
    /// <response code="200">Tablero del año: 12 importes por centro para el año y el anterior.</response>
    /// <response code="401">No autenticado o token expirado.</response>
    /// <response code="403">Sin permiso mobile.dashboard.read.</response>
    /// <response code="422">Año ausente o fuera de rango (OUT_OF_RANGE).</response>
    /// <response code="429">Demasiadas peticiones del mismo usuario.</response>
    [HttpGet("dashboard")]
    [Authorize(Policy = MobilePermissions.DashboardRead)]
    [EnableRateLimiting(RateLimitPolicies.PerUser)]
    [ProducesResponseType<ApiResponse<SalesDashboardResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] GetSalesDashboardRequest request,
        [FromServices] IQueryHandler<GetSalesDashboardQuery, SalesDashboardResponse> handler,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);
        return HandleResult(await handler.Handle(request.ToQuery(), ct));
    }
}
