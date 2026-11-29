-- =====================================================================
-- SIGA Web API · Lectura de tablas legadas para el tablero de ventas
-- (GET api/v1/sales/dashboard). Ejecutar con un usuario administrador.
-- Solo SELECT y solo las columnas que mapea la API (mínimo privilegio).
-- =====================================================================
USE [Administracion];
GO

GRANT SELECT ON dbo.Factura         (Folio, Fecha, Estatus, Total, CentroCostos)                         TO siga_api;
GRANT SELECT ON dbo.Remision        (Folio, Fecha, Estatus, Total, CentroCostos)                         TO siga_api;
GRANT SELECT ON dbo.MovimientoBanco (IdMovimiento, Fecha, ClaveCuentaBancaria, Tipo, Importe)            TO siga_api;
GRANT SELECT ON dbo.CuentasBancarias(Clave, CentroCostos)                                                TO siga_api;
GRANT SELECT ON dbo.CentroCostos    (Clave, Nombre)                                                      TO siga_api;
GO

-- Índices recomendados (opcional, revisar con el DBA antes de crearlos en dbo; la API NO los crea):
--   dbo.Factura (Fecha) INCLUDE (Estatus, Total, CentroCostos)
--   dbo.Remision (Fecha) INCLUDE (Estatus, Total, CentroCostos)
--   dbo.MovimientoBanco (Tipo, Fecha) INCLUDE (ClaveCuentaBancaria, Importe)
