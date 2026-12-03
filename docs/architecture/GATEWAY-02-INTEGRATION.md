# GATEWAY-02 — Integración funcional del API Gateway de SaaS Vital

## 1. Objetivo

Integrar funcionalmente `saas-gateway` con los contratos HTTP verificados de los microservicios de SaaS Vital y conciliar su exposición pública frente al frontend (`Vital`), preservando las fronteras de dominio, el modelo fail-closed, la arquitectura modular ligera y los controles de tráfico acreditados en GATEWAY-01.

## 2. Baseline

- Repositorio: `maverick0322/saas-gateway`
- Rama base: `develop` @ `90f04f9b7cbc2f16e949a565c39a3fe05b59b72a`
- Rama de trabajo: `feature/gateway-02-integration`
- Stack: `.NET 10` (`net10.0`, SDK `10.0.100`), `YARP 2.3.0`, contenedor Linux `amd64` no root (`UID 1654`), puerto `8080`.
- Regresión baseline: 59 pruebas aprobadas (5 unitarias, 54 de integración).

## 3. Arquitectura resultante

Gateway permanece como un servicio stateless sin base de datos ni persistencia propia, organizado en módulos cohesivos bajo `src/Saas.Gateway/`:

- `Authentication/`: validación JWT `RS256` (`saas-identity` / `vital-saas`), clave pública PEM `SubjectPublicKeyInfo` >= 2048 bits, rechazo estricto de claves privadas/secretos y validación de JSON crudo (`JwtClaimsValidator`).
- `Tenancy/`: resolución de `TenantContext` (`SUPER_ADMIN` sin `tenant_id`; roles clínicos con `tenant_id` UUID único).
- `Authorization/`: políticas perimetrales `Authenticated`, `PlatformAdmin`, `ClinicAccount`, `ClinicAdmin`, `SpecialistOnly`, `ClinicalStaff`, `ClinicAdminOrAuxiliary`, `ClinicAdminOrSpecialist`.
- `Routing/`:
  - `GatewayRouteSpec` y `GatewayRouteCatalog`: catálogo canónico único de 94 rutas explícitas en 6 clústeres (`identity`, `platform`, `clinical`, `agenda`, `billing`, `documents`), preservando las restricciones `:guid` de los servicios propietarios y manteniendo `{tenantId}`/`{planId}` sin restricción conforme a `saas-platform`.
  - `GatewayUpstreamConfigProvider`: proveedor YARP único en entornos normales (`Production`, `Development`) que lee `Gateway:Upstreams:<clusterId>` y materializa únicamente los clústeres configurados con orígenes HTTP(S) válidos; rechaza explícitamente configuraciones residuales en `ReverseProxy` fuera de `GatewayTests` y conflictos entre ambos proveedores en `GatewayTests`. En ausencia de upstreams arranca en modo base técnica con 0 rutas habilitadas.
  - `GatewayRouteFilter`: valida cada ruta contra el catálogo (o sondas `GatewayTests` en ambiente de pruebas), asigna políticas CORS, rate limiting, timeouts y tamaño máximo de cuerpo por perfil de tráfico (`Session`, `StandardRead`, `StandardMutation`, `DocumentUpload`, `DocumentDownload`), y configura `ActivityTimeout` por clúster.
  - `GatewayResponseTransforms`: elimina encabezados CORS downstream y `Set-Cookie`, normaliza `Location` relativa y deshabilita `StatusCodePages` sobre respuestas proxificadas.
- `TrafficControl/`: CORS explícito, rate limiting local en memoria (`session`, `identity`, `document-upload`) y timeouts (`normal`, `mutation`, `document`).
- `Errors/`, `Observability/`: Problem Details propios sanitizados, propagación exclusiva de `traceparent` W3C y logging estructurado sin secretos ni datos clínicos.

## 4. Responsabilidades

- **Gateway:** terminación perimetral HTTP, validación criptográfica JWT, coherencia de claims, autorización gruesa por rol, filtrado de encabezados no confiables, rate limiting local, límites de payload, timeouts, CORS y enrutamiento explícito por método y plantilla.
- **Microservicios propietarios:** autorización por objeto/expediente/asignación, validación efectiva del estado del tenant (`Platform`) y de la cuenta (`Identity`), reglas de negocio, concurrencia optimista y persistencia.
- **Exclusión de tráfico interno:** los listeners gRPC internos (`Platform:8092`, `Identity:8082`, `Clinical:8093`, `Agenda:8094`), agregados internos de BI (`/v1/bi/aggregates/*`, `/v1/metrics/*`), OpenAPI/Scalar y sondas `/health*` downstream no se exponen públicamente.

## 5. Contratos y catálogo de rutas

Ver matriz completa en [GATEWAY-02-ROUTE-CATALOG.md](../contracts/GATEWAY-02-ROUTE-CATALOG.md).

Resumen por microservicio:

- `identity`: 11 rutas públicas (4 anónimas de sesión, 2 autenticadas, 5 de administración de personal `ClinicAdmin`).
- `platform`: 12 rutas públicas (`PlatformAdmin`).
- `clinical`: 39 rutas públicas clínicas (`GET /v1/metrics/clinic/encounters` excluida del catálogo público).
- `agenda`: 12 rutas públicas operacionales (`GET /v1/metrics/clinic/activity` y `GET /v1/metrics/platform/activity` excluidas).
- `billing`: 16 rutas públicas operacionales (`GET /v1/metrics/clinic/payments` y `GET /v1/metrics/clinic/cuts` excluidas; `GET /v1/catalog/concepts` restringido perimetralmente a `ClinicAccount`).
- `documents`: 4 rutas públicas operacionales (`GET /v1/metrics/platform/consumption` excluida; `POST /v1/documents` restringido a `SpecialistOnly`).
- `bi`: 0 rutas públicas (`saas-business-intelligence` permanece en scaffolding BI-01).

## 6. Configuración por entorno

- Clave pública JWT: `Jwt:PublicKeyPem` o `Jwt:PublicKeyPemPath` (exactamente una).
- Orígenes CORS: `Traffic:AllowedOrigins`.
- Destinos por clúster: `Gateway:Upstreams:<clusterId>` (por ejemplo `Gateway__Upstreams__clinical=http://clinical-api:8080/`).
- Comportamiento fail-closed:
  - Clúster desconocido en `Gateway:Upstreams` -> fallo de arranque.
  - Origen inválido (path no raíz, esquema distinto de HTTP/HTTPS, userinfo/query/fragment) -> fallo de arranque.
  - `DangerousAcceptAnyServerCertificate=true` -> fallo de arranque.
  - Clúster no configurado -> rutas no materializadas (`404`).

## 7. Autenticación, autorización y multitenancy

- Conforme a `docs/IDENTITY-SEC-01-JWT-CONTRACT.md`: `RS256`, `iss=saas-identity`, `aud=vital-saas`, `ClockSkew=30s`, `MapInboundClaims=false`, `RoleClaimType=role`.
- `POST /v1/auth/login`, `POST /v1/auth/platform/login`, `POST /v1/auth/refresh` y `POST /v1/auth/logout` operan sin JWT Bearer (refresh/logout utilizan `refreshToken` en cuerpo JSON; sin cookies).
- `TenantContext` toma `AccountId` (`sub`), `Role` (`role`) y `TenantId` (`tenant_id`) exclusivamente del JWT validado. Se eliminan `X-Tenant-Id`, `X-User-Id`, `X-Role`, `X-Internal-*`, `X-Forwarded-*` y `Forwarded` enviados por clientes.
- `SUPER_ADMIN` carece de `tenant_id` y es rechazado en rutas de clínica (`403`). Las cuentas de clínica requieren `tenant_id` y son rechazadas en `Platform` (`403`).

## 8. Encabezados, límites, timeouts, CORS y rate limiting

- **Encabezados de entrada permitidos:** `Authorization`, `X-Expected-Tenant-Version`, `Accept`, `Accept-Language`, `Content-Type`, `Content-Encoding`, `If-Match`, `If-None-Match`, `If-Modified-Since`, `If-Unmodified-Since`, `Range`, `If-Range`.
- **Encabezados de respuesta:** se preservan `X-Tenant-Version`, `Location` (relativa segura), `Retry-After`, `WWW-Authenticate`, `Content-Disposition`, `Cache-Control`, `X-Content-Type-Options`, `ETag`. Se eliminan `Access-Control-*` upstream y `Set-Cookie`.
- **CORS:** `AllowAnyOrigin` prohibido; `AllowCredentials` deshabilitado; métodos `GET, POST, PUT, PATCH, DELETE`; headers permitidos `Authorization, Content-Type, X-Expected-Tenant-Version, Accept`; headers expuestos `X-Tenant-Version, Location, Retry-After, WWW-Authenticate, Content-Disposition, ETag`. Los encabezados condicionales (`If-Match`, `If-None-Match`, `If-Modified-Since`, `If-Unmodified-Since`, `Range`, `If-Range`) permanecen habilitados en el proxy para clientes HTTP directos, pero no se incluyen en `WithHeaders` de CORS porque ni el frontend actual (`Vital`) ni los endpoints vigentes los utilizan cross-origin; si se adoptan en el frontend, deberán añadirse explícitamente en `GatewayTraffic.cs`.
- **Rate limiting (en memoria por instancia, no compartido entre réplicas):**
  - `session`: 10 req/min por IP de conexión (`Traffic:SessionPerMinute`).
  - `identity`: 120 req/min por `tenant_id + sub` (`Traffic:IdentityPerMinute`).
  - `document-upload`: 10 req/min por `tenant_id + sub` (`Traffic:DocumentUploadPerMinute`).
- **Tamaños máximos de cuerpo:**
  - `Session`: 32 KiB.
  - `StandardRead` / `StandardMutation` / `DocumentDownload`: 1 MiB.
  - `DocumentUpload` (`POST /v1/documents`): 12 MiB (`12582912` bytes, `Traffic:DocumentUploadMaxBytes`), compatible con el límite PDF de 10 MiB (`10485760` bytes) + overhead multipart y el límite de 12 MiB de `saas-documents`.
- **Timeouts:**
  - `normal`: 15 s (`Traffic:NormalSeconds`).
  - `mutation`: 30 s (`Traffic:MutationSeconds`).
  - `document`: 60 s (`Traffic:DocumentSeconds`) + `DocumentIdleSeconds=60` en el clúster `documents`.

## 9. Integración documental y resiliencia

- YARP transmite `multipart/form-data` y respuestas binarias `application/pdf` por streaming sin buffering completo en memoria ni archivos temporales.
- Se verificó en Kestrel real (con `Content-Length` y `Transfer-Encoding: chunked`) que cargas multipart de 2 MiB en `POST /v1/documents` pasan, cargas > 12 MiB se rechazan con `413` y rutas JSON ordinarias mantienen el límite de 1 MiB (`413`).
- Ante discrepancia crítica en `saas-documents` (código permite carga a `AUXILIAR` y bloquea lectura/descarga), Gateway bloquea `POST /v1/documents` para `AUXILIAR` (`403` en perímetro) y permite el paso de `GET /v1/documents*` para `ClinicalStaff`, propagando transparentemente el `403` de `saas-documents` hasta su corrección en el microservicio propietario.
- Sin reintentos de mutaciones; caída de un clúster devuelve `502` aislado sin afectar otros clústeres ni `/health/live` o `/health/ready`.

## 10. Handoff de integración

### Frontend (`Vital`)
- Incorporar `VITE_GATEWAY_URL` (o base URL unificada) en reemplazo de las 4 URLs independientes (`VITE_IDENTITY_API_URL`, `VITE_AGENDA_API_URL`, `VITE_BILLING_API_URL`, `VITE_DOCUMENTS_API_URL`) y construir clientes HTTP para `Platform` y `Clinical` (actualmente simulados en `MockStoreContext`).
- Migrar las consultas directas del navegador a `/v1/metrics/*` (`ClinicBiPage.tsx`, `PlatformBiPage.tsx`) hacia los futuros endpoints de composición de `saas-business-intelligence` cuando estén implementados.
- Agregar mutex/deduplicación de `POST /v1/auth/refresh` ante respuestas `401` concurrentes y lectura del header `Retry-After` en `429`.

### Microservicios y pendientes externos
- **Identity (`main` @ `535407b`, base anterior `263cc4c`):** añade `tenant_metadata` first-binding, `VerifyFull` en Global DB y hardening SMTP/bootstrap sin cambios en endpoints HTTP. `Platform:Mode` por defecto es `Local` (`appsettings.json:81`); requiere `Platform__Mode=Grpc` + TLS + `x-internal-service-key` en integración real. Su `401` devuelve cuerpo vacío en lugar de Problem Details.
- **Platform (`develop` @ `0c44fcfe`):** `AdminApi:Enabled` e `InternalGrpc:Enabled` por defecto en `false`. `PLATFORM_ADMIN_HTTP_v1.md` está desactualizado (PLAT-04A).
- **Clinical (`develop` @ `68aa66a4`):** `appsettings.json` omite la sección `Agenda` para el cliente gRPC `IAgendaReferenceClient`. Contrato de `GET /v1/metrics/clinic/encounters` difiere de `BI-00-DESIGN.md` (sin desglose por especialista).
- **Agenda (`main` @ `6cf2b54c`):** `ITenantAccessStatePort` y `IAgendaAccessControlPort` están cableados exclusivamente a adaptadores locales (`LocalTenantAccessStateAdapter`, `LocalAgendaAccessControlAdapter`). Solo `Directory:Mode=Grpc` es real.
- **Billing (`main` @ `58277fc`, base anterior `527d48a`):** añade `GrpcBillingDirectoryAdapter` (`Directory:Mode=Grpc` + TLS) y `VerifyFull` + `tenant_metadata` sin cambios en endpoints HTTP. Permanecen como stubs locales `LocalTenantBillingAccessAdapter`, `LocalBillingAccessControlAdapter` y `LocalClinicalEncounterGatewayAdapter`. `GET /v1/catalog/concepts` no restringe `SUPER_ADMIN` en Billing (mitigado perimetralmente en Gateway).
- **Documents (`main` @ `4d0adb5`, base anterior `86b283d`):** añade `VerifyFull` + `tenant_metadata` sin cambios en endpoints HTTP; conserva el defecto invertido de `AUXILIAR` en `DownloadStudyDocumentContentUseCase.cs` (permite upload y bloquea download). Ambos puertos interservicios (`Platform`, `AccessControl`) son stubs locales. `Range` no soportado en `/content`.
- **Vital (`main` local `bfb09b4`, remoto `0fc28a8`):** añade integración con `saas-prescription` en remoto (fuera del alcance de Gateway-02).
- **Business Intelligence:** en estado BI-01 (solo `/health/live` y `/health/ready`, sin auth ni endpoints de dashboard). Pendiente BI-02..BI-05.
- **Infraestructura / GATEWAY-03:** definir reverse proxy de ingreso, `ForwardedHeaders` de confianza, orígenes CORS productivos, montaje de clave pública RSA, NetworkPolicies y despliegue K3s por digest.
