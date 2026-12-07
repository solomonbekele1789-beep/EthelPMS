-- =============================================================
-- 0041: Fix inbox_messages primary key to match EF Core model.
--
-- EF Core maps InboxMessage with HasKey(x => new { x.Id, x.ConsumerName })
-- but the SQL table was created with id as the sole PK.  This means two
-- different consumers processing the same event will cause a PK violation
-- on the second insert.  Replace the single-column PK with a composite one.
-- =============================================================

-- Drop the unique index (it duplicates the new composite PK)
DROP INDEX IF EXISTS outbox.uq_inbox_consumer;

-- Drop existing PK constraint
ALTER TABLE outbox.inbox_messages DROP CONSTRAINT IF EXISTS inbox_messages_pkey;

-- Add composite PK matching EF Core's HasKey(id, consumer_name)
ALTER TABLE outbox.inbox_messages
    ADD CONSTRAINT inbox_messages_pkey PRIMARY KEY (id, consumer_name);
