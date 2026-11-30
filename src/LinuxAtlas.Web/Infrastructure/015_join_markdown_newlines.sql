UPDATE linuxatlas.contents SET body=replace(body,E'\\n',E'\n'),updated_at=now(),revision=revision+1 WHERE kind='page' AND slug='join';
UPDATE linuxatlas.content_translations SET body=replace(body,E'\\n',E'\n') WHERE content_id=(SELECT id FROM linuxatlas.contents WHERE kind='page' AND slug='join');
INSERT INTO linuxatlas.schema_versions(version) VALUES(15);
