using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Siga.Api.Contracts;
using Siga.Api.Contracts.Income;
using Siga.Api.Extensions;
using Siga.Application.Abstractions.Messaging;
using Siga.Application.Features.Auth;
using Siga.Application.Features.Income.GetIncomeDashboard;

namespace Siga.Api.Controllers.V1;

/// <summary>Indicadores de ingresos (cobros a clientes) para la aplicación móvil.</summary>
[Route("api/v1/income")]
[Tags("Ingresos")]
public sealed class IncomeController : ApiControllerBase
{
    /// <summary>Tablero anual de ingresos: lo cobrado por mes, centro de costos, cuenta bancaria y forma de pago.</summary>
    /// <remarks>
    /// Suma los cobros con pago mayor a cero (un cobro cancelado tiene pago en cero) del año indicado y del anterior.
    /// El centro de costos es el de la factura o remisión pagada; lo que no se liga a un centro va en <c>unassigned</c>.
    /// Las cuentas bancarias se muestran enmascaradas (últimos 4 dígitos). <c>summary</c> incluye recargos, descuentos,
    /// lo facturado del año (para el % cobrado) y la cartera actual (saldo de facturas y remisiones no canceladas).
    /// </remarks>
    /// <response code="200">Tablero del año con 12 importes por centro para el año y el anterior.</response>
    /// <response code="401">No autenticado o token expirado.</response>
    /// <response code="403">Sin permiso mobile.dashboard.read.</response>
    /// <response code="422">Año ausente o fuera de rango (OUT_OF_RANGE).</response>
    /// <response code="429">Demasiadas peticiones del mismo usuario.</response>
    [HttpGet("dashboard")]
    [Authorize(Policy = MobilePermissions.DashboardRead)]
    [EnableRateLimiting(RateLimitPolicies.PerUser)]
    [ProducesResponseType<ApiResponse<IncomeDashboardResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] GetIncomeDashboardRequest request,
        [FromServices] IQueryHandler<GetIncomeDashboardQuery, IncomeDashboardResponse> handler,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);
        return HandleResult(await handler.Handle(request.ToQuery(), ct));
    }
}
