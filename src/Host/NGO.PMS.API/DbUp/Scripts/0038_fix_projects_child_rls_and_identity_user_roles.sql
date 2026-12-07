-- =============================================================
-- 0038: Fix USING(true) RLS policies on Projects child tables
--       and identity.user_roles.
--
-- Problems fixed:
--   * project_phases, project_revisions, project_team_members,
--     indicator_targets, project_intervention_areas all used
--     USING(true) — every tenant could read every row.
--   * identity.user_roles used USING(true).
--
-- Approach: replace USING(true) with EXISTS join to the nearest
-- parent that carries organization_id.  No schema changes needed.
-- =============================================================

-- ---- projects.project_phases ------------------------------------
DROP POLICY IF EXISTS project_phases_tenant_isolation ON projects.project_phases;
CREATE POLICY project_phases_tenant_isolation ON projects.project_phases
    USING (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

-- ---- projects.project_revisions ---------------------------------
DROP POLICY IF EXISTS project_revisions_tenant_isolation ON projects.project_revisions;
CREATE POLICY project_revisions_tenant_isolation ON projects.project_revisions
    USING (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

-- ---- projects.project_team_members ------------------------------
DROP POLICY IF EXISTS project_team_members_tenant_isolation ON projects.project_team_members;
CREATE POLICY project_team_members_tenant_isolation ON projects.project_team_members
    USING (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

-- ---- projects.indicator_targets ---------------------------------
-- indicator_targets -> indicators (via indicator_id) -> projects (via project_id)
DROP POLICY IF EXISTS indicator_targets_tenant_isolation ON projects.indicator_targets;
CREATE POLICY indicator_targets_tenant_isolation ON projects.indicator_targets
    USING (
        EXISTS (
            SELECT 1 FROM projects.indicators i
            JOIN projects.projects p ON p.id = i.project_id
            WHERE i.id = indicator_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM projects.indicators i
            JOIN projects.projects p ON p.id = i.project_id
            WHERE i.id = indicator_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

-- ---- projects.project_intervention_areas ------------------------
DROP POLICY IF EXISTS project_intervention_areas_tenant_isolation ON projects.project_intervention_areas;
CREATE POLICY project_intervention_areas_tenant_isolation ON projects.project_intervention_areas
    USING (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM projects.projects p
            WHERE p.id = project_id
              AND p.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

-- ---- identity.user_roles ----------------------------------------
-- user_roles has no organization_id; scope through the user record.
DROP POLICY IF EXISTS user_roles_tenant_isolation ON identity.user_roles;
CREATE POLICY user_roles_tenant_isolation ON identity.user_roles
    USING (
        EXISTS (
            SELECT 1 FROM identity.users u
            WHERE u.id = user_id
              AND (
                  NULLIF(current_setting('app.current_org_id', true), '') IS NULL
                  OR u.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
              )
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM identity.users u
            WHERE u.id = user_id
              AND (
                  NULLIF(current_setting('app.current_org_id', true), '') IS NULL
                  OR u.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
              )
        )
    );

-- Enable + Force RLS on these tables (in case 0036 didn't cover them)
ALTER TABLE projects.project_phases           ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects.project_phases           FORCE  ROW LEVEL SECURITY;
ALTER TABLE projects.project_revisions        ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects.project_revisions        FORCE  ROW LEVEL SECURITY;
ALTER TABLE projects.project_team_members     ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects.project_team_members     FORCE  ROW LEVEL SECURITY;
ALTER TABLE projects.indicator_targets        ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects.indicator_targets        FORCE  ROW LEVEL SECURITY;
ALTER TABLE projects.project_intervention_areas ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects.project_intervention_areas FORCE  ROW LEVEL SECURITY;
ALTER TABLE identity.user_roles               ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity.user_roles               FORCE  ROW LEVEL SECURITY;
