---
name: generatecore
description: 用 GenerateCore 生成器（gcore CLI + dotnet new gcore-api 模板）一键生成基于 CoreFrameWebAPI 的 .NET 9 微服务骨架，并在已有服务内增量生成实体四件套、领域事件，或从 PostgreSQL 逆向表结构生成代码。当用户要"新建一个服务/项目/Web API 骨架"、提到 gcore、gcore-api、GenerateCore、生成微服务、加实体/加事件/db-first，或要为生成的服务接 SQLite/PG 数据库时使用。框架本身的 API 用法（DDD 基类、UoW、事件总线、装配顺序）参见 coreframe-webapi 技能。
---

# GenerateCore 微服务生成器

输入项目名 + 数据库连接串，产出可运行的三层服务骨架（Domain / Application / WebApi + tests），引用 CoreFrameWebAPI 1.1.0 NuGet 包。支持 PostgreSQL（默认）与 SQLite。

## 关键路径

- 生成器仓库：`C:\Achong\M\Project\GitHub\GenerateCore`
- CLI 编译产物：`<仓库>\src\GenerateCore.Cli\bin\Debug\net9.0\gcore.exe`（未装全局工具时直接调用，或 `dotnet run --project src/GenerateCore.Cli -- <args>`，须在仓库目录下）
- 模板：`<仓库>\templates\gcore-api`（首次使用先 `dotnet new install <该路径>`）
- 框架包本地源：`C:\Achong\M\Project\GitHub\CoreFrame\CoreFrameWebAPI\artifacts`（包未发布 nuget.org 前，生成项目还原需在 nuget.config 加此本地源）
- 端口登记表：`%USERPROFILE%\.gcore\registry.json`（NextPort 自增 + 服务名/端口/绝对路径）

## 生成服务

```bash
# PG（推荐 gcore：自动分配端口、随机 JWT Secret、写登记表）
gcore new OrderService -d "PORT=5432;DATABASE=order_db;HOST=localhost;USER ID=order;PASSWORD=pwd"

# SQLite
gcore new OrderService -d "DataSource=order.db" -t sqlite

# 指定输出目录（绝对/相对均可）
gcore new TESTWEBAPI -o "C:\Some\Dir\TESTWEBAPI" -d "DataSource=C:\data\user_log.db" -t sqlite
```

`new` 的位置参数是**项目名**（PascalCase，字母开头、仅字母数字），不是路径；路径用 `-o`。`-o` 即项目根目录本身，不会再嵌套一层项目名；目录非空则中止不覆盖。不传 `-o` 生成到 `当前目录/<项目名>`。

模板直用（无 CLI 时）：

```bash
dotnet new gcore-api -n OrderService -db "PORT=5432;DATABASE=db;HOST=localhost;USER ID=u;PASSWORD=p" -p 19110
dotnet new gcore-api -n OrderService -db "DataSource=C:/data/order.db" --dbType 2 -p 19110
```

模板参数（大小写敏感，无 kebab 别名）：`-db/--dbConnection`、`-p/--port`、`-au/--authEnabled`（true|false）、`--dbType`（4=PG / 2=SQLite，无短别名）、`-te/--tests`（false 时无 tests 项目）。

## 服务内增量生成

`--project-dir` 指项目根目录（含 `{服务名}.sln` 与 `src/{服务名}.Domain`），省略用当前目录；已存在文件一律拒绝覆盖。

```bash
gcore add entity Product --table product --schema plat --project-dir ./OrderService   # 实体+IService+Service+Controller 四件套
gcore add event ProductChanged --payload ProductId --group Products --project-dir ./OrderService
gcore db-first --tables plat.product,plat.stock_detail --project-dir ./OrderService   # 仅 PG；SQLite 会明确提示不支持
```

## 硬规则与已验证的坑（勿再踩）

1. **dotnet new 直用时，Windows 绝对路径连接串必须写正斜杠**（`DataSource=C:/data/x.db`）。模板 `-db` 是纯文本替换，反斜杠会产出非法 JSON 转义。`gcore new` 无此问题（生成后用 JsonNode 回写连接串，自动转义）。
2. **Swagger UI 在站点根**：`http://localhost:{port}/index.html`（不是 `/{项目名}/index.html`），OpenAPI 在 `/swagger/v1/swagger.json`。仅 Development 环境启用；模板已带 `Properties/launchSettings.json`。
3. **SQLite 无 schema**：模板示例实体的 `plat.demo_order` 在 SQLite 中是"名字带点的表"。接已有 SQLite 库须把 `[SugarTable]` 改成真实表名并去掉 schema。框架不建库建表；SQLite 库文件在首次真正查询时才创建（启动不建）。
4. **db-first 只支持 PG**，且需真实可连的数据库；未在本机端到端验证过列类型映射，首次使用需人工核对生成的实体列类型。
5. **PowerShell 调用带分号/空格连接串时**，`dotnet run --project ... -- new ... -d "..."` 可用；直接 `& gcore.exe` 偶发引号丢失/挂起，可靠做法是 `Start-Process cmd.exe '/c ""<exe路径>" new ... -d "..." ..."'`。
6. Spectre 短选项只能 1 字符（`-t` 合法，`-dt` 非法）；给 dotnet new 传数据库类型只能用长名 `--dbType`。
7. 本机 SDK 仅 9.0.316（无 .NET 10 SDK）；生成项目统一 net9.0。框架包多目标 net8.0/net9.0。

## 生成后验证清单

1. `dotnet build`（若框架包未发布：先在项目 nuget.config 加本地 artifacts 源再 restore）。
2. `dotnet run --project src/<名>.WebApi` → 访问 `http://localhost:{port}/index.html` 应 200。
3. 调 `POST /api/DemoOrder/Get`（body `{"PageIndex":1,"PageSize":1}`）验证数据库连通：返回 `no such table` 说明库已打开、表未建；`unable to open database file` 才是路径问题。
4. 业务表就绪后用 `gcore add entity` / `db-first` 生成真实四件套替换 Demo。