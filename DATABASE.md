# 表结构与 API 契约

## 数据表（全部位于 linuxatlas Schema）

|表|主键 / 关键字段|约束与用途|
|---|---|---|
|schema_versions|version, applied_at|迁移历史|
|admins|id UUID, username, password_hash, session_version, role, display_name, email|用户名唯一，哈希密码；admin/editor/publisher/both角色|
|applications|id UUID, name, slug, summary, description, website_url, icon_url, license, status, revision, created_at, updated_at|slug唯一，draft/published，revision乐观锁|
|categories|id UUID, name, slug|slug唯一|
|application_categories|application_id + category_id|复合主键、多对多；分类被引用不可删除|
|channels|id UUID, application_id, name, package_type, version, source_url, install_command, sort_order|归属应用，一对多|
|audit_logs|id UUID, actor_id, action, entity_id, occurred_at|操作人和实体标识；不记录密码或全文内容|
|contents|id UUID, kind, slug, title, body, links JSONB, screenshots JSONB, source_url, source_published_at, status, revision|资讯/指南/发行版/桌面环境/页面；kind+slug唯一，来源与本站发布时间分开；最多60张资料图|
|application_metadata|application_id UUID, source_url, checked_at, developer, screenshots JSONB, license_detail|应用外键兼主键，来源元数据快照|
|feedback|id UUID, name, email, subject, message, status, created_at|访客反馈，new/done状态|
|site_settings|id=1, operator_name, contact_email, feedback_url, 社群链接、二维码、双语加入说明、revision|站点公开与社区配置，单行及乐观锁|
|news_sources|id, name, feed_url, cadence_minutes, ETag/Last-Modified, next_check_at, status|经管理员认可的 RSS/Atom 来源与低频抓取状态|
|news_candidates|id, source_id, external_id, title, summary, url, published_at, status, content_id|自动采集候选；pending/imported/rejected，不直接公开|
|locales|code, name, native_name, enabled, sort_order|可用语言注册表；目前zh-CN、en|
|category_translations|category_id + locale, name|分类译文，复合主键|
|application_translations|application_id + locale, name, summary, description|软件译文；基础记录保持中文回退|
|content_translations|content_id + locale, title, summary, body, topic, links|资讯、指南、发行版和页面译文|
|contributor_applications|id, name, email, desired_role, motivation, status, review fields|公开申请与管理员审核记录|
|contributor_invites|id, application_id, token_hash, expires_at, used_at|只存令牌SHA-256摘要；一次使用、7天失效|
|submissions|id, kind, entity_id, author_id, status, review fields|投稿者自己的软件/资讯草稿及审核状态|
|software_sources|id, application_id, source_type, url, cadence_minutes, ETag/指纹/状态|管理员核准的 HTTPS 版本来源与低频检查状态|
|software_release_snapshots|id, source_id, version, packages, architectures, fingerprint|不可变检测快照与证据|
|update_candidates|id, application_id, candidate_version, confidence, status|必须人工批准或拒绝的版本候选|
|update_reports|id, application_id, evidence_url, status|访客纠错和处理记录|
|ai_provider_configs / ai_runs|提供商端点、模型、密钥环境变量名、预算与调用日志|不保存明文 Key；缓存和每日预算控制|

UUID采用.NET UUID v7。时间用timestamptz，接口时间为UTC。包类型使用字符串便于新增渠道。软件包版本是来源记录的属性，不推断所有渠道共享同一版本。软件与分类更新在事务内同步审计；更新安装来源会整体替换当前软件的来源列表。

当前结构版本为15。第11号迁移新增资讯候选箱与社区字段，第12号建立8套官方桌面图库基线，第13至15号更新 KDE/GNOME/Debian 来源、RSS 内容协商及加入页面内容；不删除既有业务表。

`application_metadata.support_level` 使用可校验值 `native`、`official-web`、`compatibility`、`unavailable`；`platform_notes` 为按语言键组织的JSON。公开API接受 `lang=en` 或 `lang=zh-CN`，缺少译文时回退基础中文记录。添加第三种语言只需注册locale并写翻译行，不需要给业务表新增语言列。

## 数据库权限

初始化连接需要创建Schema及表的权限。长期运行账号只授予该Schema的USAGE及所需表的SELECT/INSERT/UPDATE/DELETE；迁移由独立迁移账号执行。密码由运维安全创建，下例不包含任何真实密码：

```sql
-- 先由数据库管理员创建 atlas_runtime 登录角色，并安全配置密码
GRANT USAGE ON SCHEMA linuxatlas TO atlas_runtime;
GRANT SELECT,INSERT,UPDATE,DELETE ON linuxatlas.applications,linuxatlas.categories,
  linuxatlas.application_categories,linuxatlas.channels,linuxatlas.admins TO atlas_runtime;
GRANT SELECT,INSERT ON linuxatlas.audit_logs TO atlas_runtime;
GRANT SELECT ON linuxatlas.schema_versions TO atlas_runtime;
GRANT SELECT,INSERT,UPDATE,DELETE ON linuxatlas.contents,linuxatlas.application_metadata,
  linuxatlas.feedback,linuxatlas.site_settings TO atlas_runtime;
GRANT SELECT,INSERT,UPDATE,DELETE ON linuxatlas.locales,linuxatlas.category_translations,
  linuxatlas.application_translations,linuxatlas.content_translations TO atlas_runtime;
GRANT SELECT,INSERT,UPDATE,DELETE ON linuxatlas.contributor_applications,
  linuxatlas.contributor_invites,linuxatlas.submissions TO atlas_runtime;
```

## API

0.2新增内容、来源元数据、反馈、站点设置与RSS接口见 [内容运营说明](CONTENT-OPERATIONS.md)。迁移按SQL文件名前缀排序，已记录的版本不重复执行；内容导入按slug跳过现有记录，不覆盖人工编辑。

JSON字段camelCase；成功单资源直接返回对象；列表是 `{items,total,page,pageSize}`。错误为Problem Details，HTTP状态码有意义。写请求必须携带 `X-CSRF-TOKEN`；从GET `/api/v1/auth/csrf` 获取token并保留同源Cookie。登录和退出后重新获取token。

|方法|路径|用途|
|---|---|---|
|GET|/api/v1/categories|公开分类|
|GET|/api/v1/applications?q=&category=&page=1|已发布软件，category为slug|
|GET|/api/v1/applications/{slug}|已发布详情|
|GET|/api/v1/auth/csrf|获取CSRF token|
|POST|/api/v1/auth/login|username,password|
|GET|/api/v1/auth/me|当前管理员|
|POST|/api/v1/auth/logout|退出|
|POST|/api/v1/auth/password|currentPassword,newPassword|
|GET|/api/v1/admin/applications|包括草稿，支持同样筛选|
|GET|/api/v1/admin/applications/{id}|管理详情|
|POST|/api/v1/admin/applications|新建|
|PUT|/api/v1/admin/applications/{id}|全量更新，If-Match请求头填revision|
|POST|/api/v1/admin/categories|新建分类|
|PUT|/api/v1/admin/categories/{id}|编辑分类|
|DELETE|/api/v1/admin/categories/{id}|删除未使用分类|
|GET|/api/v1/admin/audit|最近100条审计|
|POST|/api/v1/contributors/apply|公开申请投稿角色|
|POST|/api/v1/contributors/activate|用一次性令牌建立投稿账号|
|GET|/api/v1/contributor/submissions|投稿者查看自己的审核状态|
|POST|/api/v1/contributor/content|editor/both提交资讯草稿|
|POST|/api/v1/contributor/applications|publisher/both提交软件草稿|
|GET/PUT|/api/v1/admin/contributors/applications|管理员查看及批准/拒绝申请|
|GET/PUT|/api/v1/admin/contributors/submissions|管理员查看及批准/拒绝投稿|
|GET|/api/v1/admin/news-collector/sources|查看资讯源健康状态|
|GET|/api/v1/admin/news-collector/candidates|查看待审核候选|
|POST|/api/v1/admin/news-collector/collect|立即检查全部启用来源|
|POST|/api/v1/admin/news-collector/candidates/{id}/import|导入为资讯草稿|
|POST|/api/v1/admin/news-collector/candidates/{id}/reject|忽略候选|
|POST|/api/v1/admin/desktops/sync-galleries|从官方页面同步桌面图库；不足20张时保留现有基线|

新建/编辑软件请求示例（示意数据，不自动写入）：

```json
{
  "name": "Example App",
  "slug": "example-app",
  "summary": "简短用途说明",
  "description": "纯文本详情",
  "websiteUrl": "https://example.com",
  "iconUrl": "",
  "license": "MIT",
  "status": "draft",
  "screenshots": ["https://example.com/screenshots/main.png"],
  "categoryIds": [],
  "channels": [
    {
      "name": "官方网站",
      "packageType": "appimage",
      "version": "",
      "sourceUrl": "https://example.com/download",
      "installCommand": ""
    }
  ]
}
```

GET详情增加id、revision、updatedAt、categories（id/name/slug对象数组）。创建返回201和id，编辑返回204。错误：400输入/CSRF错误、401未登录、404不存在或未发布、409slug重复/分类引用/编辑冲突、428缺少If-Match、429登录限流、500数据库或服务异常。前端不把接口字符串插入未转义HTML。
