-- =============================================================
-- 0048: KoboToolbox / DataSync incremental tracking columns & RLS-safe lookup helpers
-- =============================================================

ALTER TABLE IF EXISTS importexport.data_sync_configs
    ADD COLUMN IF NOT EXISTS last_synced_submission_id bigint,
    ADD COLUMN IF NOT EXISTS last_sync_status character varying(30),
    ADD COLUMN IF NOT EXISTS last_sync_summary character varying(1000);

-- RLS-safe minimal lookup for Hangfire scheduled Kobo sync (returns no secrets/api_key)
CREATE OR REPLACE FUNCTION importexport.get_active_kobo_sync_schedules()
RETURNS TABLE (
    id uuid,
    organization_id uuid,
    sync_frequency character varying(100),
    last_sync_at timestamp with time zone
)
LANGUAGE sql
SECURITY DEFINER
SET search_path = importexport, pg_temp
AS $$
    SELECT d.id, d.organization_id, d.sync_frequency, d.last_sync_at
    FROM importexport.data_sync_configs d
    WHERE d.is_active = true
      AND d.source_type = 'KoboToolbox'
      AND d.sync_frequency IS NOT NULL
      AND btrim(d.sync_frequency) <> '';
$$;

-- RLS-safe tenant lookup for incoming KoboToolbox REST Services webhooks (returns only organization_id)
CREATE OR REPLACE FUNCTION importexport.get_kobo_config_organization_id(p_config_id uuid)
RETURNS uuid
LANGUAGE sql
SECURITY DEFINER
SET search_path = importexport, pg_temp
AS $$
    SELECT d.organization_id
    FROM importexport.data_sync_configs d
    WHERE d.id = p_config_id
      AND d.is_active = true
      AND d.source_type = 'KoboToolbox'
    LIMIT 1;
$$;

DO $$ BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'ethelpms_app') THEN
        GRANT EXECUTE ON FUNCTION importexport.get_active_kobo_sync_schedules() TO ethelpms_app;
        GRANT EXECUTE ON FUNCTION importexport.get_kobo_config_organization_id(uuid) TO ethelpms_app;
    END IF;
END $$;
