CREATE TABLE linuxatlas.locales (
 code varchar(10) PRIMARY KEY,
 name varchar(60) NOT NULL,
 native_name varchar(60) NOT NULL,
 enabled boolean NOT NULL DEFAULT true,
 sort_order integer NOT NULL DEFAULT 0
);
INSERT INTO linuxatlas.locales(code,name,native_name,sort_order) VALUES
 ('zh-CN','Simplified Chinese','简体中文',0),('en','English','English',1);

CREATE TABLE linuxatlas.category_translations (
 category_id uuid NOT NULL REFERENCES linuxatlas.categories(id) ON DELETE CASCADE,
 locale varchar(10) NOT NULL REFERENCES linuxatlas.locales(code),
 name varchar(100) NOT NULL,
 PRIMARY KEY(category_id,locale)
);
CREATE TABLE linuxatlas.application_translations (
 application_id uuid NOT NULL REFERENCES linuxatlas.applications(id) ON DELETE CASCADE,
 locale varchar(10) NOT NULL REFERENCES linuxatlas.locales(code),
 name varchar(160) NOT NULL,
 summary varchar(400) NOT NULL,
 description text NOT NULL,
 PRIMARY KEY(application_id,locale)
);
CREATE TABLE linuxatlas.content_translations (
 content_id uuid NOT NULL REFERENCES linuxatlas.contents(id) ON DELETE CASCADE,
 locale varchar(10) NOT NULL REFERENCES linuxatlas.locales(code),
 title varchar(200) NOT NULL,
 summary varchar(500) NOT NULL,
 body text NOT NULL,
 topic varchar(60) NOT NULL DEFAULT '',
 links jsonb NOT NULL DEFAULT '[]',
 PRIMARY KEY(content_id,locale)
);
ALTER TABLE linuxatlas.application_metadata
 ADD COLUMN support_level varchar(24) NOT NULL DEFAULT 'native'
   CHECK(support_level IN ('native','official-web','compatibility','unavailable')),
 ADD COLUMN platform_notes jsonb NOT NULL DEFAULT '{}'::jsonb;
CREATE INDEX ix_application_translations_search ON linuxatlas.application_translations(locale,name);
INSERT INTO linuxatlas.schema_versions(version) VALUES(3);
