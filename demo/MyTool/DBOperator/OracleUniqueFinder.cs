using System.Diagnostics;
using System.Text;
using Oracle.ManagedDataAccess.Client;

namespace MyTool.DBOperator;

/// <summary>
/// Oracle 唯一索引探测参数
/// </summary>
public class OracleUniqueFinderParam
{
    /// <summary>Oracle 连接串（生产环境建议使用只读账号）</summary>
    public string ConnectionString { get; set; } = "";

    /// <summary>待探测的表名集合（不含 schema 前缀，schema 统一由 Schema 属性指定）</summary>
    public List<string> Tables { get; set; } = new();

    /// <summary>schema / owner，为空则使用登录用户的默认 schema</summary>
    public string Schema { get; set; } = "";

    /// <summary>
    /// 候选字段关键词，按优先级排列，忽略大小写、包含匹配。
    /// 例：TIME_STAMP 排在 TIME 前，则同时包含两者的字段按 TIME_STAMP 的优先级算。
    /// </summary>
    public List<string> Keywords { get; set; } = new() { "TIME_STAMP", "TIME", "LOT_ID", "LOTID", "MAG_ID", "MAGID" };

    /// <summary>组合字段数上限，默认 3：先测单字段，不行再加到两字段、三字段</summary>
    public int MaxColumns { get; set; } = 3;

    /// <summary>每张表最多执行的验证 SQL 次数，防止候选组合过多拖垮生产库</summary>
    public int MaxAttemptsPerTable { get; set; } = 12;

    /// <summary>并发线程数（生产环境建议 1~2）</summary>
    public int ThreadCount { get; set; } = 2;

    /// <summary>每执行一条 SQL 前的睡眠毫秒数，降低对生产库的压力</summary>
    public int SleepMsBetweenSql { get; set; } = 1000;

    /// <summary>是否输出控制台日志（所有 Console 输出统一受此开关控制）。批量跑表时可设 false 静默运行，结果仍会写入 OutputPath 文件。</summary>
    public bool EnableConsoleLog { get; set; } = false;

    /// <summary>
    /// 抽样预筛行数。>0 时每个组合先在"前 N 行"抽样集上查重复，抽样就重复的组合直接跳过，
    /// 不跑全表扫描（大幅减少对大表的全表聚合）；只有抽样无重复的才上全表确认。0 = 关闭抽样，直接全表。
    /// </summary>
    public long SampleSize { get; set; } = 500000;

    /// <summary>结果文档输出路径；为空则只打印控制台不落盘</summary>
    public string OutputPath { get; set; } = "";
}

/// <summary>
/// Oracle 无主键/唯一索引表的"唯一字段组合"自动探测工具。
/// 模拟人工排查过程：
///   1. 查 ALL_TAB_COLUMNS 拿到表的全部字段；
///   2. 按关键词模糊匹配出候选字段（按关键词优先级排序）；
///   3. 依次尝试 1 个字段、2 个字段、最多 MaxColumns 个字段的组合，
///      每个组合用  SELECT COUNT(1) FROM t GROUP BY ... HAVING COUNT(*) &gt; 1 FETCH FIRST 1 ROWS ONLY
///      验证：有返回行 = 存在重复 = 不唯一；无返回行 = 该组合全表唯一，命中；
///   4. 输出文档格式（TAB 分割三列）：表名 → 唯一索引（null / #0 / #字段组合）→ 尝试过的字段组合历史。
///      表数据为 0 行时结果直接填 #0（空表任意组合都"唯一"，单独标注避免误导）。
///      例：EES_EAP_EVENT_MESSAGE_INFO	null	EVENT_ID -> EVENT_ID,EVENT_CREATE_TIME
///          EES_EAP_NEED_MERGE_LOT_INFO_RT	#TIME_STAMP	TIME -> TIME_STAMP
/// 全部组合都重复则该表填 null。
/// </summary>
public class OracleUniqueFinder
{
    /// <summary>单行结果：表名 → 结果 → 历史</summary>
    public record TableResult(string Table, string Result, string History, string? Error = null);

    /// <summary>本次运行参数（统一限流入口用）</summary>
    private OracleUniqueFinderParam _p = null!;

    public async Task<List<TableResult>> RunAsync(OracleUniqueFinderParam p)
    {
        if (p.Tables.Count == 0) throw new ArgumentException("Tables 不能为空");
        if (p.Keywords.Count == 0) throw new ArgumentException("Keywords 不能为空");
        if (p.ThreadCount < 1) p.ThreadCount = 1;
        _p = p;

        var results = new List<TableResult>();
        var lockObj = new object();
        using var sem = new SemaphoreSlim(p.ThreadCount);

        var tasks = p.Tables.Select(async table =>
        {
            await sem.WaitAsync();
            try
            {
                TableResult r;
                try
                {
                    Log($"开始探测表: {table}", true);
                    r = await ProbeTable(p, table);
                }
                catch (Exception ex)   // 单表异常不中断整批（连接失败/权限不足等）
                {
                    r = new TableResult(table, "null", "-", $"探测异常: {ex.Message}");
                }
                lock (lockObj) results.Add(r);
                Log($"[{r.Result}] {table}  尝试: {r.History}{(r.Error == null ? "" : $"  错误: {r.Error}")}", true);
            }
            finally
            {
                sem.Release();
            }
        });
        await Task.WhenAll(tasks);

        // 按传入的表顺序输出
        results = p.Tables.Select(t => results.First(r => r.Table == t)).ToList();

        // 输出文档：表名 → 唯一索引 → 历史记录（TAB 分割）
        if (!string.IsNullOrWhiteSpace(p.OutputPath))
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(p.OutputPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            sb.AppendLine("# 表名\t唯一索引(#0 或 null 或 #字段,字段)\t匹配尝试历史");
            foreach (var r in results)
                sb.AppendLine($"{r.Table}\t{r.Result}\t{r.History}");
            File.WriteAllText(p.OutputPath, sb.ToString(), new UTF8Encoding(false));
            Log($"结果已写入: {p.OutputPath}", true);
        }
        return results;
    }

    #region 统一 SQL 执行入口（所有对库查询先睡眠限流再执行，避免生产库压力过大）

    /// <summary>统一日志入口：所有控制台输出都走这里，受 EnableConsoleLog 开关控制</summary>
    private void Log(string msg, bool isOutput = false)
    {
        if (!_p.EnableConsoleLog && !isOutput)
            return;
        Console.WriteLine(msg);
    }

    /// <summary>打印每条 SQL 的睡眠耗时 / 执行耗时，用于定位"慢"到底来自限流还是查询本身</summary>
    private void LogSqlTiming(string sql, long sleepMs, long execMs)
    {
        var preview = sql.Length > 60 ? sql[..60] + "..." : sql;
        Log($"[SQL] sleep={sleepMs,4}ms  exec={execMs,5}ms  {preview.Replace('\n', ' ')}");
    }

    /// <summary>统一标量查询入口：执行前睡眠限流</summary>
    private async Task<object?> QueryScalarAsync(OracleConnection conn, string sql, params (string Name, object Value)[] binds)
    {
        var sw = Stopwatch.StartNew();
        await Task.Delay(_p.SleepMsBetweenSql);
        var sleepMs = sw.ElapsedMilliseconds;

        await using var cmd = new OracleCommand(sql, conn) { BindByName = true };
        foreach (var (name, value) in binds)
            cmd.Parameters.Add(name, value);
        sw.Restart();
        var result = await cmd.ExecuteScalarAsync();
        LogSqlTiming(sql, sleepMs, sw.ElapsedMilliseconds);
        return result;
    }

    /// <summary>统一多行查询入口：执行前睡眠限流</summary>
    private async Task<List<string[]>> QueryRowsAsync(OracleConnection conn, string sql, params (string Name, object Value)[] binds)
    {
        var sw = Stopwatch.StartNew();
        await Task.Delay(_p.SleepMsBetweenSql);
        var sleepMs = sw.ElapsedMilliseconds;

        var rows = new List<string[]>();
        await using var cmd = new OracleCommand(sql, conn) { BindByName = true };
        foreach (var (name, value) in binds)
            cmd.Parameters.Add(name, value);
        sw.Restart();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var vals = new string[reader.FieldCount];
            for (int i = 0; i < reader.FieldCount; i++)
                vals[i] = reader.GetValue(i)?.ToString() ?? "";
            rows.Add(vals);
        }
        LogSqlTiming(sql, sleepMs, sw.ElapsedMilliseconds);
        return rows;
    }

    #endregion

    /// <summary>探测单张表</summary>
    private async Task<TableResult> ProbeTable(OracleUniqueFinderParam p, string table)
    {
        await using var conn = new OracleConnection(p.ConnectionString);
        await conn.OpenAsync();

        // 1. 取字段元数据（比 select * where rownum<10 更轻，只查数据字典不扫业务表）
        var (columns, owner) = await GetColumnsAsync(conn, p.Schema, table);
        if (columns.Count == 0)
            return new TableResult(table, "null", "-", "表不存在或无字段");

        // 0 行表直接标记 #0（空表任意组合都"唯一"，单独标注避免误导）
        long rowCount = await GetRowCountAsync(conn, owner, table);
        if (rowCount == 0)
            return new TableResult(table, "#0", "表数据为 0 行");

        // 小表（行数 ≤ SampleSize）抽样退化成全表，直接跳过抽样阶段，避免双倍全表扫描
        bool useSample = p.SampleSize > 0 && rowCount > p.SampleSize;

        // 2. 关键词模糊匹配 → 候选字段（按关键词优先级 + 非空字段优先 + 字段顺序）
        var candidates = columns
            .Select(c =>
            {
                int kw = p.Keywords.FindIndex(k => c.Name.Contains(k, StringComparison.OrdinalIgnoreCase));
                return (c.Name, kw, NotNull: c.Nullable == "N");
            })
            .Where(x => x.kw >= 0)
            .OrderBy(x => x.kw)
            .ThenByDescending(x => x.NotNull)
            .Select(x => x.Name)
            .ToList();

        if (candidates.Count == 0)
            return new TableResult(table, "null", "-", "无关键词匹配字段");
        StringBuilder comboStrLog = new();
        // 3. 生成组合：1 字段 → 2 字段 → ... → MaxColumns 字段（最优字段固定打头）
        //    size = 2 → [c0, ci]；size = 3 → [c0, c1, ci]...（前 size-1 个最优字段 + 其余每个字段）
        var combos = new List<string[]>();
        for (int size = 1; size <= Math.Min(p.MaxColumns, candidates.Count); size++)
        {
            if (size == 1)
                combos.AddRange(candidates.Select(c => new[] { c }));
            else
                combos.AddRange(candidates.Skip(size - 1)
                    .Select(c => candidates.Take(size - 1).Append(c).ToArray()));
            if (combos.Count >= p.MaxAttemptsPerTable) break;
        }
        combos = combos.Take(p.MaxAttemptsPerTable).ToList();
        
        var parts = new List<string>();
        foreach (var combo in combos)
            parts.Add(string.Join(",", combo));
        comboStrLog.Append(string.Join("#", parts));
        Log($"共生成 {parts.Count} 个组合：{comboStrLog}", true);

        // 4. 逐组合验证：先抽样预筛（抽样有重复 → 直接淘汰，不跑全表）→ 抽样无重复才全表确认
        //    抽样淘汰是安全的：全表唯一 ⇒ 任意子集唯一，故"抽样有重复"必意味着全表有重复，不会误杀
        var history = new List<string>();
        foreach (var combo in combos)
        {
            var comboStr = string.Join(",", combo);

            if (useSample)
            {
                bool? sampleDup = await HasDuplicateAsync(conn, owner, table, combo, p.SampleSize);
                if (sampleDup == true)
                {
                    history.Add(comboStr + "(抽样有重复)");   // 抽样已发现重复，直接淘汰，跳过全表扫描
                    continue;
                }
                if (sampleDup == null)
                    Log($"[抽样降级] {table} {comboStr}: 抽样 SQL 失败，改为直接全表验证");
                // 抽样无重复或抽样失败 → 落到下方全表确认
            }

            history.Add(comboStr);
            bool? hasDup = await HasDuplicateAsync(conn, owner, table, combo, 0);   // 限流在统一入口里
            if (hasDup == null)
                return new TableResult(table, "#null", string.Join(" -> ", history), "验证 SQL 执行失败");
            if (hasDup == false)
                return new TableResult(table, "#" + comboStr, string.Join(" -> ", history));
        }
        return new TableResult(table, "null", string.Join(" -> ", history));
    }

    /// <summary>
    /// 取表字段。schema 为空时先取登录用户的默认 schema；
    /// 查不到时再不限 OWNER 兜底查一次（QA/生产库表 owner 常与登录用户不一致），
    /// 返回实际命中的 owner 供后续验证 SQL 使用。
    /// </summary>
    private async Task<(List<(string Name, string Nullable)> Columns, string Owner)> GetColumnsAsync(
        OracleConnection conn, string schema, string table)
    {
        string owner = schema;
        if (string.IsNullOrWhiteSpace(owner))
            owner = (await QueryScalarAsync(conn, "SELECT USER FROM DUAL"))?.ToString() ?? "";

        var cols = (await QueryRowsAsync(conn, """
            SELECT COLUMN_NAME, NULLABLE
              FROM ALL_TAB_COLUMNS
             WHERE OWNER = :p_owner AND TABLE_NAME = :p_table
             ORDER BY COLUMN_ID
            """, ("p_owner", owner.ToUpperInvariant()), ("p_table", table.ToUpperInvariant())))
            .Select(r => (Name: r[0], Nullable: r[1]))
            .ToList();

        if (cols.Count == 0)
        {
            // 兜底：不限 OWNER，按表名全局找（多条命中时取字典序第一个 owner）
            var rowsAny = await QueryRowsAsync(conn, """
                SELECT OWNER, COLUMN_NAME, NULLABLE
                  FROM ALL_TAB_COLUMNS
                 WHERE TABLE_NAME = :p_table
                 ORDER BY OWNER, COLUMN_ID
                """, ("p_table", table.ToUpperInvariant()));
            if (rowsAny.Count > 0)
            {
                owner = rowsAny[0][0];
                cols = rowsAny.Select(r => (Name: r[1], Nullable: r[2])).ToList();
            }
        }
        return (cols, owner);
    }

    /// <summary>查表总行数（空表判断用）</summary>
    private async Task<long> GetRowCountAsync(OracleConnection conn, string schema, string table)
    {
        string target = string.IsNullOrWhiteSpace(schema) ? Quote(table) : $"{Quote(schema)}.{Quote(table)}";
        var obj = await QueryScalarAsync(conn, $"SELECT COUNT(1) FROM {target}");
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt64(obj);
    }

    /// <summary>
    /// 验证字段组合是否唯一。返回 true=存在重复(不唯一)、false=唯一、null=SQL 出错。
    /// sampleRows &gt; 0 时只在前 sampleRows 行（物理顺序）上验证，用于抽样预筛；
    /// sampleRows = 0 时全表验证。
    /// </summary>
    private async Task<bool?> HasDuplicateAsync(
        OracleConnection conn, string schema, string table, string[] combo, long sampleRows)
    {
        string target = string.IsNullOrWhiteSpace(schema) ? Quote(table) : $"{Quote(schema)}.{Quote(table)}";
        string cols = string.Join(", ", combo.Select(Quote));
        // ROWNUM 过滤先于 GROUP BY：先截取前 N 行，再在子集上聚合判重
        string rownumFilter = sampleRows > 0 ? $" WHERE ROWNUM <= {sampleRows}" : "";
        string sql = $"SELECT COUNT(1) FROM {target}{rownumFilter} GROUP BY {cols} " +
                     "HAVING COUNT(*) > 1 FETCH FIRST 1 ROWS ONLY";
        try
        {
            var obj = await QueryScalarAsync(conn, sql);
            if (obj == null || obj == DBNull.Value) return false;   // 无返回行 → 无重复 → 唯一
            return Convert.ToDecimal(obj) > 0;
        }
        catch (Exception ex)
        {
            Log($"[SQL错误] {table} {string.Join(",", combo)}{(sampleRows > 0 ? $" (抽样{sampleRows}行)" : "")}: {ex.Message}");
            return null;
        }
    }

    private static string Quote(string name) => "\"" + name.ToUpperInvariant().Replace("\"", "\"\"") + "\"";
}
