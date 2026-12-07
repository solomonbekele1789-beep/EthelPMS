-- =============================================================
-- 0037: Add organization_id to Training and Risk child entities.
-- These entities previously lacked tenant scoping at the DB level.
-- EF Core and RLS policies are updated to enforce tenancy.
-- =============================================================

-- ---- Add columns (nullable initially for safe ALTER on existing tables) ------

ALTER TABLE training.training_programs     ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE training.trainers              ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE training.training_sessions     ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE training.training_materials    ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE training.training_participants ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE training.training_evaluations  ADD COLUMN IF NOT EXISTS organization_id UUID;

ALTER TABLE risk.risk_assessments ADD COLUMN IF NOT EXISTS organization_id UUID;
ALTER TABLE risk.risk_mitigations  ADD COLUMN IF NOT EXISTS organization_id UUID;

-- ---- Backfill from parent entities ------------------------------------------

-- TrainingProgram: derive from projects (which owns the org_id)
UPDATE training.training_programs tp
SET organization_id = p.organization_id
FROM projects.projects p
WHERE tp.project_id = p.id
  AND tp.organization_id IS NULL;

-- TrainingSession → TrainingProgram
UPDATE training.training_sessions ts
SET organization_id = tp.organization_id
FROM training.training_programs tp
WHERE ts.training_program_id = tp.id
  AND ts.organization_id IS NULL;

-- TrainingMaterial → TrainingProgram
UPDATE training.training_materials tm
SET organization_id = tp.organization_id
FROM training.training_programs tp
WHERE tm.training_program_id = tp.id
  AND tm.organization_id IS NULL;

-- TrainingParticipant → TrainingSession → TrainingProgram
UPDATE training.training_participants tpa
SET organization_id = ts.organization_id
FROM training.training_sessions ts
WHERE tpa.training_session_id = ts.id
  AND tpa.organization_id IS NULL;

-- TrainingEvaluation → TrainingSession → TrainingProgram
UPDATE training.training_evaluations te
SET organization_id = ts.organization_id
FROM training.training_sessions ts
WHERE te.training_session_id = ts.id
  AND te.organization_id IS NULL;

-- RiskAssessment → Risk
UPDATE risk.risk_assessments ra
SET organization_id = r.organization_id
FROM risk.risks r
WHERE ra.risk_id = r.id
  AND ra.organization_id IS NULL;

-- RiskMitigation → Risk
UPDATE risk.risk_mitigations rm
SET organization_id = r.organization_id
FROM risk.risks r
WHERE rm.risk_id = r.id
  AND rm.organization_id IS NULL;

-- ---- Update RLS policies on training tables ---------------------------------
-- Drop old USING (true) policies and replace with proper org filter.

DROP POLICY IF EXISTS training_programs_tenant ON training.training_programs;
CREATE POLICY training_programs_tenant ON training.training_programs
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS training_sessions_tenant ON training.training_sessions;
CREATE POLICY training_sessions_tenant ON training.training_sessions
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS training_participants_tenant ON training.training_participants;
CREATE POLICY training_participants_tenant ON training.training_participants
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS trainers_tenant ON training.trainers;
CREATE POLICY trainers_tenant ON training.trainers
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS training_materials_tenant ON training.training_materials;
CREATE POLICY training_materials_tenant ON training.training_materials
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS training_evaluations_tenant ON training.training_evaluations;
CREATE POLICY training_evaluations_tenant ON training.training_evaluations
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

-- ---- Update RLS policies on risk child tables -------------------------------

DROP POLICY IF EXISTS risk_assessments_tenant ON risk.risk_assessments;
CREATE POLICY risk_assessments_tenant ON risk.risk_assessments
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

DROP POLICY IF EXISTS risk_mitigations_tenant ON risk.risk_mitigations;
CREATE POLICY risk_mitigations_tenant ON risk.risk_mitigations
    USING (organization_id = current_setting('app.current_org_id', true)::uuid);

-- ---- Add indexes for the new column -----------------------------------------

CREATE INDEX IF NOT EXISTS ix_training_programs_org     ON training.training_programs(organization_id);
CREATE INDEX IF NOT EXISTS ix_trainers_org              ON training.trainers(organization_id);
CREATE INDEX IF NOT EXISTS ix_training_sessions_org     ON training.training_sessions(organization_id);
CREATE INDEX IF NOT EXISTS ix_training_materials_org    ON training.training_materials(organization_id);
CREATE INDEX IF NOT EXISTS ix_training_participants_org ON training.training_participants(organization_id);
CREATE INDEX IF NOT EXISTS ix_training_evaluations_org  ON training.training_evaluations(organization_id);
CREATE INDEX IF NOT EXISTS ix_risk_assessments_org      ON risk.risk_assessments(organization_id);
CREATE INDEX IF NOT EXISTS ix_risk_mitigations_org      ON risk.risk_mitigations(organization_id);
