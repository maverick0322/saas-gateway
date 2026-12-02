# Git, CI/CD y publicación — Gateway

## Flujo previsto

- Ramas feature desde develop; PR a develop con checks obligatorios.
- Promoción a main mediante PR; sincronizar main hacia develop según la convención de Platform/Clinical, sin force push.
- Rulesets previstos para develop y main: exigir PR y checks Build and test (.NET 10) y Docker build verification; impedir force push y eliminación. Aplicar después de observar los checks reales y antes de fusionar. Sin aprobación humana obligatoria en este repositorio académico, conforme al flujo de referencia; no conceder bypass general.

## Workflow CI

El workflow CI ejecuta restore, build Release y pruebas en Linux. Después construye la imagen Docker y prueba liveness, readiness, UID no root y rechazo 404 de una ruta no configurada. Usa una clave RSA pública sintética generada durante el job. No recibe material privado de Identity ni necesita secretos adicionales para el smoke test.

Solo un push a main con ambos jobs exitosos exporta la imagen validada a un artefacto temporal (retención de un día). El job de publicación carga esa misma imagen y publica ghcr.io/maverick0322/saas-gateway:<SHA completo>. Registra el digest del registro. No publica latest; una etiqueta SHA por sí sola no impide sobrescrituras. Para GitOps se utilizará el digest verificado. Un reintento tardío tras expirar el artefacto exige volver a construir y validar desde el mismo commit.

Los jobs de PR y develop no tienen packages: write. El job de publicación usa GITHUB_TOKEN con permiso packages: write, sin PAT. Las acciones se fijan por SHA siguiendo el workflow de Clinical consultado para este incremento.

## Límites

Este pipeline no despliega ni configura Kubernetes. No acredita integración real ni ausencia absoluta de vulnerabilidades. Los checks, rulesets y publicación GHCR quedan pendientes de evidencia remota; revisar dependencias con NuGet y las imágenes base como parte de la operación. El smoke test se limita al bootstrap de Gateway con rutas vacías.
