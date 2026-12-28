-- Salon, eğitmen ve ders türü için ekleme, ad güncelleme ve silme izinleri.
-- 01_schema.sql'den sonra, Supabase SQL Editor'da postgres rolüyle bir kez çalıştırın.
-- Bağlı oturumu olan kaydın silinmesini tablolardaki REFERENCES kuralı zaten engeller.
GRANT INSERT, DELETE ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT UPDATE (name) ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT USAGE, SELECT ON SEQUENCE studio.rooms_id_seq, studio.trainers_id_seq, studio.lesson_types_id_seq TO studio_backend;
