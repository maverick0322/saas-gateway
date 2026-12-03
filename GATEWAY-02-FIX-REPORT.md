# GATEWAY-02-FIX-REPORT

## A. Dictamen final local

**`GATEWAY02_FIX_LOCAL_PASS_WITH_CONDITIONS`**

Los seis hallazgos de auditoría (`H-01` a `H-06`) han sido resueltos dentro de `saas-gateway` y acreditados mediante pruebas automatizadas (`247/247` aprobadas), compilación Release (`0` advertencias, `0` errores), escaneo de dependencias (`0` vulnerables) y 4 pruebas smoke Docker.

El dictamen es `PASS_WITH_CONDITIONS` únicamente por pendientes externos documentados fuera de `saas-gateway` (defecto de `AUXILIAR` en `saas-documents`, adaptadores locales pendientes en `saas-agenda`/`saas-billing`/`saas-documents`, `saas-business-intelligence` sin endpoints funcionales, adaptación de `Vital` a Gateway y despliegue K3s de GATEWAY-03).

---

## B. Matriz de resolución

| ID | Severidad | Estado | Causa | Corrección implementada | Archivo y ubicación | Pruebas asociadas | Evidencia | Riesgo residual |
|---|---|---|---|---|---|---|---|---|
| **H-01** | ALTA | **RESOLVED** | `Program.cs` cargaba `.LoadFromConfig("ReverseProxy")` en todo entorno y `appsettings.json` incluía `ReverseProxy`. | `LoadFromConfig("ReverseProxy")` restringido a `GatewayTests`; `GatewayUpstreamConfigProvider` rechaza `ReverseProxy` no vacío fuera de `GatewayTests` y colisiones en `GatewayTests`; eliminado `ReverseProxy` de `appsettings.json`. | `Program.cs:26-34`, `GatewayUpstreamConfigProvider.cs:13-62`, `appsettings.json` | `ResidualReverseProxyConfig_IsRejectedOutsideGatewayTests`, `NormalEnvironments_WithEmptyUpstreams_BootWithZeroRoutes`, `ConflictingClusterBetweenUpstreamsAndLegacyReverseProxy_IsRejectedInGatewayTests`, Smoke 4 | `247/247` tests + Smoke 4 exit `139` | Ninguno dentro de Gateway |
| **H-02** | ALTA | **RESOLVED** | `GatewayRouteCatalog` omitía `:guid` en parámetros UUID. | Restaurado `:guid` en todos los parámetros de Identity, Clinical, Agenda, Billing y Documents; preservado `{tenantId}`/`{planId}` sin `:guid` conforme a `saas-platform`. | `GatewayRouteCatalog.cs:17-147` | `Catalog_PreservesExactGuidConstraintsPerOwnerContract`, `NonGuidEncodedAndInvalidMethodPaths_AreNotForwarded`, `PlatformNonGuidPath_IsForwardedToOwnerForContractual400`, `TrailingSlashAndCaseInsensitivePath_FollowAspNetCoreRoutingSemantics` | `0` hits upstream en no-UUID | Ninguno; `saas-platform` conserva validación manual 400 |
| **H-03** | MEDIA | **RESOLVED** | Cobertura parcial de path, query, JWT y matriz de roles en integración. | Creada referencia independiente `GatewayContractExpectations` (94 ops) y suite parametrizada `GatewayContractMatrixTests` (94 ops × 5 actores = 470 comprobaciones HTTP). | `GatewayContractExpectations.cs`, `GatewayContractMatrixTests.cs` | `IndependentContractReference_MatchesCatalogOneToOne`, `All94Operations_EnforceRolePerimeterAndPreserveContractVerbatim` (94 casos) | 94/94 operaciones acreditadas | No acredita authz por objeto downstream |
| **H-04** | MEDIA | **RESOLVED** | Faltaba límite exacto de 10 MiB, cancelación determinista y descarga autorizada de `AUXILIAR`. | Añadidos tests Kestrel reales para `10 MiB` (`Content-Length` y `chunked`), cancelación con `TaskCompletionSource` sin sleeps y descarga PDF autorizada de `AUXILIAR`. | `GatewayDocumentsTests.cs:35-49, 260-322` | `MultipartUpload_AtExact10MiBFileLimit_Succeeds` (`false`/`true`), `ClientCancellation_DuringTransfer_PropagatesToUpstreamWithoutRetry`, `AuxiliaryRole_WhenDownstreamAuthorizesDownload_ReceivesPdfAndSecurityHeaders` | Kestrel real `201`, cancelación sin retry, `200 PDF` | Descarga real de `AUXILIAR` bloqueada en `saas-documents` |
| **H-05** | MEDIA | **RESOLVED** | Existían commits posteriores en Identity (`535407b`), Billing (`58277fc`), Documents (`4d0adb5`) y Vital (`0fc28a8`). | Inspeccionados en solo lectura mediante `git fetch`/`diff`/`show`; rectificada la precisión de `GrpcBillingDirectoryAdapter` en Billing y actualizados docs/catálogo. | `GATEWAY-02-INTEGRATION.md`, `GATEWAY-02-ROUTE-CATALOG.md` | Inspección de código/diffs | `535407b`, `58277fc`, `4d0adb5`, `0fc28a8` verificados | Cambios futuros de servicios hermanos |
| **H-06** | BAJA | **RESOLVED** | Conteo de pruebas por clase (34/13 vs 38/9) e inventario (104 vs 102+2) imprecisos en reporte previo. | Rectificado desglose histórico (21/38/9 = 68) y distinción 102 implementadas + 2 planificadas en `GATEWAY-02-IMPLEMENTATION-REPORT.md` y catálogo. | `GATEWAY-02-IMPLEMENTATION-REPORT.md`, `GATEWAY-02-ROUTE-CATALOG.md` | Conteo real del runner `dotnet test` | `27 + 220 = 247` | Ninguno |

---

## C. Estado Git

- **Baseline `develop`:** `90f04f9b7cbc2f16e949a565c39a3fe05b59b72a`
- **SHA auditado previamente:** `60e66e683c9e8b5d434990d0c4e76c463d3b4fc8`
- **Rama:** `feature/gateway-02-integration`
- **Commits de GATEWAY-02 preservados intactos:** `1e9b675`, `60e66e6`
- **Nuevos commits locales:** *(registrados inmediatamente tras este reporte en la entrega final)*
- **Estado del árbol de trabajo en los 8 repositorios hermanos:** `CLEAN` (sin modificaciones).

---

## D. Inventario contractual

- **Operaciones HTTP implementadas inspeccionadas:** **102** (+ sondas `/health*` + OpenAPI/Scalar condicional + gRPC internos).
- **Operaciones públicas incorporadas al catálogo:** **94** (`identity`: 11, `platform`: 12, `clinical`: 39, `agenda`: 12, `billing`: 16, `documents`: 4).
- **Operaciones internas excluidas:** **8** métricas/agregados BI + gRPC (`8082`, `8092`, `8093`, `8094`) + `/health*` + `/openapi/v1.json` + `/scalar/*`.
- **Operaciones planificadas (BI-01):** **2** (`GET /v1/bi/platform/dashboard`, `GET /v1/bi/clinic/dashboard`).
- **Restricciones `:guid`:** aplicadas en todos los parámetros UUID de `identity`, `clinical`, `agenda`, `billing` y `documents`; `{tenantId}` y `{planId}` en `platform` permanecen sin `:guid` conforme a su controlador.
- **Baselines externas verificadas:** `saas-identity` (`535407b`), `saas-platform` (`0c44fcfe`), `saas-clinical` (`68aa66a4`), `saas-agenda` (`6cf2b54c`), `saas-billing` (`58277fc`, con `GrpcBillingDirectoryAdapter` + 3 stubs locales), `saas-documents` (`4d0adb5`), `saas-business-intelligence` (`6f8727c2`), `Vital` (`bfb09b4f` local / `0fc28a83` remoto).

---

## E. Resultados de pruebas

- **Total anterior (corte `60e66e6`):** **127** (59 GATEWAY-01 + 68 GATEWAY-02: 21 unitarias + 38 `GatewayCatalogIntegrationTests` + 9 `GatewayDocumentsTests`).
- **Casos nuevos añadidos en GATEWAY-02-FIX:** **120** (1 unitario en `GatewayRouteCatalogTests`; 115 en integración de catálogo/matriz [95 en `GatewayContractMatrixTests` + 20 en `GatewayCatalogIntegrationTests`]; 4 en `GatewayDocumentsTests`).
- **Casos anteriores modificados:** 1 aserción de ruta en `GatewayRouteCatalogTests` actualizada a `{encounterId:guid}` por H-02; las 59 pruebas de GATEWAY-01 permanecieron intactas.
- **Total final ejecutado (`dotnet test`):** **247** (**27** `Saas.Gateway.UnitTests` + **220** `Saas.Gateway.IntegrationTests`).
- **Aprobadas:** **247** | **Fallidas:** **0** | **Omitidas:** **0**.
- **Evidencias Docker (`saas-gateway:gateway-02-fix-local`):**
  - Smoke 1 (sin clave JWT): `Exit 139`, `GATEWAY_JWT_CONFIGURATION_INVALID`.
  - Smoke 2 (RSA 2048 sintética, sin upstreams): `UID 1654`, `/health/live` `200`, `/health/ready` `200`, `/v1/tenants` `404`.
  - Smoke 3 (RSA 2048 sintética + `Gateway__Upstreams__platform`): `/health/ready` `200`, `/v1/tenants` `401` (`WWW-Authenticate: Bearer`), `/v1/patients` `404`.
  - Smoke 4 (RSA 2048 sintética + `ReverseProxy__Clusters__platform__...` en `Production`): `Exit 139`, `Direct ReverseProxy configuration is forbidden outside GatewayTests; configure Gateway:Upstreams instead.`

---

## F. Calidad arquitectónica

- Se preserva la arquitectura modular ligera sin capas artificiales ni nuevas dependencias NuGet.
- `GatewayUpstreamConfigProvider` mantiene baja complejidad ciclomática con separación clara entre carga de `Gateway:Upstreams` y validación de ausencia de `ReverseProxy` residual.
- Cancelación propagada mediante `CancellationToken`, liberación determinista de recursos en pruebas Kestrel y sin almacenamiento intermedio de PDFs en memoria.
- CORS: verificado que el frontend actual (`Vital`) no envía encabezados condicionales (`If-Match`, `If-None-Match`, `Range`, etc.) cross-origin; si se adoptan en el futuro, quedan documentados para añadirse a `WithHeaders` en `GatewayTraffic.cs`.

---

## G. Pendientes externos

- **Documents:** corregir permisos invertidos de `AUXILIAR` (`DownloadStudyDocumentContentUseCase.cs`) y soporte `Range` si se requiere.
- **Adaptadores interservicios:** sustituir stubs locales en `saas-agenda` (Platform/AccessControl), `saas-billing` (Platform/AccessControl/Clinical; ya cuenta con `GrpcBillingDirectoryAdapter`) y `saas-documents` (Platform/AccessControl), y habilitar `Platform:Mode=Grpc` en `saas-identity`.
- **Frontend (`Vital`):** unificar en `VITE_GATEWAY_URL`, añadir clientes Platform/Clinical, deduplicar `/v1/auth/refresh`, leer `Retry-After` en `429` y migrar `/v1/metrics/*` hacia BI.
- **BI:** completar BI-02..BI-05 antes de exponer `/v1/bi/*`.
- **Infraestructura / GATEWAY-03:** reverse proxy externo, `ForwardedHeaders`, orígenes CORS de producción, montaje de clave pública RSA, NetworkPolicies y despliegue K3s por digest.

---

## H. Declaración de alcance

- Modificaciones en otros repositorios: **No**.
- Nuevas dependencias NuGet: **No**.
- Modificaciones a `Dockerfile` o `.github/workflows/ci.yml`: **No**.
- Alteración de pruebas originales de GATEWAY-01: **No** (59/59 intactas).
- Rutas adicionales habilitadas respecto al catálogo de 94 operaciones: **No**.
- Push, PR, merge, publicación GHCR o despliegue realizados: **No**.
