UPDATE linuxatlas.software_sources
SET etag='',last_modified='',last_fingerprint='',last_status='never',last_error='',next_check_at=now(),updated_at=now();
INSERT INTO linuxatlas.schema_versions(version) VALUES(10);
