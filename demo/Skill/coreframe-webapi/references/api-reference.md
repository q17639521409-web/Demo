# CoreFrameWebAPI API 参考

## 目录

- [命名空间与类型](#命名空间与类型)
- [CoreFrameWebAPI.Abstractions](#coreframeworkapiabstractions)
- [CoreFrameWebAPI.Core](#coreframeworkapicore)
- [CoreFrameWebAPI.AspNetCore](#coreframeworkapiaspnetcore)
- [配置键清单](#配置键清单)
- [已知限制](#已知限制)

## 命名空间与类型

三个包命名空间与包名一致：`CoreFrameWebAPI.Abstractions`、`CoreFrameWebAPI.Core`、`CoreFrameWebAPI.AspNetCore`。AspNetCore 包内有 `GlobalUsings.cs`，宿主侧仍需自己 using 三个命名空间。

| 类型 | 包 | 命名空间 |
|---|---|---|
| `IDbContext<T>` / `IUnitOfWork` | Abstractions | CoreFrameWebAPI.Abstractions |
| `ResultModel` / `ResultModel<T>` / `ReturnResultModel<T>` / `ReturnPageModel<T>` / `DocResultModel` | Abstractions | 同上 |
| `BasicSearchModel` / `SortModel` / `ConditionFieldModel` / `ConditionModel` | Abstractions | 同上 |
| `DatabaseConfig` / `MutiDBOperate` / `DataBaseType` / `MainDb` / `EnumApiVersion` | Abstractions | 同上 |
| `AppSetting` / `JsonHelper` / `LogHelper` / `HttpHelper` / `Message` / `UtilConvert` | Core | CoreFrameWebAPI.Core |
| `DbContext<T>` / `UnitOfWork` / `AutofacModuleRegister` / `BaseDBConfig` / `DbLog` | AspNetCore | CoreFrameWebAPI.AspNetCore |
| `SqlsugarSetup` / `JwtExt` / `AuthorizationSetup` / `SwaggerExt` / `HttpContextSetup` / `MiddlewareHelpers` | AspNetCore | 同上 |
| `JwtHelper` / `TokenModelJwt` / `PermissionRequirement` / `PermissionHandler` / `PermissionItem` / `StaticHttpContext` / `IHttpContextCore` | AspNetCore | 同上 |

## CoreFrameWebAPI.Abstractions

### IDbContext&lt;T&gt;（T 必须 class, new()）

```csharp
ISqlSugarClient Db { get; }
Task<List<T>> Query();
Task<List<T>> Query(int pageIndex, int pageSize, int total);   // total 为 Oracle 分页用的总记录数
Task<List<T>> Query(Expression<Func<T, bool>> whereExpression);
Task<List<T>> QueryPage(Expression<Func<T, bool>> whereExpression, int pageIndex, int pageSize);
Task<int> Insertable(List<T> list);
Task<bool> Insert(T entity);
Task<bool> Update(T entity);
Task<bool> Delete(Expression<Func<T, bool>> whereExpression);
Task<bool> Delete(List<T> list);
```

### IUnitOfWork

```csharp
SqlSugarClient GetDbClient();
void BeginTran();
void CommitTran();
void RollbackTran();
void Dispose();
```

### 返回模型

| 类型 | 字段 | 默认值 |
|---|---|---|
| `ResultModel` | `string ResultCode` / `string ResultMsg` / `object Data` / `string MethodName` | `"100000"` / `"执行成功"` |
| `ResultModel<T>` | 同上，`Data` 为 `T` | 同上 |
| `ReturnResultModel<T>` | 同上（用于 Swagger 响应文档） | 同上 |
| `ReturnPageModel<T>` | `List<T> List` / `int Count` / `int PageIndex` / `int PageSize` / `int PageCount` | 1 / 0 / 1 / 0 / 100 |
| `DocResultModel` | `fileId` / `mongoDbId` / `fileName` / `base64` | — |

### 查询模型

`BasicSearchModel`：`PageIndex`(1)、`PageSize`(100)、`List<SortModel> SortList`、`List<string> FieldList`、`List<ConditionFieldModel> ConditionList`。

`SortModel`：`SortParam`、`Ascending`。

`ConditionFieldModel`：`Field`、`List<ConditionModel> Conditions`。

`ConditionModel`：`Type`（eq/ne/lt/lte/gt/gte/like/in/between）、`FirstValue`、`SecondValue`、`Operation`（and/or，默认 and）。

> 注意：`BasicSearchModel` 只是参数载体，框架**不会**自动把它翻译成 SQL；条件拼装需要业务自行实现。

### 数据库配置模型

```csharp
DatabaseConfig     { ConnId, DBType(int), Enabled, HitRate, Connection }
MutiDBOperate      { ConnId, MainConnId, Enabled, HitRate, Connection, DbType(DataBaseType) }
DataBaseType       { MySql=0, SqlServer=1, Sqlite=2, Oracle=3, PostgreSQL=4 }
MainDb.CurrentDbConnId  // 静态字段，AddFrameSqlSugar 时从配置 MainDB 赋值
```

## CoreFrameWebAPI.Core

### AppSetting

```csharp
AppSetting(IConfiguration configuration)   // 宿主注入，框架所有静态读取依赖它
AppSetting()                               // 读程序目录下的 AppSetting.json
static string App(params string[] sections)        // AppSetting.App("Audience","Secret")
static List<T> App<T>(params string[] sections)    // 绑定数组节点，如 App<MutiDBOperate>("DBS")
```

读取失败统一返回空串或空列表，不抛异常。

### UtilConvert（全部为扩展方法）

| 方法 | 行为 |
|---|---|
| `GetCString()` / `GetCString(errorValue)` | `ToString().Trim()`，null 返回 `""` 或指定值 |
| `GetCInt()` / `GetCInt(errorValue)` | 解析失败返回 0 或指定值 |
| `GetCDouble()` / `GetCDouble(errorValue)` | 同上，double |
| `GetCDecimal()` / `GetCDecimal(errorValue)` | 同上，decimal |
| `GetCMoney()` / `GetCMoney(errorValue)` | 同上，double |
| `GetCDate()` / `GetCDate(errorValue)` | 解析失败返回 `DateTime.MinValue` 或指定值 |
| `GetCBool()` | `bool.TryParse`，失败为 false |
| `GetIsEmptyOrNull()` | 空串 / `"undefined"` / `"null"` 视为空 |
| `GetIsNotEmptyOrNull()` | 上一条取反 |

### JsonHelper（Newtonsoft.Json 封装）

`ObjectToJson` / `JsonToObject(string,Type)` / `JsonToObject<T>` / `Serialize` / `Deserialize<T>` / `DataTableToJson` / `JsonToDataSet` / `JsonToDataTable` / `NewJsonToDataTable` / `GetJSON<T>` / `JSON<T>(List<T>)` / `ParseFormByJson<T>` / `JSON1<T>` / `ExtractObj` / `ExtractArr` / `ExtractAll` / `IsJson` / `JsonFormat`。

### LogHelper

```csharp
LogHelper.WriteLog(name, methodName, params string[] dataParas);
LogHelper.WriteErrorLog(name, methodName, Exception ex);   // 记完整堆栈
```

落盘路径：`{AppContext.BaseDirectory}/log/{yyyy-MM-dd}/{name}_{yyyyMMdd}.txt`，UTF-8，`FileShare.ReadWrite`。

### 其他

- `Message.GetMessage(this string str, int code, string language)`：**原样返回 str**，当前为占位实现。
- `HttpHelper.ParseQueryString(Dictionary<string,string>)`：查询串拼装。
- `HttpHelper` 内含实例化的 HttpRequestHelper 等（未在本次梳理中完整展开，需要具体请求能力时直接读源码或改用 `HttpClient`）。

## CoreFrameWebAPI.AspNetCore

### 数据访问

```csharp
public class DbContext<TEntity> : IDbContext<TEntity>
{
    DbContext();                       // 仅供 Autofac 泛型注册，直接 new 会报“未初始化”
    DbContext(IUnitOfWork unitOfWork); // 正常路径
    void ChangeDatabase(string configId);
    bool _multiTask;                   // true 时 Db 返回 CopyNew()，用于并发
}
```

`Db` 取值逻辑：实体带 `[SugarTable(TableDescription="xxx")]` 时先 `ChangeDatabase(xxx)`，再返回客户端。

`UnitOfWork(ISqlSugarClient)`：包装 AddFrameSqlSugar 注册的 `SqlSugarClient` 做事务。

`BaseDBConfig.MutiConnectionString`：`(allDbs, slaveDbs)`，按 `Enabled && MainConnId` 是否为空拆分主/从。

`DbLog`：SQL 审计日志载体（Ip/Api/User/Class/Method/Line/Sql/Para/ExecutionTime/BeforeData/AfterData/Ex）。

### 扩展方法一览

| 扩展 | 接收者 | 作用 | 依赖配置 |
|---|---|---|---|
| `AddFrameJwt()` | `WebApplicationBuilder` | JWT Bearer 认证，HS256，30s ClockSkew，失败回写 `Token-Error` 头 | `Audience:*` |
| `AddAuthentication_JWTSetup()` | `IServiceCollection` | 同上但走 services，供无 builder 场景 | `Audience:*` |
| `AddFrameAuthorization()` | `IServiceCollection` | 注册 `Client`/`Admin`/`SystemOrAdmin`/`A_S_O`/`Permission` 策略与 `PermissionHandler` | `Audience:*` |
| `AddFrameSwagger()` | `IServiceCollection` | Swagger 文档 + Basic 认证 | `Startup:Swagger:*` |
| `AddFrameSqlSugar()` | `IServiceCollection` | 多库 `SqlSugarClient`，主从、AOP 审计日志 | `MainDB`、`DBS`、`AppSetting:SqlAOP:Enabled` |
| `AddFrameHttpContext()` | `IServiceCollection` | 注册 `IHttpContextAccessor` | — |
| `AddFrameNewtonsoftJson()` | `IServiceCollection` | MVC 使用 Newtonsoft 序列化 | — |
| `UseStaticHttpContexts()` | `IApplicationBuilder` | 启用 `StaticHttpContext` | — |
| `UseJwtTokenAuth()` | `IApplicationBuilder` | `JwtTokenAuth` 中间件 | `Audience:*` |
| `UseOptionsReuestMildd()` | `IApplicationBuilder` | 处理 OPTIONS 预检 | — |

### 认证与权限

```csharp
JwtHelper.IssueJwt(TokenModelJwt)      // 签发
JwtHelper.SerializeJwt(string jwtStr)  // 解析（不验证签名，仅解码）
TokenModelJwt { Uid, Role, Expiration, IsPermanent, PastDueTime }
PermissionItem { Url, Name }           // 权限项
PermissionRequirement(deniedAction, permissions, claimType, issuer, audience, signingCredentials, expiration)
PermissionHandler : AuthorizationHandler<PermissionRequirement>
```

`Permission` 策略的实际行为：

- `Authentication:Enabled = false` → 直接 `Succeed`，不做任何校验（开发期默认）。
- 开启后仅检查请求头是否带 `x-token`，带了就放行；远程校验、Redis 校验、过期刷新在源码中被注释，属于尚未实现。

### StaticHttpContext

```csharp
StaticHttpContext.Current        // 当前 HttpContext
StaticHttpContext.IP             // 客户端 IP
StaticHttpContext.API            // 请求路径
StaticHttpContext.User           // x-user 头
StaticHttpContext.Configure(IHttpContextAccessor)
```

需配合 `app.UseStaticHttpContexts()`，SQL 审计日志依赖它取上下文。

### AutofacModuleRegister

```csharp
new AutofacModuleRegister(params Assembly[] assemblies)
```

注册内容：`DbContext<>`→`IDbContext<>`、`UnitOfWork`→`IUnitOfWork`（PerLifetimeScope），传入程序集内类型 `AsImplementedInterfaces()`（PerDependency）。

## 配置键清单

| 键路径 | 类型 | 说明 |
|---|---|---|
| `Audience:Issuer` | string | JWT 发行人，必须与签发一致 |
| `Audience:Audience` | string | JWT 订阅人 |
| `Audience:Secret` | string | HS256 密钥，**至少 16 位**；`SecretFile` 为密钥文件路径 |
| `Audience:Expiration` | string | 过期秒数（签发侧使用） |
| `Authentication:Enabled` | bool | false 时 `Permission` 策略全放行 |
| `Authentication:RemoteAuthentication` / `Type` / `RemoteUrl` | — | 远程认证预留，未启用 |
| `MainDB` | string | 主库 ConnId，对应 `DBS` 中的 `ConnId` |
| `DBS` | array | `ConnId` / `MainConnId` / `DBType`(0-4) / `Enabled` / `HitRate` / `Connection` |
| `Startup:Swagger:ApiName` / `XmlName` / `Xmls` / `Versions` | string / array | 文档名、主 XML、附加 XML 列表 |
| `Startup:Swagger:Auth:Enabled` / `UserName` / `Passwrod` | — | Swagger 页面 Basic 认证（**注意拼写是 Passwrod**） |
| `Startup:Cors:PolicyName` / `EnableAllIPs` / `AllowIPs` | — | CORS 策略名与白名单 |
| `AppSetting:SqlAOP:Enabled` | bool | 开启 SQL 执行日志 |
| `AppSetting:DBAOP:Enabled` | bool | 数据变更审计（RabbitMQ 发送尚未接上） |
| `SqlSugar:EnableSqlLog` | bool | 预留 |
| `Serilog:Info:Enabled` / `Error:Enabled` | bool | 预留 |
| `Urls` | string | Kestrel 监听地址，如 `http://*:19101` |

DBType 数字映射：MySql=0、SqlServer=1、Sqlite=2、Oracle=3、PostgreSQL=4。

## 已知限制

1. `AppSetting` 是静态单例，多租户或多配置源场景需要自己改造为 `IOptions<T>`。
2. `BasicSearchModel` 的 `ConditionList` 没有内置解析器，动态查询需业务实现。
3. `Message.GetMessage` 为空实现。
4. `PermissionHandler` 只做 `x-token` 存在性检查，完整令牌校验未启用。
5. `DbContext` 无参构造仅供 Autofac 泛型注册，直接 `new DbContext<T>()` 使用 `Db` 会抛 `InvalidOperationException`。
6. 包版本 1.0.0 发布于 nuget.org；本项目源码在 `CoreFrameWebAPI` 仓库的 `src/` 下。
