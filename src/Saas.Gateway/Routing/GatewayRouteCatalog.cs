using Saas.Gateway.Authorization;

namespace Saas.Gateway.Routing;

public static class GatewayRouteCatalog
{
    private static readonly GatewayRouteSpec[] IdentityRoutes =
    [
        new("identity-auth-login", "identity", "POST", "/v1/auth/login", "anonymous", GatewayTrafficProfile.Session),
        new("identity-auth-platform-login", "identity", "POST", "/v1/auth/platform/login", "anonymous", GatewayTrafficProfile.Session),
        new("identity-auth-refresh", "identity", "POST", "/v1/auth/refresh", "anonymous", GatewayTrafficProfile.Session),
        new("identity-auth-logout", "identity", "POST", "/v1/auth/logout", "anonymous", GatewayTrafficProfile.Session),
        new("identity-auth-change-password", "identity", "POST", "/v1/auth/change-password", GatewayPolicies.Authenticated, GatewayTrafficProfile.StandardMutation),
        new("identity-auth-me", "identity", "GET", "/v1/auth/me", GatewayPolicies.Authenticated, GatewayTrafficProfile.StandardRead),
        new("identity-staff-list", "identity", "GET", "/v1/staff", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardRead),
        new("identity-staff-create", "identity", "POST", "/v1/staff", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("identity-staff-role-update", "identity", "PUT", "/v1/staff/{accountId}/role", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("identity-staff-status-update", "identity", "PATCH", "/v1/staff/{accountId}/status", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("identity-staff-links-update", "identity", "PUT", "/v1/staff/{accountId}/links", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] PlatformRoutes =
    [
        new("platform-tenants-create", "platform", "POST", "/v1/tenants", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-tenants-list", "platform", "GET", "/v1/tenants", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-get", "platform", "GET", "/v1/tenants/{tenantId}", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-update", "platform", "PATCH", "/v1/tenants/{tenantId}", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-tenants-quota-update", "platform", "PUT", "/v1/tenants/{tenantId}/quota", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-tenants-suspend", "platform", "POST", "/v1/tenants/{tenantId}/suspend", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-tenants-reactivate", "platform", "POST", "/v1/tenants/{tenantId}/reactivate", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-plans-create", "platform", "POST", "/v1/plans", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-plans-list", "platform", "GET", "/v1/plans", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-plans-get", "platform", "GET", "/v1/plans/{planId}", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-subscription-get", "platform", "GET", "/v1/tenants/{tenantId}/subscription", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-subscription-update", "platform", "PUT", "/v1/tenants/{tenantId}/subscription", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] ClinicalRoutes =
    [
        // Patients (5)
        new("clinical-patients-create", "clinical", "POST", "/v1/patients", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-search", "clinical", "POST", "/v1/patients/search", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-duplicate-check", "clinical", "POST", "/v1/patients/duplicate-check", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-get", "clinical", "GET", "/v1/patients/{patientId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("clinical-patients-update", "clinical", "PUT", "/v1/patients/{patientId}", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),

        // Records & Primary Assignment (4)
        new("clinical-records-get", "clinical", "GET", "/v1/clinical-records/{recordId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("clinical-records-primary-assign", "clinical", "POST", "/v1/clinical-records/{recordId}/primary-assignment", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-primary-reassign", "clinical", "PUT", "/v1/clinical-records/{recordId}/primary-assignment", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-assignment-history", "clinical", "GET", "/v1/clinical-records/{recordId}/assignment-history", GatewayPolicies.ClinicAdminOrSpecialist, GatewayTrafficProfile.StandardRead),

        // Treating Specialists (3)
        new("clinical-records-treating-list", "clinical", "GET", "/v1/clinical-records/{recordId}/treating-specialists", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardRead),
        new("clinical-records-treating-assign", "clinical", "POST", "/v1/clinical-records/{recordId}/treating-specialists", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-treating-end", "clinical", "POST", "/v1/clinical-records/{recordId}/treating-specialists/{assignmentId}/end", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),

        // Clinical History (7)
        new("clinical-history-get", "clinical", "GET", "/v1/clinical-records/{recordId}/history", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-history-blood-type-update", "clinical", "PUT", "/v1/clinical-records/{recordId}/history/blood-type", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-no-known-allergies-update", "clinical", "PUT", "/v1/clinical-records/{recordId}/history/no-known-allergies", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-allergies-create", "clinical", "POST", "/v1/clinical-records/{recordId}/history/allergies", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-medical-entries-create", "clinical", "POST", "/v1/clinical-records/{recordId}/history/medical-entries", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-allergies-correction", "clinical", "POST", "/v1/clinical-records/{recordId}/history/allergies/{allergyId}/corrections", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-medical-entries-correction", "clinical", "POST", "/v1/clinical-records/{recordId}/history/medical-entries/{entryId}/corrections", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),

        // Preparations (6)
        new("clinical-preparations-create", "clinical", "POST", "/v1/clinical-records/{recordId}/preparations", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-list", "clinical", "GET", "/v1/clinical-records/{recordId}/preparations", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-preparations-get", "clinical", "GET", "/v1/preparations/{preparationId}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-preparations-update", "clinical", "PUT", "/v1/preparations/{preparationId}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-review", "clinical", "POST", "/v1/preparations/{preparationId}/review", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-addenda-create", "clinical", "POST", "/v1/preparations/{preparationId}/addenda", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Encounters (4)
        new("clinical-encounters-create", "clinical", "POST", "/v1/clinical-records/{recordId}/encounters", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-encounters-list", "clinical", "GET", "/v1/clinical-records/{recordId}/encounters", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-encounters-get", "clinical", "GET", "/v1/encounters/{encounterId}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-encounters-finalize", "clinical", "POST", "/v1/encounters/{encounterId}/finalize", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Clinical Notes (7)
        new("clinical-notes-create", "clinical", "POST", "/v1/encounters/{encounterId}/notes", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-list", "clinical", "GET", "/v1/encounters/{encounterId}/notes", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-open-list", "clinical", "GET", "/v1/clinical-notes/open", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-get", "clinical", "GET", "/v1/clinical-notes/{noteId}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-update", "clinical", "PUT", "/v1/clinical-notes/{noteId}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-close", "clinical", "POST", "/v1/clinical-notes/{noteId}/close", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-addenda-create", "clinical", "POST", "/v1/clinical-notes/{noteId}/addenda", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Indications (2)
        new("clinical-indications-create", "clinical", "POST", "/v1/encounters/{encounterId}/indications", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-indications-list", "clinical", "GET", "/v1/encounters/{encounterId}/indications", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),

        // Timeline (1)
        new("clinical-timeline-get", "clinical", "GET", "/v1/clinical-records/{recordId}/timeline", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead)
    ];

    private static readonly GatewayRouteSpec[] AgendaRoutes =
    [
        new("agenda-appointments-list", "agenda", "GET", "/v1/appointments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-appointments-get", "agenda", "GET", "/v1/appointments/{appointmentId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-appointments-create", "agenda", "POST", "/v1/appointments", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("agenda-appointments-reschedule", "agenda", "PUT", "/v1/appointments/{appointmentId}/reschedule", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("agenda-appointments-status-update", "agenda", "PATCH", "/v1/appointments/{appointmentId}/status", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("agenda-clinic-schedule-get", "agenda", "GET", "/v1/schedules/clinic", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-clinic-schedule-update", "agenda", "PUT", "/v1/schedules/clinic", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-schedule-get", "agenda", "GET", "/v1/schedules/specialists/{specialistId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-specialist-schedule-update", "agenda", "PUT", "/v1/schedules/specialists/{specialistId}", GatewayPolicies.ClinicAdminOrSpecialist, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-exceptions-create", "agenda", "POST", "/v1/schedules/specialists/{specialistId}/exceptions", GatewayPolicies.ClinicAdminOrSpecialist, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-exceptions-delete", "agenda", "DELETE", "/v1/schedules/specialists/{specialistId}/exceptions/{exceptionId}", GatewayPolicies.ClinicAdminOrSpecialist, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-availability-get", "agenda", "GET", "/v1/schedules/specialists/{specialistId}/availability", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead)
    ];

    private static readonly GatewayRouteSpec[] BillingRoutes =
    [
        new("billing-catalog-concepts-list", "billing", "GET", "/v1/catalog/concepts", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-charge-sheets-list", "billing", "GET", "/v1/charge-sheets", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-charge-sheets-get", "billing", "GET", "/v1/charge-sheets/{chargeSheetId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-encounter-charge-sheet-upsert", "billing", "PUT", "/v1/encounters/{encounterId}/charge-sheet", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-charge-sheets-review", "billing", "POST", "/v1/charge-sheets/{chargeSheetId}/review", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-charge-sheets-reopen", "billing", "POST", "/v1/charge-sheets/{chargeSheetId}/reopen", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-payments-list", "billing", "GET", "/v1/payments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-payments-create", "billing", "POST", "/v1/payments", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-list", "billing", "GET", "/v1/cuts", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-cuts-get", "billing", "GET", "/v1/cuts/{cutId}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-cuts-create", "billing", "POST", "/v1/cuts", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-update", "billing", "PUT", "/v1/cuts/{cutId}", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-confirm", "billing", "POST", "/v1/cuts/{cutId}/confirm", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-observe", "billing", "POST", "/v1/cuts/{cutId}/observe", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("billing-adjustments-list", "billing", "GET", "/v1/adjustments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-adjustments-create", "billing", "POST", "/v1/adjustments", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] DocumentsRoutes =
    [
        new("documents-list", "documents", "GET", "/v1/documents", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("documents-get", "documents", "GET", "/v1/documents/{documentId}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        // Perimeter enforces functional decision: AUXILIAR may read metadata/content, not upload.
        new("documents-upload", "documents", "POST", "/v1/documents", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.DocumentUpload),
        new("documents-content-download", "documents", "GET", "/v1/documents/{documentId}/content", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.DocumentDownload)
    ];

    public static IReadOnlyList<GatewayRouteSpec> AllRoutes { get; } =
        [.. IdentityRoutes, .. PlatformRoutes, .. ClinicalRoutes, .. AgendaRoutes, .. BillingRoutes, .. DocumentsRoutes];

    public static IReadOnlySet<string> ApprovedClusters { get; } =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "identity",
            "platform",
            "clinical",
            "agenda",
            "billing",
            "documents"
        };

    private static readonly Dictionary<string, GatewayRouteSpec> ByMethodAndPath =
        AllRoutes.ToDictionary(spec => $"{spec.Method} {spec.Path}", StringComparer.Ordinal);

    private static readonly ILookup<string, GatewayRouteSpec> ByCluster =
        AllRoutes.ToLookup(spec => spec.ClusterId, StringComparer.Ordinal);

    public static bool TryFind(string method, string path, out GatewayRouteSpec? spec) =>
        ByMethodAndPath.TryGetValue($"{method} {path}", out spec);

    public static IEnumerable<GatewayRouteSpec> GetRoutesForCluster(string clusterId) =>
        ByCluster[clusterId];
}
