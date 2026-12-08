-- =============================================================
-- 0044: Monitoring schema — system events, incidents, health checks.
--
-- The monitoring schema is cross-tenant by design and has no RLS.
-- Only the SuperAdmin role can query this schema.
-- system_events has a 30-day soft retention (purged by daily job).
-- incidents are retained permanently as audit history.
-- =============================================================

CREATE SCHEMA IF NOT EXISTS monitoring;

-- ── Raw captured telemetry ─────────────────────────────────────
CREATE TABLE IF NOT EXISTS monitoring.system_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID,
    fingerprint VARCHAR(32) NOT NULL,
    event_category VARCHAR(50) NOT NULL,
    severity VARCHAR(20) NOT NULL,
    trace_id VARCHAR(32),
    span_id VARCHAR(16),
    correlation_id UUID,
    module VARCHAR(100) NOT NULL,
    endpoint VARCHAR(500),
    http_status_code INT,
    exception_type VARCHAR(500),
    error_code VARCHAR(100),
    error_message TEXT NOT NULL,
    stack_trace TEXT,
    is_processed BOOLEAN NOT NULL DEFAULT FALSE,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_system_events_fingerprint_unprocessed
    ON monitoring.system_events (fingerprint)
    WHERE is_processed = FALSE;

CREATE INDEX IF NOT EXISTS ix_system_events_occurred_at
    ON monitoring.system_events (occurred_at DESC);

CREATE INDEX IF NOT EXISTS ix_system_events_tenant_id
    ON monitoring.system_events (tenant_id)
    WHERE tenant_id IS NOT NULL;

-- ── Grouped, lifecycle-managed incidents ──────────────────────
CREATE SEQUENCE IF NOT EXISTS monitoring.incident_number_seq START 1;

CREATE TABLE IF NOT EXISTS monitoring.incidents (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_number INT NOT NULL DEFAULT nextval('monitoring.incident_number_seq'),
    title VARCHAR(500) NOT NULL,
    scope VARCHAR(30) NOT NULL,
    severity VARCHAR(20) NOT NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'New',
    category VARCHAR(50) NOT NULL,
    affected_module VARCHAR(100),
    affected_endpoint VARCHAR(500),
    primary_error_code VARCHAR(100),
    primary_exception_type VARCHAR(500),
    error_description TEXT,
    suspected_root_cause TEXT,
    emergency_recommendation TEXT,
    permanent_recommendation TEXT,
    first_occurrence_at TIMESTAMPTZ NOT NULL,
    last_occurrence_at TIMESTAMPTZ NOT NULL,
    resolved_at TIMESTAMPTZ,
    occurrence_count INT NOT NULL DEFAULT 1,
    affected_tenant_count INT NOT NULL DEFAULT 0,
    assigned_to UUID,
    acknowledged_at TIMESTAMPTZ,
    fingerprint VARCHAR(32) NOT NULL,
    organization_id UUID,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_incidents_number
    ON monitoring.incidents (incident_number);

CREATE INDEX IF NOT EXISTS ix_incidents_fingerprint
    ON monitoring.incidents (fingerprint);

CREATE INDEX IF NOT EXISTS ix_incidents_status_severity
    ON monitoring.incidents (status, severity);

CREATE INDEX IF NOT EXISTS ix_incidents_last_occurrence
    ON monitoring.incidents (last_occurrence_at DESC);

-- ── Occurrence links ───────────────────────────────────────────
CREATE TABLE IF NOT EXISTS monitoring.incident_occurrences (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID NOT NULL
        REFERENCES monitoring.incidents(id) ON DELETE CASCADE,
    system_event_id UUID NOT NULL
        REFERENCES monitoring.system_events(id) ON DELETE CASCADE,
    tenant_id UUID,
    occurred_at TIMESTAMPTZ NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_incident_occurrences_incident
    ON monitoring.incident_occurrences (incident_id);

-- ── Investigation notes ────────────────────────────────────────
CREATE TABLE IF NOT EXISTS monitoring.incident_notes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID NOT NULL
        REFERENCES monitoring.incidents(id) ON DELETE CASCADE,
    content TEXT NOT NULL,
    created_by VARCHAR(200) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_incident_notes_incident
    ON monitoring.incident_notes (incident_id);

-- ── Health check snapshots ─────────────────────────────────────
CREATE TABLE IF NOT EXISTS monitoring.health_check_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    check_name VARCHAR(100) NOT NULL,
    check_type VARCHAR(50) NOT NULL,
    status VARCHAR(20) NOT NULL,
    description TEXT,
    duration_ms INT,
    previous_status VARCHAR(20),
    checked_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_health_check_name_checked
    ON monitoring.health_check_results (check_name, checked_at DESC);

-- ── Configurable alert thresholds ─────────────────────────────
CREATE TABLE IF NOT EXISTS monitoring.alert_thresholds (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    metric_name VARCHAR(100) NOT NULL,
    warning_threshold DECIMAL(10,2) NOT NULL,
    critical_threshold DECIMAL(10,2) NOT NULL,
    evaluation_window_minutes INT NOT NULL DEFAULT 5,
    consecutive_breaches_for_incident INT NOT NULL DEFAULT 3,
    consecutive_breaches_current INT NOT NULL DEFAULT 0,
    is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_alert_thresholds_metric
    ON monitoring.alert_thresholds (metric_name);

-- Seed default thresholds
INSERT INTO monitoring.alert_thresholds
    (metric_name, warning_threshold, critical_threshold,
     evaluation_window_minutes, consecutive_breaches_for_incident)
VALUES
    ('db_connection_pool_pct',  70, 90,   5, 3),
    ('memory_usage_pct',        75, 90,   5, 3),
    ('disk_usage_pct',          80, 95,  15, 2),
    ('avg_api_response_ms',   2000, 5000, 5, 3),
    ('hangfire_queue_depth',   100, 500, 10, 3)
ON CONFLICT DO NOTHING;

-- Grant DML on monitoring schema to app role (idempotent)
DO $$ BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
    GRANT USAGE ON SCHEMA monitoring TO ethelpms_app;
    GRANT SELECT, INSERT, UPDATE, DELETE
      ON ALL TABLES IN SCHEMA monitoring TO ethelpms_app;
    GRANT USAGE, SELECT
      ON ALL SEQUENCES IN SCHEMA monitoring TO ethelpms_app;
    ALTER DEFAULT PRIVILEGES IN SCHEMA monitoring
      GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO ethelpms_app;
    ALTER DEFAULT PRIVILEGES IN SCHEMA monitoring
      GRANT USAGE, SELECT ON SEQUENCES TO ethelpms_app;
  END IF;
END $$;
