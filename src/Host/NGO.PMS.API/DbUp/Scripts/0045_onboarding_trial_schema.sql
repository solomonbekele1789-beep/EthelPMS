-- =============================================================
-- 0045: Tenant Onboarding, Activation Keys & 1-Month Trial Governance
-- =============================================================

-- 1. Extend platform.tenants with onboarding metadata & trial governance
ALTER TABLE platform.tenants
    ADD COLUMN IF NOT EXISTS organization_type      varchar(50)  NOT NULL DEFAULT 'LocalNGO',
    ADD COLUMN IF NOT EXISTS country_code           varchar(3)   NOT NULL DEFAULT 'ETH',
    ADD COLUMN IF NOT EXISTS default_currency       varchar(3)   NOT NULL DEFAULT 'ETB',
    ADD COLUMN IF NOT EXISTS calendar_preference    smallint     NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS head_office_name       varchar(150) NOT NULL DEFAULT 'Head Office',
    ADD COLUMN IF NOT EXISTS admin_first_name       varchar(100),
    ADD COLUMN IF NOT EXISTS admin_last_name        varchar(100),
    ADD COLUMN IF NOT EXISTS admin_phone            varchar(30),
    ADD COLUMN IF NOT EXISTS admin_job_title        varchar(100),
    ADD COLUMN IF NOT EXISTS pending_password_hash  text,
    ADD COLUMN IF NOT EXISTS trial_started_at       timestamptz,
    ADD COLUMN IF NOT EXISTS trial_ends_at          timestamptz,
    ADD COLUMN IF NOT EXISTS trial_extended_count   int          NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS trial_lock_mode        varchar(20)  NOT NULL DEFAULT 'ReadOnly',
    ADD COLUMN IF NOT EXISTS trial_warned_7d_at     timestamptz,
    ADD COLUMN IF NOT EXISTS trial_warned_2d_at     timestamptz,
    ADD COLUMN IF NOT EXISTS trial_expired_email_at timestamptz;

-- 2. Single-tenant, one-time, short-lived activation access keys
CREATE TABLE IF NOT EXISTS platform.tenant_activation_keys (
    id                uuid          PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id         uuid          NOT NULL REFERENCES platform.tenants(id) ON DELETE CASCADE,
    key_salt          varchar(64)   NOT NULL,
    key_hash          varchar(128)  NOT NULL,
    issued_to_email   varchar(256)  NOT NULL,
    brevo_message_id  varchar(128),
    expires_at        timestamptz   NOT NULL,
    consumed_at       timestamptz,
    consumed_ip       varchar(45),
    revoked_at        timestamptz,
    failed_attempts   int           NOT NULL DEFAULT 0,
    max_attempts      int           NOT NULL DEFAULT 5,
    created_at        timestamptz   NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_activation_keys_tenant_active
    ON platform.tenant_activation_keys (tenant_id)
    WHERE consumed_at IS NULL AND revoked_at IS NULL;

-- 3. SuperAdmin-controlled Global Onboarding & Trial Policy (singleton row)
CREATE TABLE IF NOT EXISTS platform.trial_policies (
    id                         uuid        PRIMARY KEY DEFAULT 'a0000000-0000-4000-8000-000000000001',
    self_registration_enabled  boolean     NOT NULL DEFAULT true,
    require_superadmin_review  boolean     NOT NULL DEFAULT false,
    default_trial_days         int         NOT NULL DEFAULT 30,
    trial_max_users            int         NOT NULL DEFAULT 25,
    trial_max_projects         int         NOT NULL DEFAULT 15,
    trial_max_storage_mb       int         NOT NULL DEFAULT 2048,
    activation_key_ttl_minutes int         NOT NULL DEFAULT 15,
    default_lock_mode          varchar(20) NOT NULL DEFAULT 'ReadOnly',
    allowed_trial_modules      text[]      NOT NULL,
    updated_at                 timestamptz NOT NULL DEFAULT now(),
    updated_by                 varchar(128)
);

INSERT INTO platform.trial_policies (
    id, self_registration_enabled, require_superadmin_review,
    default_trial_days, trial_max_users, trial_max_projects, trial_max_storage_mb,
    activation_key_ttl_minutes, default_lock_mode, allowed_trial_modules
)
VALUES (
    'a0000000-0000-4000-8000-000000000001',
    true, false, 30, 25, 15, 2048, 15, 'ReadOnly',
    ARRAY[
        'identity', 'settings', 'notifications',
        'projects', 'planning', 'meal', 'participants', 'reporting', 'field-ops',
        'fund-accounting', 'cash-bank', 'procurement', 'assets', 'donors', 'partnerships',
        'tasks', 'risk', 'training', 'travel', 'documents', 'chat', 'feedback',
        'knowledge', 'governance', 'hr', 'administration',
        'dashboards', 'system-reports', 'import-export'
    ]
)
ON CONFLICT (id) DO NOTHING;

-- 4. Grant DML on platform tables to app role (idempotent)
DO $$ BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
    GRANT SELECT, INSERT, UPDATE, DELETE
      ON ALL TABLES IN SCHEMA platform TO ethelpms_app;
    GRANT USAGE, SELECT
      ON ALL SEQUENCES IN SCHEMA platform TO ethelpms_app;
  END IF;
END $$;
