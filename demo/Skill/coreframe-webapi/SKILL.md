---
name: coreframe-webapi
description: 用 CoreFrameWebAPI 三个 NuGet 包（Abstractions / Core / AspNetCore）搭建 .NET 8 Web API。当用户要新建或改造 ASP.NET Core Web API 项目、接入该框架、用 SqlSugar 写泛型仓储与 Service/Controller、配置 JWT 权限与 Swagger、装配 Program.cs 与 appsettings.json，或排查该框架的用法和报错时使用。也用于复用其固定的 Entity + Service + Controller 增删改查套路，避免重新设计分层和装配。
---

# CoreFrameWebAPI 接入

## 包结构与依赖方向

依赖单向：`Abstractions ← Core ← AspNetCore`，反方向禁止。

| 包 | 内容 | 谁引用 |
|---|---|---|
| `CoreFrameWebAPI.Abstractions` | `IDbContext<T>`、`IUnitOfWork`、`ResultModel`、`BasicSearchModel`、`DatabaseConfig`、`MutiDBOperate` | 类库、业务项目 |
| `CoreFrameWebAPI.Core` | `AppSetting`、`JsonHelper`、`LogHelper`、`HttpHelper`、`Message`、`UtilConvert` | 由 AspNetCore 传递引用，一般不用直接引 |
| `CoreFrameWebAPI.AspNetCore` | `DbContext<T>`、`UnitOfWork`、`AutofacModuleRegister`、JWT/授权/Swagger 扩展方法 | Web 宿主 |

引用：类库项目只引 Abstractions；宿主引 AspNetCore（自动带回 Core 与 Abstractions）。

```xml
<PackageReference Include="CoreFrameWebAPI.AspNetCore" Version="1.0.0" />
```

若 nuget.org 尚未索引到，或需要改源码，退回本地源：在 `nuget.config` 里加 `artifacts` 目录为 source，或直接 `ProjectReference`。

## 装配顺序（顺序错了会启动失败）

三条硬规则：

1. `new AppSetting(builder.Configuration)` **必须最先执行**。框架里所有 `AppSetting.App(...)` 读的是静态 Configuration，晚于任何 `AddFrame*` 就会读到空值。
2. `AddFrameJwt` 的接收者是 `WebApplicationBuilder`，不是 `IServiceCollection`。
3. 业务程序集必须显式传给 `AutofacModuleRegister`，框架不再读配置里的 dll 文件名。

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(new AppSetting(builder.Configuration)); // 必须第一行

builder.AddFrameJwt();                     // JWT 认证（读 Audience 节点）
builder.Services.AddFrameAuthorization();  // 四种角色策略 + Permission 策略
builder.Services.AddFrameSwagger();        // 读 Startup:Swagger
builder.Services.AddFrameSqlSugar();       // 读 MainDB / DBS
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();

builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(cb =>
    cb.RegisterModule(new AutofacModuleRegister(typeof(YourService).Assembly)));

var app = builder.Build();
app.UseRouting();
app.UseStaticHttpContexts();   // 让 SQL 审计日志拿到 IP/API/User
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

`AutofacModuleRegister` 内部已注册：`DbContext<>` → `IDbContext<>`、`UnitOfWork` → `IUnitOfWork`（均为 InstancePerLifetimeScope），业务类型按 `AsImplementedInterfaces()` 注册。所以 **Service 必须有对应接口**，否则注入不到。

## 业务代码四件套

### 1. 实体

```csharp
[SugarTable("plat.code_mstr")]              // schema.table 直接写在表名里
public class CodeMstr
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "code_id")]
    public string CodeId { get; set; }

    [SugarColumn(ColumnName = "code_crt_datetime", IsOnlyIgnoreUpdate = true)]
    public DateTime? CodeCrtDatetime { get; set; }

    [SugarColumn(ColumnName = "code_mod_datetime", IsOnlyIgnoreInsert = true)]
    public DateTime? CodeModDatetime { get; set; }
}
```

- 用 `IsOnlyIgnoreUpdate` 标记“只在插入时写”的创建字段，`IsOnlyIgnoreInsert` 标记“只在更新时写”的修改字段。
- 属性名与列名不一致必须写 `ColumnName`。

### 2. 服务接口 + 实现

```csharp
public interface ICodeMstrService
{
    Task<ResultModel> Get(BasicSearchModel searchModel);
    Task<ResultModel> Post(CodeMstr entity);
    Task<ResultModel> Put(CodeMstr entity);
    Task<ResultModel> Delete(List<CodeMstr> list);
}

public class CodeMstrService : ICodeMstrService
{
    private readonly IDbContext<CodeMstr> _dal;
    public CodeMstrService(IDbContext<CodeMstr> dal) => _dal = dal;

    public async Task<ResultModel> Get(BasicSearchModel searchModel)
    {
        var rm = new ResultModel();
        try
        {
            rm.Data = await _dal.Query(x => !SqlFunc.IsNullOrEmpty(x.CodeName));
        }
        catch (Exception ex) { rm.ResultCode = "10001"; rm.ResultMsg = ex.Message; }
        return rm;
    }
}
```

`IDbContext<T>` 只有这些方法：`Query()`、`Query(pageIndex,pageSize,total)`、`Query(where)`、`QueryPage(where,pageIndex,pageSize)`、`Insert(entity)`、`Insertable(list)`、`Update(entity)`、`Delete(where)`、`Delete(list)`，另有 `Db` 暴露 `ISqlSugarClient` 做复杂查询。

需要事务时注入 `IUnitOfWork`，用 `BeginTran / CommitTran / RollbackTran`。

### 3. 控制器

```csharp
[ApiController]
[Route("api/[controller]/[action]")]
[Authorize("Permission")]
public class BasicController : ControllerBase { }

public class CodeMstrController : BasicController
{
    private readonly ICodeMstrService _svc;
    public CodeMstrController(ICodeMstrService svc) => _svc = svc;

    [HttpPost] public async Task<IActionResult> Get([FromBody] BasicSearchModel m) => Ok(await _svc.Get(m));
    [HttpPost] public async Task<IActionResult> Post([FromBody] CodeMstr e) => Ok(await _svc.Post(e));
    [HttpPut]  public async Task<IActionResult> Put([FromBody] CodeMstr e) => Ok(await _svc.Put(e));
    [HttpDelete] public async Task<IActionResult> Delete([FromBody] List<CodeMstr> l) => Ok(await _svc.Delete(l));
}
```

固定套路：`api/[controller]/[action]` 路由、POST 查 / POST 增 / PUT 改 / DELETE 删。

### 4. 配置文件最小集

`appsettings.json` 必须包含：`Audience`（Issuer/Audience/Secret，Secret 至少 16 位）、`Authentication`（Enabled=false 时 Permission 策略直接放行）、`MainDB` + `DBS` 数组（DBType 用数字，PG=4）、`Startup:Swagger`（ApiName/XmlName/Xmls）、`AppSetting:SqlAOP:Enabled`。完整样例见 [references/project-template.md](references/project-template.md)。

## 约定与易踩的坑

- **返回码**：`ResultModel.ResultCode` 默认 `"100000"` 表示成功，业务里统一用 `"10001"` 表示失败（历史约定，与 100000 不构成数字区间）。前端按字符串判断。
- `Message.GetMessage(code, language)` 目前是**原样返回**的空实现，不要指望它取多语言文案。
- `DbContext<T>.Db` 会检查实体 `[SugarTable]` 的 `TableDescription`，非空时切库；只用 `TableName` 不会切库。
- SqlSugar 连接串配置在 `DBS`，`MainDB` 填主库的 `ConnId`；从库用 `MainConnId` 指向主库 ConnId。
- 直连 PG 时框架默认 `PgSqlIsAutoToLower = true`，表名/列名按小写处理。
- 日志落盘在 `{程序目录}/log/{yyyy-MM-dd}/{name}_{yyyyMMdd}.txt`，`LogHelper.WriteErrorLog` 记完整堆栈。
- 权限策略：`Client` / `Admin` / `SystemOrAdmin` / `A_S_O` 按角色；`Permission` 走 `PermissionHandler`，`Authentication:Enabled=false` 时全部放行。

## 参考文件

- 完整成员签名、配置键清单：[references/api-reference.md](references/api-reference.md)
- 可直接复制的项目骨架与配置文件：[references/project-template.md](references/project-template.md)
