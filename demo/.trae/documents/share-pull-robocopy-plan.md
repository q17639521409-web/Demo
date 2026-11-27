# 计划：MyTool 增加 SMB 共享文件夹高效拉取步骤（SearchCode 前置）

## Context（背景）

用户当前流程：
1. **手动**从共享文件夹 `\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log\csj-mp-ees21\Logs\{日期}\SEE` 复制日志到本地
2. 运行 `MyTool` 的 `SearchCode`（[SearchCode.cs](file:///c:/Achong/M/Project/GitHub/Demo/demo/MyTool/FileSearchCode/SearchCode.cs)）在本地副本中搜索文本关键词

痛点：
- 直接把 UNC 路径喂给 SearchCode 执行特别慢——当前实现是**单线程串行**逐文件扫描，每个文件都要走 SMB 网络 open/read/close 往返，海量小日志文件时延迟叠加严重
- 手动 Explorer 复制也是单线程、无增量，重复拉取浪费时间

**结论**：方向仍然是"先拉到本地、再本地搜索"（本地磁盘随机读远快于 SMB），只需把拉取这一步自动化并提速。

## 方案：新增 SharePuller（robocopy 封装）+ Program.cs 串联"拉取→搜索"

选用 robocopy 而非 C# 手写并行拷贝的理由：
- Windows 内置、SMB 上最快最稳的拷贝引擎，`/MT` 多线程并发
- `/XO` 增量同步：本地已存在且不旧于远端的文件直接跳过 → 重复按天拉日志时秒级完成
- `/R:1 /W:1` 失败快速重试，不被被占用文件卡死
- 零 NuGet 依赖，代码量小

（备选方案：在 SearchCode 内部对 UNC 路径做并行化直接搜远端——仍受每文件网络往返限制，收益远低于本地化，且改动大，不采用。）

## 改动文件

### 1. 新增 `MyTool/FileSearchCode/SharePuller.cs`

新类 `SharePuller`，风格与现有 `SearchCode` 一致（数据类 + 服务类 + 注释）：

```csharp
public class PullOptions
{
    List<string> RemotePaths;      // UNC 远端目录列表（如 \\autosys_log.ad.shared\...\2026-03-11\SEE）
    string LocalRoot;              // 本地镜像根目录（如 MyTool\FileSearchCode\share_cache）
    int ThreadCount = 32;          // robocopy /MT
    bool Incremental = true;       // /XO 跳过已存在且不旧的文件
    bool EnableConsoleLog = true;  // 是否转发 robocopy 输出
}

public class PullResult
{
    List<string> LocalFolders;     // 实际落地的本地目录（供 SearchCode 直接消费）
    int ExitCode;                  // robocopy 退出码
    TimeSpan Elapsed;
    string RawOutput;              // robocopy 完整输出（排查用）
}

public class SharePuller
{
    public PullResult Pull(PullOptions options);
}
```

实现要点：
- 对每个 `RemotePath` 计算本地目标目录：`{LocalRoot}\{倒数第3段主机名}\{日期}\{末段子目录}`（保持远端结构，天然支持跨日期增量缓存）；简单做法：取 UNC 路径中 `Logs` 之后的相对结构拼接到 LocalRoot
- 组装 robocopy 参数：
  `robocopy "<remote>" "<local>" /E /MT:{ThreadCount} /R:1 /W:1 /NFL /NDL /NP /XO`
  （`/NFL /NDL /NP` 关掉逐文件/逐目录列表与进度条，减少输出量加速；`/XO` 受 Incremental 开关控制）
- `Process.Start` + `ReadToEndAsync` 同步捕获 stdout/stderr，EnableConsoleLog 时同时转发到 Console
- **退出码判定**：robocopy 0–7 均为成功（0=无变化，1=有复制，2=有多余文件，4=有不匹配…），`>=8` 才按失败处理并抛异常/记录错误
- 成功后将各本地目录加入 `PullResult.LocalFolders`

### 2. 修改 `MyTool/Program.cs`

在现有"扫描指定文本信息 (zip/txt)" region 前面增加"共享文件夹拉取"步骤并串联（保持现有注释掉的示例风格，提供可启用的一键流程）：

```csharp
// 第 1 步：从共享文件夹增量拉取到本地镜像
var puller = new SharePuller();
var pull = puller.Pull(new PullOptions
{
    RemotePaths = new List<string> { @"\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log\csj-mp-ees21\Logs\2026-03-11\SEE" },
    LocalRoot = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\share_cache",
    ThreadCount = 32,
    Incremental = true
});

// 第 2 步：SearchCode 搜索本地镜像（SearchPaths = pull.LocalFolders）
var options = new SearchOptions { SearchPaths = pull.LocalFolders, SearchText = "...", ... };
var result = searcher.Search(options);
searcher.ExportReportToFile(result, options, reportCsv);
```

### 3. 不改动的部分

- `SearchCode.cs` 核心逻辑不动（它只面向本地路径，职责清晰）
- 项目无新依赖（robocopy 是系统命令）

## 验证方式

1. `dotnet build MyTool` 编译通过
2. 用一个小的远端子目录（如某个单日 SEE 目录）跑一次：确认本地 `share_cache` 结构正确、文件数与远端一致、`PullResult.LocalFolders` 指向正确
3. **再跑一次同一目录**：验证 `/XO` 增量生效（秒级完成，日志显示跳过）
4. 串上 SearchCode 搜索关键词（如 `TCP error code 10061:`），确认 CSV 报告生成、行号/文件夹统计正常
5. 对比耗时：直接搜 UNC vs 拉取+本地搜索，确认后者显著更快
