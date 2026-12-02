# Linux Atlas 0.13 — 工具箱、清单分享与社区交流

本版新增无需注册的本地收藏工具箱（`/saved`）、资料/软件清单分享与导入、审核后公开的话题和回复（`/community`），以及后台社区审核。Schema 17 已应用；354 款软件与 17 个资讯源继续保留。运营流程、功能限制与下一阶段建议见 [社区运营手册](docs/COMMUNITY_OPERATIONS.md)，最新验证见 [项目状态](docs/PROJECT_STATE.md)。

启动本地 Docker：`./Start-Test.ps1`（5081）或 `./Start-Docker.ps1`（5080）。当前开发阶段仍使用 `.env` 配置的远程数据库；手动后台修改会保存到那里。新目录已有忽略的本地 `.env`，公开仓库不应包含它。

让其他 AI Agent 准备日报、收录软件或提交草稿时，使用 [Linux Atlas 内容协作规范](docs/AGENT_PUBLISHING.md)。

## 历史内容扩展：0.11

0.11 将双语目录扩展至 350 款：在已有 ImHex、GHex 基础上新增 Beyond Compare、Meld、KDiff3、P4Merge、Kompare、Diffuse、010 Editor、Okteta、Bless、wxHexEditor 与 REHex，覆盖文件/目录比较、二向/三向合并、补丁审阅、图片差异与十六进制 GUI。开源项目接入每周低频更新监控；商业软件保留官方来源和人工核对。Docker 本机启动、桌面图库、资讯候选箱、加入我们与经济更新监控继续保留；详见 [内容运营说明](CONTENT-OPERATIONS.md) 与 [用户增长方案](PRODUCT-GROWTH-PLAN.md)。

首次部署：依次执行 `--migrate`、`--create-admin`、`--seed-content`。升级现有站点：备份后执行 `--migrate` 与 `--seed-content`，再重启。初始化按slug跳过既有内容，不覆盖管理员修改。

这是实际连接 PostgreSQL 的 .NET 10 应用，包含公开目录和同站点管理后台。旧版 HTML 原型独立保留。本版没有虚构评分、下载量、认证标记或预填软件。

## 功能

|功能|行为|
|---|---|
|软件管理|新增、编辑、草稿、发布、下架；并发版本检查|
|分类管理|新增、编辑、删除；已被软件引用的分类禁止删除|
|软件分类|一个软件可属于多个分类|
|安装来源|每个软件可维护多个来源、包类型（deb/rpm/tar.gz/AppImage/Flatpak/仓库/Web等）、版本、链接与安装命令|
|中英文|独立翻译表、`lang` API参数、界面切换与逐字段回退；后台维护中英文内容|
|兼容状态|区分原生/官方Linux、官方Web、兼容层和暂无官方Linux版|
|Markdown|软件和内容正文支持安全子集、工具栏和实时预览；原始HTML不执行|
|编辑工作台|中英文正文均为左侧编辑、右侧实时预览，窄屏自动改为上下布局|
|主题|默认跟随系统浅色/深色偏好，访客可手动切换并在浏览器中记住选择|
|社区投稿|公开申请资讯投稿者、软件发布者或两者；管理员审核后发放7天一次性邀请|
|审核流|投稿账号只能创建自己的待审核草稿；管理员批准后才公开，拒绝则继续保留草稿|
|产品媒体|支持 HTTPS 或本站 `/media/` 图标与截图；软件和发行版详情提供响应式轮播、缩略图、计数器、键盘切换及原图入口|
|相关推荐|按共同分类自动给出最多6款相关软件|
|公开目录|名称/简介搜索、分类筛选、每页24项、详情页|
|分类导航|桌面端分组固定侧栏、实时软件数量与选中状态；移动端热门横向入口和完整分类弹层|
|桌面环境图鉴|GNOME、KDE Plasma、Xfce、Cinnamon、MATE、LXQt、Budgie、COSMIC 的中英文介绍、列表封面及每项20张官方来源轮播图|
|资讯采集候选箱|后台定时读取7个启用的 RSS/Atom 来源，使用 ETag/Last-Modified 去重；候选必须人工导入草稿，不自动发布或转载全文|
|加入我们|公开中英文参与方式；后台配置微信号、Telegram、知识星球链接和二维码，未配置时不显示虚假账号|
|更新与纠错|访客报告版本落后；后台审核报告、监控来源和更新候选，不自动发布|
|经济监控|每周 Atom/API/元数据检查、ETag/指纹去重、稳定版过滤；DeepSeek/Qwen OpenAI兼容接口仅作预算受控兜底|
|后台账号|管理员登录、登出、修改密码并使旧会话失效|
|审计|保存软件、分类变更、修改密码写入事务内审计日志|
|安全基础|Cookie、CSRF、登录限流、参数化SQL、文本输出转义、生产HTTPS|

软件采用下架保留数据，不提供永久删除软件。图标可使用管理员填写的 HTTPS URL 或本地 `/media/` 路径；种子条目包含来源截图与核对日期。本版不含文件上传、评论、推荐评分、邮件自动发送或收费模块。AI 提供商默认关闭且不保存明文 Key；配置环境变量并在后台启用后才可能按预算调用。

## 项目结构

```text
src/LinuxAtlas.Web/
  Program.cs                    服务组装、Cookie、CSRF、错误处理、启动命令
  Modules/Catalog/Models.cs     输入契约与验证
  Modules/Catalog/Endpoints.cs  公开与管理目录接口
  Modules/Identity/Auth.cs      管理员认证与账号初始化
  Modules/Editorial/           内容、反馈、站点设置、RSS与初始化
  Modules/Contributions/       投稿申请、邀请开通、角色投稿与管理员审核
  Modules/Monitoring/          安全抓取、规则检测、定时协调与更新审核接口
  Modules/AiAssist/            可选 OpenAI 兼容 AI 兜底与调用预算/缓存
  Infrastructure/Database.cs   参数化数据访问与事务
  Infrastructure/001_initial.sql  第一版结构迁移
  Infrastructure/002_editorial.sql  内容运营结构迁移
  Infrastructure/003_localization_and_formats.sql  多语言与平台支持迁移
  Infrastructure/004_contributors.sql  投稿角色、申请、邀请与审核迁移
  Infrastructure/005_content_media.sql  发行版/内容截图字段迁移
  Infrastructure/006_desktops_and_updates.sql  桌面类型、监控、报告、候选与AI配置
  Infrastructure/007-014_*.sql  经济监控、官方图库、资讯采集与社群配置
  Seed/                        经核对的软件与内容初始化数据
  wwwroot/                     实际前台与管理后台
tests/                         端到端及v0.5只读浏览器验证脚本
```

技术选择：C# / .NET 10、ASP.NET Core Minimal APIs、Npgsql 10、PostgreSQL 17+、原生 JavaScript。数据层采用参数化 SQL 和显式 SQL 迁移；目录、内容、投稿、监控和 AI 辅助按模块组织在一个部署项目中，保持模块化单体的低运维成本。尚未引入 OpenSearch、消息队列或微服务。

## 本地运行

当前工作电脑已通过 .NET User Secrets 配置远程数据库连接，可在项目目录运行 `./Start-Configured.ps1`。密钥存放在当前Windows用户的专用配置中，不随源码分发。拷贝到另一台机器时按下面步骤重新配置。当前远程端口无TLS，已根据用户明确授权使用未加密连接；上线前应切换加密连接或私网。

### Docker Desktop 一键运行（当前本机）

项目根目录的私有 `.env` 已按项目所有者要求临时配置为当前远程 PostgreSQL；该文件同时被 `.gitignore` 与 `.dockerignore` 排除，不会进入镜像或版本库。启动脚本依次执行迁移、幂等内容初始化和容器启动：

```powershell
./Start-Docker.ps1
```

浏览 `http://127.0.0.1:5080/`；停止时运行 `./Stop-Docker.ps1`。后续只想启动而不重新构建可使用 `./Start-Docker.ps1 -SkipBuild`，不想重复执行内容种子可再加 `-SkipSeed`。`compose.local.yaml` 只启动 Web 容器，不会额外创建 PostgreSQL 或 Caddy；生产部署仍使用下方的 `compose.yaml`。

需要 .NET 10 SDK 和可访问的 PostgreSQL。运行项目根目录脚本会交互输入数据库密码与初始管理员账号，不把密码保存到代码或文档。

```powershell
./Start-Local.ps1 -DatabaseHost YOUR_DB_HOST -DatabasePort 15432 -DatabaseName postgres -DatabaseUser postgres
```

默认要求验证数据库TLS证书；使用匹配证书的主机名。对于本机数据库，才指定 `-SslMode Disable`。Development 只监听本机 HTTP，方便预览；公网应使用下方的 Production HTTPS 部署。

浏览：`http://localhost:5080/`，后台：`http://localhost:5080/admin`。管理员密码由启动时自行指定（至少14位）。账号已存在时不会重置密码。首次进入后台先添加分类，再添加软件并选择“已发布”。

也可以通过环境变量运行：`ConnectionStrings__Atlas` 提供连接字符串，`Bootstrap__Username` / `Bootstrap__Password` 仅用于首次建账号。命令如下：

```powershell
dotnet run --project src/LinuxAtlas.Web -- --inspect-db
dotnet run --project src/LinuxAtlas.Web -- --migrate
dotnet run --project src/LinuxAtlas.Web -- --create-admin
dotnet run --project src/LinuxAtlas.Web -- --urls http://127.0.0.1:5080
```

日常运行不应保留 Bootstrap 密码环境变量。数据库名未提供时本地脚本默认 `postgres`；所有项目表均在独立 `linuxatlas` Schema 内。迁移使用事务和 advisory lock，并按 schema_versions 跳过已应用的编号；不会删除既有表。后续新增结构应添加新的编号迁移。

## Linux HTTPS 部署

在本地提交代码并推送 GitHub，然后 SSH 登录 `sg-gcv`（`172.93.209.123`），在 `/data/linuxatlas` 拉取并发布。首次部署时把 GitHub 仓库克隆到该目录。`compose.sg-gcp.yaml` 只管理 Linux Atlas。Nginx 与 PostgreSQL 分别由 `/data/nginx` 和 `/data/postgresql` 独立管理。

1. 复用服务器已有的 PostgreSQL。新建 Linux Atlas 专用实例时，将 `deploy/postgresql.production.yaml` 安装为 `/data/postgresql/docker-compose.yml`，在同目录用权限为 `0600` 的 `.env` 配置 `POSTGRES_ADMIN_PASSWORD`，创建 `docker network create --internal linuxatlas-db` 后启动。为 Linux Atlas 确认数据库、迁移角色和运行角色。
2. 在服务器的应用目录按 `.env.example` 创建权限为 `0600` 的生产 `.env`。设置 `SITE_DOMAIN`、运行账号的 `ATLAS_CONNECTION_STRING`，并将 `ATLAS_DB_NETWORK` 指向实际存在的外部 Docker 网络。证书与连接主机名匹配时使用 `SSL Mode=VerifyFull`。数据库端口留在私网。
3. 确认域名和 TLS。将 `ATLAS_TRUSTED_PROXY` 指向 Nginx 容器的私网 IP，并让 Nginx 在共享网络上代理到 `linuxatlas-web:8080`。主机侧调试端口默认只绑定 `127.0.0.1:18081`。

首次发布和日常更新从同一目录执行。构建期间旧应用继续服务，应用容器替换时可能短暂中断。

```sh
cd /data/linuxatlas
git pull --ff-only
compose=(docker compose -f compose.sg-gcp.yaml)
"${compose[@]}" build app
# 有待应用的迁移时，在 Bash 中输入迁移账号的连接字符串
(
  read -rs -p 'Migration connection string: ' ConnectionStrings__Atlas
  printf '\n'
  export ConnectionStrings__Atlas
  "${compose[@]}" run --rm --no-deps -e ConnectionStrings__Atlas app --migrate
)
# 首次部署时先完成运行角色授权、创建管理员和初始化内容，再启动站点
"${compose[@]}" up -d --no-deps app
```

首次初始化时，在完成迁移和运行账号授权后，先通过一次性容器环境传入 `Bootstrap__Username` 和 `Bootstrap__Password` 执行 `--create-admin`，再以同一 Compose 配置执行 `--seed-content`。应用密钥由命名卷持久化。发布后通过站点 HTTPS 检查 `/health/ready` 和 `/api/v1/applications`。

没有共享反向代理的服务器可以用 `compose.yaml` 启动应用和 Caddy，由 Caddy 提供 HTTPS。此方式需要 80/443 可用，以及独立的数据库网络。

正式域名确定前，可将 `SITE_DOMAIN` 设为服务器公网 IP，并运行 `docker compose -f compose.sg-gcp.yaml --profile ip-preview up -d app preview`。临时 Nginx 默认通过 TCP 15432 提供 HTTP 只读预览。

正式 HTTPS 使用 `deploy/nginx-sg-gcp.conf`，安装在服务器的 `/data/nginx/conf.d/linuxatlas.conf`。为配置内的五个根域名和五个 `www` 域名启用 Cloudflare DNS 代理及 **Full (strict)**。源站 Origin CA 证书和私钥放在 `/data/certificates/cloudflare/linuxatlas-origin.crt` 和 `linuxatlas-origin.key`。在服务器 `.env` 中将 `SITE_DOMAIN` 设为 `linuxatlas.io`，将 `ATLAS_ALLOWED_HOSTS` 设为由分号分隔的十个主机名。用 `docker exec nginx nginx -t` 验证配置后热重载 Nginx。公网 HTTPS 验证通过后可停止 `preview`。

在管理后台「社群与加入我们」编辑公开联系方式。源站将 `/data/linuxatlas-community` 只读挂载到 `/media/community/`，用于公开的二维码图片。发布新图片时使用新的文件名，再更新后台图片地址。备份此目录可保留图片。

## 备份与升级

上线前先建立可恢复备份。对独立数据库使用 `pg_dump -Fc`，将备份保存在服务器之外并定期验证 `pg_restore`。现有共享数据库可只导出 `--schema=linuxatlas`。keys卷也需要备份。

升级顺序：备份 → 构建新镜像 → 执行已审核的新迁移 → 重启应用 → 检查 `/health/ready` 与后台登录。不要在升级脚本里删除数据库卷。

## 测试

见 `tests/README.md` 与 `VERIFICATION.md`。集成测试会创建自己的测试条目，必须指向隔离数据库，不能对真实运营库运行。部署配置尚需在目标Linux服务器验证。
