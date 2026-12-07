-- =============================================================
-- 1030: Missing and mismatched module permissions
-- Adds: CashBank, Governance, HR, and fixes Dashboard/Notifications/ImportExport codes
-- =============================================================

-- ---- CashBank ------------------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'cashbank.accounts.create',          'cashbank', 'accounts',       'create',  'Create bank accounts'),
    (gen_random_uuid(), 'cashbank.accounts.read',            'cashbank', 'accounts',       'read',    'View bank accounts'),
    (gen_random_uuid(), 'cashbank.accounts.update',          'cashbank', 'accounts',       'update',  'Update bank accounts'),
    (gen_random_uuid(), 'cashbank.pettycash.create',         'cashbank', 'pettycash',      'create',  'Create petty cash funds'),
    (gen_random_uuid(), 'cashbank.pettycash.read',           'cashbank', 'pettycash',      'read',    'View petty cash funds'),
    (gen_random_uuid(), 'cashbank.pettycash.update',         'cashbank', 'pettycash',      'update',  'Update petty cash funds'),
    (gen_random_uuid(), 'cashbank.reconciliations.create',   'cashbank', 'reconciliations','create',  'Create bank reconciliations'),
    (gen_random_uuid(), 'cashbank.reconciliations.read',     'cashbank', 'reconciliations','read',    'View bank reconciliations'),
    (gen_random_uuid(), 'cashbank.reconciliations.update',   'cashbank', 'reconciliations','update',  'Update bank reconciliations'),
    (gen_random_uuid(), 'cashbank.transactions.approve',     'cashbank', 'transactions',   'approve', 'Approve cash/bank transactions'),
    (gen_random_uuid(), 'cashbank.transactions.create',      'cashbank', 'transactions',   'create',  'Create cash/bank transactions'),
    (gen_random_uuid(), 'cashbank.transactions.post',        'cashbank', 'transactions',   'post',    'Post cash/bank transactions'),
    (gen_random_uuid(), 'cashbank.transactions.read',        'cashbank', 'transactions',   'read',    'View cash/bank transactions'),
    (gen_random_uuid(), 'cashbank.transactions.void',        'cashbank', 'transactions',   'void',    'Void cash/bank transactions')
ON CONFLICT DO NOTHING;

-- ---- Governance ----------------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'governance.board.create',        'governance', 'board',       'create', 'Create board records'),
    (gen_random_uuid(), 'governance.board.read',          'governance', 'board',       'read',   'View board records'),
    (gen_random_uuid(), 'governance.board.update',        'governance', 'board',       'update', 'Update board records'),
    (gen_random_uuid(), 'governance.compliance.create',   'governance', 'compliance',  'create', 'Create compliance records'),
    (gen_random_uuid(), 'governance.compliance.read',     'governance', 'compliance',  'read',   'View compliance records'),
    (gen_random_uuid(), 'governance.compliance.update',   'governance', 'compliance',  'update', 'Update compliance records'),
    (gen_random_uuid(), 'governance.meetings.create',     'governance', 'meetings',    'create', 'Create governance meetings'),
    (gen_random_uuid(), 'governance.meetings.read',       'governance', 'meetings',    'read',   'View governance meetings'),
    (gen_random_uuid(), 'governance.meetings.update',     'governance', 'meetings',    'update', 'Update governance meetings'),
    (gen_random_uuid(), 'governance.policies.create',     'governance', 'policies',    'create', 'Create governance policies'),
    (gen_random_uuid(), 'governance.policies.read',       'governance', 'policies',    'read',   'View governance policies'),
    (gen_random_uuid(), 'governance.policies.update',     'governance', 'policies',    'update', 'Update governance policies'),
    (gen_random_uuid(), 'governance.resolutions.create',  'governance', 'resolutions', 'create', 'Create board resolutions'),
    (gen_random_uuid(), 'governance.resolutions.read',    'governance', 'resolutions', 'read',   'View board resolutions'),
    (gen_random_uuid(), 'governance.resolutions.update',  'governance', 'resolutions', 'update', 'Update board resolutions')
ON CONFLICT DO NOTHING;

-- ---- HR ------------------------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'hr.contracts.create',    'hr', 'contracts',   'create',  'Create HR contracts'),
    (gen_random_uuid(), 'hr.contracts.read',      'hr', 'contracts',   'read',    'View HR contracts'),
    (gen_random_uuid(), 'hr.contracts.update',    'hr', 'contracts',   'update',  'Update HR contracts'),
    (gen_random_uuid(), 'hr.departments.create',  'hr', 'departments', 'create',  'Create departments'),
    (gen_random_uuid(), 'hr.departments.read',    'hr', 'departments', 'read',    'View departments'),
    (gen_random_uuid(), 'hr.employees.create',    'hr', 'employees',   'create',  'Create employee records'),
    (gen_random_uuid(), 'hr.employees.read',      'hr', 'employees',   'read',    'View employee records'),
    (gen_random_uuid(), 'hr.employees.update',    'hr', 'employees',   'update',  'Update employee records'),
    (gen_random_uuid(), 'hr.leave.approve',       'hr', 'leave',       'approve', 'Approve leave requests'),
    (gen_random_uuid(), 'hr.leave.create',        'hr', 'leave',       'create',  'Submit leave requests'),
    (gen_random_uuid(), 'hr.leave.read',          'hr', 'leave',       'read',    'View leave requests')
ON CONFLICT DO NOTHING;

-- ---- Dashboards (add CRUD variants — controllers require these) -------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'dashboards.widgets.create', 'dashboards', 'widgets', 'create', 'Create dashboard widgets'),
    (gen_random_uuid(), 'dashboards.widgets.read',   'dashboards', 'widgets', 'read',   'View dashboard widgets'),
    (gen_random_uuid(), 'dashboards.widgets.update', 'dashboards', 'widgets', 'update', 'Update dashboard widgets'),
    (gen_random_uuid(), 'dashboards.widgets.delete', 'dashboards', 'widgets', 'delete', 'Delete dashboard widgets')
ON CONFLICT DO NOTHING;

-- ---- Notifications (add specific codes controllers require) ----------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'notifications.notifications.read',    'notifications', 'notifications', 'read',   'View own notifications'),
    (gen_random_uuid(), 'notifications.notifications.update',  'notifications', 'notifications', 'update', 'Mark notifications as read/dismissed'),
    (gen_random_uuid(), 'notifications.preferences.read',      'notifications', 'preferences',   'read',   'View own notification preferences'),
    (gen_random_uuid(), 'notifications.preferences.update',    'notifications', 'preferences',   'update', 'Update own notification preferences')
ON CONFLICT DO NOTHING;

-- ---- ImportExport (add missing update and sync permissions) ----------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'importexport.import.update',  'importexport', 'import', 'update', 'Update import jobs'),
    (gen_random_uuid(), 'importexport.sync.create',    'importexport', 'sync',   'create', 'Create data sync jobs'),
    (gen_random_uuid(), 'importexport.sync.read',      'importexport', 'sync',   'read',   'View data sync jobs'),
    (gen_random_uuid(), 'importexport.sync.update',    'importexport', 'sync',   'update', 'Update data sync jobs'),
    (gen_random_uuid(), 'importexport.sync.delete',    'importexport', 'sync',   'delete', 'Delete data sync jobs')
ON CONFLICT DO NOTHING;

-- ---- Documents (controllers require .documents.* not .files.*) -------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'documents.documents.create', 'documents', 'documents', 'create', 'Upload documents'),
    (gen_random_uuid(), 'documents.documents.read',   'documents', 'documents', 'read',   'View documents'),
    (gen_random_uuid(), 'documents.documents.update', 'documents', 'documents', 'update', 'Update documents')
ON CONFLICT DO NOTHING;

-- ---- Partnerships (4 missing codes) ----------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'partnerships.compliance.update',    'partnerships', 'compliance',    'update', 'Update partnership compliance records'),
    (gen_random_uuid(), 'partnerships.dashboard.read',       'partnerships', 'dashboard',     'read',   'View partnerships dashboard'),
    (gen_random_uuid(), 'partnerships.disbursements.update', 'partnerships', 'disbursements', 'update', 'Update disbursement records'),
    (gen_random_uuid(), 'partnerships.reports.update',       'partnerships', 'reports',       'update', 'Update partnership reports')
ON CONFLICT DO NOTHING;

-- ---- Chat (2 missing codes) ------------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'chat.messages.read',  'chat', 'messages', 'read',  'View chat messages'),
    (gen_random_uuid(), 'chat.messages.react', 'chat', 'messages', 'react', 'React to chat messages')
ON CONFLICT DO NOTHING;

-- ---- Donors (1 missing code) -----------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'donors.grants.update', 'donors', 'grants', 'update', 'Update donor grants')
ON CONFLICT DO NOTHING;

-- ---- Projects (1 missing code) ---------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'projects.interventionareas.delete', 'projects', 'interventionareas', 'delete', 'Delete intervention areas')
ON CONFLICT DO NOTHING;

-- ---- Reports (2 missing codes) ---------------------------------------
INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'reports.generated.create', 'reports', 'generated', 'create', 'Generate system reports'),
    (gen_random_uuid(), 'reports.schedules.delete', 'reports', 'schedules', 'delete', 'Delete report schedules')
ON CONFLICT DO NOTHING;
