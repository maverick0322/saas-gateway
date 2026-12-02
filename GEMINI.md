# GEMINI.md — saas-gateway

## 1. Contexto, autoridad y alcance

Repositorio: `maverick0322/saas-gateway`. Gateway pertenece a SaaS Vital (Plataforma SaaS Gestión Hospitalaria), proyecto académico multitenant de clínicas, de dos desarrolladores y ocho semanas, exclusivamente con datos sintéticos. No es un sistema hospitalario completo ni un producto certificado para expedientes reales.

GATEWAY-INIT ratificó .NET 10 / ASP.NET Core + YARP, arquitectura modular ligera, Gateway stateless, Tenant Router interno, seguridad perimetral y exposición explícita por método y ruta. Los tres incrementos aprobados son GATEWAY-01 (base técnica y perímetro), GATEWAY-02 (integración real), GATEWAY-03 (infraestructura y validación integral).

Este documento establece reglas persistentes; no autoriza por sí solo cambios, incrementos ni publicación. Antes de modificar código, leer este archivo, README, ADR, contratos y especificación del incremento autorizado. Distinguir confirmado, propuesta, inferencia, pendiente y evidencia. No convertir valores candidatos en requisitos. Ante contradicción material, reportarla y detener la parte afectada hasta resolución. Los estados, SHA y resultados deben conservarse en evidencias de seguimiento, no como constantes del código.

## 2. Fronteras y responsabilidades

Gateway es el punto de entrada HTTP controlado para las APIs externas, no un servicio de negocio ni un intermediario obligatorio de todas las llamadas internas.

- Identity es el único propietario de cuentas, credenciales, sesiones, roles organizacionales, emisión JWT y refresh tokens. Las cuentas clínicas son independientes por tenant.
- Platform posee catálogo de clínicas, estado operativo, vigencia comercial, decisión efectiva de acceso del tenant y coordinación de aprovisionamiento.
- Clinical posee pacientes, expedientes, asignaciones, atenciones y reglas de autorización sobre sus recursos.
- Agenda, Billing, Document, Prescription (si se incorpora conforme al alcance ratificado) y BI conservan sus propias responsabilidades y autorización. BI compone agregados propietarios; Gateway no compone indicadores ni datos de negocio.
- No consultar bases de datos de otros servicios, ni montar DSN, claves AES, credenciales PostgreSQL o secretos de aprovisionamiento. No incorporar base propia, EF Core, repositorios de persistencia, Redis, RabbitMQ, service mesh, CQRS distribuido ni Tenant Router independiente.
- Las comunicaciones internas entre servicios utilizan sus contratos directos y no pasan obligatoriamente por Gateway. No exponer gRPC de aprovisionamiento, directorios, reflection ni endpoints internos.
- Gateway no sustituye la autorización interna, el estado vigente de permisos ni el control de acceso por objeto. No compensar adaptadores locales o integraciones incompletas con autorizaciones ficticias en el perímetro.

## 3. Arquitectura interna

Un proyecto principal `src/Saas.Gateway/` y proyectos de pruebas según necesidades reales (`tests/Saas.Gateway.UnitTests/`, `tests/Saas.Gateway.IntegrationTests/`). Organización orientativa por responsabilidades: Authentication, Authorization, Tenancy, Routing, TrafficControl, Observability, Errors, Health, Configuration. Crear solo módulos con contenido necesario; no exigir carpetas vacías ni interfaces por ritual.

`Program.cs` es la raíz de composición; mantenerla legible mediante extensiones cohesionadas si se justifica. Usar YARP para proxy y capacidades nativas de ASP.NET Core para middleware, autenticación, autorización, CORS, rate limiting, configuración y health checks. No reimplementar un reverse proxy. No introducir proyectos Domain, Application o Infrastructure artificialmente ni copiar Clean Architecture o Hexagonal de otros servicios.

Validar configuración antes de atender tráfico; destinos controlados por configuración de despliegue, nunca por parámetros, headers o URLs arbitrarios del cliente. Separar configuración de entorno y reglas de seguridad. Fijar dependencias y versiones compatibles con .NET 10, justificando paquetes adicionales. No introducir dependencias entre código de Gateway y entidades o proyectos internos de servicios hermanos.

## 4. Identidad, autorización y multitenancy

### 4.1. Contrato transversal IDENTITY-SEC-01

- JWT Bearer firmado exclusivamente con RS256; clave pública RSA PEM SubjectPublicKeyInfo de al menos 2048 bits. Identity conserva la clave privada y el secreto HMAC de refresh. Gateway no recibe ninguno de esos secretos ni emite o transforma tokens.
- Issuer `saas-identity`, audience `vital-saas`, `ClockSkew` 30 segundos, `MapInboundClaims=false`, `RoleClaimType=role`. Validar firma, algoritmo, expiración, emisor y audiencia; rechazar HS256, none, firma ausente, clave inválida y fallback inseguro.
- `sub` es UUID de cuenta no vacío. Roles cerrados: `SUPER_ADMIN`, `ADMIN_CLINICA`, `ESPECIALISTA`, `AUXILIAR`. Las cuentas clínicas requieren `tenant_id` UUID no vacío; SUPER_ADMIN exige ausencia de `tenant_id`. Validar claims obligatorios, tipos, unicidad y coherencia conforme al contrato canónico; rechazar ambigüedad o contradicciones.
- Ausencia o invalidez de autenticación: 401 y `WWW-Authenticate: Bearer` en rutas protegidas; identidad válida sin autoridad: 403. Conciliar los Problem Details propios con el contrato vigente sin alterar los del destino.
- Conservar el Bearer original hacia el destino. No reenviar identidades fabricadas ni basar autorización en X-Tenant-Id, X-User-Id, X-Role o equivalentes suministrados por el cliente. No confiar en encabezados internos de autenticación.
- La validación criptográfica local no prueba que la cuenta siga activa, que los permisos no hayan cambiado o que la sesión no haya sido revocada. El contrato reconoce una ventana de aceptación predeterminada de hasta 15 minutos y 30 segundos para tokens stateless. No afirmar revocación inmediata ni añadir introspección universal, Redis o listas negras sin aprobación.
- Distribución de clave pública mediante configuración controlada o archivo montado de solo lectura; no aceptar claves privadas ni algoritmos alternativos. No introducir JWKS automático sin decisión.

### 4.2. Contexto del tenant

Gateway resuelve contexto desde el JWT validado y selecciona el servicio destino; cada servicio resuelve su propia base y autoriza sus recursos. No crear rutas o instancias de Gateway por clínica. En login clínico, Identity interpreta `clinicSlug`; en refresh y logout Identity interpreta el refresh token. En operaciones de SuperAdmin, el tenantId de la ruta representa el recurso administrado, no un tenant de sesión.

Platform es fuente autoritativa de `may_authenticate`: ACTIVA y vigencia comercial válida. Los servicios consumidores comprueban acceso efectivo mediante contratos reales cuando corresponda. Gateway no consulta universalmente Platform, no duplica reglas comerciales ni guarda caché de estado del tenant. Servicios con adaptadores locales no se consideran integrados; no habilitar exposición definitiva hasta acreditar autorización efectiva y controles por recurso.

## 5. Exposición y contratos HTTP

Denegación por defecto: lista explícita de combinaciones método/ruta, sin catch-all público que permita exponer operaciones futuras. Los parámetros de rutas no seleccionan destinos arbitrarios. No agregar prefijos a los contratos existentes por iniciativa propia. Verificar colisiones y equivalencias de rutas (normalización, encoding, métodos, barra final y variantes). Configuración incompleta o insegura debe fallar cerrado.

### 5.1. Identity — superficie candidata ratificada para conciliación

- Sin access token obligatorio: POST `/v1/auth/login`, `/v1/auth/platform/login`, `/v1/auth/refresh`, `/v1/auth/logout`. Esto no elimina las validaciones de credenciales de Identity. No exigir JWT vigente para renovar o cerrar sesión.
- Autenticadas: POST `/v1/auth/change-password`; GET `/v1/auth/me`.
- Contexto clínico: GET y POST `/v1/staff`; PUT `/v1/staff/{accountId}/role`; PATCH `/v1/staff/{accountId}/status`; PUT `/v1/staff/{accountId}/links`. Identity aplica permisos concretos. No atribuir automáticamente permiso administrativo a todos los roles clínicos.
- Preservar el contrato real de refresh/logout y formato de tokens. No imponer cookies, BFF ni mecanismos de almacenamiento del frontend no ratificados.

### 5.2. Platform — operaciones administrativas protegidas

Exigir SUPER_ADMIN sin tenant_id; preservar la validación interna de Platform, incluyendo comprobaciones de vigencia y rol para las mutaciones que el contrato establezca.

| Método | Ruta |
|---|---|
| POST, GET | `/v1/tenants` |
| GET, PATCH | `/v1/tenants/{tenantId}` |
| PUT | `/v1/tenants/{tenantId}/quota` |
| POST | `/v1/tenants/{tenantId}/suspend` |
| POST | `/v1/tenants/{tenantId}/reactivate` |
| POST, GET | `/v1/plans` |
| GET | `/v1/plans/{planId}` |
| GET, PUT | `/v1/tenants/{tenantId}/subscription` |

Los agregados `/v1/bi/aggregates/tenants-by-state` y `/v1/bi/aggregates/contracted-capacity` quedan internos para composición BI salvo decisión expresa posterior. Las rutas de Clinical, Agenda, Billing, Document y BI se conciliarán en GATEWAY-02, por método, patrón, política, destino, límites y estado de habilitación. No inventar rutas faltantes ni convertir familias documentales en comodines.

### 5.3. Transparencia y errores

Preservar método, query, contenido, status, Problem Details y cabeceras contractuales: Authorization, X-Expected-Tenant-Version, X-Tenant-Version, Location, WWW-Authenticate, Retry-After, Content-Type, Content-Disposition, Cache-Control y X-Content-Type-Options según dirección y contrato. Location no debe revelar host interno; conservar su semántica y reescribir únicamente cuando sea necesario y probado. No normalizar errores del destino a un 200 ni perder códigos 409/422 u otros.

Eliminar cabeceras de identidad no confiables y credenciales internas (incluida X-Internal-Service-Key) del tráfico externo. Reconstruir forwarding headers a partir de proxies de confianza explícitos; no confiar en X-Forwarded-For arbitrario. Gestionar traceparent y trazas conforme a W3C sin tratar la correlación como autenticación. No reenviar datos de tracing sensibles.

Los fallos propios del Gateway deben tener códigos estables y respuestas sanitizadas (por ejemplo 401, 403, 404, 413, 429 y errores de transporte 502/503/504 según causa y fase). No confundir un fallo de conectividad con denegación de acceso. Si ya se inició una respuesta binaria, no intentar sustituirla por un JSON de error; gestionar la interrupción de forma segura.

## 6. Control de tráfico y seguridad operativa

- CORS externo con orígenes explícitos; preflight sin JWT. Evitar headers CORS duplicados o contradictorios de upstream. Permitir y exponer headers contractuales necesarios, especialmente X-Expected-Tenant-Version, X-Tenant-Version y Location. No usar orígenes indiscriminados con credenciales. CORS no sustituye autenticación ni protección CSRF si posteriormente se usan cookies.
- Rate limiting local por instancia, sin almacenamiento distribuido. Login por IP confiable, operaciones autenticadas por identidad validada (tenant_id y sub según ámbito). Considerar particiones acotadas y protección de endpoints de sesión. Rechazar con 429 y Retry-After cuando corresponda. Identity mantiene su bloqueo de cuentas. Documentar que los contadores no se comparten ni sobreviven reinicios.
- Limitar cuerpos, cabeceras y cargas por ruta, incluyendo solicitudes sin Content-Length; conciliar límites del proxy de infraestructura, YARP/Kestrel y servicio propietario. Document tiene límite contractual PDF de 10 MB según revisión inicial; verificar unidades exactas y margen multipart antes de fijar valores. No cargar PDFs completos para proxificarlos, ni validar contenido clínico en Gateway. Preservar streaming, cancelación y cabeceras de descarga.
- Aplicar timeouts totales y de inactividad explícitos, coherentes con destinos y dependencias; distinguir cancelación del cliente de timeout. No reintentar automáticamente mutaciones. Un timeout no acredita que no se haya confirmado una escritura.
- Exponer solo rutas autorizadas; mantener health, métricas técnicas, OpenAPI/Scalar de servicios y RPC internos fuera del acceso público ordinario. Herramientas de desarrollo solo bajo configuración explícita y acceso controlado.
- Los números exactos de rate limiting, cuerpos, timeouts, CPU/RAM y réplicas son pendientes de diseño/medición; no presentarlos como aprobados.
- TLS externo, certificados, reverse proxy de infraestructura y confianza interna se coordinan con saas-infra. NGINX, Caddy o Traefik no están seleccionados definitivamente. No desactivar validación de certificados, usar fallback inseguro ni aceptar proxy headers desde cualquier origen. No configurar infraestructura por iniciativa propia.

## 7. Calidad de código y manejo de errores

- KISS, YAGNI, DRY y SOLID donde aporten mantenibilidad. Alta cohesión, bajo acoplamiento, responsabilidades concretas, nombres expresivos, dependencias explícitas. Evitar clases genéricas que acumulen autenticación, rutas, negocio y red; no crear abstracciones sin consumidor o motivo comprobable.
- Complejidad ciclomática orientativa <= 10 por método. Revisar métodos complejos, anidamiento y duplicación; justificar excepciones y reportar mediciones reales o revisión estática. No fragmentar código artificialmente para alcanzar una cifra.
- Aplicar validación de configuración y guard clauses; usar tipos y opciones fuertemente tipadas cuando aporten claridad. Mantener nullable y advertencias bajo control; no ocultar errores con supresiones indiscriminadas.
- Capturar excepciones solo donde exista recuperación, traducción, limpieza o responsabilidad del fallo. Ordenar catch específicos antes del general; no usar capturas vacías, ni comparar mensajes como clasificación principal. Usar `throw;` al relanzar. Traducir fallos inesperados en límites de aplicación con mecanismos nativos apropiados, sin interferir con el flujo de YARP ni sustituir errores válidos del destino.
- Propagar CancellationToken a operaciones asíncronas; distinguir cancelación ordinaria de fallo técnico. Liberar recursos con using/await using/finally cuando corresponda. No crear HttpClient por solicitud ni implementar transporte HTTP manual si YARP cubre la necesidad.
- Fallar cerrado frente a configuración insegura, autenticación inválida, contexto ambiguo o ruta no autorizada. No desactivar controles para pasar pruebas. Si un servicio no está disponible, aislar su fallo y conservar disponibilidad de los demás.

## 8. Observabilidad y confidencialidad

- Usar ILogger<T> y logging estructurado nativo; registrar método, identificador de ruta, destino lógico, estado, duración, código de fallo y trace ID cuando sean seguros. No duplicar el mismo error en múltiples capas.
- LogError para fallos técnicos relevantes de operación; LogCritical para fallos graves de arranque o pérdida de garantías esenciales del proceso. No marcar cancelaciones ordinarias, rechazos esperados o una caída aislada como fatal. Utilizar Warning/Information/Debug proporcionalmente.
- No registrar JWT, refresh tokens, contraseñas, cookies, Authorization, headers internos, payloads, archivos, datos clínicos, parámetros sensibles de búsqueda, claves o excepciones que los contengan. No habilitar logging de cuerpos ni URLs completas con query sensible. Minimizar identificadores personales. Adjuntar excepciones solo si su representación es segura. No imprimir secretos en CI ni reportes.
- Health `/health/live` indica proceso vivo; `/health/ready` indica capacidad propia para recibir tráfico con configuración válida. No hacer fallar readiness global por indisponibilidad de un destino aislado. No afirmar disponibilidad clínica por una sonda de proceso.
- Logs a stdout/stderr compatibles con Kubernetes. Métricas y OpenTelemetry/Grafana/Prometheus opcionales sujetos a necesidad y recursos; no imponer una plataforma adicional en el primer incremento.

## 9. Pruebas y definición de terminado

Conservar xUnit y pruebas previas. Verificar riesgos reales, no cobertura artificial. Pruebas de unidad para políticas y configuración; pruebas HTTP de integración con destinos controlados, usando transporte real cuando corresponda (por ejemplo Kestrel local para upstream YARP). No exigir PostgreSQL para Gateway ni modificar bases del laboratorio en pruebas.

- Rutas exactas y métodos autorizados, rutas desconocidas, variantes normalizadas, rechazo de RPC y endpoints internos, no SSRF ni destinos derivados del cliente.
- JWT válido e inválido: firma alterada, HS256/none, emisor/audiencia erróneos, expiración, claims ausentes/duplicados/contradictorios, rol cerrado, SuperAdmin con tenant y cuenta clínica sin tenant. Comprobar que solicitudes rechazadas no llegan al destino. Probar rutas anónimas sin access token y refresh/logout con token vencido cuando corresponda.
- Propagación de Bearer y cabeceras contractuales, eliminación de cabeceras falsificadas y credenciales internas, forwarding desde proxies no confiables, preservación de status y Problem Details, Location y versiones de tenant.
- CORS permitido y no permitido, preflight, rate limiting y Retry-After, límites de JSON y multipart (incluido chunked), descarga binaria, cancelación y timeout; verificar ausencia de reintentos automáticos de mutaciones y que caída aislada no inutilice otros destinos.
- Integración real GATEWAY-02/03: autenticación de Identity, operaciones Platform, suspensión y vigencia vencida con JWT anterior, acceso cruzado entre dos tenants y autorización por objeto en servicios propietarios. No declarar esos escenarios probados con mocks ni exponer servicios que no cumplan los guardrails.
- Calidad: comprobar cohesión, acoplamiento, complejidad, manejo de fallos, liberación de recursos y logs sanitizados. Registrar comandos, resultado y pruebas no ejecutadas. Diferenciar PASS local, CI, GHCR y despliegue real.

## 10. Git, CI/CD y operación

Flujo adoptado: `feature/*` desde `develop` -> PR a `develop` -> validación -> PR a `main` -> GHCR -> PR declarativo por digest en `saas-infra` -> Argo CD -> K3s.

- Inspeccionar repositorio, ramas y checks reales. No asumir rulesets existentes. Proteger main/develop cuando se autorice y después de acreditar checks reales, siguiendo la convención de Platform: `Build and test (.NET 10)` y `Docker build verification`. No bloquear el bootstrap exigiendo checks inexistentes.
- No hacer push directo a ramas protegidas, force push, reset destructivo, borrado, merge, cambios de permisos o rulesets, publicación o despliegue sin autorización. Tras promoción por merge commit, sincronizar main hacia develop mediante merge commit, no squash, para preservar ascendencia.
- CI: restore, build Release, test, Docker build y smoke técnico; permisos contents: read para validación. Publicar solo desde main, packages: write únicamente en el job correspondiente. Validar la misma imagen que se publica, etiquetar SHA completo, registrar digest y desplegar por digest inmutable; no latest desplegable. No exponer secretos en PR ni artefactos.
- Docker multi-stage .NET 10, usuario no root, puerto no privilegiado (referencia 8080), permisos mínimos; imágenes base oficiales compatibles. No incorporar secretos o PEM privados en capas de imagen.
- saas-infra conserva Ansible, K3s, Argo CD, manifiestos, exposición externa, NetworkPolicy y configuración operativa. Gateway no necesita Kubernetes API ni montar service account token automáticamente. Los servicios propietarios permanecen privados. No modificar repositorios hermanos, recursos del clúster o bases sin autorización específica.

## 11. Protocolo de ejecución y evidencia

Gemini implementa lo expresamente solicitado; ChatGPT realiza análisis y auditoría independiente. El usuario opera Git, PowerShell, infraestructura y promoción según checkpoints. No ejecutar dos agentes modificadores simultáneamente sobre el mismo árbol.

1. Inspeccionar `git status`, rama, HEAD y archivos; respetar trabajo ajeno. Confirmar alcance, contratos, exclusiones y criterios de aceptación del encargo.
2. Implementar un incremento cohesionado, sin dividir artificialmente en microtareas ni anticipar funcionalidades. Detener solo la parte afectada por bloqueo material; no inventar permisos, contratos ni resultados.
3. Ejecutar verificaciones autorizadas y revisar diff, dependencias, seguridad, complejidad, cohesión, errores y logging. No relajar controles para aprobar tests.
4. Entregar reporte con alcance, exclusiones, rama, base y HEAD, archivos modificados, decisiones, contratos y versiones, comandos y resultados reales, evidencias de pruebas y Docker, revisión de calidad, riesgos, bloqueos y comprobaciones omitidas. Indicar explícitamente qué no se publicó ni desplegó.
5. No crear PR, mergear, publicar ni iniciar siguiente incremento sin autorización. Auditorías de solo lectura no deben corregir silenciosamente hallazgos. No afirmar PASS por inspección estática.

## 12. Referencias para conciliación

- GATEWAY-INIT: decisiones ratificadas y tres incrementos. Consultar ADR y especificación del incremento cuando existan.
- Platform: `maverick0322/saas-platform`, `docs/contracts/openapi/platform-admin.v1.yaml`, `docs/contracts/proto/platform_identity/v1/platform_identity.proto` (`TenantAccessService.GetTenantAccessState`), PLAT-07, convenciones `docs/engineering/GIT-CI-CD.md`.
- Identity: `Eugene1805/saas-identity`, `docs/IDENTITY-SEC-01-JWT-CONTRACT.md`, endpoints Auth y Staff, contratos internos vigentes.
- Clinical: `maverick0322/saas-clinical`; conciliar endpoints de CLINICAL-04 y posteriores mediante contrato real, no README histórico.
- Agenda, Billing, Documents: `Eugene1805/saas-agenda`, `Eugene1805/saas-billing`, `Eugene1805/saas-documents`. Verificar adaptadores de integración real antes de habilitar rutas. Las revisiones iniciales identificaron adaptadores locales en estos servicios; no asumir que siguen siendo los mismos sin inspección actualizada.
- Infraestructura: `maverick0322/saas-infra`. Consultar en modo lectura; tecnología del reverse proxy externo pendiente de ratificación.

Verificar revisiones exactas de contratos antes de implementar. No utilizar este resumen como sustituto del contrato canónico ni copiar reglas internas de otros servicios que no pertenecen a Gateway.
