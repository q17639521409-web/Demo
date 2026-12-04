using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MyTool.FileSearchCode
{
    /// <summary>
    /// 共享文件夹拉取任务的配置参数
    /// 远端固定结构：{RemoteRoot}\{Host}\Logs\{Date}\{SubFolder}
    /// 例如：\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log\csj-mp-ees21\Logs\2026-03-11\SEE
    /// 其中 Host（主机名）与 Date（日期）会变动，作为参数传入
    /// </summary>
    public class PullOptions
    {
        /// <summary>
        /// 远端共享根目录（固定前缀），默认 \\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log
        /// </summary>
        public string RemoteRoot { get; set; } = @"\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log";

        /// <summary>
        /// 日志主机名（会变动），如 csj-mp-ees21
        /// </summary>
        public string Host { get; set; }

        /// <summary>
        /// 日志日期（会变动），如 2026-03-11
        /// </summary>
        public string Date { get; set; }

        /// <summary>
        /// 日期目录下的子目录名（默认 SEE；同层还有其他子目录，暂时只需要 SEE 的文件内容）
        /// </summary>
        public string SubFolder { get; set; } = "SEE";

        /// <summary>
        /// 本地镜像缓存根目录；远端 {Host}\{Date}\{SubFolder} 的内容会镜像到 {LocalRoot}\{Host}\{Date}\{SubFolder}
        /// 保留结构后天然支持跨日期增量缓存
        /// </summary>
        public string LocalRoot { get; set; }

        /// <summary>
        /// 只拉取这些扩展名的文件（默认 .zip 和 .txt）
        /// </summary>
        public List<string> PullExtensions { get; set; } = new List<string> { ".zip", ".txt" };

        /// <summary>
        /// 是否递归拉取子目录（默认 true）
        /// </summary>
        public bool Recursive { get; set; } = true;

        /// <summary>
        /// 增量模式：本地已存在同名且同大小的文件时跳过（默认 true）
        /// </summary>
        public bool Incremental { get; set; } = true;

        /// <summary>
        /// 并行拉取的最大线程数（默认 16；对 SMB 大量小文件场景，并发是提速关键）
        /// </summary>
        public int MaxDegreeOfParallelism { get; set; } = 16;

        /// <summary>
        /// 是否在控制台输出进度日志（默认 true）
        /// </summary>
        public bool EnableConsoleLog { get; set; } = false;
    }

    /// <summary>
    /// 一次拉取操作的结果汇总
    /// </summary>
    public class PullResult
    {
        /// <summary>
        /// 远端源目录完整路径（UNC）
        /// </summary>
        public string RemoteFolder { get; set; }

        /// <summary>
        /// 本地镜像目录完整路径（可直接作为 SearchOptions.SearchPaths 的输入）
        /// </summary>
        public string LocalFolder { get; set; }

        /// <summary>
        /// 远端匹配扩展名的文件总数
        /// </summary>
        public int TotalFiles { get; set; }

        /// <summary>
        /// 本次实际复制到本地的文件数
        /// </summary>
        public int CopiedFiles { get; set; }

        /// <summary>
        /// 增量跳过的文件数（本地已存在同名同大小文件）
        /// </summary>
        public int SkippedFiles { get; set; }

        /// <summary>
        /// 拉取失败的文件数
        /// </summary>
        public int FailedFiles { get; set; }

        /// <summary>
        /// 本次实际复制的总字节数
        /// </summary>
        public long CopiedBytes { get; set; }

        /// <summary>
        /// 本次拉取总耗时
        /// </summary>
        public TimeSpan Elapsed { get; set; }
    }

    /// <summary>
    /// 批量拉取参数：填写服务器名称列表 + 日期范围，可修改文件夹地址等
    /// 将按 Hosts × [StartDate, EndDate] 逐个（主机 × 每一天）执行拉取
    /// </summary>
    public class BatchPullParam
    {
        /// <summary>
        /// 服务器名称列表（如 csj-mp-ees01、csj-mp-ees21），可一次拉取多台
        /// </summary>
        public List<string> Hosts { get; set; }

        /// <summary>
        /// 起始日期（含）
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// 结束日期（含）
        /// </summary>
        public DateTime EndDate { get; set; }

        /// <summary>
        /// 远端共享根目录（固定前缀，可修改）
        /// </summary>
        public string RemoteRoot { get; set; } = @"\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log";

        /// <summary>
        /// 日期目录下的子目录名（默认 SEE，可修改为其他子目录）
        /// </summary>
        public string SubFolder { get; set; } = "SEE";

        /// <summary>
        /// 本地镜像缓存根目录；远端 {Host}\{Date}\{SubFolder} → 本地 {LocalRoot}\{Host}\{Date}\{SubFolder}
        /// </summary>
        public string LocalRoot { get; set; }

        /// <summary>
        /// 只拉取这些扩展名的文件（默认 .zip 和 .txt）
        /// </summary>
        public List<string> PullExtensions { get; set; } = new List<string> { ".zip", ".txt" };

        /// <summary>
        /// 是否递归拉取子目录（默认 true）
        /// </summary>
        public bool Recursive { get; set; } = true;

        /// <summary>
        /// 增量模式：本地已存在同名且同大小的文件时跳过（默认 true）
        /// </summary>
        public bool Incremental { get; set; } = true;

        /// <summary>
        /// 单个 (Host, Date) 拉取的并行线程数（默认 16）
        /// </summary>
        public int MaxDegreeOfParallelism { get; set; } = 16;

        /// <summary>
        /// 是否输出每文件进度日志（关键/汇总日志始终输出）
        /// </summary>
        public bool EnableConsoleLog { get; set; } = false;
    }

    /// <summary>
    /// 批量拉取结果汇总
    /// </summary>
    public class BatchPullResult
    {
        /// <summary>
        /// 每个成功 (Host, Date) 的拉取结果
        /// </summary>
        public List<PullResult> Pulls { get; set; } = new List<PullResult>();

        /// <summary>
        /// 远端不存在的目录（host + date 组合），已跳过未中断批次
        /// </summary>
        public List<string> MissingFolders { get; set; } = new List<string>();

        public int TotalFiles => Pulls.Sum(p => p.TotalFiles);
        public int CopiedFiles => Pulls.Sum(p => p.CopiedFiles);
        public int SkippedFiles => Pulls.Sum(p => p.SkippedFiles);
        public int FailedFiles => Pulls.Sum(p => p.FailedFiles);
        public long CopiedBytes => Pulls.Sum(p => p.CopiedBytes);
        public TimeSpan Elapsed { get; set; }
    }

    /// <summary>
    /// 从 SMB 共享文件夹并行拉取（zip/txt 等）文件到本地镜像目录的服务类
    /// 拉取完成后将 PullResult.LocalFolder 传给 SearchCode 即可在本地高速搜索，
    /// 避免直接在共享路径上逐文件串行读取造成的网络往返延迟
    /// </summary>
    public class SharePuller
    {
        private PullOptions _options;

        /// <summary>
        /// 批量拉取：按 Hosts × [StartDate, EndDate] 逐台主机、逐天拉取到本地镜像
        /// 单个 (Host, Date) 远端目录不存在时记录到 MissingFolders 并跳过，不中断整个批次
        /// </summary>
        /// <param name="options">批量拉取参数</param>
        /// <returns>批量拉取结果汇总（Pulls 内每个结果的 LocalFolder 可直接交给 SearchCode 搜索）</returns>
        public BatchPullResult BatchPull(BatchPullParam options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));
            if (options.Hosts == null || options.Hosts.Count == 0)
                throw new ArgumentException("Hosts（服务器名称列表）不能为空", nameof(options.Hosts));
            if (string.IsNullOrWhiteSpace(options.LocalRoot))
                throw new ArgumentException("LocalRoot（本地镜像根目录）不能为空", nameof(options.LocalRoot));
            if (options.StartDate > options.EndDate)
                throw new ArgumentException("StartDate 不能大于 EndDate", nameof(options));
            if (options.SubFolder == null)
                options.SubFolder = "SEE";

            int totalDays = (int)(options.EndDate.Date - options.StartDate.Date).TotalDays + 1;
            var watch = Stopwatch.StartNew();
            var batchResult = new BatchPullResult();

            Log($"[批量拉取启动] 主机数={options.Hosts.Count}（{string.Join(", ", options.Hosts)}），日期范围={options.StartDate:yyyy-MM-dd} ~ {options.EndDate:yyyy-MM-dd}（{totalDays} 天），子目录={options.SubFolder}");

            foreach (var host in options.Hosts)
            {
                for (DateTime date = options.StartDate; date <= options.EndDate; date = date.AddDays(1))
                {
                    try
                    {
                        var pull = Pull(new PullOptions
                        {
                            Host = host,
                            Date = date.ToString("yyyy-MM-dd"),
                            LocalRoot = options.LocalRoot,
                            SubFolder = options.SubFolder,
                            RemoteRoot = options.RemoteRoot,
                            PullExtensions = options.PullExtensions,
                            Recursive = options.Recursive,
                            Incremental = options.Incremental,
                            MaxDegreeOfParallelism = options.MaxDegreeOfParallelism,
                            EnableConsoleLog = options.EnableConsoleLog,
                        });
                        batchResult.Pulls.Add(pull);
                    }
                    catch (DirectoryNotFoundException)
                    {
                        // 远端该 (主机, 日期) 目录不存在：跳过继续下一组，不中断批次
                        string missing = Path.Combine(options.RemoteRoot, host, "Logs", date.ToString("yyyy-MM-dd"), options.SubFolder);
                        batchResult.MissingFolders.Add(missing);
                        LogError($"[批量拉取] 远端目录不存在，跳过: {missing}");
                    }
                }
            }

            watch.Stop();
            batchResult.Elapsed = watch.Elapsed;

            Log($"[批量拉取完成] 组合数={options.Hosts.Count * totalDays}，成功={batchResult.Pulls.Count}，远端缺失={batchResult.MissingFolders.Count}，" +
                $"总文件={batchResult.TotalFiles}，本次复制={batchResult.CopiedFiles}（{batchResult.CopiedBytes / 1024.0 / 1024.0:F2} MB），" +
                $"增量跳过={batchResult.SkippedFiles}，失败={batchResult.FailedFiles}，耗时={batchResult.Elapsed.TotalSeconds:F2}s");

            return batchResult;
        }

        /// <summary>
        /// 执行拉取：远端 {RemoteRoot}\{Host}\Logs\{Date}\{SubFolder} → 本地 {LocalRoot}\{Host}\{Date}\{SubFolder} 
        /// \\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log \csj-mp-ees21\Logs\2026-03-11\SEE
        /// </summary>
        /// <param name="options">拉取配置参数</param>
        /// <returns>拉取结果（含本地镜像目录，可直接交给 SearchCode 搜索）</returns>
        public PullResult Pull(PullOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.Host))
                throw new ArgumentException("Host 不能为空（如 csj-mp-ees21）", nameof(options.Host));
            if (string.IsNullOrWhiteSpace(options.Date))
                throw new ArgumentException("Date 不能为空（如 2026-03-11）", nameof(options.Date));
            if (string.IsNullOrWhiteSpace(options.LocalRoot))
                throw new ArgumentException("LocalRoot（本地镜像根目录）不能为空", nameof(options.LocalRoot));
            if (options.SubFolder == null)
                options.SubFolder = "SEE";

            _options = options;

            // 远端路径：固定前缀 + 主机 + Logs + 日期 + 子目录（默认 SEE）
            string remoteFolder = Path.Combine(options.RemoteRoot, options.Host, "Logs", options.Date, options.SubFolder);
            // 本地镜像：保留 Host\Date\SubFolder 结构，支持跨日期增量缓存
            string localFolder = Path.Combine(options.LocalRoot, options.Host, options.Date, options.SubFolder);

            if (!Directory.Exists(remoteFolder))
                throw new DirectoryNotFoundException($"远端目录不存在或无权访问: {remoteFolder}");

            var watch = Stopwatch.StartNew();
            Log($"[拉取启动] 远端: {remoteFolder}, 本地: {localFolder}", true);
            Log($"[拉取条件] 扩展名={string.Join(" ", options.PullExtensions)}，递归={options.Recursive}，增量={options.Incremental}，并行度={options.MaxDegreeOfParallelism}", true);

            // 1. 安全递归枚举远端匹配文件（遇权限错误的子目录跳过，不中断整体）
            var remoteFiles = new List<FileInfo>();
            CollectRemoteFiles(remoteFolder, remoteFiles);

            // 2. 并行复制到本地镜像
            Directory.CreateDirectory(localFolder);
            int copied = 0, skipped = 0, failed = 0;
            long copiedBytes = 0;

            Parallel.ForEach(remoteFiles, new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, options.MaxDegreeOfParallelism)
            }, fi =>
            {
                // 计算远端文件相对 remoteFolder 的路径，保持目录结构镜像
                string relative = fi.FullName.Substring(remoteFolder.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string dest = Path.Combine(localFolder, relative);
                string destDir = Path.GetDirectoryName(dest);

                try
                {
                    // 增量模式：同名且同大小 → 跳过（重复运行秒级完成）
                    if (options.Incremental && File.Exists(dest) && new FileInfo(dest).Length == fi.Length)
                    {
                        Interlocked.Increment(ref skipped);
                        return;
                    }

                    if (!string.IsNullOrEmpty(destDir))
                        Directory.CreateDirectory(destDir);

                    File.Copy(fi.FullName, dest, true);
                    Interlocked.Increment(ref copied);
                    Interlocked.Add(ref copiedBytes, fi.Length);
                    Log($"      [已拉取] {relative}  ({fi.Length / 1024.0:F1} KB)", true);
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref failed);
                    LogError($"拉取文件出错 [{fi.FullName} -> {dest}]: {ex.Message}");
                }
            });

            watch.Stop();

            var result = new PullResult
            {
                RemoteFolder = remoteFolder,
                LocalFolder = localFolder,
                TotalFiles = remoteFiles.Count,
                CopiedFiles = copied,
                SkippedFiles = skipped,
                FailedFiles = failed,
                CopiedBytes = copiedBytes,
                Elapsed = watch.Elapsed
            };

            Log($"[拉取完成] 总文件={result.TotalFiles}，本次复制={result.CopiedFiles}（{result.CopiedBytes / 1024.0 / 1024.0:F2} MB），" +
                $"增量跳过={result.SkippedFiles}，失败={result.FailedFiles}，耗时={result.Elapsed.TotalSeconds:F2}s", true);

            return result;
        }

        /// <summary>
        /// 递归枚举远端目录中匹配扩展名的文件（安全递归：单个子目录出错只跳过该目录）
        /// </summary>
        /// <param name="folder">当前枚举的远端目录</param>
        /// <param name="files">收集到的远端文件列表</param>
        private void CollectRemoteFiles(string folder, List<FileInfo> files)
        {
            try
            {
                var di = new DirectoryInfo(folder);

                foreach (var fi in di.EnumerateFiles())
                {
                    string ext = fi.Extension.ToLowerInvariant();
                    if (_options.PullExtensions == null || !_options.PullExtensions.Contains(ext))
                        continue;
                    files.Add(fi);
                }

                if (!_options.Recursive)
                    return;

                foreach (var sub in di.EnumerateDirectories())
                {
                    CollectRemoteFiles(sub.FullName, files);
                }
            }
            catch (Exception ex)
            {
                LogError($"枚举远端目录出错 [{folder}]: {ex.Message}");
            }
        }

        /// <summary>
        /// 输出普通信息日志（带时间戳前缀）；isDetail=true 的明细日志（每文件进度）受 EnableConsoleLog 开关控制，
        /// 关键日志（启动/条件/完成/批量汇总）始终输出
        /// </summary>
        private void Log(string message, bool isDetail = false, bool EnableConsole = false)
        {
            if (isDetail && _options != null && !_options.EnableConsoleLog && !EnableConsole)
                return;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
        }

        /// <summary>
        /// 输出错误级别日志到标准错误流（不受 EnableConsoleLog 影响，始终输出）
        /// </summary>
        private void LogError(string message)
        {
            Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [错误] {message}");
        }
    }
}
