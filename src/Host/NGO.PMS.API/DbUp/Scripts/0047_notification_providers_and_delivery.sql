-- =============================================================
-- 0047: Multi-Tenant Email & SMS Notification Providers,
--       Channel Policies, and Delivery Audit Logs
-- =============================================================

-- 1. SuperAdmin System Default Providers (Activation, Platform Alerts, Optional Fallback)
CREATE TABLE IF NOT EXISTS platform.system_notification_providers (
    id                  UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    channel             VARCHAR(10)   NOT NULL CHECK (channel IN ('Email', 'Sms')),
    provider_name       VARCHAR(40)   NOT NULL,
    api_key_encrypted   TEXT          NOT NULL,
    api_key_last4       VARCHAR(10)   NOT NULL,
    extra_config_enc    TEXT,
    sender_identity     VARCHAR(150)  NOT NULL,
    sender_display_name VARCHAR(150),
    is_active           BOOLEAN       NOT NULL DEFAULT TRUE,
    key_version         INT           NOT NULL DEFAULT 1,
    last_tested_at      TIMESTAMPTZ,
    last_test_status    VARCHAR(20),
    last_error_message  TEXT,
    updated_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_by          VARCHAR(128)
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_sys_notif_active_channel
    ON platform.system_notification_providers (channel)
    WHERE is_active = TRUE;

-- 2. Per-Tenant Encrypted Provider API Keys (managed exclusively by SuperAdmin)
CREATE TABLE IF NOT EXISTS platform.tenant_notification_providers (
    id                  UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id           UUID          NOT NULL REFERENCES platform.tenants(id) ON DELETE CASCADE,
    channel             VARCHAR(10)   NOT NULL CHECK (channel IN ('Email', 'Sms')),
    provider_name       VARCHAR(40)   NOT NULL,
    api_key_encrypted   TEXT          NOT NULL,
    api_key_last4       VARCHAR(10)   NOT NULL,
    extra_config_enc    TEXT,
    sender_identity     VARCHAR(150)  NOT NULL,
    sender_display_name VARCHAR(150),
    is_active           BOOLEAN       NOT NULL DEFAULT TRUE,
    key_version         INT           NOT NULL DEFAULT 1,
    last_tested_at      TIMESTAMPTZ,
    last_test_status    VARCHAR(20),
    last_error_message  TEXT,
    created_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_tenant_notif_provider_channel
    ON platform.tenant_notification_providers (tenant_id, channel)
    WHERE is_active = TRUE;

-- 3. Per-Tenant Channel Policy & Quotas
CREATE TABLE IF NOT EXISTS platform.tenant_notification_policies (
    tenant_id               UUID        PRIMARY KEY REFERENCES platform.tenants(id) ON DELETE CASCADE,
    superadmin_allowed_mode VARCHAR(20) NOT NULL DEFAULT 'EmailAndSms',
    tenant_selected_mode    VARCHAR(20) NOT NULL DEFAULT 'EmailOnly',
    allow_system_fallback   BOOLEAN     NOT NULL DEFAULT FALSE,
    monthly_email_limit     INT         NOT NULL DEFAULT 5000,
    monthly_sms_limit       INT         NOT NULL DEFAULT 500,
    quiet_hours_start       TIME,
    quiet_hours_end         TIME,
    default_language        VARCHAR(5)  NOT NULL DEFAULT 'en',
    updated_at              TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 4. Delivery Audit & Retry Log
CREATE TABLE IF NOT EXISTS collab.notification_delivery_logs (
    id                  UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    notification_id     UUID          REFERENCES collab.notifications(id) ON DELETE SET NULL,
    tenant_id           UUID,
    channel             VARCHAR(10)   NOT NULL,
    provider_name       VARCHAR(40)   NOT NULL,
    used_system_default BOOLEAN       NOT NULL DEFAULT FALSE,
    recipient_masked    VARCHAR(150)  NOT NULL,
    event_type          VARCHAR(100)  NOT NULL,
    status              VARCHAR(20)   NOT NULL,
    provider_message_id VARCHAR(150),
    sms_segments        INT           NOT NULL DEFAULT 0,
    attempt_count       INT           NOT NULL DEFAULT 1,
    error_code          VARCHAR(64),
    error_message       TEXT,
    created_at          TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    delivered_at        TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_delivery_logs_tenant_created
    ON collab.notification_delivery_logs (tenant_id, created_at DESC);

CREATE INDEX IF NOT EXISTS ix_delivery_logs_provider_msg
    ON collab.notification_delivery_logs (provider_message_id)
    WHERE provider_message_id IS NOT NULL;

-- 5. Grant DML to ethelpms_app (idempotent)
DO $$ BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
    GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA platform TO ethelpms_app;
    GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA collab TO ethelpms_app;
    GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA platform TO ethelpms_app;
    GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA collab TO ethelpms_app;
  END IF;
END $$;
