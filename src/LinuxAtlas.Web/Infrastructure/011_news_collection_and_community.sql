ALTER TABLE linuxatlas.site_settings
 ADD COLUMN wechat_id varchar(100) NOT NULL DEFAULT '',
 ADD COLUMN telegram_url text NOT NULL DEFAULT '',
 ADD COLUMN knowledge_planet_url text NOT NULL DEFAULT '',
 ADD COLUMN knowledge_planet_qr_url text NOT NULL DEFAULT '',
 ADD COLUMN join_summary_zh varchar(1000) NOT NULL DEFAULT 'Linux Atlas 欢迎编辑、开发者、发行版用户和软件维护者参与。你可以从投稿、纠错或提供可靠资料开始。',
 ADD COLUMN join_summary_en varchar(1000) NOT NULL DEFAULT 'Linux Atlas welcomes editors, developers, distribution users and software maintainers. Start by contributing, correcting a listing, or sharing reliable sources.';

CREATE TABLE linuxatlas.news_sources (
 id uuid PRIMARY KEY, name varchar(160) NOT NULL, feed_url text NOT NULL UNIQUE, website_url text NOT NULL,
 language varchar(20) NOT NULL DEFAULT 'en', enabled boolean NOT NULL DEFAULT true,
 cadence_minutes integer NOT NULL DEFAULT 360 CHECK(cadence_minutes BETWEEN 60 AND 10080),
 etag text NOT NULL DEFAULT '', last_modified text NOT NULL DEFAULT '', last_checked_at timestamptz,
 next_check_at timestamptz NOT NULL DEFAULT now(), last_status varchar(20) NOT NULL DEFAULT 'never'
 CHECK(last_status IN ('never','unchanged','imported','failed')), last_error varchar(500) NOT NULL DEFAULT '',
 created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_news_sources_due ON linuxatlas.news_sources(enabled,next_check_at);

CREATE TABLE linuxatlas.news_candidates (
 id uuid PRIMARY KEY, source_id uuid NOT NULL REFERENCES linuxatlas.news_sources(id) ON DELETE CASCADE,
 external_id varchar(500) NOT NULL, title varchar(300) NOT NULL, summary varchar(1200) NOT NULL DEFAULT '',
 url text NOT NULL, author varchar(160) NOT NULL DEFAULT '', published_at timestamptz,
 status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','imported','rejected')),
 content_id uuid REFERENCES linuxatlas.contents(id) ON DELETE SET NULL,
 created_at timestamptz NOT NULL DEFAULT now(), reviewed_at timestamptz,
 UNIQUE(source_id,external_id)
);
CREATE INDEX ix_news_candidates_queue ON linuxatlas.news_candidates(status,published_at DESC,created_at DESC);

INSERT INTO linuxatlas.news_sources(id,name,feed_url,website_url,language,cadence_minutes) VALUES
 ('01994000-0000-7000-8000-000000000001','OMG! Ubuntu!','https://www.omgubuntu.co.uk/feed','https://www.omgubuntu.co.uk/','en',180),
 ('01994000-0000-7000-8000-000000000002','Ubuntu Blog','https://ubuntu.com/blog/feed','https://ubuntu.com/blog','en',360),
 ('01994000-0000-7000-8000-000000000003','Fedora Magazine','https://fedoramagazine.org/feed/','https://fedoramagazine.org/','en',360),
 ('01994000-0000-7000-8000-000000000004','KDE.news','https://dot.kde.org/rss.xml','https://dot.kde.org/','en',360),
 ('01994000-0000-7000-8000-000000000005','Linux Mint Blog','https://blog.linuxmint.com/?feed=rss2','https://blog.linuxmint.com/','en',360)
ON CONFLICT(feed_url) DO NOTHING;

INSERT INTO linuxatlas.contents(id,kind,slug,title,summary,body,topic,status,published_at)
VALUES('01994000-0000-7000-8000-000000000010','page','join','加入 Linux Atlas','把兴趣沉淀成可信的软件资料、资讯线索和社区连接。','## 你可以怎样参与\n\n- 申请成为软件资料或资讯投稿者\n- 报告版本落后、链接失效或资料错误\n- 提供官方截图、安装来源和发行版实测信息\n- 参与中英文翻译与内容审核\n\n我们不要求你一次投入很多时间，从一条可核验的纠错开始就很好。','社区','published',now())
ON CONFLICT(kind,slug) DO NOTHING;
INSERT INTO linuxatlas.content_translations(content_id,locale,title,summary,body,topic)
VALUES('01994000-0000-7000-8000-000000000010','en','Join Linux Atlas','Turn shared interest into trustworthy software profiles, news leads, and community connections.','## Ways to participate\n\n- Apply as a software or news contributor\n- Report outdated versions, broken links, or incorrect information\n- Share official screenshots, installation sources, and distribution test results\n- Help with Chinese-English translation and review\n\nYou do not need a large time commitment. One verifiable correction is a great start.','Community')
ON CONFLICT(content_id,locale) DO NOTHING;

INSERT INTO linuxatlas.schema_versions(version) VALUES(11);
