using Saas.Gateway.Tenancy;

namespace Saas.Gateway.IntegrationTests;

public sealed record ContractExpectation(
    string Method,
    string Template,
    string Cluster,
    bool IsAnonymous,
    string[] AllowedRoles,
    string? SampleQuery = null,
    string? SampleBody = null)
{
    public string MaterializePath(Guid id) => Template
        .Replace("{accountId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{tenantId}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{planId}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{patientId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{recordId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{assignmentId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{allergyId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{entryId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{preparationId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{encounterId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{noteId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{appointmentId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{specialistId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{exceptionId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{closureId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{chargeSheetId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{cutId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{prescriptionId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{documentId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{roomId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{reservationId:guid}", id.ToString("D"), StringComparison.Ordinal)
        .Replace("{medicationId:guid}", id.ToString("D"), StringComparison.Ordinal);
}

public static class GatewayContractExpectations
{
    private static readonly string[] AllRoles =
        [TenantContext.SuperAdmin, TenantContext.ClinicAdmin, TenantContext.Specialist, TenantContext.Auxiliary];
    private static readonly string[] ClinicRoles =
        [TenantContext.ClinicAdmin, TenantContext.Specialist, TenantContext.Auxiliary];
    private static readonly string[] SuperAdminOnly = [TenantContext.SuperAdmin];
    private static readonly string[] ClinicAdminOnly = [TenantContext.ClinicAdmin];
    private static readonly string[] SpecialistOnly = [TenantContext.Specialist];
    private static readonly string[] AuxiliaryOnly = [TenantContext.Auxiliary];
    private static readonly string[] ClinicalStaff = [TenantContext.Specialist, TenantContext.Auxiliary];
    private static readonly string[] AdminOrAux = [TenantContext.ClinicAdmin, TenantContext.Auxiliary];
    private static readonly string[] AdminOrSpec = [TenantContext.ClinicAdmin, TenantContext.Specialist];

    public static IReadOnlyList<ContractExpectation> All { get; } =
    [
        // Identity (11)
        new("POST", "/v1/auth/login", "identity", true, AllRoles, null, "{\"clinicSlug\":\"c1\"}"),
        new("POST", "/v1/auth/platform/login", "identity", true, AllRoles, null, "{\"email\":\"a@b.test\"}"),
        new("POST", "/v1/auth/refresh", "identity", true, AllRoles, null, "{\"refreshToken\":\"rt\"}"),
        new("POST", "/v1/auth/logout", "identity", true, AllRoles, null, "{\"refreshToken\":\"rt\"}"),
        new("POST", "/v1/auth/change-password", "identity", false, AllRoles, null, "{\"currentPassword\":\"a\"}"),
        new("GET", "/v1/auth/me", "identity", false, AllRoles),
        new("GET", "/v1/staff", "identity", false, ClinicAdminOnly),
        new("POST", "/v1/staff", "identity", false, ClinicAdminOnly, null, "{\"email\":\"s@b.test\"}"),
        new("PUT", "/v1/staff/{accountId:guid}/role", "identity", false, ClinicAdminOnly, null, "{\"role\":\"AUXILIAR\"}"),
        new("PATCH", "/v1/staff/{accountId:guid}/status", "identity", false, ClinicAdminOnly, null, "{\"active\":true}"),
        new("PUT", "/v1/staff/{accountId:guid}/links", "identity", false, ClinicAdminOnly, null, "{\"specialistIds\":[]}"),

        // Platform (12)
        new("POST", "/v1/tenants", "platform", false, SuperAdminOnly, null, "{\"name\":\"Clinica\"}"),
        new("GET", "/v1/tenants", "platform", false, SuperAdminOnly, "?page=1&pageSize=20"),
        new("GET", "/v1/tenants/{tenantId}", "platform", false, SuperAdminOnly),
        new("PATCH", "/v1/tenants/{tenantId}", "platform", false, SuperAdminOnly, null, "{\"name\":\"Clinica2\"}"),
        new("PUT", "/v1/tenants/{tenantId}/quota", "platform", false, SuperAdminOnly, null, "{\"maxActiveAccounts\":10}"),
        new("POST", "/v1/tenants/{tenantId}/suspend", "platform", false, SuperAdminOnly),
        new("POST", "/v1/tenants/{tenantId}/reactivate", "platform", false, SuperAdminOnly),
        new("DELETE", "/v1/tenants/{tenantId}", "platform", false, SuperAdminOnly),
        new("GET", "/v1/audit", "platform", false, SuperAdminOnly),
        new("POST", "/v1/plans", "platform", false, SuperAdminOnly, null, "{\"code\":\"BASIC\"}"),
        new("GET", "/v1/plans", "platform", false, SuperAdminOnly),
        new("GET", "/v1/plans/{planId}", "platform", false, SuperAdminOnly),
        new("GET", "/v1/tenants/{tenantId}/subscription", "platform", false, SuperAdminOnly),
        new("PUT", "/v1/tenants/{tenantId}/subscription", "platform", false, SuperAdminOnly, null, "{\"planId\":\"p1\"}"),
        new("PUT", "/v1/tenants/{tenantId}/billing-applicability", "platform", false, SuperAdminOnly, null, "{\"usesBilling\":true}"),

        // Clinical (41)
        new("GET", "/v1/patients", "clinical", false, ClinicRoles, "?page=1&pageSize=10"),
        new("POST", "/v1/patients", "clinical", false, ClinicRoles, null, "{\"fullName\":\"Paciente\"}"),
        new("POST", "/v1/patients/search", "clinical", false, ClinicRoles, null, "{\"query\":\"Pac\"}"),
        new("POST", "/v1/patients/duplicate-check", "clinical", false, ClinicRoles, null, "{\"curp\":\"X\"}"),
        new("GET", "/v1/patients/{patientId:guid}", "clinical", false, ClinicRoles),
        new("PUT", "/v1/patients/{patientId:guid}", "clinical", false, ClinicRoles, null, "{\"fullName\":\"Pac2\"}"),
        new("GET", "/v1/clinical-records/{recordId:guid}", "clinical", false, ClinicRoles),
        new("POST", "/v1/clinical-records/{recordId:guid}/primary-assignment", "clinical", false, AdminOrAux, null, "{\"specialistId\":\"s\"}"),
        new("PUT", "/v1/clinical-records/{recordId:guid}/primary-assignment", "clinical", false, ClinicAdminOnly, null, "{\"specialistId\":\"s\"}"),
        new("GET", "/v1/clinical-records/{recordId:guid}/assignment-history", "clinical", false, AdminOrSpec),
        new("GET", "/v1/clinical-records/{recordId:guid}/treating-specialists", "clinical", false, ClinicAdminOnly),
        new("POST", "/v1/clinical-records/{recordId:guid}/treating-specialists", "clinical", false, ClinicAdminOnly, null, "{\"specialistId\":\"s\"}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/treating-specialists/{assignmentId:guid}/end", "clinical", false, ClinicAdminOnly, null, "{}"),
        new("GET", "/v1/clinical-records/{recordId:guid}/history", "clinical", false, ClinicalStaff),
        new("PUT", "/v1/clinical-records/{recordId:guid}/history/blood-type", "clinical", false, ClinicalStaff, null, "{\"bloodType\":\"O+\"}"),
        new("PUT", "/v1/clinical-records/{recordId:guid}/history/no-known-allergies", "clinical", false, ClinicalStaff, null, "{\"noKnownAllergies\":true}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/history/allergies", "clinical", false, ClinicalStaff, null, "{\"substance\":\"Penicilina\"}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/history/medical-entries", "clinical", false, ClinicalStaff, null, "{\"description\":\"Hipertension\"}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/history/allergies/{allergyId:guid}/corrections", "clinical", false, ClinicalStaff, null, "{\"reason\":\"typo\"}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/history/medical-entries/{entryId:guid}/corrections", "clinical", false, ClinicalStaff, null, "{\"reason\":\"typo\"}"),
        new("POST", "/v1/clinical-records/{recordId:guid}/preparations", "clinical", false, ClinicalStaff, null, "{\"temperatureC\":36.5}"),
        new("GET", "/v1/clinical-records/{recordId:guid}/preparations", "clinical", false, ClinicalStaff, "?page=1&pageSize=10"),
        new("GET", "/v1/preparations/{preparationId:guid}", "clinical", false, ClinicalStaff),
        new("PUT", "/v1/preparations/{preparationId:guid}", "clinical", false, ClinicalStaff, null, "{\"temperatureC\":36.8}"),
        new("POST", "/v1/preparations/{preparationId:guid}/review", "clinical", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/preparations/{preparationId:guid}/addenda", "clinical", false, SpecialistOnly, null, "{\"note\":\"ok\"}"),
        new("GET", "/v1/encounters/billable", "clinical", false, AdminOrAux, "?page=1&pageSize=50"),
        new("POST", "/v1/clinical-records/{recordId:guid}/encounters", "clinical", false, SpecialistOnly, null, "{\"reason\":\"Control\"}"),
        new("GET", "/v1/clinical-records/{recordId:guid}/encounters", "clinical", false, SpecialistOnly, "?page=1&pageSize=10"),
        new("GET", "/v1/encounters/{encounterId:guid}", "clinical", false, SpecialistOnly),
        new("POST", "/v1/encounters/{encounterId:guid}/finalize", "clinical", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/encounters/{encounterId:guid}/notes", "clinical", false, SpecialistOnly, null, "{\"subjective\":\"S\"}"),
        new("GET", "/v1/encounters/{encounterId:guid}/notes", "clinical", false, SpecialistOnly),
        new("GET", "/v1/clinical-notes/open", "clinical", false, SpecialistOnly, "?page=1&pageSize=10"),
        new("GET", "/v1/clinical-notes/{noteId:guid}", "clinical", false, SpecialistOnly),
        new("PUT", "/v1/clinical-notes/{noteId:guid}", "clinical", false, SpecialistOnly, null, "{\"subjective\":\"S2\"}"),
        new("POST", "/v1/clinical-notes/{noteId:guid}/close", "clinical", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/clinical-notes/{noteId:guid}/addenda", "clinical", false, SpecialistOnly, null, "{\"text\":\"Add\"}"),
        new("POST", "/v1/encounters/{encounterId:guid}/indications", "clinical", false, SpecialistOnly, null, "{\"text\":\"Reposo\"}"),
        new("GET", "/v1/encounters/{encounterId:guid}/indications", "clinical", false, SpecialistOnly),
        new("GET", "/v1/clinical-records/{recordId:guid}/timeline", "clinical", false, SpecialistOnly, "?fromDateGmt6=2026-12-01&page=1"),

        // Agenda (32)
        new("GET", "/v1/appointments", "agenda", false, ClinicRoles, "?fromDateGmt6=2026-12-01"),
        new("GET", "/v1/appointments/{appointmentId:guid}", "agenda", false, ClinicRoles),
        new("POST", "/v1/appointments", "agenda", false, AuxiliaryOnly, null, "{\"durationMinutes\":30}"),
        new("PUT", "/v1/appointments/{appointmentId:guid}/reschedule", "agenda", false, AuxiliaryOnly, null, "{\"durationMinutes\":45}"),
        new("PATCH", "/v1/appointments/{appointmentId:guid}/status", "agenda", false, AuxiliaryOnly, null, "{\"nextStatus\":\"CONFIRMED\"}"),
        new("GET", "/v1/schedules/clinic", "agenda", false, ClinicRoles),
        new("PUT", "/v1/schedules/clinic", "agenda", false, ClinicAdminOnly, null, "{\"slots\":[]}"),
        new("GET", "/v1/schedules/clinic/closures", "agenda", false, ClinicRoles),
        new("POST", "/v1/schedules/clinic/closures", "agenda", false, ClinicAdminOnly, null, "{\"dateGmt6\":\"2026-12-25\",\"reason\":\"Feriado\"}"),
        new("DELETE", "/v1/schedules/clinic/closures/{closureId:guid}", "agenda", false, ClinicAdminOnly),
        new("GET", "/v1/schedules/specialists/{specialistId:guid}", "agenda", false, ClinicRoles),
        new("PUT", "/v1/schedules/specialists/{specialistId:guid}", "agenda", false, SpecialistOnly, null, "{\"useClinicFallback\":true}"),
        new("POST", "/v1/schedules/specialists/{specialistId:guid}/exceptions", "agenda", false, SpecialistOnly, null, "{\"isUnavailable\":true}"),
        new("DELETE", "/v1/schedules/specialists/{specialistId:guid}/exceptions/{exceptionId:guid}", "agenda", false, SpecialistOnly),
        new("GET", "/v1/schedules/specialists/{specialistId:guid}/availability", "agenda", false, ClinicRoles, "?dateGmt6=2026-12-02&durationMinutes=30"),
        new("GET", "/v1/consultation-rooms", "agenda", false, ClinicRoles),
        new("POST", "/v1/consultation-rooms", "agenda", false, ClinicAdminOnly, null, "{\"code\":\"CONS-101\",\"name\":\"Consultorio 1\"}"),
        new("PUT", "/v1/consultation-rooms/{roomId:guid}", "agenda", false, ClinicAdminOnly, null, "{\"code\":\"CONS-101\",\"name\":\"Consultorio 1\"}"),
        new("PATCH", "/v1/consultation-rooms/{roomId:guid}/status", "agenda", false, ClinicAdminOnly, null, "{\"active\":true}"),
        new("GET", "/v1/consultation-room-assignments", "agenda", false, ClinicRoles),
        new("POST", "/v1/consultation-room-assignments", "agenda", false, ClinicAdminOnly, null, "{\"dailyStartTime\":\"07:00\",\"dailyEndTime\":\"14:00\"}"),
        new("DELETE", "/v1/consultation-room-assignments/{assignmentId:guid}", "agenda", false, ClinicAdminOnly),
        new("GET", "/v1/operating-rooms", "agenda", false, ClinicRoles),
        new("POST", "/v1/operating-rooms", "agenda", false, ClinicAdminOnly, null, "{\"code\":\"QUIR-01\",\"name\":\"Quirofano 1\"}"),
        new("PUT", "/v1/operating-rooms/{roomId:guid}", "agenda", false, ClinicAdminOnly, null, "{\"code\":\"QUIR-01\",\"name\":\"Quirofano 1\"}"),
        new("PATCH", "/v1/operating-rooms/{roomId:guid}/status", "agenda", false, ClinicAdminOnly, null, "{\"active\":true}"),
        new("GET", "/v1/operating-room-reservations", "agenda", false, ClinicRoles),
        new("POST", "/v1/operating-room-reservations", "agenda", false, ClinicalStaff, null, "{\"durationMinutes\":90,\"purpose\":\"Cirugia\"}"),
        new("POST", "/v1/operating-room-reservations/{reservationId:guid}/confirm", "agenda", false, ClinicAdminOnly, null, "{}"),
        new("POST", "/v1/operating-room-reservations/{reservationId:guid}/reject", "agenda", false, ClinicAdminOnly, null, "{\"note\":\"Ocupado\"}"),
        new("POST", "/v1/operating-room-reservations/{reservationId:guid}/complete", "agenda", false, ClinicAdminOnly, null, "{}"),
        new("POST", "/v1/operating-room-reservations/{reservationId:guid}/cancel", "agenda", false, ClinicRoles, null, "{}"),

        // Billing (16)
        new("GET", "/v1/catalog/concepts", "billing", false, ClinicRoles),
        new("GET", "/v1/charge-sheets", "billing", false, ClinicRoles, "?status=OPEN"),
        new("GET", "/v1/charge-sheets/{chargeSheetId:guid}", "billing", false, ClinicRoles),
        new("PUT", "/v1/encounters/{encounterId:guid}/charge-sheet", "billing", false, ClinicRoles, null, "{\"items\":[]}"),
        new("POST", "/v1/charge-sheets/{chargeSheetId:guid}/review", "billing", false, ClinicRoles),
        new("POST", "/v1/charge-sheets/{chargeSheetId:guid}/reopen", "billing", false, ClinicRoles),
        new("GET", "/v1/payments", "billing", false, ClinicRoles, "?unassignedOnly=true"),
        new("POST", "/v1/payments", "billing", false, AdminOrAux, null, "{\"amountMxn\":500}"),
        new("GET", "/v1/cuts", "billing", false, ClinicRoles, "?status=PENDING"),
        new("GET", "/v1/cuts/{cutId:guid}", "billing", false, ClinicRoles),
        new("POST", "/v1/cuts", "billing", false, AdminOrAux, null, "{\"paymentIds\":[]}"),
        new("PUT", "/v1/cuts/{cutId:guid}", "billing", false, AdminOrAux, null, "{\"paymentIds\":[]}"),
        new("POST", "/v1/cuts/{cutId:guid}/confirm", "billing", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/cuts/{cutId:guid}/observe", "billing", false, SpecialistOnly, null, "{\"note\":\"Revisar\"}"),
        new("GET", "/v1/adjustments", "billing", false, ClinicRoles, "?targetType=PAYMENT"),
        new("POST", "/v1/adjustments", "billing", false, ClinicAdminOnly, null, "{\"deltaMxn\":-50}"),

        // Documents (4)
        new("GET", "/v1/documents", "documents", false, ClinicalStaff, "?patientId=11111111-1111-1111-1111-111111111111"),
        new("GET", "/v1/documents/{documentId:guid}", "documents", false, ClinicalStaff),
        new("POST", "/v1/documents", "documents", false, SpecialistOnly, null, "{\"synthetic\":\"multipart-or-json\"}"),
        new("GET", "/v1/documents/{documentId:guid}/content", "documents", false, ClinicalStaff),

        // Prescription (11)
        new("GET", "/v1/prescriptions", "prescription", false, SpecialistOnly),
        new("GET", "/v1/prescriptions/{prescriptionId:guid}", "prescription", false, SpecialistOnly),
        new("GET", "/v1/prescriptions/{prescriptionId:guid}/html", "prescription", false, SpecialistOnly),
        new("POST", "/v1/prescriptions", "prescription", false, SpecialistOnly, null, "{}"),
        new("PUT", "/v1/prescriptions/{prescriptionId:guid}", "prescription", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/prescriptions/{prescriptionId:guid}/issue", "prescription", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/prescriptions/{prescriptionId:guid}/cancel", "prescription", false, SpecialistOnly, null, "{}"),
        new("POST", "/v1/prescriptions/{prescriptionId:guid}/cancel-and-duplicate", "prescription", false, SpecialistOnly, null, "{}"),
        new("GET", "/v1/medications", "prescription", false, AllRoles, "?q=para"),
        new("POST", "/v1/medications", "prescription", false, SuperAdminOnly, null, "{\"genericName\":\"Ibuprofeno\"}"),
        new("PATCH", "/v1/medications/{medicationId:guid}/status", "prescription", false, SuperAdminOnly, null, "{\"active\":false}"),

        // Business Intelligence (2)
        new("GET", "/v1/bi/platform/dashboard", "bi", false, SuperAdminOnly, "?fromDateGmt6=2026-11-01&toDateGmt6=2026-11-30"),
        new("GET", "/v1/bi/clinic/dashboard", "bi", false, ClinicAdminOnly, "?fromDateGmt6=2026-11-01&toDateGmt6=2026-11-30")
    ];
}
