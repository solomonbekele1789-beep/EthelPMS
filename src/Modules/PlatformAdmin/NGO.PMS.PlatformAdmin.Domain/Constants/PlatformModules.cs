namespace NGO.PMS.PlatformAdmin.Domain.Constants;

public sealed record ModuleCatalogItem(
    string Slug,
    string Name,
    string Category,
    string Description,
    bool IsLockedCore = false,
    string[]? RecommendedDependencies = null);

public sealed record WorkspacePreset(
    string Id,
    string Name,
    string Description,
    string[] Modules);

public static class PlatformModules
{
    public static readonly IReadOnlyList<string> CoreLocked =
        ["identity", "settings", "notifications"];

    public static readonly IReadOnlyList<ModuleCatalogItem> Catalog =
    [
        // Core (Always Included)
        new("identity", "Users, Roles & Offices", "Core", "Authentication, RBAC permissions, and office hierarchy.", true),
        new("settings", "Organization Settings", "Core", "Calendar preferences, branding, and workspace configuration.", true),
        new("notifications", "Notifications", "Core", "In-app alerts, approvals, and lifecycle notifications.", true),

        // Program Lifecycle
        new("projects", "Projects & Logframe", "Program Lifecycle", "Projects, outcomes, outputs, indicators, and intervention areas."),
        new("planning", "Workplans & DIP", "Program Lifecycle", "Annual/quarterly/monthly workplans and detailed implementation plans.", false, ["projects"]),
        new("meal", "MEAL & Evaluations", "Program Lifecycle", "Monitoring, evaluation, accountability, learning, and GESI.", false, ["projects"]),
        new("participants", "Beneficiaries & Graduation", "Program Lifecycle", "Individual participant profiles, households, and graduation tracking."),
        new("reporting", "Donor & Narrative Reporting", "Program Lifecycle", "Configurable report templates and multi-level approval workflows.", false, ["projects"]),
        new("field-ops", "Field Operations & Offline", "Program Lifecycle", "Field visit reports and offline-capable data synchronization."),

        // Finance & Supply Chain
        new("fund-accounting", "Fund Accounting & Budgets", "Finance & Supply Chain", "Chart of accounts, budgets, journal entries, and statutory statements."),
        new("cash-bank", "Cash & Bank Management", "Finance & Supply Chain", "Bank accounts, petty cash funds, and bank reconciliations.", false, ["fund-accounting"]),
        new("procurement", "Procurement & Vendors", "Finance & Supply Chain", "Purchase requisitions, RFQs, vendor evaluations, and POs."),
        new("assets", "Assets & Warehouse Inventory", "Finance & Supply Chain", "Fixed assets, depreciation, warehouses, stock batches, and transfers."),
        new("donors", "Donors & Grants", "Finance & Supply Chain", "Donor CRM, grant agreements, conditions, and compliance tracking."),
        new("partnerships", "Sub-Grantees & Partners", "Finance & Supply Chain", "Implementing partner profiles, disbursements, and compliance.", false, ["donors"]),

        // Operations & Collaboration
        new("tasks", "Task Management", "Operations & Collaboration", "Team tasks, milestones, and assignment tracking."),
        new("risk", "Risk Register", "Operations & Collaboration", "Risk matrix, assessments, escalations, and mitigation plans."),
        new("training", "Training & Capacity Building", "Operations & Collaboration", "Training programs, sessions, attendance, and evaluations."),
        new("travel", "Travel & Missions", "Operations & Collaboration", "Mission requests, per-diem calculations, and travel approvals."),
        new("documents", "Documents & Contracts", "Operations & Collaboration", "Document repository, versioning, and contract expiry tracking."),
        new("chat", "Team Chat", "Operations & Collaboration", "Project channels and direct team messaging."),
        new("feedback", "Beneficiary Feedback (CRM)", "Operations & Collaboration", "Complaints, feedback intake, escalation, and resolution."),
        new("knowledge", "Knowledge Management", "Operations & Collaboration", "Best practices, SOPs, and institutional knowledge base."),
        new("governance", "Governance & Board", "Operations & Collaboration", "Board meetings, resolutions, action items, and compliance."),
        new("hr", "HR, Leave & Timesheets", "Operations & Collaboration", "Staff profiles, contracts, leave requests, and timesheets."),
        new("administration", "General Administration", "Operations & Collaboration", "Fleet, facilities, and office administration workflows."),

        // Analytics & Bulk Data
        new("dashboards", "Executive Dashboards", "Analytics & Bulk Data", "Real-time KPI widgets across programs and finance."),
        new("system-reports", "System Reports", "Analytics & Bulk Data", "Scheduled cross-module exports and analytical reports."),
        new("import-export", "Import & Accounting Export", "Analytics & Bulk Data", "Bulk CSV/Excel imports and QuickBooks/Peachtree exports.")
    ];

    public static readonly IReadOnlyList<string> All =
        Catalog.Select(c => c.Slug).ToList();

    // Backward-compatible legacy aliases still present in older seed scripts/routes
    private static readonly HashSet<string> LegacyAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        "results-framework", "graduation", "reports", "knowledgemgmt", "fundacct"
    };

    public static readonly IReadOnlyList<WorkspacePreset> Presets =
    [
        new(
            "program-me",
            "Program & M&E Starter",
            "Ideal for program delivery teams focused on projects, workplans, MEAL, and beneficiaries.",
            ["identity", "settings", "notifications", "projects", "planning", "meal", "participants", "reporting", "tasks", "documents", "dashboards"]),
        new(
            "finance-grants",
            "Finance & Grants Starter",
            "Built for finance and grants officers managing budgets, cash/bank, procurement, and donor compliance.",
            ["identity", "settings", "notifications", "projects", "fund-accounting", "cash-bank", "procurement", "assets", "donors", "partnerships", "reporting", "dashboards"]),
        new(
            "full-suite",
            "Full NGO Suite (Trial Default)",
            "Every EthelPMS module enabled out of the box—toggle off anything your team doesn't need.",
            [.. All])
    ];

    public static readonly IReadOnlyDictionary<string, string[]> TierDefaults =
        new Dictionary<string, string[]>
        {
            ["Free"] = ["identity", "settings", "notifications", "projects", "reporting"],
            ["Pro"] = ["identity", "settings", "notifications", "projects", "planning", "reporting", "meal", "participants", "tasks", "documents", "dashboards"],
            ["Enterprise"] = [.. All]
        };

    public static bool IsValid(string moduleName) =>
        All.Contains(moduleName, StringComparer.OrdinalIgnoreCase) || LegacyAliases.Contains(moduleName);
}
