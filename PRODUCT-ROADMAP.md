# Linux Atlas 产品版图与更新系统提案

日期：2026-09-10。本文是产品与技术设计，不代表相关模块已经上线。

## 一个平台、六个一级产品

现阶段不拆分域名和独立站点。共用账户、搜索、标签、内容审核和视觉系统，在 Linux Atlas 内形成六个一级入口：

1. **Apps / 软件目录**：现有核心，回答“Linux 有什么软件、怎么安装、是否原生支持”。
2. **Daily / Linux 日报**：现有资讯与投稿，回答“今天有什么更新”。
3. **Distros / 发行版图鉴**：强化现有发行版导航，加入版本、发布节奏、默认桌面、包管理器、支持周期、硬件与适用人群。
4. **Desktops / 桌面环境图鉴**：新增 GNOME、KDE Plasma、Xfce、Cinnamon、MATE、LXQt、Budgie、COSMIC 等。这里的行业通用简称是 **DE（Desktop Environment）**，不建议写成 LDE。
5. **Start / 新手起步**：保留短引导和官方文档入口，不复制发行版的整套文档。
6. **Update Hub / 更新与纠错中心**：公开“报告新版本、纠正安装来源、补充截图”，后台统一审核。

建议路由：`/apps`、`/news`、`/distros`、`/desktops`、`/start`、`/updates`。首页用统一搜索和任务入口串联它们，不做六个互相割裂的网站。

## 发行版与桌面环境如何连接

发行版和桌面环境不是同一层级。数据关系应允许：

- 一个发行版版本提供多个桌面版本或安装变体；
- 一个桌面环境被多个发行版采用；
- 同一发行版不同版本可能更换默认桌面或显示服务器；
- 软件兼容性可关联到发行版、桌面环境、Wayland/X11 和包来源。

公开页面应突出“这是什么”“适合谁”“默认体验”“安装软件方式”“官方截图”“官方文档”和“相关软件”，并提供比较器：发行版 A 对 B、GNOME 对 KDE Plasma。

## 下一批高价值版块

### P0：直接增强核心价值

- **桌面环境图鉴**：视觉辨识度高，也能自然连接软件截图、Wayland、主题和扩展。
- **Linux 选择器**：用 6—8 个问题生成 3 个候选发行版，结果页说明理由并链接官方文档。
- **更新与纠错中心**：把用户发现的版本差异转为可审核任务。
- **Windows/macOS 到 Linux 替代方案**：如 Photoshop → GIMP/Krita、Office → WPS/LibreOffice，适合搜索流量和新手决策。

### P1：形成长期壁垒

- **硬件与驱动中心**：显卡、打印机、触控板、指纹、游戏手柄的官方资料入口与社区实测。
- **安装来源百科**：deb、rpm、Flatpak、Snap、AppImage、tar.gz、官方仓库的差异、安全性和更新方式。
- **精选集合**：办公电脑、游戏掌机、开发者、设计师、中文用户必备、低配置设备。
- **兼容性标签**：Wayland、X11、ARM64、龙芯、NVIDIA、沙盒权限、中文输入法。

### P2：有审核能力后再做

- 用户评分、评论、设备实测和下载趋势；
- 收藏、订阅版本变化和邮件/站内通知；
- 厂商认领页面及认证发布者。

## 低成本软件更新监控

AI 应是“最后一层解析器”，不是定时访问所有官网的爬虫。推荐流水线：

1. **确定性数据源优先**：GitHub/GitLab Releases、RSS/Atom、AppStream、Flathub、厂商 JSON/API、软件仓库元数据。
2. **条件请求**：记录 `ETag`、`Last-Modified` 和内容指纹；页面没变化就结束，不调用模型。
3. **规则解析**：版本正则、结构化 JSON、RSS 字段和下载文件名先处理。
4. **AI 兜底**：只有页面变化且规则无法可靠解释时，向便宜模型发送白名单页面中的少量相关文本。
5. **生成候选而非自动发布**：展示版本差异、证据链接、置信度和包格式变化，由编辑确认。
6. **用户报告补充**：详情页提供“报告新版本”，报告进入同一候选队列；去重后提高检查优先级，而不是直接改公开数据。

这会让大多数检查只产生少量 HTTP 流量，模型调用集中在真正变化且难解析的页面。内容哈希相同的输入复用结果；设置日/月预算、单次 token 上限、并发限制和低置信度升级规则。

## .NET 模块边界

保持模块化单体，暂不引入微服务：

```text
Modules/
  Monitoring/       数据源、调度、条件请求、内容指纹
  ReleaseCatalog/   版本快照、包格式、架构、证据
  UpdateReports/    用户报告、去重、反滥用
  ReviewQueue/      候选差异、审核、发布
  AiAssist/         模型适配器、预算、审计，不直接发布
  Notifications/    后续订阅通知
```

核心扩展接口：

```csharp
public interface IReleaseSourceDetector
{
    string SourceType { get; }
    Task<DetectionResult> CheckAsync(MonitorSource source, CancellationToken cancellationToken);
}

public interface IAiProvider
{
    Task<StructuredReleaseHint> ExtractReleaseAsync(AiExtractionRequest request, CancellationToken cancellationToken);
}
```

`IReleaseSourceDetector` 可分别实现 GitHub、RSS、Flathub、AppStream、厂商 JSON 和 HTML 变化检测；新增来源无需修改审核与发布流程。`IAiProvider` 使用 OpenAI-compatible 配置适配 DeepSeek、千问或其他模型，通过 `BaseUrl + Model + SecretReference` 切换。

## 建议表结构

- `software_sources`：软件、来源类型、URL、检查频率、解析配置、ETag、Last-Modified、下次检查时间、启停状态。
- `software_release_snapshots`：版本、发布日期、包格式、架构、内容指纹、证据URL、采集时间。
- `update_candidates`：当前值、候选值、差异JSON、检测方式、置信度、审核状态、证据。
- `update_reports`：软件、报告版本、证据URL、说明、联系方式（可选）、状态、反滥用哈希。
- `ai_provider_configs`：名称、BaseUrl、模型、密钥引用、预算和启停状态；数据库不保存明文 Key。
- `ai_runs`：输入哈希、提示词版本、模型、token、估算成本、状态、输出哈希和候选记录。

后台首页增加四张卡片：待审核候选、用户报告、检查失败、预算使用。软件编辑页显示“最后检查时间、监控来源、当前官网版本、立即检查”。

## 安全与运营边界

- 只自动抓取管理员批准的域名和 URL；用户提交的 URL 不应自动访问，避免 SSRF。
- 屏蔽私网、环回、云元数据地址，限制响应大小、重定向次数和超时。
- AI 输出必须符合 JSON Schema，不能执行命令、生成安装命令或绕过人工审核。
- 证据链接和检测时间随每次公开更新保存，允许回滚。
- 初期使用 .NET `BackgroundService` 与 PostgreSQL 队列即可；任务规模和多实例部署后再引入 Quartz/Hangfire 或独立 Worker。

## 推荐实施顺序

1. 用户“报告新版本”与后台审核队列；
2. GitHub、RSS、Flathub、AppStream 四类无 AI 检测器；
3. 条件请求、指纹、调度和失败告警；
4. OpenAI-compatible AI 兜底与预算控制；
5. 订阅通知、可信投稿者加权和厂商认领。

这个顺序先获得用户反馈闭环，再引入自动化，能以最低成本验证更新系统是否真正有用。
