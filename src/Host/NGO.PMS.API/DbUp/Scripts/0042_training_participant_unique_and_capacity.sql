-- =============================================================
-- 0042: Prevent duplicate participant registrations.
--
-- The RegisterParticipant handler was using CountAsync without a
-- row-level lock, allowing concurrent requests to both pass the
-- capacity check and both succeed (classic TOCTOU race).
--
-- This migration adds a unique constraint so the database is the
-- final arbiter for duplicate registrations.  EF Core maps this
-- to a DbUpdateException (Npgsql 23505) which the app treats as
-- a ConflictException.
-- =============================================================

-- Unique constraint: an identified participant can only register
-- for a given session once.  Walk-ins (participant_id IS NULL) are
-- exempt because NULL != NULL in SQL.
CREATE UNIQUE INDEX IF NOT EXISTS uq_training_participants_session_participant
    ON training.training_participants (organization_id, training_session_id, participant_id)
    WHERE participant_id IS NOT NULL;
