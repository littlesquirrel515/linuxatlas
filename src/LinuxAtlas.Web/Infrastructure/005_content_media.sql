ALTER TABLE linuxatlas.contents
 ADD COLUMN screenshots jsonb NOT NULL DEFAULT '[]'::jsonb;

INSERT INTO linuxatlas.schema_versions(version) VALUES(5);
