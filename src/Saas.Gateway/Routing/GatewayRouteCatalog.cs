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
        new("identity-staff-role-update", "identity", "PUT", "/v1/staff/{accountId:guid}/role", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("identity-staff-status-update", "identity", "PATCH", "/v1/staff/{accountId:guid}/status", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("identity-staff-links-update", "identity", "PUT", "/v1/staff/{accountId:guid}/links", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation)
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
        new("platform-tenants-delete", "platform", "DELETE", "/v1/tenants/{tenantId}", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-plans-create", "platform", "POST", "/v1/plans", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-plans-list", "platform", "GET", "/v1/plans", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-plans-get", "platform", "GET", "/v1/plans/{planId}", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-subscription-get", "platform", "GET", "/v1/tenants/{tenantId}/subscription", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("platform-tenants-subscription-update", "platform", "PUT", "/v1/tenants/{tenantId}/subscription", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-tenants-billing-applicability-update", "platform", "PUT", "/v1/tenants/{tenantId}/billing-applicability", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("platform-audit-list", "platform", "GET", "/v1/audit", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead)
    ];

    private static readonly GatewayRouteSpec[] ClinicalRoutes =
    [
        // Patients (6)
        new("clinical-patients-list", "clinical", "GET", "/v1/patients", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("clinical-patients-create", "clinical", "POST", "/v1/patients", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-search", "clinical", "POST", "/v1/patients/search", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-duplicate-check", "clinical", "POST", "/v1/patients/duplicate-check", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("clinical-patients-get", "clinical", "GET", "/v1/patients/{patientId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("clinical-patients-update", "clinical", "PUT", "/v1/patients/{patientId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),

        // Records & Primary Assignment (4)
        new("clinical-records-get", "clinical", "GET", "/v1/clinical-records/{recordId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("clinical-records-primary-assign", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/primary-assignment", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-primary-reassign", "clinical", "PUT", "/v1/clinical-records/{recordId:guid}/primary-assignment", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-assignment-history", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/assignment-history", GatewayPolicies.ClinicAdminOrSpecialist, GatewayTrafficProfile.StandardRead),

        // Treating Specialists (3)
        new("clinical-records-treating-list", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/treating-specialists", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardRead),
        new("clinical-records-treating-assign", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/treating-specialists", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("clinical-records-treating-end", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/treating-specialists/{assignmentId:guid}/end", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),

        // Clinical History (7)
        new("clinical-history-get", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/history", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-history-blood-type-update", "clinical", "PUT", "/v1/clinical-records/{recordId:guid}/history/blood-type", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-no-known-allergies-update", "clinical", "PUT", "/v1/clinical-records/{recordId:guid}/history/no-known-allergies", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-allergies-create", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/history/allergies", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-medical-entries-create", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/history/medical-entries", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-allergies-correction", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/history/allergies/{allergyId:guid}/corrections", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-history-medical-entries-correction", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/history/medical-entries/{entryId:guid}/corrections", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),

        // Preparations (6)
        new("clinical-preparations-create", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/preparations", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-list", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/preparations", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-preparations-get", "clinical", "GET", "/v1/preparations/{preparationId:guid}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("clinical-preparations-update", "clinical", "PUT", "/v1/preparations/{preparationId:guid}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-review", "clinical", "POST", "/v1/preparations/{preparationId:guid}/review", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-preparations-addenda-create", "clinical", "POST", "/v1/preparations/{preparationId:guid}/addenda", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Encounters (5)
        new("clinical-encounters-billable-list", "clinical", "GET", "/v1/encounters/billable", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardRead),
        new("clinical-encounters-create", "clinical", "POST", "/v1/clinical-records/{recordId:guid}/encounters", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-encounters-list", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/encounters", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-encounters-get", "clinical", "GET", "/v1/encounters/{encounterId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-encounters-finalize", "clinical", "POST", "/v1/encounters/{encounterId:guid}/finalize", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Clinical Notes (7)
        new("clinical-notes-create", "clinical", "POST", "/v1/encounters/{encounterId:guid}/notes", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-list", "clinical", "GET", "/v1/encounters/{encounterId:guid}/notes", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-open-list", "clinical", "GET", "/v1/clinical-notes/open", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-get", "clinical", "GET", "/v1/clinical-notes/{noteId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("clinical-notes-update", "clinical", "PUT", "/v1/clinical-notes/{noteId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-close", "clinical", "POST", "/v1/clinical-notes/{noteId:guid}/close", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-notes-addenda-create", "clinical", "POST", "/v1/clinical-notes/{noteId:guid}/addenda", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),

        // Indications (2)
        new("clinical-indications-create", "clinical", "POST", "/v1/encounters/{encounterId:guid}/indications", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("clinical-indications-list", "clinical", "GET", "/v1/encounters/{encounterId:guid}/indications", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),

        // Timeline (1)
        new("clinical-timeline-get", "clinical", "GET", "/v1/clinical-records/{recordId:guid}/timeline", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead)
    ];

    private static readonly GatewayRouteSpec[] AgendaRoutes =
    [
        new("agenda-appointments-list", "agenda", "GET", "/v1/appointments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-appointments-get", "agenda", "GET", "/v1/appointments/{appointmentId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-appointments-create", "agenda", "POST", "/v1/appointments", GatewayPolicies.AuxiliaryOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-appointments-reschedule", "agenda", "PUT", "/v1/appointments/{appointmentId:guid}/reschedule", GatewayPolicies.AuxiliaryOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-appointments-status-update", "agenda", "PATCH", "/v1/appointments/{appointmentId:guid}/status", GatewayPolicies.AuxiliaryOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-clinic-schedule-get", "agenda", "GET", "/v1/schedules/clinic", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-clinic-schedule-update", "agenda", "PUT", "/v1/schedules/clinic", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-clinic-closures-list", "agenda", "GET", "/v1/schedules/clinic/closures", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-clinic-closures-create", "agenda", "POST", "/v1/schedules/clinic/closures", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-clinic-closures-delete", "agenda", "DELETE", "/v1/schedules/clinic/closures/{closureId:guid}", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-schedule-get", "agenda", "GET", "/v1/schedules/specialists/{specialistId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-specialist-schedule-update", "agenda", "PUT", "/v1/schedules/specialists/{specialistId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-exceptions-create", "agenda", "POST", "/v1/schedules/specialists/{specialistId:guid}/exceptions", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-exceptions-delete", "agenda", "DELETE", "/v1/schedules/specialists/{specialistId:guid}/exceptions/{exceptionId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("agenda-specialist-availability-get", "agenda", "GET", "/v1/schedules/specialists/{specialistId:guid}/availability", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-consultation-rooms-list", "agenda", "GET", "/v1/consultation-rooms", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-consultation-rooms-create", "agenda", "POST", "/v1/consultation-rooms", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-consultation-rooms-update", "agenda", "PUT", "/v1/consultation-rooms/{roomId:guid}", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-consultation-rooms-status-update", "agenda", "PATCH", "/v1/consultation-rooms/{roomId:guid}/status", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-consultation-room-assignments-list", "agenda", "GET", "/v1/consultation-room-assignments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-consultation-room-assignments-create", "agenda", "POST", "/v1/consultation-room-assignments", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-consultation-room-assignments-delete", "agenda", "DELETE", "/v1/consultation-room-assignments/{assignmentId:guid}", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-rooms-list", "agenda", "GET", "/v1/operating-rooms", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-operating-rooms-create", "agenda", "POST", "/v1/operating-rooms", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-rooms-update", "agenda", "PUT", "/v1/operating-rooms/{roomId:guid}", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-rooms-status-update", "agenda", "PATCH", "/v1/operating-rooms/{roomId:guid}/status", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-room-reservations-list", "agenda", "GET", "/v1/operating-room-reservations", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("agenda-operating-room-reservations-create", "agenda", "POST", "/v1/operating-room-reservations", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-room-reservations-confirm", "agenda", "POST", "/v1/operating-room-reservations/{reservationId:guid}/confirm", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-room-reservations-reject", "agenda", "POST", "/v1/operating-room-reservations/{reservationId:guid}/reject", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-room-reservations-complete", "agenda", "POST", "/v1/operating-room-reservations/{reservationId:guid}/complete", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation),
        new("agenda-operating-room-reservations-cancel", "agenda", "POST", "/v1/operating-room-reservations/{reservationId:guid}/cancel", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] BillingRoutes =
    [
        new("billing-catalog-concepts-list", "billing", "GET", "/v1/catalog/concepts", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-charge-sheets-list", "billing", "GET", "/v1/charge-sheets", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-charge-sheets-get", "billing", "GET", "/v1/charge-sheets/{chargeSheetId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-encounter-charge-sheet-upsert", "billing", "PUT", "/v1/encounters/{encounterId:guid}/charge-sheet", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-charge-sheets-review", "billing", "POST", "/v1/charge-sheets/{chargeSheetId:guid}/review", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-charge-sheets-reopen", "billing", "POST", "/v1/charge-sheets/{chargeSheetId:guid}/reopen", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardMutation),
        new("billing-payments-list", "billing", "GET", "/v1/payments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-payments-create", "billing", "POST", "/v1/payments", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-list", "billing", "GET", "/v1/cuts", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-cuts-get", "billing", "GET", "/v1/cuts/{cutId:guid}", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-cuts-create", "billing", "POST", "/v1/cuts", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-update", "billing", "PUT", "/v1/cuts/{cutId:guid}", GatewayPolicies.ClinicAdminOrAuxiliary, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-confirm", "billing", "POST", "/v1/cuts/{cutId:guid}/confirm", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("billing-cuts-observe", "billing", "POST", "/v1/cuts/{cutId:guid}/observe", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("billing-adjustments-list", "billing", "GET", "/v1/adjustments", GatewayPolicies.ClinicAccount, GatewayTrafficProfile.StandardRead),
        new("billing-adjustments-create", "billing", "POST", "/v1/adjustments", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] DocumentsRoutes =
    [
        new("documents-list", "documents", "GET", "/v1/documents", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        new("documents-get", "documents", "GET", "/v1/documents/{documentId:guid}", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.StandardRead),
        // Perimeter enforces functional decision: AUXILIAR may read metadata/content, not upload.
        new("documents-upload", "documents", "POST", "/v1/documents", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.DocumentUpload),
        new("documents-content-download", "documents", "GET", "/v1/documents/{documentId:guid}/content", GatewayPolicies.ClinicalStaff, GatewayTrafficProfile.DocumentDownload)
    ];

    private static readonly GatewayRouteSpec[] PrescriptionRoutes =
    [
        new("prescription-list", "prescription", "GET", "/v1/prescriptions", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("prescription-get", "prescription", "GET", "/v1/prescriptions/{prescriptionId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("prescription-html", "prescription", "GET", "/v1/prescriptions/{prescriptionId:guid}/html", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardRead),
        new("prescription-create", "prescription", "POST", "/v1/prescriptions", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("prescription-update", "prescription", "PUT", "/v1/prescriptions/{prescriptionId:guid}", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("prescription-issue", "prescription", "POST", "/v1/prescriptions/{prescriptionId:guid}/issue", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("prescription-cancel", "prescription", "POST", "/v1/prescriptions/{prescriptionId:guid}/cancel", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("prescription-cancel-and-duplicate", "prescription", "POST", "/v1/prescriptions/{prescriptionId:guid}/cancel-and-duplicate", GatewayPolicies.SpecialistOnly, GatewayTrafficProfile.StandardMutation),
        new("prescription-medications-search", "prescription", "GET", "/v1/medications", GatewayPolicies.Authenticated, GatewayTrafficProfile.StandardRead),
        new("prescription-medications-create", "prescription", "POST", "/v1/medications", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation),
        new("prescription-medications-status-update", "prescription", "PATCH", "/v1/medications/{medicationId:guid}/status", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardMutation)
    ];

    private static readonly GatewayRouteSpec[] BiRoutes =
    [
        new("bi-platform-dashboard", "bi", "GET", "/v1/bi/platform/dashboard", GatewayPolicies.PlatformAdmin, GatewayTrafficProfile.StandardRead),
        new("bi-clinic-dashboard", "bi", "GET", "/v1/bi/clinic/dashboard", GatewayPolicies.ClinicAdmin, GatewayTrafficProfile.StandardRead)
    ];

    public static IReadOnlyList<GatewayRouteSpec> AllRoutes { get; } =
        [.. IdentityRoutes, .. PlatformRoutes, .. ClinicalRoutes, .. AgendaRoutes, .. BillingRoutes, .. DocumentsRoutes, .. PrescriptionRoutes, .. BiRoutes];

    public static IReadOnlySet<string> ApprovedClusters { get; } =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "identity",
            "platform",
            "clinical",
            "agenda",
            "billing",
            "documents",
            "bi",
            "prescription"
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
