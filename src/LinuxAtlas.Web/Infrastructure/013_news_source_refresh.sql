UPDATE linuxatlas.news_sources SET name='Planet KDE',feed_url='https://planet.kde.org/index.xml',website_url='https://planet.kde.org/',last_status='never',last_error='',next_check_at=now(),etag='',last_modified='' WHERE name='KDE.news';
INSERT INTO linuxatlas.news_sources(id,name,feed_url,website_url,language,cadence_minutes) VALUES
 ('01994000-0000-7000-8000-000000000006','This Week in GNOME','https://thisweek.gnome.org/index.xml','https://thisweek.gnome.org/','en',360),
 ('01994000-0000-7000-8000-000000000007','GNOME Planet','https://planet.gnome.org/atom.xml','https://planet.gnome.org/','en',360),
 ('01994000-0000-7000-8000-000000000008','Debian News','https://www.debian.org/News/news','https://www.debian.org/News/','en',720)
ON CONFLICT(feed_url) DO NOTHING;
INSERT INTO linuxatlas.schema_versions(version) VALUES(13);
