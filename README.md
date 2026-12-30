# NewTrending

抓取 GitHub 每日 Trending 榜单并保存到 SQLite 的小型 Web 应用。

- 后端：ASP.NET Core（net11.0）+ EF Core SQLite + Serilog
- 前端：Vue 3 + Vite + Tailwind CSS（构建到后端 `wwwroot`）
- 默认地址：<http://localhost:5000>
- 数据目录：可执行文件旁的 `data/db/database.db`
- 日志目录：可执行文件旁的 `data/logs/`

## 功能

- 手动下载 GitHub 每日 Trending 榜单（`https://github.com/trending?since=daily`）
- 服务启动后立即抓取一次，之后每 1 小时自动抓取
- 按 `owner/repo` 全局去重：同一仓库只入库一次，后续再次上榜或 Star 变化都会跳过
- 前端分页列表，支持按名称、创建（入库）日期开始/结束筛选
- “只显示今日更新”默认勾选，仅显示服务器本地时区今天入库的记录
- 系统配置：代理服务器地址（默认 `http://localhost:7890`）和是否启用代理（默认关闭），保存后下次抓取立即生效
- 自动建库（EF Core 迁移），Serilog 按天/大小滚动记录日志

## 本地开发

要求：.NET SDK 11、Node.js 24。

```bat
cd src\frontend
npm install
npm run build

cd ..\..\src\backend
dotnet run
```

打开 <http://localhost:5000>。

前端热更新开发时，另开终端运行 `npm run dev`（Vite 会把 `/api` 代理到 `http://localhost:5000`）。

## 发布与 Windows 服务

在仓库根目录执行：

```bat
src\scripts\windows\publish.bat
```

脚本会依次构建前端、发布后端（win-x64 自包含单文件）到 `publish\windows`，并生成以下文件：

```text
publish\windows\
  NewTrending.exe
  appsettings.json
  release.txt
  wwwroot\
  install.bat / uninstall.bat / start.bat / stop.bat / restart.bat
  upgrade.bat / upgrade.ps1
```

把整个 `publish\windows` 目录复制到目标机器后，双击 `install.bat` 安装并启动服务（需要管理员权限）：

| 脚本 | 作用 |
| --- | --- |
| `install.bat` | 创建或更新自启动服务并启动，保留已有 `data` 数据 |
| `uninstall.bat` | 停止并删除服务，保留 `data` 数据 |
| `start.bat` / `stop.bat` / `restart.bat` | 启动 / 停止 / 重启服务 |
| `upgrade.bat` | 检查 GitHub 最新 Release，版本不一致时自动下载并替换文件 |

服务名为 `NewTrending`。修改 `appsettings.json` 可调整监听地址（`Urls`）。

## 自动升级（upgrade.bat）

`upgrade.bat` 与 `upgrade.ps1`、`release.txt` 一起包含在发布目录和 Release 压缩包中：

1. 读取本地 `release.txt` 第一行作为当前版本。
2. 请求 `https://api.github.com/repos/wq3333/new-trending/releases/latest` 获取最新 Release 版本。
3. 版本一致则直接退出；不一致则下载 Release 中的 `NewTrending-v{version}-win-x64.zip`。
4. 校验压缩包内的 `NewTrending.exe` 和 `release.txt` 版本，停止正在运行的服务，保留 `data` 目录并覆盖其他文件，然后重新启动服务。

说明：

- 需要管理员权限；若服务未安装但控制台正在运行 `NewTrending.exe`，会提示先关闭。
- 更新包中若包含新版 `upgrade.bat` / `upgrade.ps1` 会一并替换。
- 下载默认直连 GitHub；如本机需要代理，可在运行前设置环境变量 `HTTPS_PROXY` 或 `HTTP_PROXY`（例如 `set HTTPS_PROXY=http://localhost:7890`）。

## GitHub Release

根目录 `version.txt` 的格式：

```text
1.0.1
- 修复 xxx
- 优化 xxx
1.0.0
- 初始版本
```

- 第一行是当前版本（`x.y.z`）；之后的说明属于当前版本，直到遇到下一个纯版本号行；后续块是历史版本。
- 推送到 `main` 且 `version.txt` 发生变化时，`.github/workflows/release.yml` 会比较第一行版本号：
  - 版本号未变化（只改说明）或对应 `v版本号` 标签已存在时跳过。
  - 版本号变化时构建 Windows 发布包 `NewTrending-v{version}-win-x64.zip`，创建 `v{version}` 标签和 GitHub Release，并上传压缩包。

升级时只需修改 `version.txt` 第一行版本号并补充当前版本说明，提交推送到 `main` 即可。

## API

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| `GET` | `/api/trending` | 查询参数：`name`、`startDate`、`endDate`（`yyyy-MM-dd`）、`onlyToday`（默认 `true`）、`page`（默认 1）、`pageSize`（默认 20，最大 100） |
| `POST` | `/api/trending/download` | 手动抓取，返回 `{ fetched, inserted, skipped }`；正在抓取时返回 409 |
| `GET` | `/api/settings` | 获取代理配置 `{ proxyEnabled, proxyUrl }` |
| `PUT` | `/api/settings` | 保存代理配置 |
