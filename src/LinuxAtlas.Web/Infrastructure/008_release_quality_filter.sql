UPDATE linuxatlas.update_candidates
SET status='rejected',review_note='System: replaced by stable-release filtering after initial monitor verification.',reviewed_at=now()
WHERE status='pending' AND source_id IN (SELECT id FROM linuxatlas.software_sources);

UPDATE linuxatlas.software_sources
SET last_fingerprint='',last_status='never',last_error='',next_check_at=now(),updated_at=now();

INSERT INTO linuxatlas.schema_versions(version) VALUES(8);
