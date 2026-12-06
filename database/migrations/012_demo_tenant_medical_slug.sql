-- Align demo tenant slug/name with MedTax branding (existing databases seeded as demo-hospital).
UPDATE tenant.Tenants
SET Slug = N'demo-medical', Name = N'Demo Medical'
WHERE Id = '11111111-1111-1111-1111-111111111111'
  AND Slug = N'demo-hospital';
GO