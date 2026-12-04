using System.Text;
using Microsoft.Data.Sqlite;

namespace MyTool.DBOperator;

/// <summary>
/// SQLite 数据库操作类。- 尝试查询数据表中是否存在按照配置字段唯一索引
/// SQLite 单条命令默认有 100 万字符上限（SQLITE_MAX_SQL_LENGTH），
/// 把整个 .sql 文件一次性塞进一个 Command 执行会报 "SQL too long"。
/// 本类会自动把脚本拆成单条语句、放进同一个事务里逐条执行，既不超长、速度也快。
/// </summary>
public class SqliteOperator : IDisposable
{
    private readonly SqliteConnection _conn;

    /// <param name="dbPath">数据库文件路径，不存在会自动创建</param>
    public SqliteOperator(string dbPath)
    {
        dbPath = Path.GetFullPath(dbPath);
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        _conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = dbPath
        }.ToString());
        _conn.Open();
    }

    #region 执行 SQL

    /// <summary>
    /// 执行一段 SQL 文本（可包含多条语句），自动按语句拆分，不会报 "SQL too long"。
    /// 返回受影响的行数总和。
    /// </summary>
    public int ExecuteSql(string sql)
    {
        var statements = SplitStatements(sql);
        if (statements.Count == 0) return 0;

        int affected = 0;
        using (var tx = _conn.BeginTransaction())
        {
            foreach (var statement in statements)
            {
                using var cmd = _conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = statement;
                affected += cmd.ExecuteNonQuery();
            }
            tx.Commit();
        }
        return affected;
    }

    /// <summary>
    /// 执行一个 .sql 脚本文件（如导出的 user_log_output.sql），自动拆分执行。
    /// </summary>
    public int ExecuteSqlFile(string sqlFilePath)
    {
        return ExecuteSql(File.ReadAllText(sqlFilePath));
    }

    /// <summary>
    /// 执行单条查询，返回第一行第一列的值（如 SELECT COUNT(*)）。
    /// </summary>
    public object? ExecuteScalar(string sql)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    #endregion

    #region 插入

    /// <summary>
    /// 批量插入：参数化 + 多行 VALUES 自动分块（每块 rowsPerStatement 行），
    /// 既防 SQL 注入，也避免拼出超长 SQL。
    /// 示例：
    ///   db.Insert("user_operation_log",
    ///             new[] { "time", "userid" },
    ///             new[] { new object?[] { "2026-07-24 00:17:04", "1000299532" },
    ///                     new object?[] { "2026-07-24 10:00:20", "" } });
    /// </summary>
    /// <param name="table">表名</param>
    /// <param name="columns">列名数组</param>
    /// <param name="rows">行数据，每行的列数必须与 columns 一致</param>
    /// <param name="rowsPerStatement">每条 INSERT 拼多少行，默认 500</param>
    /// <returns>受影响的总行数</returns>
    public int Insert(string table, string[] columns, IEnumerable<object?[]> rows, int rowsPerStatement = 500)
    {
        if (columns.Length == 0) throw new ArgumentException("columns 不能为空");
        if (rowsPerStatement < 1) rowsPerStatement = 1;

        string tableSql = QuoteName(table);
        string colsSql = string.Join(", ", columns.Select(QuoteName));

        int affected = 0;
        using var tx = _conn.BeginTransaction();

        foreach (var chunk in rows.Chunk(rowsPerStatement))
        {
            var sql = new StringBuilder();
            sql.Append("INSERT INTO ").Append(tableSql)
               .Append(" (").Append(colsSql).Append(") VALUES ");

            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;

            int r = 0;
            foreach (var row in chunk)
            {
                if (row.Length != columns.Length)
                    throw new ArgumentException($"第 {r} 行的列数 ({row.Length}) 与 columns ({columns.Length}) 不一致");

                sql.Append(r == 0 ? "(" : ",(");
                for (int c = 0; c < columns.Length; c++)
                {
                    if (c > 0) sql.Append(',');
                    string p = $"@r{r}c{c}";
                    sql.Append(p);
                    cmd.Parameters.AddWithValue(p, row[c] ?? DBNull.Value);
                }
                sql.Append(')');
                r++;
            }

            cmd.CommandText = sql.ToString();
            affected += cmd.ExecuteNonQuery();
        }

        tx.Commit();
        return affected;
    }

    #endregion

    /// <summary>把 SQL 文本按语句拆开（正确跳过字符串字面量和注释里的分号）。</summary>
    private static List<string> SplitStatements(string sql)
    {
        var list = new List<string>();
        var sb = new StringBuilder();
        int i = 0, n = sql.Length;

        while (i < n)
        {
            char c = sql[i];

            // 单引号字符串（含 '' 转义）
            if (c == '\'')
            {
                sb.Append(c);
                i++;
                while (i < n)
                {
                    char cc = sql[i];
                    sb.Append(cc);
                    if (cc == '\'')
                    {
                        if (i + 1 < n && sql[i + 1] == '\'') // '' 转义
                        {
                            sb.Append('\'');
                            i += 2;
                            continue;
                        }
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }

            // 行注释 --
            if (c == '-' && i + 1 < n && sql[i + 1] == '-')
            {
                while (i < n && sql[i] != '\n') sb.Append(sql[i++]);
                continue;
            }

            // 块注释 /* */
            if (c == '/' && i + 1 < n && sql[i + 1] == '*')
            {
                sb.Append("/*");
                i += 2;
                while (i + 1 < n && !(sql[i] == '*' && sql[i + 1] == '/')) sb.Append(sql[i++]);
                if (i + 1 < n) { sb.Append("*/"); i += 2; }
                continue;
            }

            // 语句结束
            if (c == ';')
            {
                var statement = sb.ToString().Trim();
                if (statement.Length > 0) list.Add(statement);
                sb.Clear();
                i++;
                continue;
            }

            sb.Append(c);
            i++;
        }

        // 最后一条（可能没有分号结尾）
        var last = sb.ToString().Trim();
        if (last.Length > 0) list.Add(last);

        return list;
    }

    private static string QuoteName(string name)
        => "\"" + name.Replace("\"", "\"\"") + "\"";

    public void Dispose() => _conn.Dispose();
}
