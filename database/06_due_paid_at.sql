-- Aidatlara ödeme tarihi (paid_at) ekler. Haftalık/aylık tahsilat raporu bu tarihe göre toplar.
-- 01_schema.sql'den sonra, Supabase SQL Editor'da postgres rolüyle bir kez çalıştırın.
BEGIN;
ALTER TABLE studio.membership_dues ADD COLUMN paid_at date;
-- Daha önce ödendi işaretlenmiş kayıtlara bugünün tarihi verilir (geçmiş tarih bilinmiyor).
UPDATE studio.membership_dues
SET paid_at = (CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date
WHERE is_paid AND paid_at IS NULL;
-- Tutarlılık kuralı: ödendi ise tarih dolu, bekliyor ise boş olmak zorunda.
ALTER TABLE studio.membership_dues ADD CONSTRAINT membership_dues_paid_at_check
    CHECK ((is_paid AND paid_at IS NOT NULL) OR (NOT is_paid AND paid_at IS NULL));
-- Rapor sorgusu "ödenmiş ve şu tarih aralığında" diye arar; bu index o aramayı hızlandırır.
CREATE INDEX membership_dues_paid_at_idx ON studio.membership_dues (paid_at) WHERE is_paid;
COMMIT;
-- Not: 01_schema.sql tablo seviyesinde SELECT/INSERT/UPDATE verdiği için yeni kolon için ayrıca izin gerekmez.
