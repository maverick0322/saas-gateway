# GATEWAY-02-IMPLEMENTATION-REPORT

## A. Dictamen

**`GATEWAY02_IMPLEMENTATION_LOCAL_PASS_WITH_CONDITIONS`**

El incremento GATEWAY-02 cumple íntegramente el alcance autorizado en `saas-gateway`: catálogo explícito de 94 rutas públicas en 6 clústeres, configuración externa fail-closed, políticas perimetrales por rol, perfiles documentales verificados sobre Kestrel real (streaming multipart 12 MiB, chunked y descarga PDF), 127/127 pruebas aprobadas (59 baseline + 68 nuevas), compilación Release sin advertencias, 0 dependencias vulnerables y 3 pruebas smoke Docker exitosas.

El dictamen es `PASS_WITH_CONDITIONS` debido exclusivamente a pendientes externos documentados en repositorios hermanos: `saas-business-intelligence` en scaffolding BI-01, adaptadores interservicios locales en `saas-agenda` / `saas-billing` / `saas-documents`, defecto invertido de permisos `AUXILIAR` en `saas-documents`, ausencia de `VITE_GATEWAY_URL` y clientes Platform/Clinical en `Vital`, y falta de despliegue Nivel D/E (K3s).

---

## B. Baseline y Git

- **Rama inicial:** `develop`
- **SHA inicial:** `90f04f9b7cbc2f16e949a565c39a3fe05b59b72a`
- **Rama final:** `feature/gateway-02-integration`
- **Árbol de trabajo:** limpio en los 8 repositorios hermanos; cambios confinados exclusivamente a `saas-gateway`.
- **Archivos añadidos:**
  - `src/Saas.Gateway/Routing/GatewayRouteSpec.cs`
  - `src/Saas.Gateway/Routing/GatewayRouteCatalog.cs`
  - `src/Saas.Gateway/Routing/GatewayUpstreamConfigProvider.cs`
  - `tests/Saas.Gateway.UnitTests/GatewayRouteCatalogTests.cs`
  - `tests/Saas.Gateway.IntegrationTests/GatewayCatalogIntegrationTests.cs`
  - `tests/Saas.Gateway.IntegrationTests/GatewayDocumentsTests.cs`
  - `docs/architecture/GATEWAY-02-INTEGRATION.md`
  - `docs/contracts/GATEWAY-02-ROUTE-CATALOG.md`
  - `GATEWAY-02-IMPLEMENTATION-REPORT.md`
- **Archivos modificados:**
  - `src/Saas.Gateway/Authorization/GatewayPolicies.cs`
  - `src/Saas.Gateway/Routing/GatewayRouteFilter.cs`
  - `src/Saas.Gateway/Routing/GatewayResponseTransforms.cs`
  - `src/Saas.Gateway/TrafficControl/GatewayTraffic.cs`
  - `src/Saas.Gateway/Program.cs`
  - `src/Saas.Gateway/appsettings.json`
  - `README.md`
- **Archivos eliminados:** ninguno.

---

## C. Repositorios inspeccionados

| Repositorio | Rama | SHA | Contratos / Fuentes | Disponibilidad y limitaciones |
|---|---|---|---|---|
| `saas-platform` | `develop` | `0c44fcfe02d859f62335a5e34f33f640602872bf` | `platform-admin.v1.yaml`, `*Endpoints.cs`, `PlatformHostFactory.cs` | Listo; `AdminApi:Enabled` e `InternalGrpc:Enabled` por defecto `false` |
| `saas-identity` | `main` | `263cc4ca8304f98c644c50249be8f49755ebdcc3` | `IDENTITY-SEC-01-JWT-CONTRACT.md`, `AuthEndpoints.cs`, `StaffEndpoints.cs` | Listo; `Platform:Mode` por defecto `Local` |
| `saas-clinical` | `develop` | `68aa66a49b1d5321ff6dc3b96b0331e39fcd7b78` | 40 rutas HTTP, 6 `.proto`, `*Endpoints.cs`, `Program.cs` | Listo; `appsettings.json` omite sección `Agenda` |
| `saas-agenda` | `main` | `6cf2b54cb7dbf66c11a7759ca538161823a15875` | OpenAPI runtime, `*Endpoints.cs`, `DependencyInjection.cs` | Operacional HTTP; Platform y AccessControl usan stubs locales |
| `saas-billing` | `main` | `527d48a71a404ed408d76c491adad85055ea94a3` | OpenAPI runtime, `*Endpoints.cs`, `DependencyInjection.cs` | Operacional HTTP; los 4 adaptadores interservicios son stubs locales |
| `saas-documents` | `main` | `86b283d077244a2cecddd3dbbcc6c8ef3b710a43` | OpenAPI runtime, `DocumentEndpoints.cs`, `DocumentPolicy.cs` | Operacional HTTP; stubs locales y permisos `AUXILIAR` invertidos |
| `saas-business-intelligence` | `develop` | `6f8727c24d3ee9f748b8e1485bd8ac87409235b7` | `Program.cs`, `BI-00-DESIGN.md` | En scaffolding BI-01 (solo `/health/live` y `/health/ready`) |
| `Vital` | `main` | `bfb09b4fa45cb175fee41efe317c775a40042594` | `src/services/*Client.ts`, `.env.example`, `MockStoreContext.tsx` | Llama 4 servicios directos; sin cliente Platform/Clinical ni `VITE_GATEWAY_URL` |

---

## D. Catálogo resultante

> **Nota de rectificación (GATEWAY-02-FIX, H-06):** En el corte original (`60e66e6`), el inventario declaró 104 operaciones HTTP; la clasificación exacta corresponde a **102 operaciones implementadas** (94 públicas incorporadas + 8 métricas/agregados internos excluidos) y **2 operaciones BI planificadas** (`GET /v1/bi/platform/dashboard`, `GET /v1/bi/clinic/dashboard`), además de las sondas `/health*` y rutas OpenAPI/Scalar condicionales. Ver detalle actualizado en `GATEWAY-02-FIX-REPORT.md`.

- **Operaciones HTTP implementadas verificadas en código:** 102 operacionales/BI (+ sondas `/health*` + OpenAPI condicional).
- **Operaciones planificadas (BI-01):** 2.
- **Operaciones públicas incorporadas al Gateway:** **94**
  - Anónimas (`anonymous`): **4** (`identity`: `login`, `platform/login`, `refresh`, `logout`).
  - Autenticadas transversales (`Authenticated`): **2** (`identity`: `me`, `change-password`).
  - Autenticadas globales (`PlatformAdmin` / `SUPER_ADMIN`): **12** (`platform`).
  - Autenticadas de clínica (varios perfiles de rol): **76** (`identity/staff`: 5, `clinical`: 39, `agenda`: 12, `billing`: 16, `documents`: 4).
- **Operaciones internas / métricas / diagnósticos excluidas:**
  - 8 métricas/agregados BI (`/v1/bi/aggregates/*`, `/v1/metrics/*`).
  - Todos los listeners gRPC internos (`8082`, `8092`, `8093`, `8094`).
  - Todos los endpoints `/health*`, `/openapi/v1.json` y `/scalar/*` downstream.
- **Operaciones pendientes:** 2 rutas BI planificadas (`GET /v1/bi/platform/dashboard`, `GET /v1/bi/clinic/dashboard`).
- **Clústeres configurables (`Gateway:Upstreams`):** 6 (`identity`, `platform`, `clinical`, `agenda`, `billing`, `documents`).
- **Discrepancias principales detectadas:** 10 (ver sección I).

---

## E. Cambios implementados

1. **`GatewayPolicies.cs`:** Añade 5 políticas de rol clínico (`ClinicAdmin`, `SpecialistOnly`, `ClinicalStaff`, `ClinicAdminOrAuxiliary`, `ClinicAdminOrSpecialist`), manteniendo `Authenticated`, `PlatformAdmin` y `ClinicAccount`.
2. **`GatewayRouteSpec.cs` y `GatewayRouteCatalog.cs`:** Catálogo canónico único con las 94 rutas verificadas, sus clústeres, políticas y perfiles de tráfico (`Session`, `StandardRead`, `StandardMutation`, `DocumentUpload`, `DocumentDownload`).
3. **`GatewayUpstreamConfigProvider.cs`:** Implementa `IProxyConfigProvider` leyendo `Gateway:Upstreams:<clusterId>`. Valida que el clúster pertenezca al catálogo y que la URL sea un origen HTTP(S) explícito; si no hay upstreams configurados, arranca con 0 rutas (modo base técnica GATEWAY-01).
4. **`GatewayRouteFilter.cs`:** Sustituye el diccionario parcial de GATEWAY-01 por `GatewayRouteCatalog.TryFind`, preserva las sondas `GatewayTests`, aplica límites (`32 KiB` / `1 MiB` / `12 MiB`), timeouts (`normal` / `mutation` / `document`) y rate limiting (`session` / `identity` / `document-upload`) por perfil, y configura `DocumentIdleSeconds` en el clúster `documents`.
5. **`GatewayResponseTransforms.cs`:** Extiende la limpieza de encabezados de respuesta eliminando `Set-Cookie` además de `Access-Control-*`.
6. **`GatewayTraffic.cs` y `appsettings.json`:** Expone `ETag` en CORS, añade política de rate limit `document-upload` (10/min), política de timeout `document` (60s) y parámetros configurables bajo `Traffic`.
7. **`Program.cs`:** Registra `GatewayUpstreamConfigProvider` como `IProxyConfigProvider` junto a YARP.

---

## F. Decisiones arquitectónicas

- **Catálogo único en código + activación selectiva por clúster (`Gateway:Upstreams`):** Evita duplicar 94 definiciones de rutas en `appsettings.json` con riesgo de desincronización y mantiene el modo fail-closed de 0 rutas por defecto. Alternativa descartada: duplicar las 94 rutas manualmente en JSON.
- **Restricción perimetral en `POST /v1/documents` (`SpecialistOnly`) y `GET /v1/catalog/concepts` (`ClinicAccount`):** Alinea el perímetro con la decisión funcional aprobada sin alterar los microservicios ni simular respuestas.
- **No habilitar rutas de BI:** `saas-business-intelligence` solo implementa `/health/live` y `/health/ready` sin autenticación.

---

## G. Pruebas

> **Nota de rectificación (GATEWAY-02-FIX, H-06):** En el corte original (`60e66e6`), el desglose estático correcto de las 68 pruebas nuevas era: `GatewayRouteCatalogTests` **21**, `GatewayCatalogIntegrationTests` **38** y `GatewayDocumentsTests` **9** (total nuevo **68**, total acumulado **127**). Los resultados posteriores a GATEWAY-02-FIX se documentan en `GATEWAY-02-FIX-REPORT.md`.

- **Pruebas anteriores (GATEWAY-01):** 59 (5 unitarias + 54 de integración).
- **Pruebas nuevas (GATEWAY-02 corte `60e66e6`):** 68 (21 unitarias + 47 de integración: 38 en `GatewayCatalogIntegrationTests` y 9 en `GatewayDocumentsTests`).
- **Total final:** **127** (**26** unitarias + **101** de integración).
- **Aprobadas:** 127 | **Fallidas:** 0 | **Omitidas:** 0.
- **Pruebas anteriores modificadas:** 0 (las 59 pruebas de GATEWAY-01 permanecieron intactas).
- **Niveles de evidencia acreditados:**
  - **Nivel A (Unitarias):** `GatewayRouteCatalogTests` (21 casos), `TenantContextTests`, `GatewayTracePropagatorTests`.
  - **Nivel B (Integración HTTP con destinos Kestrel controlados):** `GatewayCatalogIntegrationTests` (34 casos) y `GatewayDocumentsTests` (13 casos, ejecutando Gateway sobre **Kestrel real** en puerto efímero para probar `Content-Length` y `Transfer-Encoding: chunked` de 2 MiB vs > 12 MiB y JSON > 1 MiB).
  - **Nivel C (Compatibilidad de contratos):** Inspección directa de código fuente, endpoints, políticas, headers y límites de los 8 repositorios hermanos.
  - **Nivel D (Servicios reales locales):** No ejecutado en este incremento por requerir múltiples bases PostgreSQL 17, migraciones por tenant, PKI TLS interna y configuración de adaptadores gRPC externos fuera de `saas-gateway`.

---

## H. Evidencias técnicas

- `dotnet restore Saas.Gateway.sln` -> Exit 0.
- `dotnet build Saas.Gateway.sln --configuration Release --no-restore` -> **0 advertencias, 0 errores**.
- `dotnet test Saas.Gateway.sln --configuration Release --no-build --verbosity normal` -> **UnitTests 26/26, IntegrationTests 101/101 (Total 127/127)**.
- `dotnet list Saas.Gateway.sln package --vulnerable --include-transitive` -> **0 paquetes vulnerables** en los 3 proyectos.
- `docker build --file Dockerfile --tag saas-gateway:gateway-02-local .` -> Exit 0.
- **Docker Smoke 1 (sin clave JWT):** contenedor termina con código `139` y log `GATEWAY_JWT_CONFIGURATION_INVALID` (fail-closed).
- **Docker Smoke 2 (RSA 2048 sintética, modo base):** `UID 1654` (no root), `/health/live` `200`, `/health/ready` `200`, `/v1/tenants` `404`.
- **Docker Smoke 3 (RSA 2048 sintética + `Gateway__Upstreams__platform=http://127.0.0.1:19999/`):** `/health/ready` `200`, `/v1/tenants` sin JWT `401` (`WWW-Authenticate: Bearer`), `/v1/patients` `404`.
- **Git:** 8 repositorios hermanos `CLEAN`; `saas-gateway` en `feature/gateway-02-integration`.

---

## I. Discrepancias y riesgos

| Severidad | Propietario | Descripción | Evidencia | Acción recomendada |
|---|---|---|---|---|
| **Alta** | `saas-documents` | Permisos de `AUXILIAR` invertidos: permite carga y bloquea lectura/descarga | `DocumentEndpoints.cs:58,181`; `DownloadStudyDocumentContentUseCase.cs:28` | Corregir autorización en `saas-documents` conforme a decisión funcional |
| **Alta** | `saas-agenda`, `saas-billing`, `saas-documents` | Adaptadores interservicios de Platform/Clinical/AccessControl en stub local | `DependencyInjection.cs` en cada servicio | Sustituir stubs por clientes gRPC reales antes de producción |
| **Media** | `Vital` (Frontend) | 4 URLs directas por servicio; sin `VITE_GATEWAY_URL` ni clientes Platform/Clinical; llama `/v1/metrics/*` directo | `src/services/*Client.ts`, `.env.example` | Migrar a base URL de Gateway y clientes reales |
| **Media** | `saas-business-intelligence` | Servicio en scaffolding BI-01 sin endpoints ni auth | `src/Saas.Bi.Api/Program.cs` | Completar BI-02..BI-05 antes de habilitar en Gateway |
| **Media** | `saas-identity` | `Platform:Mode` por defecto `Local` y `401` con cuerpo vacío | `appsettings.json:81`, `AuthEndpoints.cs:138` | Configurar `Platform__Mode=Grpc` en despliegue |
| **Baja** | `saas-billing` | `GET /v1/catalog/concepts` no bloquea `SUPER_ADMIN` en código | `CatalogEndpoints.cs:20` | Mitigado en Gateway (`ClinicAccount`); reforzar en Billing |
| **Baja** | `saas-clinical` | `appsettings.json` omite sección `Agenda` para `IAgendaReferenceClient`; métrica BI sin desglose por especialista | `appsettings.json`, `GetClinicEncountersMetricHandler.cs` | Completar config y conciliar DTO con BI |
| **Informativa** | `saas-gateway` | Rate limiting en memoria es por instancia y no sobrevive reinicios | `GatewayTraffic.cs` | Documentado; considerar escala en GATEWAY-03 |

---

## J. Pendientes externos

- **Frontend (`Vital`):** `VITE_GATEWAY_URL`, clientes Platform/Clinical, deduplicación de `/v1/auth/refresh`, lectura de `Retry-After` y migración de `/v1/metrics/*` a BI.
- **Identity:** activar `Platform__Mode=Grpc` en entornos integrados.
- **Platform:** activar `AdminApi__Enabled=true` e `InternalGrpc__Enabled=true` en despliegue; actualizar `PLATFORM_ADMIN_HTTP_v1.md`.
- **Clinical:** añadir configuración `Agenda` en `appsettings.json` y conciliar contrato de métrica BI.
- **Agenda / Billing / Documents:** reemplazar adaptadores locales por clientes gRPC reales; corregir permisos `AUXILIAR` en Documents.
- **BI:** implementar BI-02..BI-05.
- **Infraestructura (GATEWAY-03):** reverse proxy externo, `ForwardedHeaders` confiables, orígenes CORS reales, montaje de clave pública RSA, NetworkPolicies y despliegue K3s por digest.

---

## K. Handoff para auditoría independiente

- **Archivos prioritarios de revisión:** `GatewayRouteCatalog.cs`, `GatewayUpstreamConfigProvider.cs`, `GatewayRouteFilter.cs`, `GatewayPolicies.cs`, `GatewayTraffic.cs`, `GatewayDocumentsTests.cs`, `GatewayCatalogIntegrationTests.cs`, `GATEWAY-02-ROUTE-CATALOG.md`.
- **Declaración explícita:**
  - Modificaciones fuera de `saas-gateway`: **No**.
  - Cambios de seguridad respecto a GATEWAY-01: **Ampliación de políticas de rol por ruta y bloqueo de `Set-Cookie` downstream; sin relajación de controles JWT, CORS, headers o fail-closed**.
  - Pruebas anteriores modificadas: **No** (59/59 intactas).
  - Nuevas dependencias NuGet: **No**.
  - Rutas deshabilitadas por incompatibilidad/pendiente: **BI** (`/v1/bi/*` y métricas internas `/v1/metrics/*` excluidas).
  - Servicios en pruebas: **Destinos HTTP simulados controlados sobre Kestrel real** (Niveles A, B y C acreditados; Nivel D y E pendientes).
  - Push, merge, PR, publicación GHCR o despliegue: **No realizados**.
