-- =============================================================
-- 1031: Monitoring module permissions (SuperAdmin platform only)
-- =============================================================

INSERT INTO identity.permissions (id, code, module, resource, action, display_name)
VALUES
    (gen_random_uuid(), 'monitoring.incidents.view',    'monitoring', 'incidents',  'view',   'View system incidents'),
    (gen_random_uuid(), 'monitoring.incidents.manage',  'monitoring', 'incidents',  'manage', 'Acknowledge, assign, resolve and annotate incidents'),
    (gen_random_uuid(), 'monitoring.health.view',       'monitoring', 'health',     'view',   'View platform and tenant system health'),
    (gen_random_uuid(), 'monitoring.thresholds.manage', 'monitoring', 'thresholds', 'manage', 'Configure proactive alert thresholds')
ON CONFLICT DO NOTHING;

-- Assign monitoring permissions to existing SuperAdmin / PlatformAdmin roles (idempotent)
INSERT INTO identity.role_permissions (id, role_id, permission_id)
SELECT gen_random_uuid(), r.id, p.id
FROM identity.roles r
CROSS JOIN identity.permissions p
WHERE LOWER(r.name) IN ('superadmin', 'platformadmin')
  AND p.module = 'monitoring'
ON CONFLICT DO NOTHING;
