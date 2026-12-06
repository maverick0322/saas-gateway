# GATEWAY-02 — Catálogo de Rutas y Matriz de Contratos HTTP

## 1. Fuentes inspeccionadas (sólo lectura, actualizadas en GATEWAY-02-FIX)

| Servicio | Rama | SHA inspeccionado | Estado |
|---|---|---|---|
| `saas-identity` | `main` (`origin/main`) | `535407bf4df19d66bd7f6cb02a6e170ea68aec58` (base `263cc4ca`) | 11 HTTP públicas, gRPC 8082; añade `tenant_metadata`, `VerifyFull` Global DB, hardening SMTP/bootstrap |
| `saas-platform` | `develop` | `0c44fcfe02d859f62335a5e34f33f640602872bf` | 12 HTTP públicas, 2 BI internos, gRPC 8092 |
| `saas-clinical` | `develop` | `68aa66a49b1d5321ff6dc3b96b0331e39fcd7b78` | 39 HTTP públicas, 1 BI interno, gRPC 8093 |
| `saas-agenda` | `main` | `6cf2b54cb7dbf66c11a7759ca538161823a15875` | 12 HTTP públicas, 2 BI internos, gRPC 8094 (`Directory:Mode=Grpc` opcional; stubs Platform/Clinical) |
| `saas-billing` | `main` (`origin/main`) | `58277fc8d76122657f50a9db405742ca5263b7c9` (base `527d48a7`) | 16 HTTP públicas, 2 BI internos; `GrpcBillingDirectoryAdapter` (`Directory:Mode=Grpc`) + 3 stubs locales (Platform/AccessControl/Clinical) |
| `saas-documents` | `main` (`origin/main`) | `4d0adb59676adc6b8d69b78ee464e634ba3c5b20` (base `86b283d0`) | 4 HTTP públicas, 1 BI interno; `VerifyFull` + `tenant_metadata`, 2 stubs locales, conserva defecto `AUXILIAR` |
| `saas-business-intelligence` | `develop` (local) | `6f8727c24d3ee9f748b8e1485bd8ac87409235b7` | Scaffolding BI-01 (0 rutas funcionales; `feature/bi-02-security-composition` en desarrollo) |
| `Vital` (Frontend) | `main` | `bfb09b4fa45cb175fee41efe317c775a40042594` (remoto `0fc28a83`) | 4 clientes directos (`VITE_*_API_URL`); remoto añade `saas-prescription` |

---

## 2. Resumen del catálogo público (97 rutas en 7 clústeres)

- **Identity (`identity`):** 11 rutas (4 anónimas `Session`, 2 `Authenticated`, 5 `ClinicAdmin`). Parámetros `{accountId:guid}`.
- **Platform (`platform`):** 13 rutas (`PlatformAdmin`). Parámetros `{tenantId}` y `{planId}` sin `:guid` conforme a `saas-platform`.
- **Clinical (`clinical`):** 39 rutas. Todos los parámetros usan `:guid`.
- **Agenda (`agenda`):** 12 rutas. Todos los parámetros usan `:guid`.
- **Billing (`billing`):** 16 rutas. Todos los parámetros usan `:guid`.
- **Documents (`documents`):** 4 rutas. Todos los parámetros usan `:guid`.
- **Business Intelligence (`bi`):** 2 rutas (`PlatformAdmin` para dashboard global y `ClinicAdmin` para dashboard de clínica).

---

## 3. Matriz de rutas públicas incorporadas

### 3.1 Identity (`identity`)

| RouteId | Método | Plantilla | Política | Perfil | Límite | Timeout | Rate Limit | Evidencia | Estado |
|---|---|---|---|---|---|---|---|---|---|
| `identity-auth-login` | `POST` | `/v1/auth/login` | `anonymous` | `Session` | 32 KiB | 15s | `session` (10/m IP) | `AuthEndpoints.cs:33-57` | Compatible |
| `identity-auth-platform-login` | `POST` | `/v1/auth/platform/login` | `anonymous` | `Session` | 32 KiB | 15s | `session` (10/m IP) | `AuthEndpoints.cs:59-81` | Compatible |
| `identity-auth-refresh` | `POST` | `/v1/auth/refresh` | `anonymous` | `Session` | 32 KiB | 15s | `session` (10/m IP) | `AuthEndpoints.cs:83-105` | Compatible |
| `identity-auth-logout` | `POST` | `/v1/auth/logout` | `anonymous` | `Session` | 32 KiB | 15s | `session` (10/m IP) | `AuthEndpoints.cs:107-127` | Compatible |
| `identity-auth-change-password` | `POST` | `/v1/auth/change-password` | `Authenticated` | `StandardMutation` | 1 MiB | 30s | `identity` (120/m) | `AuthEndpoints.cs:129-157` | Compatible |
| `identity-auth-me` | `GET` | `/v1/auth/me` | `Authenticated` | `StandardRead` | 1 MiB | 15s | `identity` (120/m) | `AuthEndpoints.cs:159-182` | Compatible |
| `identity-staff-list` | `GET` | `/v1/staff` | `ClinicAdmin` | `StandardRead` | 1 MiB | 15s | `identity` (120/m) | `StaffEndpoints.cs:44-66` | Compatible |
| `identity-staff-create` | `POST` | `/v1/staff` | `ClinicAdmin` | `StandardMutation` | 1 MiB | 30s | `identity` (120/m) | `StaffEndpoints.cs:68-107` | Compatible |
| `identity-staff-role-update` | `PUT` | `/v1/staff/{accountId:guid}/role` | `ClinicAdmin` | `StandardMutation` | 1 MiB | 30s | `identity` (120/m) | `StaffEndpoints.cs:109-151` | Compatible |
| `identity-staff-status-update` | `PATCH` | `/v1/staff/{accountId:guid}/status` | `ClinicAdmin` | `StandardMutation` | 1 MiB | 30s | `identity` (120/m) | `StaffEndpoints.cs:153-182` | Compatible |
| `identity-staff-links-update` | `PUT` | `/v1/staff/{accountId:guid}/links` | `ClinicAdmin` | `StandardMutation` | 1 MiB | 30s | `identity` (120/m) | `StaffEndpoints.cs:184-217` | Compatible |

### 3.2 Platform (`platform`, SHA `0c44fcfe`)

Todas requieren `PlatformAdmin` (`SUPER_ADMIN` sin `tenant_id`), `application/json`, límite 1 MiB, rate limit `identity` (120/m). Mutaciones preservan `X-Expected-Tenant-Version`, `X-Tenant-Version` y `Location`.

| RouteId | Método | Plantilla | Perfil / Timeout | Evidencia | Estado |
|---|---|---|---|---|---|
| `platform-tenants-create` | `POST` | `/v1/tenants` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs:33` | Compatible |
| `platform-tenants-list` | `GET` | `/v1/tenants` | `StandardRead` (15s) | `TenantAdminEndpoints.cs:34` | Compatible |
| `platform-tenants-get` | `GET` | `/v1/tenants/{tenantId}` | `StandardRead` (15s) | `TenantAdminEndpoints.cs:35` | Compatible |
| `platform-tenants-update` | `PATCH` | `/v1/tenants/{tenantId}` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs:36` | Compatible |
| `platform-tenants-quota-update` | `PUT` | `/v1/tenants/{tenantId}/quota` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs:37` | Compatible |
| `platform-tenants-suspend` | `POST` | `/v1/tenants/{tenantId}/suspend` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs:38` | Compatible |
| `platform-tenants-reactivate` | `POST` | `/v1/tenants/{tenantId}/reactivate` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs:39` | Compatible |
| `platform-plans-create` | `POST` | `/v1/plans` | `StandardMutation` (30s) | `PlanAdminEndpoints.cs:16` | Compatible |
| `platform-plans-list` | `GET` | `/v1/plans` | `StandardRead` (15s) | `PlanAdminEndpoints.cs:17` | Compatible |
| `platform-plans-get` | `GET` | `/v1/plans/{planId}` | `StandardRead` (15s) | `PlanAdminEndpoints.cs:18` | Compatible |
| `platform-tenants-subscription-get` | `GET` | `/v1/tenants/{tenantId}/subscription` | `StandardRead` (15s) | `TenantSubscriptionEndpoints.cs:14` | Compatible |
| `platform-tenants-subscription-update` | `PUT` | `/v1/tenants/{tenantId}/subscription` | `StandardMutation` (30s) | `TenantSubscriptionEndpoints.cs:15` | Compatible |
| `platform-tenants-billing-applicability-update` | `PUT` | `/v1/tenants/{tenantId}/billing-applicability` | `StandardMutation` (30s) | `TenantAdminEndpoints.cs` | Compatible |

### 3.3 Clinical (`clinical`, SHA `68aa66a4`)

Todas son `application/json`, límite 1 MiB, rate limit `identity` (120/m), `StandardRead` (15s) o `StandardMutation` (30s). `SUPER_ADMIN` es rechazado (`403`).

| RouteId | Método | Plantilla | Política | Perfil | Evidencia |
|---|---|---|---|---|---|
| `clinical-patients-create` | `POST` | `/v1/patients` | `ClinicAccount` | `StandardMutation` | `PatientEndpoints.cs:20` |
| `clinical-patients-search` | `POST` | `/v1/patients/search` | `ClinicAccount` | `StandardMutation` | `PatientEndpoints.cs:67` |
| `clinical-patients-duplicate-check` | `POST` | `/v1/patients/duplicate-check` | `ClinicAccount` | `StandardMutation` | `PatientEndpoints.cs:109` |
| `clinical-patients-get` | `GET` | `/v1/patients/{patientId:guid}` | `ClinicAccount` | `StandardRead` | `PatientEndpoints.cs:156` |
| `clinical-patients-update` | `PUT` | `/v1/patients/{patientId:guid}` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `PatientEndpoints.cs:187` |
| `clinical-records-get` | `GET` | `/v1/clinical-records/{recordId:guid}` | `ClinicAccount` | `StandardRead` | `ClinicalRecordEndpoints.cs:18` |
| `clinical-records-primary-assign` | `POST` | `/v1/clinical-records/{recordId:guid}/primary-assignment` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `ClinicalRecordEndpoints.cs:52` |
| `clinical-records-primary-reassign` | `PUT` | `/v1/clinical-records/{recordId:guid}/primary-assignment` | `ClinicAdmin` | `StandardMutation` | `ClinicalRecordEndpoints.cs:83` |
| `clinical-records-assignment-history` | `GET` | `/v1/clinical-records/{recordId:guid}/assignment-history` | `ClinicAdminOrSpecialist` | `StandardRead` | `ClinicalRecordEndpoints.cs:116` |
| `clinical-records-treating-list` | `GET` | `/v1/clinical-records/{recordId:guid}/treating-specialists` | `ClinicAdmin` | `StandardRead` | `TreatingSpecialistEndpoints.cs:15` |
| `clinical-records-treating-assign` | `POST` | `/v1/clinical-records/{recordId:guid}/treating-specialists` | `ClinicAdmin` | `StandardMutation` | `TreatingSpecialistEndpoints.cs:37` |
| `clinical-records-treating-end` | `POST` | `/v1/clinical-records/{recordId:guid}/treating-specialists/{assignmentId:guid}/end` | `ClinicAdmin` | `StandardMutation` | `TreatingSpecialistEndpoints.cs:67` |
| `clinical-history-get` | `GET` | `/v1/clinical-records/{recordId:guid}/history` | `ClinicalStaff` | `StandardRead` | `ClinicalHistoryEndpoints.cs:49` |
| `clinical-history-blood-type-update` | `PUT` | `/v1/clinical-records/{recordId:guid}/history/blood-type` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:67` |
| `clinical-history-no-known-allergies-update` | `PUT` | `/v1/clinical-records/{recordId:guid}/history/no-known-allergies` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:95` |
| `clinical-history-allergies-create` | `POST` | `/v1/clinical-records/{recordId:guid}/history/allergies` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:119` |
| `clinical-history-medical-entries-create` | `POST` | `/v1/clinical-records/{recordId:guid}/history/medical-entries` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:152` |
| `clinical-history-allergies-correction` | `POST` | `/v1/clinical-records/{recordId:guid}/history/allergies/{allergyId:guid}/corrections` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:182` |
| `clinical-history-medical-entries-correction` | `POST` | `/v1/clinical-records/{recordId:guid}/history/medical-entries/{entryId:guid}/corrections` | `ClinicalStaff` | `StandardMutation` | `ClinicalHistoryEndpoints.cs:217` |
| `clinical-preparations-create` | `POST` | `/v1/clinical-records/{recordId:guid}/preparations` | `ClinicalStaff` | `StandardMutation` | `PreparationEndpoints.cs:57` |
| `clinical-preparations-list` | `GET` | `/v1/clinical-records/{recordId:guid}/preparations` | `ClinicalStaff` | `StandardRead` | `PreparationEndpoints.cs:86` |
| `clinical-preparations-get` | `GET` | `/v1/preparations/{preparationId:guid}` | `ClinicalStaff` | `StandardRead` | `PreparationEndpoints.cs:115` |
| `clinical-preparations-update` | `PUT` | `/v1/preparations/{preparationId:guid}` | `ClinicalStaff` | `StandardMutation` | `PreparationEndpoints.cs:133` |
| `clinical-preparations-review` | `POST` | `/v1/preparations/{preparationId:guid}/review` | `SpecialistOnly` | `StandardMutation` | `PreparationEndpoints.cs:160` |
| `clinical-preparations-addenda-create` | `POST` | `/v1/preparations/{preparationId:guid}/addenda` | `SpecialistOnly` | `StandardMutation` | `PreparationEndpoints.cs:186` |
| `clinical-encounters-create` | `POST` | `/v1/clinical-records/{recordId:guid}/encounters` | `SpecialistOnly` | `StandardMutation` | `EncounterEndpoints.cs:23` |
| `clinical-encounters-list` | `GET` | `/v1/clinical-records/{recordId:guid}/encounters` | `SpecialistOnly` | `StandardRead` | `EncounterEndpoints.cs:55` |
| `clinical-encounters-get` | `GET` | `/v1/encounters/{encounterId:guid}` | `SpecialistOnly` | `StandardRead` | `EncounterEndpoints.cs:84` |
| `clinical-encounters-finalize` | `POST` | `/v1/encounters/{encounterId:guid}/finalize` | `SpecialistOnly` | `StandardMutation` | `EncounterEndpoints.cs:102` |
| `clinical-notes-create` | `POST` | `/v1/encounters/{encounterId:guid}/notes` | `SpecialistOnly` | `StandardMutation` | `ClinicalNoteEndpoints.cs:34` |
| `clinical-notes-list` | `GET` | `/v1/encounters/{encounterId:guid}/notes` | `SpecialistOnly` | `StandardRead` | `ClinicalNoteEndpoints.cs:65` |
| `clinical-notes-open-list` | `GET` | `/v1/clinical-notes/open` | `SpecialistOnly` | `StandardRead` | `ClinicalNoteEndpoints.cs:87` |
| `clinical-notes-get` | `GET` | `/v1/clinical-notes/{noteId:guid}` | `SpecialistOnly` | `StandardRead` | `ClinicalNoteEndpoints.cs:109` |
| `clinical-notes-update` | `PUT` | `/v1/clinical-notes/{noteId:guid}` | `SpecialistOnly` | `StandardMutation` | `ClinicalNoteEndpoints.cs:127` |
| `clinical-notes-close` | `POST` | `/v1/clinical-notes/{noteId:guid}/close` | `SpecialistOnly` | `StandardMutation` | `ClinicalNoteEndpoints.cs:156` |
| `clinical-notes-addenda-create` | `POST` | `/v1/clinical-notes/{noteId:guid}/addenda` | `SpecialistOnly` | `StandardMutation` | `ClinicalNoteEndpoints.cs:181` |
| `clinical-indications-create` | `POST` | `/v1/encounters/{encounterId:guid}/indications` | `SpecialistOnly` | `StandardMutation` | `IndicationEndpoints.cs:20` |
| `clinical-indications-list` | `GET` | `/v1/encounters/{encounterId:guid}/indications` | `SpecialistOnly` | `StandardRead` | `IndicationEndpoints.cs:49` |
| `clinical-timeline-get` | `GET` | `/v1/clinical-records/{recordId:guid}/timeline` | `SpecialistOnly` | `StandardRead` | `TimelineEndpoints.cs:11` |

### 3.4 Agenda (`agenda`, SHA `6cf2b54c`)

| RouteId | Método | Plantilla | Política | Perfil | Evidencia |
|---|---|---|---|---|---|
| `agenda-appointments-list` | `GET` | `/v1/appointments` | `ClinicAccount` | `StandardRead` | `AppointmentEndpoints.cs:31` |
| `agenda-appointments-get` | `GET` | `/v1/appointments/{appointmentId:guid}` | `ClinicAccount` | `StandardRead` | `AppointmentEndpoints.cs:70` |
| `agenda-appointments-create` | `POST` | `/v1/appointments` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `AppointmentEndpoints.cs:96` |
| `agenda-appointments-reschedule` | `PUT` | `/v1/appointments/{appointmentId:guid}/reschedule` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `AppointmentEndpoints.cs:133` |
| `agenda-appointments-status-update` | `PATCH` | `/v1/appointments/{appointmentId:guid}/status` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `AppointmentEndpoints.cs:170` |
| `agenda-clinic-schedule-get` | `GET` | `/v1/schedules/clinic` | `ClinicAccount` | `StandardRead` | `ScheduleEndpoints.cs:29` |
| `agenda-clinic-schedule-update` | `PUT` | `/v1/schedules/clinic` | `ClinicAdmin` | `StandardMutation` | `ScheduleEndpoints.cs:53` |
| `agenda-specialist-schedule-get` | `GET` | `/v1/schedules/specialists/{specialistId:guid}` | `ClinicAccount` | `StandardRead` | `ScheduleEndpoints.cs:83` |
| `agenda-specialist-schedule-update` | `PUT` | `/v1/schedules/specialists/{specialistId:guid}` | `ClinicAdminOrSpecialist` | `StandardMutation` | `ScheduleEndpoints.cs:109` |
| `agenda-specialist-exceptions-create` | `POST` | `/v1/schedules/specialists/{specialistId:guid}/exceptions` | `ClinicAdminOrSpecialist` | `StandardMutation` | `ScheduleEndpoints.cs:144` |
| `agenda-specialist-exceptions-delete` | `DELETE` | `/v1/schedules/specialists/{specialistId:guid}/exceptions/{exceptionId:guid}` | `ClinicAdminOrSpecialist` | `StandardMutation` | `ScheduleEndpoints.cs:182` |
| `agenda-specialist-availability-get` | `GET` | `/v1/schedules/specialists/{specialistId:guid}/availability` | `ClinicAccount` | `StandardRead` | `ScheduleEndpoints.cs:213` |

### 3.5 Billing (`billing`)

| RouteId | Método | Plantilla | Política | Perfil | Evidencia |
|---|---|---|---|---|---|
| `billing-catalog-concepts-list` | `GET` | `/v1/catalog/concepts` | `ClinicAccount` | `StandardRead` | `CatalogEndpoints.cs:20` |
| `billing-charge-sheets-list` | `GET` | `/v1/charge-sheets` | `ClinicAccount` | `StandardRead` | `ChargeSheetEndpoints.cs:18` |
| `billing-charge-sheets-get` | `GET` | `/v1/charge-sheets/{chargeSheetId:guid}` | `ClinicAccount` | `StandardRead` | `ChargeSheetEndpoints.cs:52` |
| `billing-encounter-charge-sheet-upsert` | `PUT` | `/v1/encounters/{encounterId:guid}/charge-sheet` | `ClinicAccount` | `StandardMutation` | `ChargeSheetEndpoints.cs:76` |
| `billing-charge-sheets-review` | `POST` | `/v1/charge-sheets/{chargeSheetId:guid}/review` | `ClinicAccount` | `StandardMutation` | `ChargeSheetEndpoints.cs:108` |
| `billing-charge-sheets-reopen` | `POST` | `/v1/charge-sheets/{chargeSheetId:guid}/reopen` | `ClinicAccount` | `StandardMutation` | `ChargeSheetEndpoints.cs:134` |
| `billing-payments-list` | `GET` | `/v1/payments` | `ClinicAccount` | `StandardRead` | `PaymentEndpoints.cs:15` |
| `billing-payments-create` | `POST` | `/v1/payments` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `PaymentEndpoints.cs:53` |
| `billing-cuts-list` | `GET` | `/v1/cuts` | `ClinicAccount` | `StandardRead` | `CutEndpoints.cs:15` |
| `billing-cuts-get` | `GET` | `/v1/cuts/{cutId:guid}` | `ClinicAccount` | `StandardRead` | `CutEndpoints.cs:49` |
| `billing-cuts-create` | `POST` | `/v1/cuts` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `CutEndpoints.cs:73` |
| `billing-cuts-update` | `PUT` | `/v1/cuts/{cutId:guid}` | `ClinicAdminOrAuxiliary` | `StandardMutation` | `CutEndpoints.cs:99` |
| `billing-cuts-confirm` | `POST` | `/v1/cuts/{cutId:guid}/confirm` | `SpecialistOnly` | `StandardMutation` | `CutEndpoints.cs:126` |
| `billing-cuts-observe` | `POST` | `/v1/cuts/{cutId:guid}/observe` | `SpecialistOnly` | `StandardMutation` | `CutEndpoints.cs:152` |
| `billing-adjustments-list` | `GET` | `/v1/adjustments` | `ClinicAccount` | `StandardRead` | `AdjustmentEndpoints.cs:15` |
| `billing-adjustments-create` | `POST` | `/v1/adjustments` | `ClinicAdmin` | `StandardMutation` | `AdjustmentEndpoints.cs:40` |

### 3.6 Documents (`documents`)

| RouteId | Método | Plantilla | Política | Perfil | Límite | Timeout | Rate Limit | Evidencia | Estado |
|---|---|---|---|---|---|---|---|---|---|
| `documents-list` | `GET` | `/v1/documents` | `ClinicalStaff` | `StandardRead` | 1 MiB | 15s | `identity` (120/m) | `DocumentEndpoints.cs:16` | Compatible |
| `documents-get` | `GET` | `/v1/documents/{documentId:guid}` | `ClinicalStaff` | `StandardRead` | 1 MiB | 15s | `identity` (120/m) | `DocumentEndpoints.cs:38` | Parcial (`AUXILIAR` limitado a propios) |
| `documents-upload` | `POST` | `/v1/documents` | `SpecialistOnly` | `DocumentUpload` | 12 MiB | 60s | `document-upload` (10/m) | `DocumentEndpoints.cs:58` | Restringido en perímetro vs código |
| `documents-content-download` | `GET` | `/v1/documents/{documentId:guid}/content` | `ClinicalStaff` | `DocumentDownload` | 1 MiB | 60s | `identity` (120/m) | `DocumentEndpoints.cs:181` | Incompatible en downstream (`AUXILIAR` -> 403 en Documents) |

### 3.7 Business Intelligence (`bi`)

| RouteId | Método | Plantilla | Política | Perfil | Evidencia |
|---|---|---|---|---|---|
| `bi-platform-dashboard` | `GET` | `/v1/bi/platform/dashboard` | `PlatformAdmin` | `StandardRead` | `PlatformDashboardEndpoints.cs` |
| `bi-clinic-dashboard` | `GET` | `/v1/bi/clinic/dashboard` | `ClinicAdmin` | `StandardRead` | `ClinicDashboardEndpoints.cs` |

---

## 4. Operaciones excluidas (8 métricas internas + sondas + OpenAPI + gRPC)

- **Implementadas públicas (97):** listadas en la sección 3.
- **Implementadas internas excluidas (8 métricas/agregados BI + sondas `/health*` + OpenAPI/Scalar + gRPC):**
  - Platform: `GET /v1/bi/aggregates/tenants-by-state`, `GET /v1/bi/aggregates/contracted-capacity`.
  - Clinical: `GET /v1/metrics/clinic/encounters`.
  - Agenda: `GET /v1/metrics/clinic/activity`, `GET /v1/metrics/platform/activity`.
  - Billing: `GET /v1/metrics/clinic/payments`, `GET /v1/metrics/clinic/cuts`.
  - Documents: `GET /v1/metrics/platform/consumption`.
  - gRPC internos: Platform `8092`, Identity `8082`, Clinical `8093`, Agenda `8094`.

## Extensión GATEWAY-03

El catálogo suma 105 rutas con ocho clústeres. `Gateway__Upstreams__prescription` activa estas rutas con la política `SpecialistOnly`. Se mantienen las dos rutas de BI y la matriz de Documents que permite lectura al auxiliar vinculado.

| Método | Ruta | Perfil |
| --- | --- | --- |
| GET | /v1/prescriptions | StandardRead |
| GET | /v1/prescriptions/{prescriptionId:guid} | StandardRead |
| GET | /v1/prescriptions/{prescriptionId:guid}/html | StandardRead |
| POST | /v1/prescriptions | StandardMutation |
| PUT | /v1/prescriptions/{prescriptionId:guid} | StandardMutation |
| POST | /v1/prescriptions/{prescriptionId:guid}/issue | StandardMutation |
| POST | /v1/prescriptions/{prescriptionId:guid}/cancel | StandardMutation |
| POST | /v1/prescriptions/{prescriptionId:guid}/cancel-and-duplicate | StandardMutation |
