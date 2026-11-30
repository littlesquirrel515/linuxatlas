UPDATE linuxatlas.software_sources
SET source_type='rss',url=url||'/releases.atom',last_status='never',last_error='',next_check_at=now(),updated_at=now()
WHERE source_type='github-releases' AND url LIKE 'https://github.com/%' AND url NOT LIKE '%/releases.atom';

INSERT INTO linuxatlas.schema_versions(version) VALUES(7);
