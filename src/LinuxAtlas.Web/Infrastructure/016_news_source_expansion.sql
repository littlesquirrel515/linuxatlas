-- Tiered daily-news coverage: established Linux media plus primary project/distribution sources.
-- All feeds were checked as parseable RSS/Atom and below the NewsCollector 2 MB fetch limit on 2026-09-19.
INSERT INTO linuxatlas.news_sources(id,name,feed_url,website_url,language,cadence_minutes) VALUES
 ('019a4200-0000-7000-8000-000000000001','Phoronix','https://www.phoronix.com/rss.php','https://www.phoronix.com/','en',180),
 ('019a4200-0000-7000-8000-000000000002','It''s FOSS','https://itsfoss.com/rss/','https://itsfoss.com/','en',180),
 ('019a4200-0000-7000-8000-000000000003','9to5Linux','https://9to5linux.com/feed/','https://9to5linux.com/','en',240),
 ('019a4200-0000-7000-8000-000000000004','DebugPoint','https://www.debugpoint.com/feed/','https://www.debugpoint.com/','en',360),
 ('019a4200-0000-7000-8000-000000000005','Arch Linux News','https://archlinux.org/feeds/news/','https://archlinux.org/news/','en',360),
 ('019a4200-0000-7000-8000-000000000006','openSUSE News','https://news.opensuse.org/feed/','https://news.opensuse.org/','en',360),
 ('019a4200-0000-7000-8000-000000000007','Snapcraft Blog','https://snapcraft.io/blog/feed','https://snapcraft.io/blog','en',720),
 ('019a4200-0000-7000-8000-000000000008','The Document Foundation Blog','https://blog.documentfoundation.org/feed/','https://blog.documentfoundation.org/','en',720),
 ('019a4200-0000-7000-8000-000000000009','kernel.org Releases','https://www.kernel.org/feeds/kdist.xml','https://www.kernel.org/','en',360),
 ('019a4200-0000-7000-8000-000000000010','DistroWatch News','https://distrowatch.com/news/dwd.xml','https://distrowatch.com/','en',360)
ON CONFLICT(feed_url) DO NOTHING;

INSERT INTO linuxatlas.schema_versions(version) VALUES(16);
