﻿﻿﻿﻿using System.Diagnostics;
using MyTool.DBOperator;
using MyTool.FileSearchCode;
using MyTool.UrlGet;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");
//Log.LogSplit.RunLogSplit("./Log/user_log.txt");

#if false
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
#endif

#if false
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
#endif

#if false
#region 从共享文件夹拉取日志到本地（zip/txt）+ 本地搜索

// 批量拉取示例：填写服务器名称列表 + 日期范围，可修改子目录/远端根目录，一次拉取多个内容
// 按 Hosts × 日期范围逐组拉取；远端某 (主机, 日期) 目录不存在会跳过并记录，不中断批次
var puller = new SharePuller();
var batchPull = puller.BatchPull(new BatchPullParam
{
   Hosts = new List<string> { "csj-mp-ees105"}, // 服务器名称列表（会变动）
   StartDate = new DateTime(2026, 12, 02),   // 起始日期（含）
   EndDate = new DateTime(2026, 12, 03),     // 结束日期（含）
   SubFolder = "SEE",                        // 修改子目录（默认 SEE）
   RemoteRoot = @"\\autosys_log.ad.shared\AutoSys_Log\RMSE3_Log", // 修改远端根目录
   LocalRoot = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\share_cache",
   Incremental = true,                       // 增量：同名同大小跳过，重复运行秒级完成
   MaxDegreeOfParallelism = 16
});
// 搜索全部拉取下来的本地镜像目录：
var searchPaths = batchPull.Pulls.Select(p => p.LocalFolder).ToList();
foreach(var path in searchPaths)
{
    Console.WriteLine($"searchPaths: {path}");
}

// // ====== 第 2 步：SearchCode 搜索本地镜像（本地磁盘读取，远快于直接搜共享路径） ======
var searcher = new SearchCode();
var options = new SearchOptions
{
    SearchPaths = searchPaths,
    //sevice:Execute - Application[   10060  10061   Exception is Could not connect to net   tcp报错:TCP error code 10061:        No Url Found    Error Code = 3014683, Source = Camstar.XMLClient.API.csiConnectionImpl.createSession()
    SearchText = "TCP error code 10061:",
    //SearchText = @"E3APPS_Email_Scheduler|APP_Service|SandiskCallEAPByCalAutoSystem_WebService|PLASMA_WebService|PORTABLE_DEVICE_SERVICE_NEW",//正则匹配
    //UseRegex = true,//正则表达式
    IgnoreCase = true,
    IncludeNoExtension = true,
    ScanZipFiles = true,
    EnableConsoleLog = false
};
var result = searcher.Search(options);

string reportDir = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\result";
if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
// 报告文件名取首个镜像目录末3段（Host_Date_SubFolder）；多组合时追加组数
string lastName = string.Join("_", searchPaths[0].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).TakeLast(3)).Replace("-", "_");
string reportName = searchPaths.Count > 1 ? $"{lastName}_等{searchPaths.Count}组" : lastName;
string reportCsv = Path.Combine(reportDir, $"res_report_{reportName}.csv");
searcher.ExportReportToFile(result, options, reportCsv);
Console.WriteLine($"报告已导出: {reportCsv}");

// 直接调用分析脚本：把刚导出的 CSV 路径作为参数传入，脚本自动在同目录生成 *_分析报告.md
string scriptPath = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\AnalyzeCSVresults\_gen_report.py";
var psi = new ProcessStartInfo
{
    FileName = "python",
    Arguments = $"\"{scriptPath}\" \"{reportCsv}\"",
    UseShellExecute = false,
    WorkingDirectory = Path.GetDirectoryName(scriptPath)!
};
Console.WriteLine($"调用分析文件: python \"{scriptPath}\" \"{reportCsv}\"");
using (var proc = Process.Start(psi))
{
    proc?.WaitForExit();
    Console.WriteLine($"分析完成（退出码 {proc?.ExitCode}），报告目录: {reportDir}");
}

#endregion
#endif

#if false
#region 本地搜索
var LocalRoot = $@"C:\Users\3000100552\Downloads\Down\181";

//SearchCode 搜索本地镜像（本地磁盘读取，远快于直接搜共享路径） ======
var searcher = new SearchCode();
var options = new SearchOptions
{
    SearchPaths = new List<string> { LocalRoot },
    //SearchPaths = new List<string> { pullResult.LocalFolder },

    SearchText = "Application[WaferCheckInCIM_Prod, 5473], Action [AppDynamicWeb, SetWaferStayout]",//[EQP_TEL_CELLCIA25_WaferStart][Call Cim To update wafer start] 10060  10061   Exception is Could not connect to net   TCP error code 10061:        No Url Found    Error Code = 3014683, Source = Camstar.XMLClient.API.csiConnectionImpl.createSession()
    //SearchText = @"E3APPS_Email_Scheduler|APP_Service|SandiskCallEAPByCalAutoSystem_WebService|PLASMA_WebService|PORTABLE_DEVICE_SERVICE_NEW",//正则匹配
    //UseRegex = true,//正则表达式

    IgnoreCase = true,
    IncludeNoExtension = true,
    ScanZipFiles = true,
    EnableConsoleLog = false
};
var result = searcher.Search(options);

string reportDir = @"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\result";
if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
// 报告文件名取本地镜像目录末3段（Host_Date_SubFolder），避免整段路径转义后过长
string reportName = string.Join("_", LocalRoot.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).TakeLast(3)).Replace("-", "_");
// string reportName = string.Join("_", pullResult.LocalFolder.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).TakeLast(3)).Replace("-", "_");
string reportCsv = Path.Combine(reportDir, $"res_report_{reportName}.csv");
searcher.ExportReportToFile(result, options, reportCsv);
Console.WriteLine($"报告已导出: {reportCsv}");
#endregion
#endif

#if true
#region Oracle 无主键表唯一索引探测（生产库：低并发 + 每条 SQL 前睡眠限流）
// 自动化人工排查：查字段 → 关键词模糊匹配候选字段 → 单字段 → 两字段 → 三字段逐组合验证唯一性
// 输出格式（TAB 分割）：表名	唯一索引(null 或 #字段,字段)	匹配尝试历史
var finder = new OracleUniqueFinder();
var findResult = await finder.RunAsync(new OracleUniqueFinderParam
{
    // QA 测试库；上生产时换成 EAPPRD 连接串
    //qa:Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=csj-dq-oraeap01.wdc.com)(PORT=1521))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=eaptxqa)));User Id=e3suite;Password=Spr1#9fl0uuer;
    //prod:Data Source = (DESCRIPTION = (ADDRESS = (PROTOCOL = TCP)(HOST = csj-dp-oraeap01.wdc.com )(PORT = 1521 )) (CONNECT_DATA = (SERVER = DEDICATED) (SERVICE_NAME = eaptxprd )));User Id = e3suite;Password=Spr1#9fl0uuer
    ConnectionString = "Data Source = (DESCRIPTION = (ADDRESS = (PROTOCOL = TCP)(HOST = csj-dp-oraeap01.wdc.com )(PORT = 1521 )) (CONNECT_DATA = (SERVER = DEDICATED) (SERVICE_NAME = eaptxprd )));User Id = e3suite;Password=Spr1#9fl0uuer;",
    Schema = "",                                 // 空 = 先用登录用户 schema，查不到自动按表名全局兜底
    Tables = new List<string>                    // 表集合
    {
        //null
        "EES_TMS_TOOLING_INFO_HIST",
"EES_TMS_IEFORM_FILLINFO",
"EES_RMS_VALIDATE_RECIPE_PARAM",
"EES_TMS_IEFORM_FILLHEARD",
"MIN_ROWID_P302",
"DUP_ROWS_P302",
"EES_RMS_RECIPE_TEMPLATE_PARAM",
"MIN_ROWID_P92",
"EES_APC_PARAMETERS",
"DUP_ROWS_P322",
"DUP_ROWS_P92",
"MIN_ROWID_P322",
"EES_RMS_RECIPE_HIST",
"EES_ACCESS_CONTROL_HISTORY",
"EES_EAP_RPT_EQP_ALM_ACT_INFO",
"EES_VERSION_CONTROL",
"EES_RMS_COMPARE_TEMPLATE_PARAM",
"EES_USER_ACTION_HISTORY",
"EES_RMS_SVID_CONTROLINFO",
"EES_RMS_BIB_BOARD_MTEST_TRACE",
"EES_RMS_BIB_HOLDRELEASEHIS",
"EES_EVENT_SCHEMA_MAP",
"EES_RMS_RECIPE_AUTO_SPECS_ROW",
"EES_RMS_RECIPETEMPLATE_VERSION",
"EES_RMS_BURNIN_RECIPE_MAPPING",
"EES_RMS_SVID_CONTROL_HISTORY",
"SYS_EXPORT_SCHEMA_01",
"EES_TMS_IEFORM_OPHIST",
"SYS_EXPORT_SCHEMA_02",
"EES_TMS_USERGROUP_MACHINE",
"EES_RMS_RECIPE_LINK_TEM",
"EES_RMS_TOOL_RECIPE_VERS_TEMP",
"EES_RMS_RECIPE_AUTO_SPECS",
"EES_WEB_MATERIAL_DEFINE",
"EES_DM_CONFIDENCE",
"EES_RMS_GOLDEN_TEMPLATE",
"SESSION_HIST",
"EES_MATERIAL_LIFETIME_SUMMARY",
"EES_TMS_TOOLING_SET_INFO",
"EES_PROCEDURE_INPUTS",
"EES_EAP_STATEMENT_PRIORITY",
"EES_RMS_BURNIN_PKG_MAPPING",
"EES_TMS_USER_INFO",
"EES_RUNTIME_TABLE_DEF",
"RMS_PNP_ALARM_CONFIG",
"EES_EAP_TOP_ENVLIST_CONFIG",
"EES_WEB_AM_GROUPNAME_EQP_LINK",
"EES_TMS_USERGROUP_MODULE",
"EES_RMS_TOOL_RECIPE_TEMP",
"EES_TOOL_DCP",
"EES_RMS_RECIPE_CRITICAL_PARAM",
"EES_PROC_TYPE_AUTOSTATS",
"EES_TMS_TOOLING_GROUP_RT",
"EES_SERVICE_CONFIG",
"EES_WEB_AM_CHECKLIST",
"EES_SERVER_HOST_CONFIG",
"EES_EAP_PORTABLE_PART_MODULES",
"EES_RMS_SVID_INFO",
"EES_RUNTIME_TABLE_INDEX_DEF",
"EES_EAP_TOP_FWNAME",
"EES_PARTITION_TO_TS_MAP",
"EES_RMS_RECIPE_AUTO_SPECS_COL",
"TOAD_PLAN_TABLE",
"EES_EAP_MOLDING_PN",
"EES_ALARM_RULES_MAP",
"EES_EAP_STEP_SETTING",
"EES_EAP_KGD_IR_PORTSTATE",
"EES_EAP_TOP_FULLNAME",
"EES_EAP_MOLDING_PN_CONFIG",
"EES_RMS_BIB_LOT_STATUS",
"EES_RMS_RECIPE_TEMPLATE_RULE",
"EES_PROC_TYPE_VAR_CLASS",
"EES_PROC_VAR_GROUP_NAME",
"EES_WEB_TOOLING_COMMENTS",
"EES_DM_CONFIG",
"EES_RMS_IDLE_REMIND",
"EES_RMS_BIB_HOLDRULE",
"EES_EAP_TOP_PROD_GROUP",
"EES_EAP_TOP_PROD_GROUP_DTL",
"EES_RMS_ADMIN",
"EES_PRODUCT_VERSION",
"EES_PROC_TYPE_VAR_CLASS_MAP",
"EES_WEB_PM_ACTION",
"EES_EPT_STATEMODEL_INFO",
"EES_EAP_TOP_PATH",
"EES_EAP_EAPADMIN_CONFIG",
"EES_WEB_GROUPNAME_EQP_LINK",
"EES_STORAGE_OPTION",
"EES_DM_NTIFICATIONS",
        //all
        // "EES_TMS_TOOLING_INFO_HIST",
        // "EES_TMS_IEFORM_FILLINFO",
        // "EES_RMS_VALIDATE_RECIPE_PARAM",
        // "EES_TMS_IEFORM_FILLHEARD",
        // "MIN_ROWID_P302",
        // "DUP_ROWS_P302",
        // "EES_RMS_RECIPE_TEMPLATE_PARAM",
        // "MIN_ROWID_P92",
        // "EES_APC_PARAMETERS",
        // "DUP_ROWS_P322",
        // "DUP_ROWS_P92",
        // "MIN_ROWID_P322",
        // "EES_RMS_RECIPE_HIST",
        // "EES_ACCESS_CONTROL_HISTORY",
        // "EES_EAP_RPT_EQP_ALM_ACT_INFO",
        // "EES_VERSION_CONTROL",
        // "EES_RMS_COMPARE_TEMPLATE_PARAM",
        // "EES_USER_ACTION_HISTORY",
        // "EES_RMS_SVID_CONTROLINFO",
        // "EES_RMS_BIB_BOARD_MTEST_TRACE",
        // "EES_RMS_BIB_HOLDRELEASEHIS",
        // "EES_ACCESS_CONTROL",
        // "EES_RMS_ALARM_BY_RULE",
        // "EES_EVENT_SCHEMA_MAP",
        // "EES_RMS_RECIPE_AUTO_SPECS_ROW",
        // "EES_RMS_RECIPETEMPLATE_VERSION",
        // "EES_RMS_BURNIN_RECIPE_MAPPING",
        // "EES_RMS_SVID_CONTROL_HISTORY",
        // "SYS_EXPORT_SCHEMA_01",
        // "EES_TMS_IEFORM_OPHIST",
        // "SYS_EXPORT_SCHEMA_02",
        // "EES_TOOL_STATUS",
        // "EES_TMS_USERGROUP_MACHINE",
        // "EES_RMS_RECIPE_LINK_TEM",
        // "EES_RMS_TOOL_RECIPE_VERS_TEMP",
        // "EES_RMS_RECIPE_AUTO_SPECS",
        // "EES_WEB_MATERIAL_DEFINE",
        // "EES_DM_CONFIDENCE",
        // "EES_RMS_GOLDEN_TEMPLATE",
        // "SESSION_HIST",
        // "EES_MATERIAL_LIFETIME_SUMMARY",
        // "EES_TMS_TOOLING_SET_INFO",
        // "EES_PROCEDURE_INPUTS",
        // "EES_EAP_STATEMENT_PRIORITY",
        // "EES_RMS_BURNIN_PKG_MAPPING",
        // "EES_TMS_FORMSTATION_RELATION",
        // "EES_TMS_USER_INFO",
        // "EES_RUNTIME_TABLE_DEF",
        // "RMS_PNP_ALARM_CONFIG",
        // "EES_EAP_TOP_ENVLIST_CONFIG",
        // "EES_WEB_AM_GROUPNAME_EQP_LINK",
        // "EES_TMS_USERGROUP_MODULE",
        // "EES_RMS_TOOL_RECIPE_TEMP",
        // "EES_RMS_GOLDEN_EQP_MAPPING",
        // "EES_TOOL_DCP",
        // "EES_RMS_RECIPE_CRITICAL_PARAM",
        // "EES_TMS_IEFORMBTN_PERMISSION",
        // "EES_PROC_TYPE_AUTOSTATS",
        // "EES_TMS_TOOLING_GROUP_RT",
        // "EES_SERVICE_CONFIG",
        // "EES_WEB_AM_CHECKLIST",
        // "EES_SERVER_HOST_CONFIG",
        // "EES_EAP_PORTABLE_PART_MODULES",
        // "EES_RMS_SVID_INFO",
        // "EES_RUNTIME_TABLE_INDEX_DEF",
        // "EES_EAP_EQP_DOWN_INFO",
        // "EES_EAP_TOP_FWNAME",
        // "EES_PARTITION_TO_TS_MAP",
        // "EES_RMS_RECIPE_AUTO_SPECS_COL",
        // "EES_TMS_IEFORM_STATION",
        // "TOAD_PLAN_TABLE",
        // "EES_RMS_TOOL_GLOBAL_MAPPING",
        // "EES_EAP_MOLDING_PN",
        // "EES_ALARM_RULES_MAP",
        // "EES_EAP_STEP_SETTING",
        // "EES_TMS_FREQUENCY_SETTING",
        // "EES_EAP_DBG_CONTROL_SET",
        // "EES_EAP_KGD_IR_PORTSTATE",
        // "EES_METALOG",
        // "EES_EAP_TOP_FULLNAME",
        // "EES_EAP_MOLDING_PN_CONFIG",
        // "EES_RMS_BIB_LOT_STATUS",
        // "EES_RMS_RECIPE_TEMPLATE_RULE",
        // "EES_PROC_TYPE_VAR_CLASS",
        // "EES_PROC_VAR_GROUP_NAME",
        // "EES_WEB_TOOLING_COMMENTS",
        // "EES_DM_CONFIG",
        // "EES_RMS_IDLE_REMIND",
        // "EES_RMS_BIB_HOLDRULE",
        // "EES_EAP_TOP_PROD_GROUP",
        // "EES_EAP_TOP_PROD_GROUP_DTL",
        // "EES_RMS_ADMIN",
        // "EES_PRODUCT_VERSION",
        // "EES_PROC_TYPE_VAR_CLASS_MAP",
        // "EES_WEB_PM_ACTION",
        // "EES_MMS_MATERIAL_VALIDATE",
        // "EES_EPT_STATEMODEL_INFO",
        // "EES_EAP_TOP_PATH",
        // "EES_EAP_EAPADMIN_CONFIG",
        // "EES_WEB_GROUPNAME_EQP_LINK",
        // "EES_STORAGE_OPTION",
        // "EES_TOOL_PROC_TYPE_EX_MAP",
        // "EES_DM_NTIFICATIONS",
        // "EES_DM_RESULT_DETAILS",
        // "EES_API_CACHE",
        // "EES_DCA_LOCKS",
        // "EES_TDD_EVENT_VIDS",
        // "EES_TDD_TOOL_COMPONENT_DESC",
        // "EES_DM_INDEPVARS",
        // "EES_ECID_SNAPSHOT",
        // "EES_REF_ECID",
        // "EES_HADOOP_CFG_INCLUDE_EXCLUDE",
        // "EES_PROC_TYPE_VAR_PEERGRP_MAP",
        // "EES_TDD_OBJECTS",
        // "EES_DB_CONFIG",
        // "EES_EQUIP_TEMPL_ECID_UC_MAP",
        // "EES_REFERENCE",
        // "EES_ANALYTICS_CTX_CRITERIA",
        // "EES_DB_MGMT",
        // "EES_DBG_TOOL_COVERAGE",
        // "EES_DBG_CSP_MTBI_INTERVALS",
        // "EES_DBG_CSP_TIME_RANGE",
        // "RESET_REASON_MAPPING",
        // "EES_PROC_LOCK",
        // "EES_TEMP_RUN_STEP",
        // "EES_TEMP_STEP_ALIAS",
        // "EES_TEMP_BIG_INPUTS",
        // "TTT",
        // "EES_TEMP_API_RUNS",
        // "EES_TEMP_API",
        // "EES_TEMP_API_CONTEXT_MAP",
        // "EES_TEMP_API_RUN_DATA",
        // "TEMP_TEST",
        // "TMP_TEST",
        // "CREATE$JAVA$LOB$TABLE",
        // "EES_EAP_NEARBY_DISTRIBUTION",
        // "EES_ECID_SNAPSHOTS",
        // "EES_OFFLINE_TABLES",
        // "SESEION",
        // "SESEION2",
        // "STUDENT",
        // "STUDENTTEST",
        // "SYS_EXPORT_SCHEMA_03",
        // "SYS_USER",
        // "EES_REF_RUN_CONTEXT",
        // "EES_REF_ALARM_EVENT_DATA",
        // "EES_REF_MATERIAL_CONTEXT",
        // "EES_REF_RUN_DATA",
        // "EES_DM_SENSOR_CONFIG",
        // "EES_DBG_API",
        // "EES_DBG_API_CONTEXT_MAP",
        // "EES_DBG_API_RUN_DATA",
        // "EES_TDD_VERSIONS",
        // "EES_EQP_TEMPL_PROC_TYPE_EX_MAP",
        // "EES_TDD_TOOL_COMPONENT_MATRIX",
        // "EES_TDD_TOOL_COMP_POSITIONS",
        // "EES_TDD_TOOL_COMP_SENSOR_SPECS",
        // "EES_TDD_TOOL_COMP_VARIANTS",
        // "EES_TDD_TOOL_TYPES",
        // "EES_TDD_SYSTEM_SENSORS",
        // "EES_TDD_SYSTEM_SENSOR_VIDS",
        // "EES_TDD_GASLINE_VIDS",
        // "EES_GROUP_HIERARCHY",
        // "EES_GROUP_TOOL",
        // "EES_TDD_SYSTEM_CONTEXT",
        // "EES_DM_JOBS",
        // "EES_DM_JOB_SETTINGS",
        // "EES_DM_RUNS",
        // "EES_DBG_BIG_INPUTS",
        // "EES_DBG_API_RUNS",
        // "ARCHIVED_MAXTIMEWINDOWDATA",
        // "EES_RMS_RECIPE_PARAMETER_HIST",
        // "EES_CEID_PROC_TYPE_EVENT_MAP",
        // "EES_DVID_MODULE_MAP",
        // "EES_DVID_PROC_TYPE_MAP",
        // "EES_DVID_PROC_TYPE_VAR_MAP",
        // "MGMT$REORG_CHECKPOINT",
        // "EES_TDD_TOOL_TYPE_EVENT_SPECS",
        // "EES_TDD_TOOL_TRIGGERS",
        // "EES_ALARM_RULES_MAP_DEF",
        // "EES_RMS_TOOL_RECIPE_HIERARCHY",
        // "EES_CEID_PROC_TYPE_MAP",
        // "TEMP_TBLSP_NAMES",
        // "EES_CEID_MODULE_MAP",
        // "EES_API_RUNS_MAPPING",
        // "VALIDATE_RECIPE_PARAM_DEV",
        // "EES_DCP_MANUALDEPLOY_COMMENTS",
    },
    Keywords = new List<string>                  // 候选字段关键词（按优先级，包含匹配）
    {
        "TIME_STAMP", "TIME", "LOT_ID", "LOTID", "TOOL", "MAG_ID", "MAGID",
        // "TIME_STAMP", "LOT_ID", "MAG_ID", "TOOL",
    },
    MaxColumns = 3,            // 组合字段数上限：1 → 2 → 3
    MaxAttemptsPerTable = 30,  // 每表最多验证次数，防止组合过多拖垮生产库
    ThreadCount = 1,           // 并发线程数（生产环境建议 1~2）
    SleepMsBetweenSql = 500,   // 每条验证 SQL 前睡眠毫秒数
    OutputPath = $@"C:\Achong\M\Project\GitHub\Demo\demo\MyTool\DBOperator\uniqueresult\unique_{DateTime.Now:yyyyMMddHHmmss}.txt",
});
Console.WriteLine($"探测完成，共 {findResult.Count} 张表");
#endregion
#endif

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

    // 2. 执行整个 .sql 脚本文件（ INSERT INTO ... VALUES (...);，自动拆分逐条执行）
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
