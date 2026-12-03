# saas-gateway

API Gateway de SaaS Vital.

## Tecnologias

- .NET 10
- ASP.NET Core
- YARP

## Arquitectura

Arquitectura modular ligera, stateless y multitenant.

## Estado

- GATEWAY-01: base técnica y perímetro seguro (cerrado).
- GATEWAY-02: integración funcional del catálogo público (94 rutas en 6 clústeres: `identity`, `platform`, `clinical`, `agenda`, `billing`, `documents`), perfiles documentales y validación local.

## Documentación clave

- [ADR-001](docs/architecture/ADR-001-GATEWAY.md)
- [GATEWAY-01C Traffic](docs/architecture/GATEWAY-01C-TRAFFIC.md)
- [GATEWAY-02 Integration](docs/architecture/GATEWAY-02-INTEGRATION.md)
- [GATEWAY-02 Route Catalog](docs/contracts/GATEWAY-02-ROUTE-CATALOG.md)
- [GATEWAY-02 Implementation Report](GATEWAY-02-IMPLEMENTATION-REPORT.md)
- [GATEWAY-02 Fix Report](GATEWAY-02-FIX-REPORT.md)

Proyecto académico. Exclusivamente datos sintéticos.
