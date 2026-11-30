CREATE TABLE linuxatlas.contents (
 id uuid PRIMARY KEY, kind varchar(20) NOT NULL CHECK(kind IN ('news','guide','page','distro')),
 slug varchar(100) NOT NULL, title varchar(200) NOT NULL, summary varchar(500) NOT NULL,
 body text NOT NULL, topic varchar(60) NOT NULL DEFAULT '', source_url text NOT NULL DEFAULT '',
 source_name varchar(120) NOT NULL DEFAULT '', source_published_at timestamptz,
 links jsonb NOT NULL DEFAULT '[]', related_application_id uuid REFERENCES linuxatlas.applications(id) ON DELETE SET NULL,
 status varchar(20) NOT NULL CHECK(status IN ('draft','published')),
 revision integer NOT NULL DEFAULT 1, published_at timestamptz, updated_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(kind,slug)
);
CREATE INDEX ix_contents_listing ON linuxatlas.contents(kind,status,published_at DESC);
CREATE TABLE linuxatlas.application_metadata (
 application_id uuid PRIMARY KEY REFERENCES linuxatlas.applications(id) ON DELETE CASCADE,
 source_url text NOT NULL, checked_at timestamptz NOT NULL, developer text NOT NULL DEFAULT '',
 screenshots jsonb NOT NULL DEFAULT '[]', license_detail text NOT NULL DEFAULT ''
);
CREATE TABLE linuxatlas.feedback (
 id uuid PRIMARY KEY, name varchar(100) NOT NULL, email varchar(254) NOT NULL DEFAULT '',
 subject varchar(200) NOT NULL, message text NOT NULL, status varchar(20) NOT NULL DEFAULT 'new' CHECK(status IN ('new','done')),
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_feedback_created ON linuxatlas.feedback(created_at DESC);
CREATE TABLE linuxatlas.site_settings (
 id integer PRIMARY KEY CHECK(id=1), operator_name varchar(160) NOT NULL DEFAULT 'Linux Atlas 项目团队',
 contact_email varchar(254) NOT NULL DEFAULT '', feedback_url text NOT NULL DEFAULT '', revision integer NOT NULL DEFAULT 1
);
INSERT INTO linuxatlas.site_settings(id) VALUES(1);
INSERT INTO linuxatlas.schema_versions(version) VALUES(2);
