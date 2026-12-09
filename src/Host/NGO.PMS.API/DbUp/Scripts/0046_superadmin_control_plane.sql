-- =============================================================
-- 0046: SuperAdmin Platform Control Plane schema
-- Adds tenant lifecycle/quota columns, multi-currency subscription
-- packages, module catalog (global kill-switch), daily usage
-- snapshots, billing ledger (invoices & payments), platform
-- announcements, and feature flags / maintenance mode.
-- =============================================================

-- 1. Extend platform.tenants
ALTER TABLE platform.tenants
    ADD COLUMN IF NOT EXISTS max_storage_mb          INT NOT NULL DEFAULT 2048,
    ADD COLUMN IF NOT EXISTS api_requests_per_minute INT NOT NULL DEFAULT 300,
    ADD COLUMN IF NOT EXISTS paused_at               TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS pause_reason            VARCHAR(500),
    ADD COLUMN IF NOT EXISTS decommissioned_at       TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS decommission_reason     VARCHAR(500);

-- 2. Extend platform.subscription_packages
ALTER TABLE platform.subscription_packages
    ADD COLUMN IF NOT EXISTS code                    VARCHAR(50),
    ADD COLUMN IF NOT EXISTS description             TEXT,
    ADD COLUMN IF NOT EXISTS badge_text              VARCHAR(40),
    ADD COLUMN IF NOT EXISTS sort_order              INT NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS price_annual_usd        DECIMAL(10,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS price_monthly_etb       DECIMAL(12,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS price_annual_etb        DECIMAL(12,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS max_storage_mb          INT NOT NULL DEFAULT 2048,
    ADD COLUMN IF NOT EXISTS api_requests_per_minute INT NOT NULL DEFAULT 300,
    ADD COLUMN IF NOT EXISTS is_public               BOOLEAN NOT NULL DEFAULT TRUE,
    ADD COLUMN IF NOT EXISTS is_archived             BOOLEAN NOT NULL DEFAULT FALSE;

UPDATE platform.subscription_packages
SET code = LOWER(REGEXP_REPLACE(name, '[^a-zA-Z0-9]+', '-', 'g'))
WHERE code IS NULL;

-- 3. Extend platform.tenant_modules
ALTER TABLE platform.tenant_modules
    ADD COLUMN IF NOT EXISTS is_override             BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS override_reason         VARCHAR(500),
    ADD COLUMN IF NOT EXISTS expires_at              TIMESTAMPTZ;

-- 4. Platform Module Catalog (global kill-switch & metadata)
CREATE TABLE IF NOT EXISTS platform.module_catalog (
    module_name          VARCHAR(60)   PRIMARY KEY,
    display_name         VARCHAR(120)  NOT NULL,
    category             VARCHAR(60)   NOT NULL,
    is_core              BOOLEAN       NOT NULL DEFAULT FALSE,
    globally_enabled     BOOLEAN       NOT NULL DEFAULT TRUE,
    maintenance_message  VARCHAR(300),
    sort_order           INT           NOT NULL DEFAULT 0,
    updated_at           TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

INSERT INTO platform.module_catalog (module_name, display_name, category, is_core, globally_enabled, sort_order)
VALUES
    ('identity',         'Identity & Access',          'Core',         TRUE,  TRUE,  1),
    ('settings',         'Organization Settings',      'Core',         TRUE,  TRUE,  2),
    ('notifications',    'Notifications',              'Core',         TRUE,  TRUE,  3),
    ('projects',         'Projects',                   'Programs',     FALSE, TRUE, 10),
    ('planning',         'Annual & Work Planning',     'Programs',     FALSE, TRUE, 11),
    ('meal',             'MEAL & Indicators',          'Programs',     FALSE, TRUE, 12),
    ('participants',     'Participants & Beneficiaries','Programs',    FALSE, TRUE, 13),
    ('reporting',        'Program Reporting',          'Programs',     FALSE, TRUE, 14),
    ('field-ops',        'Field Operations',           'Programs',     FALSE, TRUE, 15),
    ('fund-accounting',  'Fund Accounting',            'Finance',      FALSE, TRUE, 20),
    ('cash-bank',        'Cash & Bank',                'Finance',      FALSE, TRUE, 21),
    ('procurement',      'Procurement',                'Finance',      FALSE, TRUE, 22),
    ('assets',           'Asset Management',           'Finance',      FALSE, TRUE, 23),
    ('donors',           'Donors & Grants',            'Finance',      FALSE, TRUE, 24),
    ('partnerships',     'Partnerships',               'Finance',      FALSE, TRUE, 25),
    ('tasks',            'Tasks & Workflows',          'Operations',   FALSE, TRUE, 30),
    ('risk',             'Risk Management',            'Operations',   FALSE, TRUE, 31),
    ('training',         'Training & Capacity',        'Operations',   FALSE, TRUE, 32),
    ('travel',           'Travel Management',          'Operations',   FALSE, TRUE, 33),
    ('documents',        'Documents & Repository',     'Collaboration',FALSE, TRUE, 40),
    ('chat',             'Team Chat',                  'Collaboration',FALSE, TRUE, 41),
    ('feedback',         'Feedback & Complaints',      'Collaboration',FALSE, TRUE, 42),
    ('knowledge',        'Knowledge Base',             'Collaboration',FALSE, TRUE, 43),
    ('governance',       'Governance & Board',         'Administration',FALSE,TRUE, 50),
    ('hr',               'Human Resources',            'Administration',FALSE,TRUE, 51),
    ('administration',   'Office Administration',      'Administration',FALSE,TRUE, 52),
    ('dashboards',       'Executive Dashboards',       'Analytics',    FALSE, TRUE, 60),
    ('system-reports',   'System Reports',             'Analytics',    FALSE, TRUE, 61),
    ('import-export',    'Data Import & Export',       'Analytics',    FALSE, TRUE, 62)
ON CONFLICT (module_name) DO NOTHING;

-- 5. Daily Tenant Usage Snapshots (for time-series analytics)
CREATE TABLE IF NOT EXISTS platform.tenant_daily_usage (
    id                    UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id             UUID         NOT NULL REFERENCES platform.tenants(id) ON DELETE CASCADE,
    snapshot_date         DATE         NOT NULL,
    total_users_count     INT          NOT NULL DEFAULT 0,
    active_users_count    INT          NOT NULL DEFAULT 0,
    projects_count        INT          NOT NULL DEFAULT 0,
    storage_bytes         BIGINT       NOT NULL DEFAULT 0,
    open_incidents_count  INT          NOT NULL DEFAULT 0,
    created_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_tenant_daily_usage_tenant_date
    ON platform.tenant_daily_usage (tenant_id, snapshot_date);

CREATE INDEX IF NOT EXISTS ix_tenant_daily_usage_date
    ON platform.tenant_daily_usage (snapshot_date DESC);

-- 6. Billing Ledger: Invoices & Payments
CREATE SEQUENCE IF NOT EXISTS platform.invoice_number_seq START 1001;

CREATE TABLE IF NOT EXISTS platform.invoices (
    id                    UUID           PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id             UUID           NOT NULL REFERENCES platform.tenants(id) ON DELETE RESTRICT,
    invoice_number        VARCHAR(40)    NOT NULL UNIQUE,
    currency              VARCHAR(3)     NOT NULL DEFAULT 'USD',
    amount                DECIMAL(14,2)  NOT NULL,
    status                VARCHAR(20)    NOT NULL DEFAULT 'Draft',
    billing_period_start  DATE           NOT NULL,
    billing_period_end    DATE           NOT NULL,
    due_date              DATE           NOT NULL,
    issued_at             TIMESTAMPTZ,
    paid_at               TIMESTAMPTZ,
    notes                 TEXT,
    created_at            TIMESTAMPTZ    NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ    NOT NULL DEFAULT NOW(),
    created_by            UUID,
    updated_by            UUID,
    is_deleted            BOOLEAN        NOT NULL DEFAULT FALSE,
    deleted_at            TIMESTAMPTZ,
    deleted_by            UUID
);

CREATE INDEX IF NOT EXISTS ix_platform_invoices_tenant
    ON platform.invoices (tenant_id, status);
CREATE INDEX IF NOT EXISTS ix_platform_invoices_due
    ON platform.invoices (due_date) WHERE status IN ('Issued', 'Overdue');

CREATE TABLE IF NOT EXISTS platform.payments (
    id                UUID           PRIMARY KEY DEFAULT gen_random_uuid(),
    invoice_id        UUID           NOT NULL REFERENCES platform.invoices(id) ON DELETE RESTRICT,
    tenant_id         UUID           NOT NULL REFERENCES platform.tenants(id) ON DELETE RESTRICT,
    currency          VARCHAR(3)     NOT NULL DEFAULT 'USD',
    amount            DECIMAL(14,2)  NOT NULL,
    payment_method    VARCHAR(40)    NOT NULL DEFAULT 'BankTransfer',
    reference_number  VARCHAR(120),
    received_at       TIMESTAMPTZ    NOT NULL DEFAULT NOW(),
    recorded_by       VARCHAR(256),
    notes             TEXT,
    created_at        TIMESTAMPTZ    NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_platform_payments_invoice
    ON platform.payments (invoice_id);

-- 7. Platform Announcements
CREATE TABLE IF NOT EXISTS platform.announcements (
    id                UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    title             VARCHAR(200)  NOT NULL,
    body              TEXT          NOT NULL,
    severity          VARCHAR(20)   NOT NULL DEFAULT 'Info',
    target_scope      VARCHAR(30)   NOT NULL DEFAULT 'AllTenants',
    target_tenant_id  UUID          REFERENCES platform.tenants(id) ON DELETE SET NULL,
    is_active         BOOLEAN       NOT NULL DEFAULT TRUE,
    starts_at         TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    ends_at           TIMESTAMPTZ,
    created_at        TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at        TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    created_by        UUID,
    updated_by        UUID,
    is_deleted        BOOLEAN       NOT NULL DEFAULT FALSE,
    deleted_at        TIMESTAMPTZ,
    deleted_by        UUID
);

CREATE INDEX IF NOT EXISTS ix_platform_announcements_active
    ON platform.announcements (is_active, starts_at DESC);

-- 8. Platform Feature Flags & Maintenance Mode
CREATE TABLE IF NOT EXISTS platform.feature_flags (
    id                  UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    key                 VARCHAR(100)  NOT NULL UNIQUE,
    name                VARCHAR(160)  NOT NULL,
    description         TEXT,
    is_enabled          BOOLEAN       NOT NULL DEFAULT FALSE,
    rollout_percentage  INT           NOT NULL DEFAULT 100,
    target_tenant_ids   UUID[]        NOT NULL DEFAULT '{}',
    created_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    created_by          UUID,
    updated_by          UUID,
    is_deleted          BOOLEAN       NOT NULL DEFAULT FALSE,
    deleted_at          TIMESTAMPTZ,
    deleted_by          UUID
);

INSERT INTO platform.feature_flags (key, name, description, is_enabled, rollout_percentage)
VALUES
    ('platform.maintenance_mode', 'Global Maintenance Mode',
     'When enabled, all non-SuperAdmin API requests receive HTTP 503 Maintenance Mode.', FALSE, 100),
    ('onboarding.self_service_wizard', 'Self-Service NGO Onboarding Wizard',
     'Enables public 4-step self-registration flow for new NGOs.', TRUE, 100),
    ('billing.etb_invoicing', 'ETB Local Currency Invoicing',
     'Enables Ethiopian Birr (ETB) billing and Chapa/Telebirr payment tracking.', TRUE, 100)
ON CONFLICT (key) DO NOTHING;

-- 9. Grant DML on platform tables & sequences to app role (idempotent)
DO $$ BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
    GRANT SELECT, INSERT, UPDATE, DELETE
      ON ALL TABLES IN SCHEMA platform TO ethelpms_app;
    GRANT USAGE, SELECT
      ON ALL SEQUENCES IN SCHEMA platform TO ethelpms_app;
  END IF;
END $$;
