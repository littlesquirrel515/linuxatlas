ALTER TABLE linuxatlas.contents DROP CONSTRAINT contents_kind_check;
ALTER TABLE linuxatlas.contents ADD CONSTRAINT contents_kind_check CHECK(kind IN ('news','guide','page','distro','desktop'));

CREATE TABLE linuxatlas.software_sources (
 id uuid PRIMARY KEY,
 application_id uuid NOT NULL REFERENCES linuxatlas.applications(id) ON DELETE CASCADE,
 source_type varchar(32) NOT NULL CHECK(source_type IN ('github-releases','rss','flathub','http-metadata')),
 url text NOT NULL,
 enabled boolean NOT NULL DEFAULT true,
 cadence_minutes integer NOT NULL DEFAULT 10080 CHECK(cadence_minutes BETWEEN 60 AND 525600),
 parser_config jsonb NOT NULL DEFAULT '{}'::jsonb,
 etag text NOT NULL DEFAULT '',
 last_modified text NOT NULL DEFAULT '',
 last_fingerprint varchar(64) NOT NULL DEFAULT '',
 last_checked_at timestamptz,
 next_check_at timestamptz NOT NULL DEFAULT now(),
 last_status varchar(24) NOT NULL DEFAULT 'never' CHECK(last_status IN ('never','unchanged','changed','candidate','failed')),
 last_error text NOT NULL DEFAULT '',
 created_at timestamptz NOT NULL DEFAULT now(),
 updated_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(application_id,url)
);
CREATE INDEX ix_software_sources_due ON linuxatlas.software_sources(enabled,next_check_at);

CREATE TABLE linuxatlas.software_release_snapshots (
 id uuid PRIMARY KEY,
 source_id uuid NOT NULL REFERENCES linuxatlas.software_sources(id) ON DELETE CASCADE,
 version varchar(160) NOT NULL DEFAULT '',
 published_at timestamptz,
 package_types jsonb NOT NULL DEFAULT '[]'::jsonb,
 architectures jsonb NOT NULL DEFAULT '[]'::jsonb,
 fingerprint varchar(64) NOT NULL,
 evidence_url text NOT NULL,
 excerpt_hash varchar(64) NOT NULL DEFAULT '',
 collected_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(source_id,fingerprint)
);
CREATE INDEX ix_release_snapshots_source ON linuxatlas.software_release_snapshots(source_id,collected_at DESC);

CREATE TABLE linuxatlas.update_candidates (
 id uuid PRIMARY KEY,
 application_id uuid NOT NULL REFERENCES linuxatlas.applications(id) ON DELETE CASCADE,
 source_id uuid REFERENCES linuxatlas.software_sources(id) ON DELETE SET NULL,
 current_version varchar(160) NOT NULL DEFAULT '',
 candidate_version varchar(160) NOT NULL DEFAULT '',
 diff jsonb NOT NULL DEFAULT '{}'::jsonb,
 confidence numeric(4,3) NOT NULL DEFAULT 0 CHECK(confidence BETWEEN 0 AND 1),
 detection_method varchar(40) NOT NULL,
 evidence_url text NOT NULL,
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','approved','rejected')),
 review_note text NOT NULL DEFAULT '',
 reviewed_by uuid REFERENCES linuxatlas.admins(id),
 reviewed_at timestamptz,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX ux_update_candidates_pending ON linuxatlas.update_candidates(application_id,candidate_version,evidence_url) WHERE status='pending';
CREATE INDEX ix_update_candidates_review ON linuxatlas.update_candidates(status,created_at DESC);

CREATE TABLE linuxatlas.update_reports (
 id uuid PRIMARY KEY,
 application_id uuid NOT NULL REFERENCES linuxatlas.applications(id) ON DELETE CASCADE,
 reported_version varchar(160) NOT NULL DEFAULT '',
 evidence_url text NOT NULL DEFAULT '',
 note text NOT NULL DEFAULT '',
 reporter_email varchar(254) NOT NULL DEFAULT '',
 reporter_ip_hash varchar(64) NOT NULL DEFAULT '',
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','checking','resolved','rejected')),
 review_note text NOT NULL DEFAULT '',
 reviewed_by uuid REFERENCES linuxatlas.admins(id),
 reviewed_at timestamptz,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_update_reports_review ON linuxatlas.update_reports(status,created_at DESC);

CREATE TABLE linuxatlas.ai_provider_configs (
 id uuid PRIMARY KEY,
 name varchar(100) UNIQUE NOT NULL,
 base_url text NOT NULL,
 model varchar(160) NOT NULL,
 secret_name varchar(160) NOT NULL,
 enabled boolean NOT NULL DEFAULT false,
 max_input_chars integer NOT NULL DEFAULT 12000 CHECK(max_input_chars BETWEEN 1000 AND 100000),
 max_output_tokens integer NOT NULL DEFAULT 800 CHECK(max_output_tokens BETWEEN 100 AND 8000),
 daily_request_budget integer NOT NULL DEFAULT 20 CHECK(daily_request_budget BETWEEN 0 AND 10000),
 created_at timestamptz NOT NULL DEFAULT now(),
 updated_at timestamptz NOT NULL DEFAULT now()
);
INSERT INTO linuxatlas.ai_provider_configs(id,name,base_url,model,secret_name,enabled) VALUES
 ('0199ffff-0000-7000-8000-000000000001','DeepSeek','https://api.deepseek.com','deepseek-v4-flash','AI_DEEPSEEK_API_KEY',false),
 ('0199ffff-0000-7000-8000-000000000002','Qwen','https://dashscope.aliyuncs.com/compatible-mode/v1','qwen-plus','AI_QWEN_API_KEY',false);

CREATE TABLE linuxatlas.ai_runs (
 id uuid PRIMARY KEY,
 provider_config_id uuid REFERENCES linuxatlas.ai_provider_configs(id) ON DELETE SET NULL,
 source_id uuid REFERENCES linuxatlas.software_sources(id) ON DELETE SET NULL,
 input_hash varchar(64) NOT NULL,
 prompt_version varchar(40) NOT NULL,
 model varchar(160) NOT NULL,
 input_tokens integer NOT NULL DEFAULT 0,
 output_tokens integer NOT NULL DEFAULT 0,
 status varchar(24) NOT NULL CHECK(status IN ('succeeded','failed','skipped-budget','skipped-cache')),
 response_hash varchar(64) NOT NULL DEFAULT '',
 error text NOT NULL DEFAULT '',
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_ai_runs_budget ON linuxatlas.ai_runs(provider_config_id,created_at DESC);
CREATE INDEX ix_ai_runs_cache ON linuxatlas.ai_runs(input_hash,prompt_version,status);

INSERT INTO linuxatlas.schema_versions(version) VALUES(6);
