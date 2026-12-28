-- Oturum silme için backend rolüne izin verir.
-- Ders kaydı (enrollments) silme izni 01_schema.sql'de zaten vardı.
-- 01_schema.sql'den sonra, Supabase SQL Editor'da postgres rolüyle bir kez çalıştırın.
GRANT DELETE ON studio.sessions TO studio_backend;
