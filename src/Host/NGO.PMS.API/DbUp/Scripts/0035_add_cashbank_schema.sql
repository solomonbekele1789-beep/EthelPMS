-- Add cashbank schema that was missing from initial schema creation.
-- CashBank module tables will be created by EF Core on startup.

CREATE SCHEMA IF NOT EXISTS cashbank;
