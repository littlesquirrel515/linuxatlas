UPDATE linuxatlas.software_sources SET next_check_at=now(),last_status='never',last_error='',updated_at=now();
INSERT INTO linuxatlas.schema_versions(version) VALUES(9);
