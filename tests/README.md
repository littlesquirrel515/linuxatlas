# 集成测试

`node tests/locale-catalog.mjs` 从仓库根目录运行，为只读回归检查。通过 `BASE_URL` 指定服务地址，通过 `CHROME_PATH` 指定本机 Chromium。覆盖 15 条英文公共页面、球形语言切换、英中目录排序和本批次上游版本。

0.9执行 `node v09-live.mjs`，为只读运营预览验收。覆盖8套桌面环境各20张图片、列表封面与计数、GNOME轮播加载/切换、“加入我们”页面及浏览器脚本错误；另用 `work/check_gallery_urls.py` 核验160个官方图片URL均返回图片内容。

0.7执行 `node v07-live.mjs`，为只读运营预览验收，共24项。核对317款软件、15个分类的实时计数、桌面四组分类侧栏、当前选中状态、移动端热门入口与完整分类弹层、Tauon 官网截图实际加载，以及 BleachBit、向日葵、NoMachine、GNOME Connections、Czkawka/Krokiet、Tauon、Bforartists、OpenSCAD、既有 Blender 和 BleachBit 6.0.4 双语资讯。

0.6执行 `node v06-live.mjs`，为只读运营预览验收。除0.5轮播与移动端覆盖外，还核对309款总量、游戏/开发/办公规模，以及Navicat、Wireshark、4K Video Downloader+、Hermes Agent、Docker Desktop、微信开发者工具、VMware Workstation、VirtualBox、CC Switch、flomo和Steam的支持等级与安装来源。

0.5执行 `node v05-live.mjs`，为只读测试，可用于运营库预览验收。当前覆盖15项：210款软件、15个分类、办公/开发/游戏覆盖、发行版双语长文与官方图片、软件/发行版轮播交互、移动端布局和浏览器脚本错误。

0.4执行 `node v04.mjs`，当前覆盖34项：主题持久化、QQ本地媒体实际加载、中英文投稿中心、公开申请、一次性邀请、角色权限、软件/资讯强制草稿、投稿截图入库、管理员截图编辑字段、管理员批准/拒绝及双栏编辑器。它会写申请、账号和测试内容，只能用于隔离数据库。

0.3仍可执行 `node v03.mjs`。提供 `TEST_ADMIN_PASSWORD` 时在隔离库执行51项（包括后台双语保存）；不提供密码时只读执行45项，可用于运营库验收。

0.2内容模块测试：先在隔离数据库执行 `--migrate`、创建测试管理员并执行 `--seed-content`，再设置下述环境变量，运行 `node editorial.mjs`。覆盖42项断言；原 `npm test` 覆盖31项基础回归。两组均会写测试数据，不得指向运营数据库。

对隔离数据库启动网站并创建测试管理员后，在此目录执行 `npm install` 与 `npx playwright install chromium`。

设置环境变量 `CONFIRM_ISOLATED_TEST_DB=yes`、`TEST_ADMIN_PASSWORD` 和可选 `TEST_BASE_URL`，然后 `npm test`。管理员用户名为admin。

可通过 `CHROME_PATH` 使用本机Chrome，`SCREENSHOT_DIR` 指定截图目录。测试会留下标记了时间戳的软件和分类，请只在隔离数据库运行。没有远程数据库地址或真实密码写在测试脚本内。

覆盖匿名访问、CSRF、登录、分类唯一性与引用保护、草稿隔离、安装来源、发布、筛选、并发版本冲突、URL输入、浏览器后台表单、文本转义、移动端溢出、下架、审计和退出。
# v0.13 工具箱与社区验证

`engagement.mjs` 是浏览器交互检查，读取目录 API、使用当前测试浏览器的本地存储，并对恶意正文使用 mock；不会提交公共社区内容。先启动 .NET 开发实例（关闭采集/监控），再设置 `TEST_BASE_URL`（默认 5083）、`CHROME_PATH`，执行 `node engagement.mjs`。`Start-Test.ps1` 也会调用此脚本。

从项目根目录运行 `dotnet run --project tests/community-api/CommunityApi.csproj` 验证社区 API。连接信息从 `ConnectionStrings__Atlas` 或项目现有 user secrets 读取，必须与被测网站一致。测试仅创建临时唯一管理员/话题/回复，结束清理；不修改真实用户密码。`COMMUNITY_BROWSER_CHECK=yes` 会额外启动 `community-admin.mjs` 验证后台审核界面。需要已安装 Playwright 和可用浏览器。

本测试使用真实限流：重复运行前启动新的专用开发实例，否则可能返回 429。默认综合 smoke 套件仍会操作测试软件及管理员密码，不要混淆这两种验证。

