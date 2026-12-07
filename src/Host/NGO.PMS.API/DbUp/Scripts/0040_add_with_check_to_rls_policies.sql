-- =============================================================
-- 0040: Add WITH CHECK to all RLS policies and standardize to safe NULLIF pattern.
--
-- Without WITH CHECK, PostgreSQL RLS allows INSERT/UPDATE to bypass the
-- tenant filter even when SELECT/DELETE are blocked.  Every permissive policy
-- that has USING without WITH CHECK is a potential cross-tenant write vector.
--
-- This script also:
--  * Standardises every policy to NULLIF(current_setting(..., true), '')::uuid
--    which returns NULL (allowing the query planner to shortcut) instead of
--    throwing a cast error when the GUC is not set.
--  * Drops the stale USING(true) policies on training and risk child tables
--    left over from 0017/0019 (0037 added correct policies but never removed
--    the old ones; OR-composition of permissive policies was bypassing them).
-- =============================================================

-- ─────────────────────────────────────────────────────────────
-- HELPER: single org-id expression used throughout
-- ─────────────────────────────────────────────────────────────
-- NULLIF(current_setting('app.current_org_id', true), '')::uuid
-- Returns NULL when the GUC is unset (safe), uuid otherwise.


-- ─────────────────────────────────────────────────────────────
-- 0010  PLANNING
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS plan_entries_tenant_isolation         ON planning.plan_entries;
CREATE POLICY plan_entries_tenant_isolation                 ON planning.plan_entries
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS plan_indicator_alloc_tenant_isolation ON planning.plan_indicator_allocations;
CREATE POLICY plan_indicator_alloc_tenant_isolation         ON planning.plan_indicator_allocations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS plan_activities_tenant_isolation      ON planning.plan_activities;
CREATE POLICY plan_activities_tenant_isolation              ON planning.plan_activities
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS dip_items_tenant_isolation            ON planning.dip_items;
CREATE POLICY dip_items_tenant_isolation                    ON planning.dip_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS dip_milestones_tenant_isolation       ON planning.dip_milestones;
CREATE POLICY dip_milestones_tenant_isolation               ON planning.dip_milestones
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS planning_config_tenant_isolation      ON planning.planning_configurations;
CREATE POLICY planning_config_tenant_isolation              ON planning.planning_configurations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0011  REPORTING
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON reporting.report_templates;
CREATE POLICY tenant_isolation ON reporting.report_templates
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

-- report_template_sections has no organization_id; use EXISTS join to parent.
DROP POLICY IF EXISTS tenant_isolation ON reporting.report_template_sections;
CREATE POLICY tenant_isolation ON reporting.report_template_sections
    USING (
        EXISTS (
            SELECT 1 FROM reporting.report_templates t
            WHERE t.id = report_template_id
              AND t.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    )
    WITH CHECK (
        EXISTS (
            SELECT 1 FROM reporting.report_templates t
            WHERE t.id = report_template_id
              AND t.organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid
        )
    );

DROP POLICY IF EXISTS tenant_isolation ON reporting.reports;
CREATE POLICY tenant_isolation ON reporting.reports
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reporting.report_sections;
CREATE POLICY tenant_isolation ON reporting.report_sections
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reporting.report_data_entries;
CREATE POLICY tenant_isolation ON reporting.report_data_entries
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reporting.report_approvals;
CREATE POLICY tenant_isolation ON reporting.report_approvals
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reporting.report_comments;
CREATE POLICY tenant_isolation ON reporting.report_comments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0012  MEAL
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON meal.meal_plans;
CREATE POLICY tenant_isolation ON meal.meal_plans
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.meal_indicators;
CREATE POLICY tenant_isolation ON meal.meal_indicators
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.indicator_measurements;
CREATE POLICY tenant_isolation ON meal.indicator_measurements
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.evaluations;
CREATE POLICY tenant_isolation ON meal.evaluations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.evaluation_findings;
CREATE POLICY tenant_isolation ON meal.evaluation_findings
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.gesi_assessments;
CREATE POLICY tenant_isolation ON meal.gesi_assessments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON meal.lessons_learned;
CREATE POLICY tenant_isolation ON meal.lessons_learned
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0013  PARTICIPANTS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON participants.participants;
CREATE POLICY tenant_isolation ON participants.participants
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.household_members;
CREATE POLICY tenant_isolation ON participants.household_members
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.participant_enrollments;
CREATE POLICY tenant_isolation ON participants.participant_enrollments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.participant_services;
CREATE POLICY tenant_isolation ON participants.participant_services
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.graduation_benchmarks;
CREATE POLICY tenant_isolation ON participants.graduation_benchmarks
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.graduation_assessments;
CREATE POLICY tenant_isolation ON participants.graduation_assessments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON participants.graduation_decisions;
CREATE POLICY tenant_isolation ON participants.graduation_decisions
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0014  PROCUREMENT
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON procurement.suppliers;
CREATE POLICY tenant_isolation ON procurement.suppliers
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.procurement_plans;
CREATE POLICY tenant_isolation ON procurement.procurement_plans
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.procurement_plan_items;
CREATE POLICY tenant_isolation ON procurement.procurement_plan_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.purchase_requests;
CREATE POLICY tenant_isolation ON procurement.purchase_requests
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.purchase_request_items;
CREATE POLICY tenant_isolation ON procurement.purchase_request_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.rfqs;
CREATE POLICY tenant_isolation ON procurement.rfqs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.rfq_items;
CREATE POLICY tenant_isolation ON procurement.rfq_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.rfq_responses;
CREATE POLICY tenant_isolation ON procurement.rfq_responses
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.bid_evaluations;
CREATE POLICY tenant_isolation ON procurement.bid_evaluations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.purchase_orders;
CREATE POLICY tenant_isolation ON procurement.purchase_orders
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.po_items;
CREATE POLICY tenant_isolation ON procurement.po_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.goods_received_notes;
CREATE POLICY tenant_isolation ON procurement.goods_received_notes
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.grn_items;
CREATE POLICY tenant_isolation ON procurement.grn_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.supplier_invoices;
CREATE POLICY tenant_isolation ON procurement.supplier_invoices
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON procurement.payment_requests;
CREATE POLICY tenant_isolation ON procurement.payment_requests
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0015  FUND ACCOUNTING
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON fundacct.account_categories;
CREATE POLICY tenant_isolation ON fundacct.account_categories
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.chart_of_accounts;
CREATE POLICY tenant_isolation ON fundacct.chart_of_accounts
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.fund_codes;
CREATE POLICY tenant_isolation ON fundacct.fund_codes
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.fund_restrictions;
CREATE POLICY tenant_isolation ON fundacct.fund_restrictions
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.journal_entries;
CREATE POLICY tenant_isolation ON fundacct.journal_entries
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.journal_lines;
CREATE POLICY tenant_isolation ON fundacct.journal_lines
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.budgets;
CREATE POLICY tenant_isolation ON fundacct.budgets
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.budget_lines;
CREATE POLICY tenant_isolation ON fundacct.budget_lines
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON fundacct.budget_revisions;
CREATE POLICY tenant_isolation ON fundacct.budget_revisions
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0016  ASSETS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON assets.asset_categories;
CREATE POLICY tenant_isolation ON assets.asset_categories
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.assets;
CREATE POLICY tenant_isolation ON assets.assets
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.asset_assignments;
CREATE POLICY tenant_isolation ON assets.asset_assignments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.asset_transfers;
CREATE POLICY tenant_isolation ON assets.asset_transfers
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.asset_disposals;
CREATE POLICY tenant_isolation ON assets.asset_disposals
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.asset_maintenance;
CREATE POLICY tenant_isolation ON assets.asset_maintenance
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.stock_items;
CREATE POLICY tenant_isolation ON assets.stock_items
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON assets.stock_movements;
CREATE POLICY tenant_isolation ON assets.stock_movements
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0017  TRAINING  (also fixes 0037 gap — drops stale USING(true) policies)
-- ─────────────────────────────────────────────────────────────
-- 0017 created "tenant_isolation" with USING(true); 0037 added new named
-- policies but left the old ones.  PostgreSQL OR-combines permissive policies,
-- so the USING(true) one was still letting every row through.  Drop it first.

DROP POLICY IF EXISTS tenant_isolation ON training.training_programs;
DROP POLICY IF EXISTS tenant_isolation ON training.training_sessions;
DROP POLICY IF EXISTS tenant_isolation ON training.training_participants;
DROP POLICY IF EXISTS tenant_isolation ON training.trainers;
DROP POLICY IF EXISTS tenant_isolation ON training.training_materials;
DROP POLICY IF EXISTS tenant_isolation ON training.training_evaluations;

-- Now update the 0037 policies to add WITH CHECK and use safe NULLIF pattern.
DROP POLICY IF EXISTS training_programs_tenant ON training.training_programs;
CREATE POLICY training_programs_tenant ON training.training_programs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS training_sessions_tenant ON training.training_sessions;
CREATE POLICY training_sessions_tenant ON training.training_sessions
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS training_participants_tenant ON training.training_participants;
CREATE POLICY training_participants_tenant ON training.training_participants
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS trainers_tenant ON training.trainers;
CREATE POLICY trainers_tenant ON training.trainers
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS training_materials_tenant ON training.training_materials;
CREATE POLICY training_materials_tenant ON training.training_materials
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS training_evaluations_tenant ON training.training_evaluations;
CREATE POLICY training_evaluations_tenant ON training.training_evaluations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0018  TASKS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON tasks.task_boards;
CREATE POLICY tenant_isolation ON tasks.task_boards
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON tasks.task_lists;
CREATE POLICY tenant_isolation ON tasks.task_lists
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON tasks.tasks;
CREATE POLICY tenant_isolation ON tasks.tasks
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON tasks.task_assignments;
CREATE POLICY tenant_isolation ON tasks.task_assignments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON tasks.task_comments;
CREATE POLICY tenant_isolation ON tasks.task_comments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON tasks.task_approval_logs;
CREATE POLICY tenant_isolation ON tasks.task_approval_logs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0019  RISK  (also fixes 0037 gap — drops stale USING(true) policies)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON risk.risk_categories;
CREATE POLICY tenant_isolation ON risk.risk_categories
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON risk.risks;
CREATE POLICY tenant_isolation ON risk.risks
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

-- Drop old USING(true) child policies (superseded by 0037 but never removed).
DROP POLICY IF EXISTS tenant_isolation ON risk.risk_mitigations;
DROP POLICY IF EXISTS tenant_isolation ON risk.risk_assessments;

-- Update 0037 policies with WITH CHECK and safe NULLIF pattern.
DROP POLICY IF EXISTS risk_assessments_tenant ON risk.risk_assessments;
CREATE POLICY risk_assessments_tenant ON risk.risk_assessments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS risk_mitigations_tenant ON risk.risk_mitigations;
CREATE POLICY risk_mitigations_tenant ON risk.risk_mitigations
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0020  DONORS  (uses tenant_id column, schema = donors)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS donors_tenant_isolation ON donors.donors;
CREATE POLICY donors_tenant_isolation ON donors.donors
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS donor_contacts_tenant_isolation ON donors.donor_contacts;
CREATE POLICY donor_contacts_tenant_isolation ON donors.donor_contacts
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS grants_tenant_isolation ON donors.grants;
CREATE POLICY grants_tenant_isolation ON donors.grants
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS grant_conditions_tenant_isolation ON donors.grant_conditions;
CREATE POLICY grant_conditions_tenant_isolation ON donors.grant_conditions
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS grant_reports_tenant_isolation ON donors.grant_reports;
CREATE POLICY grant_reports_tenant_isolation ON donors.grant_reports
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS donor_communications_tenant_isolation ON donors.donor_communications;
CREATE POLICY donor_communications_tenant_isolation ON donors.donor_communications
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0021  CHAT  (uses tenant_id column, schema = collab)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS chat_rooms_tenant_isolation ON collab.chat_rooms;
CREATE POLICY chat_rooms_tenant_isolation ON collab.chat_rooms
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS chat_participants_tenant_isolation ON collab.chat_participants;
CREATE POLICY chat_participants_tenant_isolation ON collab.chat_participants
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS chat_messages_tenant_isolation ON collab.chat_messages;
CREATE POLICY chat_messages_tenant_isolation ON collab.chat_messages
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0022  NOTIFICATIONS  (uses tenant_id column, schema = collab)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS notification_templates_tenant_isolation ON collab.notification_templates;
CREATE POLICY notification_templates_tenant_isolation ON collab.notification_templates
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS notifications_tenant_isolation ON collab.notifications;
CREATE POLICY notifications_tenant_isolation ON collab.notifications
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS user_notification_preferences_tenant_isolation ON collab.user_notification_preferences;
CREATE POLICY user_notification_preferences_tenant_isolation ON collab.user_notification_preferences
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0023  DOCUMENTS  (uses tenant_id column, schema = content)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS document_folders_tenant_isolation ON content.document_folders;
CREATE POLICY document_folders_tenant_isolation ON content.document_folders
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS documents_tenant_isolation ON content.documents;
CREATE POLICY documents_tenant_isolation ON content.documents
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS document_versions_tenant_isolation ON content.document_versions;
CREATE POLICY document_versions_tenant_isolation ON content.document_versions
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS document_comments_tenant_isolation ON content.document_comments;
CREATE POLICY document_comments_tenant_isolation ON content.document_comments
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0024  FEEDBACK  (uses tenant_id column, schema = content)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS feedback_categories_tenant_isolation ON content.feedback_categories;
CREATE POLICY feedback_categories_tenant_isolation ON content.feedback_categories
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS feedback_items_tenant_isolation ON content.feedback_items;
CREATE POLICY feedback_items_tenant_isolation ON content.feedback_items
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS feedback_responses_tenant_isolation ON content.feedback_responses;
CREATE POLICY feedback_responses_tenant_isolation ON content.feedback_responses
    USING      (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0025  DASHBOARDS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON dashboards.dashboard_configs;
CREATE POLICY tenant_isolation ON dashboards.dashboard_configs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.dashboard_widgets;
CREATE POLICY tenant_isolation ON dashboards.dashboard_widgets
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.saved_filters;
CREATE POLICY tenant_isolation ON dashboards.saved_filters
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0026  SETTINGS  (note: schema used in 0026 is dashboards — intentional, do not change)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON dashboards.org_settings;
CREATE POLICY tenant_isolation ON dashboards.org_settings
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.approval_configs;
CREATE POLICY tenant_isolation ON dashboards.approval_configs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.alert_thresholds;
CREATE POLICY tenant_isolation ON dashboards.alert_thresholds
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0027  KNOWLEDGE  (note: schema used in 0027 is dashboards — intentional, do not change)
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON dashboards.kb_categories;
CREATE POLICY tenant_isolation ON dashboards.kb_categories
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.kb_articles;
CREATE POLICY tenant_isolation ON dashboards.kb_articles
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON dashboards.kb_article_comments;
CREATE POLICY tenant_isolation ON dashboards.kb_article_comments
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0028  PARTNERSHIPS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON partnerships.sub_grantees;
CREATE POLICY tenant_isolation ON partnerships.sub_grantees
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON partnerships.disbursements;
CREATE POLICY tenant_isolation ON partnerships.disbursements
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON partnerships.partner_reports;
CREATE POLICY tenant_isolation ON partnerships.partner_reports
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON partnerships.partner_compliance;
CREATE POLICY tenant_isolation ON partnerships.partner_compliance
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0029  SYSTEM REPORTS
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON reports.report_templates;
CREATE POLICY tenant_isolation ON reports.report_templates
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reports.report_schedules;
CREATE POLICY tenant_isolation ON reports.report_schedules
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON reports.generated_reports;
CREATE POLICY tenant_isolation ON reports.generated_reports
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);


-- ─────────────────────────────────────────────────────────────
-- 0030  IMPORT / EXPORT
-- ─────────────────────────────────────────────────────────────

DROP POLICY IF EXISTS tenant_isolation ON importexport.import_templates;
CREATE POLICY tenant_isolation ON importexport.import_templates
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON importexport.import_jobs;
CREATE POLICY tenant_isolation ON importexport.import_jobs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON importexport.export_jobs;
CREATE POLICY tenant_isolation ON importexport.export_jobs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);

DROP POLICY IF EXISTS tenant_isolation ON importexport.data_sync_configs;
CREATE POLICY tenant_isolation ON importexport.data_sync_configs
    USING      (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid)
    WITH CHECK (organization_id = NULLIF(current_setting('app.current_org_id', true), '')::uuid);
