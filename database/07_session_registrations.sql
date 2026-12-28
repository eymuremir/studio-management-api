-- Üye–oturum kayıtlarını ve saat çakışması kuralını ekler.
-- 01_schema.sql'den sonra, Supabase SQL Editor'da postgres rolüyle bir kez çalıştırın.
BEGIN;
-- Çoktan çoğa ilişki: bir üye çok oturuma, bir oturum çok üyeye bağlanabilir.
-- İki alanlı birincil anahtar, aynı üyenin aynı oturuma iki kez yazılmasını engeller.
CREATE TABLE studio.session_registrations (
    session_id integer NOT NULL REFERENCES studio.sessions(id),
    member_id integer NOT NULL REFERENCES studio.members(id),
    PRIMARY KEY (session_id, member_id)
);
-- Üye silinirken o üyenin kayıtlarını hızlı bulmak için.
CREATE INDEX session_registrations_member_idx ON studio.session_registrations (member_id);

-- Aynı tarih ve saatte bir salonda veya bir eğitmende tek oturum olabilir.
-- Kontrol önce serviste yapılır; iki istek aynı anda gelirse son güvence bu kurallardır.
CREATE UNIQUE INDEX sessions_room_slot_idx ON studio.sessions (session_date, start_time, room_id);
CREATE UNIQUE INDEX sessions_trainer_slot_idx ON studio.sessions (session_date, start_time, trainer_id);

-- Diğer tablolarla aynı güvenlik: yalnızca backend rolü erişir.
REVOKE ALL ON studio.session_registrations FROM PUBLIC;
GRANT SELECT, INSERT, DELETE ON studio.session_registrations TO studio_backend;
ALTER TABLE studio.session_registrations ENABLE ROW LEVEL SECURITY;
ALTER TABLE studio.session_registrations FORCE ROW LEVEL SECURITY;
CREATE POLICY backend_access ON studio.session_registrations FOR ALL TO studio_backend USING (true) WITH CHECK (true);
COMMIT;
