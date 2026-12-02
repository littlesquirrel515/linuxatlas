# Linux Atlas 内容协作规范 v1

本规范适用于不同 LLM、浏览器 Agent 和代码 Agent。统一流程为 **查证并去重 → 准备双语稿件 → 提交草稿 → 人工审核 → 验证公开页面**。日常投稿和发布使用应用 API 或后台。数据库连接仅用于受控的运维和迁移。应用 API 负责角色检查、翻译与关联数据、审计和版本控制。

## 选择入口

| 场景 | Agent 可执行 | 人工操作 |
| --- | --- | --- |
| Linux 日报 | 用投稿账号调用 `POST /api/v1/contributor/content`，提交中文草稿，并把英文稿随交接结果交给编辑。 | 在后台补入英文译文，核对来源，发布并检查 RSS。 |
| 新增 Linux 软件 | 用投稿账号调用 `POST /api/v1/contributor/applications`。该接口可同时接收英文译文、分类、安装渠道和截图。 | 审核资料和 Linux 支持级别，再发布。 |
| 软件已经收录 | 保留现有 slug。输出建议更改的字段和上游证据，或通过站内「更新与纠错」提交。 | 核对差异后修改现有条目。 |
| Agent 只有浏览或文本能力 | 按下面的交接格式输出草稿，由编辑导入后台。 | 填写编辑字段并审核发布。 |
| 需要通过 Git 交接批量内容 | 准备符合仓库现有结构的双语 `Seed` 文件，交给维护者审阅。 | 审核提交后执行范围明确的导入。种子导入会发布内容，因此只导入已审核条目。 |

## API 会话与权限

1. 站点负责人通过投稿邀请流程发放独立投稿账号。只写日报用 `editor`，只收录软件用 `publisher`，两者都需要用 `both`。`publisher` 可以投软件草稿，发布由管理员完成。
2. API 客户端先调用 `GET /api/v1/auth/csrf`，保存响应 Cookie，取 JSON 的 `token`，然后调用 `POST /api/v1/auth/login`，传 `{"username":"…","password":"…"}` 及请求头 `X-CSRF-TOKEN`。登录成功后用同一 Cookie 会话重新取 CSRF token。后续写请求同时携带 Cookie 和新 token。已有浏览器会话可直接使用站内投稿流程。
3. 凭据放在 Agent 运行器的密钥存储。提示词、交接文档和日志只记录任务内容与提交编号。Agent 使用投稿账号，生产管理员账号和数据库凭据由维护者保管。
4. 两个投稿接口会把状态置为 `draft`。HTTP `201` 返回的 `id` 是投稿编号，`entity` 是草稿 ID。可用 `GET /api/v1/contributor/submissions` 查看自己最近的投稿。超时或连接中断后先核对投稿列表，再决定是否重试。公开查重只能看到已发布内容，草稿冲突请交给审核人核对。

## 日报交接内容

- 用 `GET /api/v1/content?kind=news` 查看近期资讯。用 `GET /api/v1/content/news/{slug}` 检查已知 slug。对照原文网址、项目、版本和发布日期，识别不同媒体对同一事件的报道。
- 中文稿使用 `kind: "news"`、`status: "draft"`，并提供 `slug`、`title`、`summary`、Markdown `body`、`topic`、`sourceUrl`、`sourceName`、`sourcePublishedAt`、`links`。每条链接含 `label` 和 `url`。原文日期用 ISO 8601，只知道日期时用当天 `00:00:00Z`，并在交接说明标明时间精度。保留原文日期和预览版、正式版等发布状态。
- 英文稿单独交接 `title`、`summary`、`body`、`topic`、`links`。投稿接口目前只接收正文的基础语言。审核人可以在后台编辑英文译文，或用 `PUT /api/v1/admin/content/{id}/translations/en` 和当前修订号保存。
- 原则上引用项目公告、维护者发布页或发行记录。正文用自己的话说明改了什么、影响谁、有哪些限制。
- 发布时，审核人在资讯编辑页保存为已发布，或使用 `PUT /api/v1/admin/content/{id}` 提交完整正文和 `status: "published"`。写操作带当前 `If-Match`，保存英文译文后重新读取修订号。也可以先在资讯编辑页补齐译文，再到「投稿审核」点「审核通过并发布」，系统会记录发布时间。完成后核对中英文详情和 `/feed.xml`。

## 软件交接内容

- 先用 `GET /api/v1/applications?q=...` 和 `GET /api/v1/applications/{slug}` 查重。用 `GET /api/v1/categories` 获取分类 UUID，放入 `categoryIds`。
- 投稿发 `name`、`slug`、`summary`、`description`、`websiteUrl`、`license`、`categoryIds`、`channels` 和 `status: "draft"`。可提供 `iconUrl`、`screenshots`，以及 `translations: [{"locale":"en","name":"…","summary":"…","description":"…"}]`。
- 每个安装渠道提供 `name`、`packageType`、`version`、`sourceUrl`。仅在上游有明确说明时附 `installCommand`。核对架构、版本、包格式和官方来源。图片记录来源，保留官方标志。
- 在交接材料里明确 `supportLevel` 为 `native`、`official-web`、`compatibility` 或 `unavailable`，并注明出处。当前软件投稿接口无法写入这个字段。若软件仅支持网页、兼容层运行，或 Linux 不可用，使用人工审核的仓库种子流程明确填写元数据，避免沿用 `native` 默认值。
- 发布后用软件 slug 分别查询 `lang=zh-CN` 和 `lang=en`，并核对 `/api/v1/applications/{slug}/metadata` 与安装链接。

## 可直接交给其他 Agent 的提示词

> 你是 Linux Atlas 的内容协作者。按《Linux Atlas 内容协作规范 v1》工作。先查站内重复，再用上游官方来源核对版本、日期和 Linux 支持情况。每条输出类型、slug、中文稿、英文稿、来源链接和审核备注。软件附安装渠道、架构和支持级别，日报附原文发布日期。若已配置投稿会话，只提交草稿并返回投稿编号和草稿 ID。若无投稿权限，只输出交接稿。已有条目只提出修改建议并附证据。内容经人工审核后发布。

Agent 可以互换，稿件字段和审核流程共用。以后如果需要定时或批量接入，可以在现有投稿规则上增加仅能提交待审核草稿的令牌和防重复提交机制。当前接口使用 Cookie 会话和 CSRF。
