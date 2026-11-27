﻿using MyTool.DBOperator;
using MyTool.FileSearchCode;
using MyTool.UrlGet;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");
//Log.LogSplit.RunLogSplit("./Log/user_log.txt");

#region 获取http是否可以访问
// var tool = new Geturl();
// var summary = await tool.GetUrl();

// Console.WriteLine();
// Console.WriteLine("===== 检测完成 =====");
// Console.WriteLine($"总数: {summary.Total}");
// Console.WriteLine($"成功: {summary.Ok}");
// Console.WriteLine($"失败: {summary.Fail}");
// Console.WriteLine($"输出: {summary.OutputPath}");
#endregion

#region 扫描指定文本信息 （zip/txt）
// ====== 自定义配置示例 ======
//var searcher = new SearchCode();
//var options = new SearchOptions
//{
//    // 推荐使用 SearchPaths：支持混合输入！
//    // 可以放文件夹路径（递归扫描子目录），也可以直接放具体的 txt/xml/log/zip 等文件路径
//    SearchPaths = new List<string>
//    {
//        // 示例2：直接指定一个普通文本文件（.log/.txt/.xml/无后缀 等都支持）
//        //@"C:\Users\3000100552\Downloads\single_file\error_report.log",

//        // 示例3：直接指定一个压缩包 .zip，会自动解析包内的 xml 及无后缀文件
//        //@"C:\Users\3000100552\Downloads\archive_package\202608_logs.zip",

//        // 示例1：文件夹 → 递归扫描其中所有子目录及文件
//        @"C:\Users\3000100552\Downloads\Down\test",
//    },
//    SearchText = "TCP error code 10061:",//10060  10061   Exception is Could not connect to net   TCP error code 10061:        No Url Found    Error Code = 3014683, Source = Camstar.XMLClient.API.csiConnectionImpl.createSession()
//    //SearchText = @"10060|10061",//正则匹配
//    IgnoreCase = true,
//    //UseRegex = true,//正则表达式
//    IncludeNoExtension = true,
//    ScanZipFiles = true,

//    // 控制台进度日志开关（默认 true）
//    // = true ：扫描过程中输出 [任务启动] / [扫描目录] / [!] 发现匹配 / [处理压缩包] 等带时间戳的进度日志
//    // = false：控制台更干净，只在最后打印 搜索报告正文
//    EnableConsoleLog = false
//};
//// 旧写法 SearchFolders 依然可用（也已兼容文件夹+文件混合），但推荐切到 SearchPaths
//// options.SearchFolders = new List<string> { @"C:\Users\3000100552\Downloads\logs" };
//var result = searcher.Search(options);
//string reportDir = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\resclas";
//if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
//var path = @"ees101.28_20".Replace(@"\", "_");
//path = path.Replace(@"-", "_");
//string reportCsv = Path.Combine(reportDir, $"res_report_{path}.csv");
//searcher.ExportReportToFile(result, options, reportCsv);

//// 控制台打印（输出量大时可能被 sandbox 截断，但 CSV 已经保存）
////searcher.PrintReport(result, options);
#endregion

#region 从共享文件夹拉取日志到本地（zip/txt）+ 本地搜索
// ====== 第 1 步：从共享文件夹并行拉取 zip/txt 到本地镜像 ======
// 远端固定结构：\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log\{Host}\Logs\{Date}\{SubFolder}
// 会变动的只有 Host（主机名）和 Date（日期），都做成参数；子目录暂时只需要 SEE
var puller = new SharePuller();
var pullResult = puller.Pull(new PullOptions
{
    Host = "csj-mp-ees21",          // 主机名（会变动）
    Date = "2026-03-11",             // 日期（会变动）
    SubFolder = "SEE",               // 暂时只需要 SEE 的文件内容
    LocalRoot = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\share_cache",
    PullExtensions = new List<string> { ".zip", ".txt" },
    Incremental = true,              // 增量：同名同大小跳过，重复运行秒级完成
    MaxDegreeOfParallelism = 16
});

// ====== 第 2 步：SearchCode 搜索本地镜像（本地磁盘读取，远快于直接搜共享路径） ======
var searcher = new SearchCode();
var options = new SearchOptions
{
    SearchPaths = new List<string> { pullResult.LocalFolder },
    SearchText = "TCP error code 10061:",//10060  10061   Exception is Could not connect to net   TCP error code 10061:        No Url Found    Error Code = 3014683, Source = Camstar.XMLClient.API.csiConnectionImpl.createSession()
    //SearchText = @"10060|10061",//正则匹配
    IgnoreCase = true,
    //UseRegex = true,//正则表达式
    IncludeNoExtension = true,
    ScanZipFiles = true,
    EnableConsoleLog = true
};
var result = searcher.Search(options);

string reportDir = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\resclas";
if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
// 报告文件名取本地镜像目录末3段（Host_Date_SubFolder），避免整段路径转义后过长
string reportName = string.Join("_", pullResult.LocalFolder.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).TakeLast(3)).Replace("-", "_");
string reportCsv = Path.Combine(reportDir, $"res_report_{reportName}.csv");
searcher.ExportReportToFile(result, options, reportCsv);
Console.WriteLine($"报告已导出: {reportCsv}");
#endregion

#if false // 原数据库插入示例，暂时停用（优先跑上方"拉取+搜索"流程；需要时改回 true）
#region 数据库插入
// ====== 使用路径文件内容插入 SQLite（自动拆分超长 SQL，不会报 "SQL too long"） ======
string sqlFilePath = @"C:\Users\3000100552\Downloads\sql.sql"; // 待执行的 .sql 脚本
string dbPath = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\DBOperator\db\user_log.db";  // 目标 SQLite 库文件（不存在会自动创建）

using (var db = new SqliteOperator(dbPath))
{
    // 1. 先建表（sql.sql 里只有 INSERT，没有建表语句；sourcetype 不在 INSERT 列里，走默认值 'search'）
    db.ExecuteSql("""
        CREATE TABLE IF NOT EXISTS search_strategy (
            Strategy    VARCHAR(512),
            Draft       VARCHAR(512),
            Archieved   VARCHAR(512),
            NodeId      VARCHAR(512),
            Types       VARCHAR(512),
            MatchType   VARCHAR(512),
            MatchedText VARCHAR(512),
            sourcetype  VARCHAR(32) NOT NULL DEFAULT 'search'
        );
        """);

    // 2. 执行整个 .sql 脚本文件（12562 条独立 INSERT INTO ... VALUES (...);，自动拆分逐条执行）
    int affected = db.ExecuteSqlFile(sqlFilePath);

    // 也可以只执行某一段 SQL 文本（单条 / 多条 / VALUES (),() 多行写法都支持）：
    // int affected = db.ExecuteSql("INSERT INTO search_strategy (Strategy, Draft, Archieved, NodeId, Types, MatchType, MatchedText) VALUES ('A', '', '', 'N1', 'End', 'Reference', 'X');");

    // 或者用参数化批量插入（自动按 500 行/条 分块）：
    // db.Insert("search_strategy", new[] { "Strategy", "NodeId", "Types" },
    //     new[] { new object?[] { "ACS_ActionFailPopWindows", "Start Machine", "End" },
    //             new object?[] { "ACS_APV_Arrived_Request", "AppCmd_ToACS_OK_2", "AppCmd" } });

    Console.WriteLine();
    Console.WriteLine("===== 数据库插入完成 =====");
    Console.WriteLine($"SQL 文件:   {sqlFilePath}");
    Console.WriteLine($"数据库文件: {dbPath}");
    Console.WriteLine($"受影响行数: {affected}");
    Console.WriteLine($"表内总行数: {db.ExecuteScalar("SELECT COUNT(*) FROM search_strategy")}");
}
#endregion
#endif
