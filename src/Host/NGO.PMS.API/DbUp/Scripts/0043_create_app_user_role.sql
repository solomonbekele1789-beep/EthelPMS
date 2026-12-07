-- =============================================================
-- 0043: Create a least-privilege application role.
--
-- The application MUST NOT connect as the Supabase 'postgres'
-- superuser because superusers bypass Row-Level Security (RLS),
-- which is the primary multi-tenancy isolation mechanism.
--
-- This migration creates the 'ethelpms_app' role and grants it
-- exactly the permissions it needs: DML on all application
-- schemas, sequence usage, and the ability to set the
-- app.current_organization_id GUC required by RLS policies.
--
-- After running this migration:
--   1. Set the ETHELPMS_DB_PASSWORD secret (user-secrets or env).
--   2. Update the connection string to use 'ethelpms_app'.
--   3. Revoke superuser access from the connection string user.
-- =============================================================

-- ── 1. Create the role (idempotent) ──────────────────────────
DO $$ BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
    CREATE ROLE ethelpms_app WITH LOGIN PASSWORD 'CHANGE_ME_VIA_SECRET';
  END IF;
END $$;

-- ── 2. Allow the role to set the GUC used by RLS policies ────
ALTER ROLE ethelpms_app SET search_path = public;

-- ── 3. Grant USAGE on every application schema ───────────────
GRANT USAGE ON SCHEMA
    identity, platform, projects, planning, reporting, meal,
    participants, procurement, fundacct, assets, training, travel,
    fieldops, tasks, risk, donors, collab, content, reference,
    audit, outbox, dashboards, partnerships, reports, importexport,
    governance, hr, feedback
TO ethelpms_app;

-- ── 4. Grant DML on existing tables in each schema ───────────
DO $$
DECLARE
    _schema text;
BEGIN
    FOREACH _schema IN ARRAY ARRAY[
        'identity','platform','projects','planning','reporting','meal',
        'participants','procurement','fundacct','assets','training','travel',
        'fieldops','tasks','risk','donors','collab','content','reference',
        'audit','outbox','dashboards','partnerships','reports','importexport',
        'governance','hr','feedback'
    ]
    LOOP
        EXECUTE format(
            'GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO ethelpms_app',
            _schema
        );
        EXECUTE format(
            'GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA %I TO ethelpms_app',
            _schema
        );
    END LOOP;
END $$;

-- ── 5. Extend to future tables via ALTER DEFAULT PRIVILEGES ───
-- Run once per schema so tables created by DbUp or EF are covered.
DO $$
DECLARE
    _schema text;
BEGIN
    FOREACH _schema IN ARRAY ARRAY[
        'identity','platform','projects','planning','reporting','meal',
        'participants','procurement','fundacct','assets','training','travel',
        'fieldops','tasks','risk','donors','collab','content','reference',
        'audit','outbox','dashboards','partnerships','reports','importexport',
        'governance','hr','feedback'
    ]
    LOOP
        EXECUTE format(
            'ALTER DEFAULT PRIVILEGES IN SCHEMA %I GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO ethelpms_app',
            _schema
        );
        EXECUTE format(
            'ALTER DEFAULT PRIVILEGES IN SCHEMA %I GRANT USAGE, SELECT ON SEQUENCES TO ethelpms_app',
            _schema
        );
    END LOOP;
END $$;

-- ── 6. Restrict audit schema to INSERT-only ───────────────────
-- The audit log must be append-only even for the app role.
REVOKE UPDATE, DELETE ON ALL TABLES IN SCHEMA audit FROM ethelpms_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA audit
    REVOKE UPDATE, DELETE ON TABLES FROM ethelpms_app;
