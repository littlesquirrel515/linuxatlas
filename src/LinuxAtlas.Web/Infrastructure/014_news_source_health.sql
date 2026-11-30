-- This Week in GNOME's complete feed currently exceeds the intentionally conservative 2 MB fetch limit.
-- GNOME Planet remains enabled, so GNOME project news is still represented without relaxing the safety budget.
UPDATE linuxatlas.news_sources SET enabled=false,last_error='Feed exceeds the 2 MB safety limit; GNOME Planet remains enabled.' WHERE name='This Week in GNOME';
UPDATE linuxatlas.news_sources SET next_check_at=now(),last_status='never',last_error='',etag='',last_modified='' WHERE name='Debian News';
INSERT INTO linuxatlas.schema_versions(version) VALUES(14);
