-- =============================================================
-- 0039: Harden identity.users / roles / offices RLS policies.
--
-- Problems fixed:
--   * 0031 had no WITH CHECK on any identity policy — cross-tenant
--     writes (INSERT/UPDATE) were unrestricted.
--   * user_roles used USING(true) — fixed in 0038 with EXISTS join.
--
-- Strategy (keeps login working without app-code changes):
--   * SELECT remains fail-open when app.current_org_id is unset
--     (required by LoginCommandHandler to look up user by email
--     before the tenant context is known).
--   * WITH CHECK is strict — INSERT/UPDATE are tenant-scoped and
--     will fail if the caller hasn't set app.current_org_id to the
--     correct organization.
--
-- A SECURITY DEFINER function is also created so that future
-- refactoring of LoginCommandHandler can narrow the SELECT policy
-- to strict tenant isolation as well.
-- =============================================================

-- ---- SECURITY DEFINER login helper ----------------------------
-- Allows application code to look up a user by email without
-- needing a fail-open RLS SELECT policy once LoginCommandHandler
-- is updated to call this function instead of a direct EF query.
CREATE OR REPLACE FUNCTION identity.find_user_by_email(p_email text)
RETURNS SETOF identity.users
LANGUAGE sql
SECURITY DEFINER
STABLE
SET search_path = identity, public
AS $$
    SELECT * FROM identity.users WHERE email = lower(trim(p_email)) LIMIT 1;
$$;

REVOKE ALL ON FUNCTION identity.find_user_by_email(text) FROM PUBLIC;
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'ethelpms_admin') THEN
        GRANT EXECUTE ON FUNCTION identity.find_user_by_email(text) TO ethelpms_admin;
    END IF;
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'postgres') THEN
        GRANT EXECUTE ON FUNCTION identity.find_user_by_email(text) TO postgres;
    END IF;
END $$;

-- ---- identity.users -------------------------------------------
-- SELECT: fail-open when org_id unset (login lookup)
-- INSERT/UPDATE: strict — must match current org
DROP POLICY IF EXISTS users_tenant_isolation ON identity.users;
CREATE POLICY users_tenant_isolation ON identity.users
    USING (
        NULLIF(current_setting('app.current_org_id', true), '') IS NULL
        OR organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    )
    WITH CHECK (
        organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    );

-- ---- identity.roles -------------------------------------------
DROP POLICY IF EXISTS roles_tenant_isolation ON identity.roles;
CREATE POLICY roles_tenant_isolation ON identity.roles
    USING (
        NULLIF(current_setting('app.current_org_id', true), '') IS NULL
        OR organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    )
    WITH CHECK (
        organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    );

-- ---- identity.offices -----------------------------------------
DROP POLICY IF EXISTS offices_tenant_isolation ON identity.offices;
CREATE POLICY offices_tenant_isolation ON identity.offices
    USING (
        NULLIF(current_setting('app.current_org_id', true), '') IS NULL
        OR organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    )
    WITH CHECK (
        organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
    );
