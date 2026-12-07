-- =============================================================
-- 0036: Apply FORCE ROW LEVEL SECURITY to all tenant-scoped tables.
-- Without FORCE, the table owner role bypasses RLS policies.
-- This ensures RLS applies even when connecting as the owner.
-- =============================================================

-- Reporting
ALTER TABLE reporting.report_templates         FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.report_template_sections FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.reports                  FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.report_sections          FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.report_data_entries      FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.report_approvals         FORCE ROW LEVEL SECURITY;
ALTER TABLE reporting.report_comments          FORCE ROW LEVEL SECURITY;

-- MEAL
ALTER TABLE meal.meal_plans            FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.meal_indicators       FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.indicator_measurements FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.evaluations           FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.evaluation_findings   FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.gesi_assessments      FORCE ROW LEVEL SECURITY;
ALTER TABLE meal.lessons_learned       FORCE ROW LEVEL SECURITY;

-- Participants
ALTER TABLE participants.participants             FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.household_members        FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.participant_enrollments  FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.participant_services     FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.graduation_benchmarks    FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.graduation_assessments   FORCE ROW LEVEL SECURITY;
ALTER TABLE participants.graduation_decisions     FORCE ROW LEVEL SECURITY;

-- Procurement
ALTER TABLE procurement.suppliers            FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.procurement_plans    FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.procurement_plan_items FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.purchase_requests    FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.purchase_request_items FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.rfqs                 FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.rfq_items            FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.rfq_responses        FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.bid_evaluations      FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.purchase_orders      FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.po_items             FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.goods_received_notes FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.grn_items            FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.supplier_invoices    FORCE ROW LEVEL SECURITY;
ALTER TABLE procurement.payment_requests     FORCE ROW LEVEL SECURITY;

-- Fund Accounting
ALTER TABLE fundacct.account_categories FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.chart_of_accounts  FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.fund_codes         FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.fund_restrictions  FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.journal_entries    FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.journal_lines      FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.budgets            FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.budget_lines       FORCE ROW LEVEL SECURITY;
ALTER TABLE fundacct.budget_revisions   FORCE ROW LEVEL SECURITY;

-- Assets
ALTER TABLE assets.asset_categories FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.assets            FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.asset_assignments FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.asset_transfers   FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.asset_disposals   FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.asset_maintenance FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.stock_items       FORCE ROW LEVEL SECURITY;
ALTER TABLE assets.stock_movements   FORCE ROW LEVEL SECURITY;

-- Training
ALTER TABLE training.training_programs     FORCE ROW LEVEL SECURITY;
ALTER TABLE training.training_sessions     FORCE ROW LEVEL SECURITY;
ALTER TABLE training.training_participants FORCE ROW LEVEL SECURITY;
ALTER TABLE training.trainers              FORCE ROW LEVEL SECURITY;
ALTER TABLE training.training_materials    FORCE ROW LEVEL SECURITY;
ALTER TABLE training.training_evaluations  FORCE ROW LEVEL SECURITY;

-- Tasks
ALTER TABLE tasks.task_boards       FORCE ROW LEVEL SECURITY;
ALTER TABLE tasks.task_lists        FORCE ROW LEVEL SECURITY;
ALTER TABLE tasks.tasks             FORCE ROW LEVEL SECURITY;
ALTER TABLE tasks.task_assignments  FORCE ROW LEVEL SECURITY;
ALTER TABLE tasks.task_comments     FORCE ROW LEVEL SECURITY;
ALTER TABLE tasks.task_approval_logs FORCE ROW LEVEL SECURITY;

-- Risk
ALTER TABLE risk.risk_categories  FORCE ROW LEVEL SECURITY;
ALTER TABLE risk.risks             FORCE ROW LEVEL SECURITY;
ALTER TABLE risk.risk_mitigations  FORCE ROW LEVEL SECURITY;
ALTER TABLE risk.risk_assessments  FORCE ROW LEVEL SECURITY;

-- Dashboards
ALTER TABLE dashboards.dashboard_configs FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.dashboard_widgets FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.saved_filters     FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.org_settings      FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.approval_configs  FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.alert_thresholds  FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.kb_categories     FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.kb_articles       FORCE ROW LEVEL SECURITY;
ALTER TABLE dashboards.kb_article_comments FORCE ROW LEVEL SECURITY;

-- Partnerships
ALTER TABLE partnerships.sub_grantees      FORCE ROW LEVEL SECURITY;
ALTER TABLE partnerships.disbursements     FORCE ROW LEVEL SECURITY;
ALTER TABLE partnerships.partner_reports   FORCE ROW LEVEL SECURITY;
ALTER TABLE partnerships.partner_compliance FORCE ROW LEVEL SECURITY;

-- Reports
ALTER TABLE reports.report_templates  FORCE ROW LEVEL SECURITY;
ALTER TABLE reports.report_schedules  FORCE ROW LEVEL SECURITY;
ALTER TABLE reports.generated_reports FORCE ROW LEVEL SECURITY;

-- ImportExport
ALTER TABLE importexport.import_templates  FORCE ROW LEVEL SECURITY;
ALTER TABLE importexport.import_jobs       FORCE ROW LEVEL SECURITY;
ALTER TABLE importexport.export_jobs       FORCE ROW LEVEL SECURITY;
ALTER TABLE importexport.data_sync_configs FORCE ROW LEVEL SECURITY;
