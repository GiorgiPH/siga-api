# ADR-008 — Criterio del tablero de ingresos

**Estado:** Aceptado

El tablero de ingresos de la app (`GET api/v1/income/dashboard?year=`) muestra **el dinero cobrado a clientes**.

## Decisión
- **Fuente única:** `dbo.Cobros`. No se suma `MovimientoBanco` (`Tipo = 'I'`) para no duplicar dinero que ya entra
  por un cobro; `Cobro_General` y `ConceptoCobroPago` no se usan.
- **Importe:** `Cobros.Pago` tal cual. `Recargo` y `DescuentoPago` se reportan aparte como indicadores (`summary`).
- **Cancelados:** un cobro cancelado se registra con `Pago = 0` en el ERP; solo cuentan pagos `> 0`
  (también para `collectionCount` y `availableYears`).
- **Fecha:** `Cobros.Fecha` (fecha del pago, no la del documento). Se devuelve el año pedido y el anterior.
- **Centro de costos:** el del documento pagado. `TipoConcepto` = `Factura` → `dbo.Factura.Folio = ConceptoId`;
  `Remision` → `dbo.Remision.Folio = ConceptoId` (constantes en `CustomerPayment`). Cobros sin documento,
  con documento inexistente o sin centro → `unassigned`.
- **Cuentas bancarias:** `Cobros.CuentaBancaria → CuentasBancarias.Clave`; se envía `Nombre` y la cuenta
  **enmascarada** (`****` + últimos 4). El número completo nunca sale de la API (AGENTS §7.1).
- **Forma de pago:** texto `FormaPago` normalizado con `Trim` (sin distinguir mayúsculas); vacío → "Sin forma de pago".
- **Cobranza vs ventas:** `billedTotal` = Facturas + Remisiones del año sin canceladas (mismo
  `SalesDashboard:ExcludedStatuses` de ADR-007, **sin** ingresos bancarios). La app calcula % cobrado = cobrado / facturado.
- **Cartera:** `receivableBalance` = suma de `Saldo > 0` de Facturas y Remisiones no canceladas de **todos** los años
  (corte al momento de la consulta) y `receivableDocuments` su número.
- **Divisa:** sin conversión (`IncomeDashboard:Currency`, MXN), igual que ADR-007.
- Agregación en SQL Server (`GROUP BY`); no se traen cobros a memoria.

## Consecuencias
- Ingresos (cobrado) y Ventas (facturado + otros ingresos bancarios) miden cosas distintas: sus totales no coinciden.
- El % cobrado compara pagos del año contra lo facturado en el año; puede superar 100 % si se cobra cartera de años anteriores.
- Si `ExcludedStatuses` no coincide con los estatus reales (hoy en BD: `Abierto`, `Bloqueado`), se ajusta la configuración.
