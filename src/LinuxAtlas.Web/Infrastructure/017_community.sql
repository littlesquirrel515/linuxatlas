CREATE TABLE linuxatlas.community_posts (
 id uuid PRIMARY KEY,
 parent_id uuid REFERENCES linuxatlas.community_posts(id),
 locale varchar(20) NOT NULL CHECK(locale IN ('zh-CN','en')),
 category varchar(20) NOT NULL CHECK(category IN ('question','experience','recommendation')),
 author_name varchar(80) NOT NULL,
 title varchar(160) NOT NULL DEFAULT '',
 body varchar(4000) NOT NULL,
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','published','rejected')),
 revision integer NOT NULL DEFAULT 1,
 created_at timestamptz NOT NULL DEFAULT now(),
 reviewed_at timestamptz
);
CREATE INDEX ix_community_public ON linuxatlas.community_posts(status,parent_id,created_at DESC);
INSERT INTO linuxatlas.schema_versions(version) VALUES(17);
