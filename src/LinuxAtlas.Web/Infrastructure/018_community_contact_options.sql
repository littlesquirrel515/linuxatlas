ALTER TABLE linuxatlas.site_settings
 ADD COLUMN wechat_friend_qr_url text NOT NULL DEFAULT '',
 ADD COLUMN qq_id varchar(20) NOT NULL DEFAULT '',
 ADD COLUMN qq_group_id varchar(20) NOT NULL DEFAULT '';
INSERT INTO linuxatlas.schema_versions(version) VALUES(18);
