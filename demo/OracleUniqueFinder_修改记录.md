# Oracle 唯一索引探测功能 — 修改记录

> 本次会话为 `MyTool` 控制台工具新增「Oracle 无主键表唯一字段组合自动探测」功能，并经过多轮 review 与优化。本文档汇总所有修改内容。

## 一、改动文件清单

| 文件 | 操作 | 说明 |
|---|---|---|
| `MyTool/DBOperator/OracleUniqueFinder.cs` | **新增** | 核心探测类 + 参数类 |
| `MyTool/MyTool.csproj` | 修改 | 添加 `Oracle.ManagedDataAccess.Core` 包引用 |
| `MyTool/Program.cs` | 修改 | 新增调用示例 region（`#if true`） |

## 二、参数类 `OracleUniqueFinderParam`

| 参数 | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `ConnectionString` | string | "" | Oracle 连接串（生产建议只读账号） |
| `Tables` | List\<string\> | 空 | 待探测表名集合（不含 schema 前缀） |
| `Schema` | string | "" | 表 owner；为空时先用登录用户 schema，查不到自动按表名全局兜底 |
| `Keywords` | List\<string\> | `TIME_STAMP, TIME, LOT_ID, LOTID, MAG_ID, MAGID` | 候选字段关键词，按优先级排列，忽略大小写、包含匹配 |
| `MaxColumns` | int | 3 | 组合字段数上限：1 → 2 → 3 递进 |
| `MaxAttemptsPerTable` | int | 12 | 每表最多验证次数，防止组合过多拖垮生产库 |
| `ThreadCount` | int | 2 | 并发线程数（生产建议 1~2） |
| `SleepMsBetweenSql` | int | 1000 | 每条 SQL 执行前的睡眠毫秒数（限流） |
| `SampleSize` | long | 500000 | 抽样预筛行数；>0 时先抽样查重复，抽样重复直接跳过全表；0 = 关闭抽样 |
| `OutputPath` | string | "" | 结果文档输出路径；为空则只打印控制台 |

## 三、探测逻辑（`OracleUniqueFinder`）

模拟人工排查过程：

1. **取字段** — 查 `ALL_TAB_COLUMNS`（数据字典，不扫业务表），比 `select * where rownum<10` 更轻
2. **关键词模糊匹配** — 候选字段按关键词优先级排序，非空字段优先
3. **生成组合** — 单字段 → 两字段 → 三字段递进（前 size-1 个最优字段 + 其余每个字段）
4. **抽样预筛（新增优化）** — 每个组合先在「前 N 行」抽样集上查重复：
   - 抽样有重复 → 直接淘汰，不跑全表（历史标注 `(抽样有重复)`）
   - 抽样无重复 → 才上全表确认
5. **全表验证** — `SELECT COUNT(1) FROM t GROUP BY ... HAVING COUNT(*) > 1 FETCH FIRST 1 ROWS ONLY`
   - 有返回行 = 存在重复 = 不唯一
   - 无返回行 = 全表唯一，命中
6. **空表** — 数据 0 行直接标记 `#0`（空表任意组合都"唯一"，避免误导）
7. **找不到** — 全部组合都重复则填 `null`

### 输出格式（TAB 分割三列）

```
# 表名	唯一索引(#0 或 null 或 #字段,字段)	匹配尝试历史
EES_EAP_KGD_CARRIERRECORD	#LOT_ID	LOT_ID
EES_EAP_BOP_STRIP_COUNT	#MAG_ID	LOT_ID(抽样有重复) -> MAG_ID
SOME_EMPTY_TABLE	#0	表数据为 0 行
```

- `#字段` = 命中的唯一字段组合
- `#0` = 表数据 0 行
- `null` = 未找到唯一组合
- 历史列：`->` 分隔尝试步骤，`(抽样有重复)` 表示该组合在抽样阶段被淘汰

## 四、生产库压力控制设计

1. **统一 SQL 入口** — 所有对库查询（字典查询、COUNT、组合验证）都走 `QueryScalarAsync` / `QueryRowsAsync`，入口里统一 `Task.Delay` 睡眠限流，避免散落调用漏限流
2. **耗时可观测** — 每条 SQL 打印 `[SQL] sleep=Xms  exec=Yms  SQL预览`，可定位慢来自限流还是查询本身
3. **三重限流** — 线程数 `ThreadCount` + 每 SQL 睡眠 `SleepMsBetweenSql` + 每表验证次数 `MaxAttemptsPerTable`
4. **抽样预筛** — 大表上绝大多数不唯一组合在抽样阶段（仅扫前 N 行）就被淘汰，全表扫描次数从 N 次降到 0~2 次

## 五、Review 阶段修复的问题

| 级别 | 问题 | 修复 |
|---|---|---|
| Bug·高 | 三字段组合实际永远不生效：`Take(1).Append(c)` 在 size=2/3 时生成的都是两字段组合 | 改为 `candidates.Take(size-1).Append(c)`，size=3 时生成真正的三字段组合 `[c0,c1,ci]` |
| 健壮性·高 | 单表异常（连接闪断/权限不足）会让 `Task.WhenAll` 整体抛出，整批中断、结果文件不写 | `ProbeTable` 外层兜底 catch，异常表记 `null` + 异常信息，其余表继续 |
| 小 | `HasDuplicateAsync` 的 catch 吞掉异常信息 | 改为打印 `[SQL错误] 表名 组合: ORA-xxxxx` |
| 小 | 绑定变量名用了 Oracle 保留字 `table` 导致 ORA-01745 | 改为 `:p_table` / `:p_owner` |

## 六、性能实测证据（QA 库 EES_TMS_TOOLING_INFO_HIST，优化前）

| SQL | 执行耗时 |
|---|---|
| `SELECT USER FROM DUAL` | 61ms |
| `ALL_TAB_COLUMNS` 字典查询 | 23ms |
| `SELECT COUNT(1)` 全表计数 | 2.7s |
| 每条 `GROUP BY ... HAVING` 全表验证 | 12~19s |
| 每条睡眠限流 | 500ms |

结论：慢的根因 100% 是 **GROUP BY 全表聚合**，与睡眠/字典查询无关。该表 12 个候选组合全部不唯一，约 3 分钟全表扫描全浪费 → 由此引入抽样预筛优化。

## 七、依赖

- `Oracle.ManagedDataAccess.Core` 23.6.1（`MyTool.csproj` 新增）

## 八、使用方式

`Program.cs` 中 `#if true` region，填好连接串、表集合、关键词后：

```
dotnet run --project MyTool\MyTool.csproj
```

上生产时把连接串换成 EAPPRD，`ThreadCount` 建议 1~2，`SleepMsBetweenSql` 保持 1000+，`SampleSize` 视表大小调整（大表可降到 100000~300000 加快抽样阶段）。
