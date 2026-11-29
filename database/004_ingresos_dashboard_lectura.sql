-- =====================================================================
-- SIGA Web API · Lectura de tablas legadas para el tablero de ingresos
-- (GET api/v1/income/dashboard, ADR-008). Ejecutar con un usuario administrador.
-- Solo SELECT y solo las columnas que mapea la API (mínimo privilegio).
-- Requiere 003_ventas_dashboard_lectura.sql.
-- =====================================================================
USE [Administracion];
GO

GRANT SELECT ON dbo.Cobros          (Folio, Fecha, FormaPago, Pago, Recargo, DescuentoPago,
                                     CuentaBancaria, TipoConcepto, ConceptoId)                            TO siga_api;
GRANT SELECT ON dbo.Factura         (Saldo)                                                              TO siga_api;
GRANT SELECT ON dbo.Remision        (Saldo)                                                              TO siga_api;
GRANT SELECT ON dbo.CuentasBancarias(Nombre, Cuenta)                                                     TO siga_api;
GO

-- Índice recomendado (opcional, revisar con el DBA antes de crearlo en dbo; la API NO lo crea):
--   dbo.Cobros (Fecha) INCLUDE (Pago, Recargo, DescuentoPago, CuentaBancaria, FormaPago, TipoConcepto, ConceptoId)
