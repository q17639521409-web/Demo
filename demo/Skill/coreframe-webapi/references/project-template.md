# CoreFrameWebAPI 项目骨架

以下文件可直接复制到新项目，替换命名空间与实体名即可。

## 1. 项目文件

类库（业务模型 / 服务）：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>disable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CoreFrameWebAPI.Abstractions" Version="1.0.0" />
  </ItemGroup>
</Project>
```

Web 宿主：

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>disable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CoreFrameWebAPI.AspNetCore" Version="1.0.0" />
    <PackageReference Include="Autofac.Extensions.DependencyInjection" Version="10.0.0" />
  </ItemGroup>
</Project>
```

`Swashbuckle.AspNetCore`、`Autofac`、`JwtBearer` 由 AspNetCore 包传递依赖，无需重复声明；若项目开了中央包管理（`Directory.Packages.props` + `ManagePackageVersionsCentrally`），要把这些版本一并加到 `PackageVersion`。

## 2. Program.cs

```csharp
using Autofac;
using Autofac.Extensions.DependencyInjection;
using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.AspNetCore;
using CoreFrameWebAPI.Core;
using YourApp;

var builder = WebApplication.CreateBuilder(args);

// ① 配置必须最先注入：框架内的 AppSetting.App 读的是静态 Configuration
builder.Services.AddSingleton(new AppSetting(builder.Configuration));

builder.Services.AddEndpointsApiExplorer();
builder.AddFrameJwt();                      // 需要 WebApplicationBuilder
builder.Services.AddFrameAuthorization();
builder.Services.AddFrameSwagger();
builder.Services.AddFrameSqlSugar();
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();

// ② 业务程序集显式传入
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(cb =>
    cb.RegisterModule(new AutofacModuleRegister(typeof(YourService).Assembly)));

var app = builder.Build();

app.UseRouting();
app.UseStaticHttpContexts();                // SQL 审计日志需要
if (app.Environment.IsDevelopment())
{
    app.UseFrameSwagger();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

## 3. appsettings.json 最小可用版

```json
{
  "Urls": "http://*:19101",
  "Audience": {
    "Issuer": "Mine",
    "Audience": "wr",
    "Secret": "至少16位的随机字符串",
    "Expiration": "120"
  },
  "Authentication": { "Enabled": false },
  "MainDB": "local",
  "DBS": [
    {
      "ConnId": "local",
      "MainConnId": "",
      "DBType": 4,
      "Enabled": true,
      "HitRate": 10,
      "Connection": "PORT=5432;DATABASE=Demo;HOST=localhost;USER ID=postgres;PASSWORD=postgres"
    }
  ],
  "Startup": {
    "Swagger": {
      "Enabled": true,
      "ApiName": "DemoAPI",
      "XmlName": "YourApp.xml",
      "Xmls": [ "CoreFrameWebAPI.Abstractions.xml" ],
      "Versions": [ "v1" ],
      "Auth": { "Enabled": false, "UserName": "admin", "Passwrod": "admin" }
    },
    "Cors": { "PolicyName": "CorsPolicy", "EnableAllIPs": true }
  },
  "AppSetting": {
    "SqlAOP": { "Enabled": true },
    "DBAOP": { "Enabled": false }
  },
  "SqlSugar": { "EnableSqlLog": false }
}
```

`Xmls` 里的文件名必须与 `dotnet build` 生成的 xml 一致，否则 Swagger 找不到注释。项目需开 `<GenerateDocumentationFile>true</GenerateDocumentationFile>`，并 `<NoWarn>$(NoWarn);1591</NoWarn>` 消除“缺少 XML 注释”警告。

## 4. 实体示例

```csharp
using SqlSugar;

[SugarTable("plat.demo_user")]
public class DemoUser
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "user_id")]
    public string UserId { get; set; }

    [SugarColumn(ColumnName = "user_name")]
    public string UserName { get; set; }

    [SugarColumn(ColumnName = "user_active")]
    public bool? UserActive { get; set; }

    [SugarColumn(ColumnName = "crt_datetime", IsOnlyIgnoreUpdate = true)]
    public DateTime? CrtDatetime { get; set; }

    [SugarColumn(ColumnName = "mod_datetime", IsOnlyIgnoreInsert = true)]
    public DateTime? ModDatetime { get; set; }
}
```

## 5. 服务与控制器

```csharp
public interface IDemoUserService
{
    Task<ResultModel> Get(BasicSearchModel m);
    Task<ResultModel> Post(DemoUser e);
    Task<ResultModel> Put(DemoUser e);
    Task<ResultModel> Delete(List<DemoUser> list);
}

public class DemoUserService : IDemoUserService
{
    private readonly IDbContext<DemoUser> _dal;
    public DemoUserService(IDbContext<DemoUser> dal) => _dal = dal;

    public async Task<ResultModel> Get(BasicSearchModel m)
    {
        var rm = new ResultModel();
        try
        {
            var data = await _dal.QueryPage(x => x.UserActive == true, m.PageIndex, m.PageSize);
            rm.Data = new ReturnPageModel<DemoUser> { List = data, PageIndex = m.PageIndex, PageSize = m.PageSize };
        }
        catch (Exception ex) { rm.ResultCode = "10001"; rm.ResultMsg = ex.Message; }
        return rm;
    }

    public async Task<ResultModel> Post(DemoUser e)
    {
        var rm = new ResultModel();
        try
        {
            e.UserId = Guid.NewGuid().ToString();
            e.CrtDatetime = DateTime.Now;
            if (!await _dal.Insert(e)) { rm.ResultCode = "10001"; rm.ResultMsg = "插入失败"; }
        }
        catch (Exception ex) { rm.ResultCode = "10001"; rm.ResultMsg = ex.Message; }
        return rm;
    }

    public async Task<ResultModel> Put(DemoUser e)
    {
        var rm = new ResultModel();
        try
        {
            e.ModDatetime = DateTime.Now;
            if (!await _dal.Update(e)) { rm.ResultCode = "10001"; rm.ResultMsg = "更新失败"; }
        }
        catch (Exception ex) { rm.ResultCode = "10001"; rm.ResultMsg = ex.Message; }
        return rm;
    }

    public async Task<ResultModel> Delete(List<DemoUser> list)
    {
        var rm = new ResultModel();
        try
        {
            if (!await _dal.Delete(list)) { rm.ResultCode = "10001"; rm.ResultMsg = "删除失败"; }
        }
        catch (Exception ex) { rm.ResultCode = "10001"; rm.ResultMsg = ex.Message; }
        return rm;
    }
}
```

控制器骨架：

```csharp
[ApiController]
[Route("api/[controller]/[action]")]
[Authorize("Permission")]
public class BasicController : ControllerBase { }

public class DemoUserController : BasicController
{
    private readonly IDemoUserService _svc;
    public DemoUserController(IDemoUserService svc) => _svc = svc;

    [HttpPost] public async Task<IActionResult> Get([FromBody] BasicSearchModel m) => Ok(await _svc.Get(m));
    [HttpPost] public async Task<IActionResult> Post([FromBody] DemoUser e) => Ok(await _svc.Post(e));
    [HttpPut]  public async Task<IActionResult> Put([FromBody] DemoUser e) => Ok(await _svc.Put(e));
    [HttpDelete] public async Task<IActionResult> Delete([FromBody] List<DemoUser> l) => Ok(await _svc.Delete(l));
}
```

## 6. 事务示例

```csharp
private readonly IUnitOfWork _uow;

public async Task<ResultModel> BatchInsert(List<DemoUser> list)
{
    var rm = new ResultModel();
    try
    {
        _uow.BeginTran();
        await _dal.Insertable(list);
        _uow.CommitTran();
    }
    catch (Exception ex)
    {
        _uow.RollbackTran();
        rm.ResultCode = "10001";
        rm.ResultMsg = ex.Message;
    }
    return rm;
}
```

`IUnitOfWork` 与 `IDbContext<T>` 共用同一个 `SqlSugarClient`（都是 PerLifetimeScope），所以事务能覆盖同一请求内的仓储操作。

## 7. 验证清单

1. `dotnet build` 零错误，生成的 xml 在输出目录。
2. 启动后 `/{ApiName}/index.html` 能打开，接口按 `api/[controller]/[action]` 列出。
3. `Get` 接口能打通 Controller → Service → DbContext → SqlSugar。
4. 打开 `AppSetting:SqlAOP` 后，`log/` 目录出现 SQL 日志。
