# ADR-001 — Gateway compartido y perímetro multitenant

Estado: aceptado para GATEWAY-01 (decisiones GW-D01 a GW-D12); integración y despliegue pendientes de validación.

## Contexto

Vital es un SaaS académico multitenant para clínicas. Gateway ofrece un punto de entrada HTTP controlado sin apropiarse de la lógica de negocio, las cuentas, los expedientes ni el estado comercial u operativo de una clínica. El plazo y los recursos del equipo requieren una solución pequeña, verificable y mantenible.

## Decisión

- Un único servicio stateless en .NET 10 con YARP 2.3.0 y organización modular ligera. No hay persistencia propia ni Tenant Router desplegado por separado.
- Gateway y reverse proxy de infraestructura tienen responsabilidades diferentes. La tecnología de ingreso y confianza en proxies queda para la validación de infraestructura.
- Identity emite los JWT; Gateway valida RS256, issuer, audience, tiempo, claims y coherencia rol/tenant según IDENTITY-SEC-01. Solo recibe la clave pública RSA. No emite tokens ni gestiona refresh tokens.
- Los SUPER_ADMIN son globales y no tienen tenant_id; las cuentas clínicas requieren tenant_id válido. El tenant del contexto procede del JWT validado, no de cabeceras o parámetros arbitrarios.
- La autorización perimetral no sustituye la autorización por objeto ni la verificación del estado efectivo de clínica y cuenta en los servicios propietarios. Platform conserva su autoridad sobre el estado y la vigencia comercial. Los servicios se comunican directamente cuando necesitan contratos internos.
- Catálogo explícito de método, ruta y política. No se exponen rutas internas ni comodines generales. Se mantiene el contrato HTTP del propietario, incluyendo Bearer, cabeceras de concurrencia y errores del destino. Se eliminan cabeceras de identidad no confiables.
- CORS por orígenes explícitos, rate limiting local por IP o identidad, límites de solicitud y timeouts configurables. No hay reintentos de negocio. Problem Details propios para los fallos del perímetro. Logging sanitizado y propagación exclusiva de traceparent.
- Se evita introducir Redis, mensajería, service mesh u otras dependencias sin una necesidad demostrada.
- GATEWAY-01: base técnica y perímetro con destinos simulados; GATEWAY-02: integración con servicios reales; GATEWAY-03: despliegue K3s/GitOps.

## Alternativas

Proxy genérico sin autenticación perimetral: menor trabajo inicial, pero no cubre el control explícito de entrada requerido. Gateway con persistencia, orquestación clínica o Tenant Router independiente: añade acoplamiento, infraestructura y responsabilidades ajenas. Se descartan para el alcance actual.

## Consecuencias y evidencia

59 pruebas locales aprobadas tras las correcciones de auditoría. Docker multi-stage con runtime no root, puerto 8080 y smoke test con RSA sintética. El arranque requiere una clave pública válida; por defecto no se habilitan rutas de negocio. Los límites locales no son cuotas distribuidas. La disponibilidad de health checks no acredita disponibilidad de todos los destinos. JWT stateless no implica revocación inmediata de access tokens.

## Condiciones pendientes

- GATEWAY-02: conciliación y prueba de contratos reales, catálogo completo sin colisiones, aislamiento/autorización en servicios propietarios, estado de clínicas y sesiones, PDF y solicitudes chunked.
- GATEWAY-03: TLS, confianza en proxies, montaje de clave pública, configuración de red y recursos, publicación de imagen por digest mediante GitOps y pruebas operativas.
- No se considera acreditado un despliegue real ni cumplimiento comercial de seguridad por las pruebas locales.
