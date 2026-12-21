-- Üye silme özelliği için backend rolüne silme izni verir.
-- 01_schema.sql'den sonra, Supabase SQL Editor'da postgres rolüyle bir kez çalıştırın.
-- Ders kayıtlarında (enrollments) DELETE izni zaten vardı; üye ve aidat tabloları için eklenir.
GRANT DELETE ON studio.members TO studio_backend;
GRANT DELETE ON studio.membership_dues TO studio_backend;
