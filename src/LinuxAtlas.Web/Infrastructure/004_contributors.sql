ALTER TABLE linuxatlas.admins ADD COLUMN role varchar(20) NOT NULL DEFAULT 'admin' CHECK(role IN ('admin','editor','publisher','both'));
ALTER TABLE linuxatlas.admins ADD COLUMN display_name varchar(100) NOT NULL DEFAULT '';
ALTER TABLE linuxatlas.admins ADD COLUMN email varchar(254) NOT NULL DEFAULT '';
CREATE TABLE linuxatlas.contributor_applications(
 id uuid PRIMARY KEY,name varchar(100) NOT NULL,email varchar(254) NOT NULL,
 desired_role varchar(20) NOT NULL CHECK(desired_role IN ('editor','publisher','both')),
 portfolio_url text NOT NULL DEFAULT '',motivation text NOT NULL,
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','approved','rejected')),
 review_note text NOT NULL DEFAULT '',reviewed_by uuid REFERENCES linuxatlas.admins(id),reviewed_at timestamptz,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_contributor_applications_status ON linuxatlas.contributor_applications(status,created_at DESC);
CREATE TABLE linuxatlas.contributor_invites(
 id uuid PRIMARY KEY,application_id uuid NOT NULL REFERENCES linuxatlas.contributor_applications(id) ON DELETE CASCADE,
 token_hash varchar(64) UNIQUE NOT NULL,expires_at timestamptz NOT NULL,used_at timestamptz
);
CREATE TABLE linuxatlas.submissions(
 id uuid PRIMARY KEY,kind varchar(20) NOT NULL CHECK(kind IN ('content','application')),
 entity_id uuid NOT NULL,author_id uuid NOT NULL REFERENCES linuxatlas.admins(id),
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','approved','rejected')),
 review_note text NOT NULL DEFAULT '',reviewed_by uuid REFERENCES linuxatlas.admins(id),reviewed_at timestamptz,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_submissions_review ON linuxatlas.submissions(status,created_at DESC);
INSERT INTO linuxatlas.schema_versions(version) VALUES(4);
