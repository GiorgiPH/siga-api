# ADR-007 — Criterio del tablero de ventas

**Estado:** Aceptado

El tablero de ventas de la app (`GET api/v1/sales/dashboard?year=`) replica el criterio del ERP (`PV.Clases.Graficas.DBDashboardVentas`) con tres ajustes.

## Decisión
- **Fuentes (igual que el ERP):** `dbo.Factura.Total` + `dbo.Remision.Total` + `dbo.MovimientoBanco.Importe` con `Tipo = 'I'` (otros ingresos), agrupados por mes y centro de costos.
- **Ajuste 1 — Centro de costos del banco:** se usa la FK `CuentasBancarias.CentroCostos → CentroCostos.Clave`. El ERP liga por `CentroCostos.CuentaContable = CuentasBancarias.Clave` (varchar contra int), que no corresponde a la relación del esquema.
- **Ajuste 2 — Canceladas:** se excluyen facturas y remisiones cuyo `Estatus` esté en `SalesDashboard:ExcludedStatuses` (por defecto `CANCELADA`, **por confirmar** contra datos reales). `Estatus NULL` sí cuenta.
- **Ajuste 3 — Sin conversión de divisa:** igual que el ERP, se suma `Total` sin aplicar `TipoCambio`; se reporta como `SalesDashboard:Currency` (MXN).
- Lo que no tiene centro (ventas sin centro + ingresos de cuentas sin centro o inexistentes) se devuelve agrupado en `unassigned`.
- Se devuelve el año pedido y el anterior (`months` / `previousMonths`, 12 valores cada uno) para que la app calcule variaciones, hallazgos y KPIs.
- `availableYears`: rango continuo del primer al último año con datos, incluyendo siempre el actual (limitado a 2000 … año actual + 1).
- La agregación se hace en SQL Server (`GROUP BY` centro/año/mes); no se traen documentos a memoria.

## Consecuencias
- Las cifras pueden diferir del ERP en los centros de los ingresos bancarios y por las canceladas: es esperado.
- Si el negocio requiere otros estatus o conversión de divisa, se ajusta la configuración o este ADR sin cambiar el contrato.
- El tablero de Ingresos usa `dbo.Cobros` (ver ADR-008); Egresos definirá su propio criterio.
