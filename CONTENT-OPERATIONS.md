# 内容运营说明 · 0.4

## 0.4 社区工作流与编辑体验

- `/contribute` 以中英文提供资讯投稿者、软件发布者和组合角色申请；访客提交称呼、邮箱、作品链接与说明。
- 管理员在“投稿者申请”审批。批准时后台显示一个7天有效、只能使用一次的邀请链接；当前不会自动发邮件，需运营者通过自己的邮件或沟通渠道发送。
- 投稿账号不能进入管理员API。资讯作者只能投稿资讯，软件发布者只能投稿软件；所有状态都由服务端强制改为草稿。
- 管理员在“投稿审核”批准后内容才公开，拒绝时实体继续保持草稿，审核意见会显示给投稿者。
- 后台中英文正文编辑区采用左侧Markdown、右侧实时预览的双栏布局；发布前仍需核对来源、日期、包格式、Linux支持等级和翻译。
- 默认主题为现代浅色并支持深色切换；选择保存在访问者浏览器，不写数据库。
- WPS Office、微信、QQ、钉钉、飞书、腾讯会议、网易云音乐、百度网盘、有道词典、有道云笔记和搜狗输入法使用从品牌官方站点取得的彩色资源并由本站静态托管，QQ/WPS详情有产品资料图。图像只用于识别软件与界面，商标归各权利人；更新条目时应记录来源、取得时间并确认允许使用。

## 0.3新增运营规则

- 当前共14个分类、66款软件和6篇资讯。新增26款覆盖中文常用软件、国际常用商业软件及AI Agent。
- 后台软件、资讯、指南、发行版和站点页面提供中文与英文字段；面向公众发布时应同时填写，英文缺失会回退中文。
- 正文使用Markdown安全子集：标题、粗体、斜体、列表、行内代码、代码块和HTTP(S)链接。原始HTML不会执行。
- 每个厂商格式单独建立安装来源，准确填写deb、rpm、tar.gz、AppImage、Flatpak、仓库或official web；不要把第三方封装写成官方包。
- 支持状态分为官方/原生Linux、官方Web/PWA、兼容层和暂无官方Linux版。WorkBuddy当前标为暂无官方Linux版；有道云笔记标为官方Web；Paint.NET新闻明确标为WINE实验支持。
- 详情页按共同分类生成相关推荐，参考应用商店的关联发现结构，但不使用虚构评分、排行或下载量。

## 现有内容

- 13个用途分类：浏览器与上网、办公与文档、笔记与效率、图形与摄影、音频与视频、开发工具、游戏与兼容工具、下载与文件传输、邮件与通信、密码与安全、系统与备份、教育与阅读、科学与工程。
- 40款软件：Firefox、Chromium、LibreOffice、ONLYOFFICE、Obsidian、Joplin、calibre、GIMP、Krita、Inkscape、Blender、darktable、VLC、mpv、Kdenlive、OBS、Audacity、VS Code、VSCodium、Geany、Godot、Steam、Lutris、Bottles、FileZilla、qBittorrent、Transmission、Thunderbird、Telegram、Element、KeePassXC、Bitwarden、Déjà Dup、Flatseal、Resources、Stellarium、FreeCAD、Octave、Okular、GNOME Builder。
- Ubuntu、Fedora、Linux Mint、Debian、Arch、openSUSE、Pop!_OS、Zorin OS 共8个发行版入口。
- 6篇新手任务提示：选发行版、校验镜像、备份、装软件、驱动与语言、求助。
- 4篇2026年8月官方资讯导读。它们是明确标注原文日期的历史收录，并非9月7日的新发布。
- 关于、联系、隐私、使用说明、编辑规范、收录与纠错，共6个站点页面。

软件基本元数据来自Flathub的公开AppStream接口，中文介绍由本站整理。许可证复杂时列表显示简短提示，详情保留完整来源许可证字段。版本未作固定快照，用户通过来源查看当前版本。重点图标与截图由本站静态提供，减少来源站防盗链和网络失败；其他外链仍可能受上游变化影响。未将社区打包标为上游官方维护。

核对时 Thunderbird 的旧Flathub条目标记为EOL，因此仅保留官网安装指引，不提供该来源的安装命令。官网链接和元数据快照来源分别展示。

## 后台日常操作

1. 软件管理：维护详情、分类和安装来源；下架用草稿状态。
2. 资讯管理：填写原创标题、摘要、导读、来源名称、原文网址和原文UTC时间，可关联软件ID。保存为已发布后显示到日报。
3. 新手指南 / 发行版导航：写简短提示，通过“添加链接”指向对应官方说明。
4. 站点页面：维护关于、隐私等内容。contact正文显示在反馈表单上方。
5. 站点设置：填写真实维护者名称、公开邮箱和其他反馈链接。不需要在代码里修改。
6. 访客反馈：查看消息、标记已处理、重新打开或删除。系统不自动发邮件，回复需使用运营者自己的邮箱。

管理员发布内容有版本冲突检查，避免两个编辑窗口覆盖。未发布内容不出现在公开API中。新闻要求来源与日期，不能填写未来的原文日期。

## 更新节奏建议

每日可从官方公告选择2–5条与桌面用户有关的更新，先核对原文，再写短摘要和影响提示。每周检查常用软件来源与失效链接。栏目已支持按日期列表和RSS，但没有自动抓取、定时发布或后台自动刷新来源的任务；需要运营者持续编辑。

建议来源：KDE公告、GNOME博客、Ubuntu官方博客、Linux Mint官方博客，以及各软件项目新闻。OMG! Ubuntu可作为选题参考，IT之家可作为列表密度参考。本站不整篇复制它们的报道。

## 数据表演进

- contents：kind=news/guide/distro/page，共享标题、正文、topic、links、来源、来源日期、首次发布时间、发布状态和revision。
- application_metadata：应用来源快照、核对时间、开发者、截图及完整许可证说明。
- feedback：称呼、可选邮箱、主题、消息、处理状态、提交时间。
- site_settings：维护者名称、邮箱、反馈链接、revision。

0.4 新增 contributor_applications、contributor_invites、submissions；连同既有结构当前共18张表。SQL见 Infrastructure/004_contributors.sql。长期运行角色需要相应权限；迁移账号与运行账号应分离。

## 新API

```text
GET    /api/v1/content?kind=news&page=1&topic=
GET    /api/v1/content/{kind}/{slug}
GET    /api/v1/site
GET    /api/v1/applications/{slug}/metadata
GET    /feed.xml
POST   /api/v1/feedback
GET    /api/v1/admin/content?kind=news&page=1
GET    /api/v1/admin/content/{id}
POST   /api/v1/admin/content
PUT    /api/v1/admin/content/{id}    If-Match: revision
PUT    /api/v1/admin/site            If-Match: revision
GET    /api/v1/admin/feedback?page=1
PUT    /api/v1/admin/feedback/{id}    {"status":"done"}
DELETE /api/v1/admin/feedback/{id}
```

全部写接口继续要求CSRF令牌，后台接口要求登录。反馈每IP每10分钟最多3次，带隐藏反机器人字段；不保存IP到反馈表。RSS使用本站首次发布时间，网页日报按原文日期分组。

## 验证与边界

新增测试见tests/editorial.mjs，要求隔离数据库，不能在运营库运行。外部图标或文档可能受网络、反机器人页面或上游更新影响；特别是Arch/Fedora官方Wiki可能要求浏览器验证，未因此换成不明镜像。网站当前仍在本机运行，公网部署和真实运营身份需要运营者配置。
# 0.5 图鉴与截图运营补充

## 0.7 分类导航与目录扩充

- 当前运营目录为317款软件、15个分类；分类接口返回已发布软件实时数量，首页不写死统计值。
- 首页分类按“工作与创作、开发与系统、娱乐与交流、学习与专业”组织。桌面侧栏仅服务软件目录模块；移动端使用热门入口和完整分类弹层，不挤压资讯与发行版模块。
- 新增清理维护、远程桌面、音乐播放器和3D创作软件；Blender 使用既有档案，不因用户再次提及而重复建档。
- BleachBit 的官方 DEB/RPM/AppImage 与未验证社区 Flatpak 分开表述；向日葵的个人/企业 Linux 来源分开列出；Czkawka 旧 Flatpak/Snap 不作为推荐来源。

## 0.6 目录扩充

- 当前运营目录为309款软件、15个分类：游戏65款、开发工具67款、办公42款。
- 2026-09-10新增90款 Flathub AppStream 条目和9款人工核验条目。人工条目应保留支持等级差异：微信开发者工具为暂无官方 Linux 版；flomo 为官方 Web/PWA；其余新增指定工具为官方 Linux 原生路线。
- Wireshark 的 Flathub 构建不能实时抓包，详情必须继续优先提示使用发行版原生包。VirtualBox、VMware Workstation 与 Docker Desktop 都涉及虚拟化或内核/KVM要求，不能只展示一个“安装”按钮而省略前置条件。
- Steam 已收录，不应建立重复条目；后续游戏扩充仍应区分原生 Linux 游戏、Proton 兼容与独立启动器。

- 当前默认目录为210款软件、15个分类。新增的144款应用取自 Flathub 官方公开 AppStream 接口；来源页、开发者、许可证、安装命令与核对日期随条目保存。
- Flathub 包若未标记发布者验证，详情必须明确写成“社区分发”，不能暗示由上游厂商官方维护。编辑人员应定期检查下架、EOL、权限与来源变化。
- 软件与发行版都可维护最多12张截图。优先顺序为：上游官方截图、本项目获授权的本地图、可信软件仓库的 AppStream 截图。不要用 Windows/macOS 图片冒充 Linux 客户端。
- 后台的“资料图片”每行一个 URL，支持 HTTPS 或本站 `/media/` 路径。建议同一组使用接近的宽高比，并在正文说明图片对应的版本。
- 8个发行版条目现在包含官方官网、下载、文档和截图/展示入口。Arch Linux 没有默认桌面，页面应继续明确这一事实，不用个人主题截图代表发行版默认外观。
