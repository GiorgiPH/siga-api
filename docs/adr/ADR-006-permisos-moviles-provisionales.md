# ADR-006 — Permisos de la app móvil (provisional)

**Estado:** Aceptado (provisional)

La app móvil arma su menú con `user.permissions` (`mobile.dashboard.read`, `mobile.finance.read`, `mobile.approvals.read`, `mobile.activitylog.read`) y la API debe autorizar cada rubro por política, nunca con `if (role == ...)`.

## Decisión
- Las constantes viven en `Application/Features/Auth/MobilePermissions.cs`.
- El JWT emite un claim `permissions` por cada permiso y `UserProfileResponse` los expone en `user.permissions` (campo nuevo, compatible con v1).
- La API registra una política de autorización por permiso (`RequireClaim("permissions", <permiso>)`); los endpoints usan `[Authorize(Policy = MobilePermissions.X)]`.
- **Provisional:** todo usuario activo recibe los 4 permisos.

## Consecuencias
- Cuando exista el esquema real (p. ej. tabla `seguridad.PermisosUsuario` o por `TipoUsuario`), solo cambia el origen de la lista; claims, políticas y contrato con la app se mantienen.
- Un token emitido antes de un cambio de permisos conserva los anteriores hasta expirar (15 min).
