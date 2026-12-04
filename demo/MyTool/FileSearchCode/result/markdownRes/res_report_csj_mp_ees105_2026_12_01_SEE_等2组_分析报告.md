# TCP error code 10061: 匹配日志统计报告

> **数据来源**：`res_report_csj_mp_ees105_2026_12_01_SEE_等2组.csv`
> **原始搜索文本**：`TCP error code 10061:`
> **扫描目录**：`C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\share_cache\csj-mp-ees105\2026-12-01\SEE`、`C:\Achong\M\Project\GitHub\Demo\demo\MyTool\FileSearchCode\share_cache\csj-mp-ees105\2026-12-02\SEE`
> **报告生成时间**：2026-12-02 14:54:39　**本报告生成时间**：2026-12-02

## 一、总体概览

| 指标 | 数值 |
|---|---|
| 匹配总行数 | 43（扫描文件 3688 / 压缩包 3690 / 搜索耗时 234.70 秒） |
| 结构化日志条目（带时间戳的完整行） | 22 |
| 续行片段（`<Message>` 等嵌套回显） | 21 |
| 命中独立文件数（压缩包内文件） | 8 |
| 涉及服务器 | 1 台（CSJ-MP-EES105） |
| 涉及实例 | 4 个（SEE.1、SEE.2、SEE.3、SEE.4） |
| 涉及进程ID | 4 个 |
| 涉及目标地址（net.tcp 端点） | 2 个 |
| 条目时间范围 | 2026/11/23 12:47:36 ~ 2026/12/01 10:00:50 |

核心结论：命中均为业务动作 TCP error code 10061: 的执行链日志（`------Action------` / `Start Execute` / `Execute - ...` / `End Execute` / `------------------` 五段式回显，每个动作事件打印 5 行），共 22 条结构化条目；警告级别分布：AuditError 21 条、AuditInfo 1 条；按服务器/日期/业务点的分布见后续各节。

## 二、按服务器统计

| 服务器 | 结构化条目 | 占比 | 命中文件数 | 首次出现 | 末次出现 | 主要进程ID | 主要实例 |
|---|---:|---:|---:|---|---|---|---|
| CSJ-MP-EES105 | 22 | 100.0% | 6 | 2026/11/23 12:47:36 | 2026/12/01 10:00:50 | 8420、2220、5912 | SEE.4、SEE.1、SEE.2 |

## 三、按日期与时段分布

| 日期 | 结构化条目 | 占比 |
|---|---:|---:|
| 2026/11/23 | 1 | 4.5% |
| 2026/11/24 | 3 | 13.6% |
| 2026/11/25 | 2 | 9.1% |
| 2026/11/26 | 2 | 9.1% |
| 2026/11/27 | 3 | 13.6% |
| 2026/11/28 | 1 | 4.5% |
| 2026/11/29 | 1 | 4.5% |
| 2026/11/30 | 2 | 9.1% |
| 2026/12/01 | 7 | 31.8% |

按小时（整点）分布：

| 日期 | 小时 | 条目数 | 备注 |
|---|---:|---:|---|
| 2026/11/23 | 12:00 | 1 | █ |
| 2026/11/24 | 03:00 | 3 | ███ |
| 2026/11/25 | 12:00 | 2 | ██ |
| 2026/11/26 | 16:00 | 2 | ██ |
| 2026/11/27 | 01:00 | 1 | █ |
| 2026/11/27 | 08:00 | 1 | █ |
| 2026/11/27 | 23:00 | 1 | █ |
| 2026/11/28 | 00:00 | 1 | █ |
| 2026/11/29 | 03:00 | 1 | █ |
| 2026/11/30 | 23:00 | 2 | ██ |
| 2026/12/01 | 00:00 | 2 | ██ |
| 2026/12/01 | 05:00 | 1 | █ |
| 2026/12/01 | 09:00 | 3 | ███ |
| 2026/12/01 | 10:00 | 1 | █ |

## 四、日志类型与警告级别

| 维度 | 取值 | 结构化条目 | 占比 |
|---|---|---:|---:|
| 日志类型（模块） | `AppCmdBE` | 21 | 95.5% |
| 日志类型（模块） | `SEE` | 1 | 4.5% |
| 警告级别 | `AuditError` | 21 | 95.5% |
| 警告级别 | `AuditInfo` | 1 | 4.5% |

各模块对应的警告级别：`AppCmdBE` 全部为 `AuditError`；`SEE` 全部为 `AuditInfo`。

### AuditError 按服务器报错次数

| 服务器 | AuditError 次数 | 占全部 AuditError | 占该服务器全部条目 |
|---|---:|---:|---:|
| CSJ-MP-EES105 | 21 | 100.0% | 95.5% |
| **合计** | **21** | 100.0% | 95.5%（占全部条目） |

### 警告级别 × 服务器 交叉分布

| 服务器 | AuditError | AuditInfo | AuditWarning | 合计 |
|---|---:|---:|---:|---:|
| CSJ-MP-EES105 | 21 | 1 | 0 | 22 |
| **合计** | **21** | **1** | **0** | **22** |

## 五、目标地址（net.tcp 端点）

| 目标地址 | 结构化条目引用 | 全部匹配行引用（含续行） |
|---|---:|---:|
| `10.71.88.91:61101` | 17 | 21 |
| `10.71.88.91:61102` | 5 | 6 |

## 六、命中业务点分布

### 业务类 × 调用方法（全量 17 个业务点）

| 业务类 | 调用方法 | 条目数 | 占比 |
| :-------------------- | --- | ---: | ---: |
| `Sub_E3toMES_GetLotProcessInfoWithRetry` | `Check Merged Lot` | 3 | 13.6% |
| `EAPtoMES_Sub_GetMergedLotInfoSummary` | `Check Merged Lot` | 2 | 9.1% |
| `EQP_HITACHI_RDB_TrackOutPreviousForLinkEQP` | `Get Linked Eqp Status` | 2 | 9.1% |
| `EAP_Sub_GetMergeLots` | `Check Merged Lot` | 2 | 9.1% |
| `ASD_Sub_GetAutoFlag` | `Get ASD Flag` | 1 | 4.5% |
| `ASD_Sub_GetAutoFlag` | `DataCache_1_1` | 1 | 4.5% |
| `PORTABLE_Sub_GetLotMaxTrackOutQty` | `Check Merged Lot` | 1 | 4.5% |
| `EAPClient_BOP_GetLot_MGZ_Info` | `GetMarking Data_1` | 1 | 4.5% |
| `EQP_JEC_JECXXXX_ACK_Sub_VCCopy_v1` | `New  VCLOG copy` | 1 | 4.5% |
| `EAPClient_TrackOutLot` | `Get Trackin/out flag` | 1 | 4.5% |
| `EAPClient_TrackOutLot` | `Get EQP Is LightsOff` | 1 | 4.5% |
| `ASD_DA_Sub_AutoMove2082` | `Get Next Step` | 1 | 4.5% |
| `EQP_TOWA_PMC2030_CureStart` | `Send used setting strip U` | 1 | 4.5% |
| `ASD_ST_HANDLER_Sub_SendStackerCmd` | `AppCmd_1_1` | 1 | 4.5% |
| `RTI_GetEquipmentStatus` | `GetCurrentStatus` | 1 | 4.5% |
| `EAP_E3_RecipeParaCompare` | `Get File Para` | 1 | 4.5% |
| `EQP_DISCO_DFG876X_PortUpdate` | `AppCmd` | 1 | 4.5% |
| **合计** | — | **22** | 100.0% |

### 按业务类汇总

> 首表「—」行对应无 `#[编号]` 的记录，下表统计的是有业务编号的条目。

| 排名 | 业务类 | 条目数 | 占比 | 涉及方法数 |
|---:|---|---:|---:|---:|
| 1 | `Sub_E3toMES_GetLotProcessInfoWithRetry` | 3 | 13.6% | 1 |
| 2 | `ASD_Sub_GetAutoFlag` | 2 | 9.1% | 2 |
| 3 | `EAPtoMES_Sub_GetMergedLotInfoSummary` | 2 | 9.1% | 1 |
| 4 | `EQP_HITACHI_RDB_TrackOutPreviousForLinkEQP` | 2 | 9.1% | 1 |
| 5 | `EAPClient_TrackOutLot` | 2 | 9.1% | 2 |
| 6 | `EAP_Sub_GetMergeLots` | 2 | 9.1% | 1 |
| 7 | `PORTABLE_Sub_GetLotMaxTrackOutQty` | 1 | 4.5% | 1 |
| 8 | `EAPClient_BOP_GetLot_MGZ_Info` | 1 | 4.5% | 1 |
| 9 | `EQP_JEC_JECXXXX_ACK_Sub_VCCopy_v1` | 1 | 4.5% | 1 |
| 10 | `ASD_DA_Sub_AutoMove2082` | 1 | 4.5% | 1 |
| 11 | `EQP_TOWA_PMC2030_CureStart` | 1 | 4.5% | 1 |
| 12 | `ASD_ST_HANDLER_Sub_SendStackerCmd` | 1 | 4.5% | 1 |
| 13 | `RTI_GetEquipmentStatus` | 1 | 4.5% | 1 |
| 14 | `EAP_E3_RecipeParaCompare` | 1 | 4.5% | 1 |
| 15 | `EQP_DISCO_DFG876X_PortUpdate` | 1 | 4.5% | 1 |

### 按调用方法汇总（Top 15）

| 排名 | 调用方法 | 条目数 | 占比 |
|---:|---|---:|---:|
| 1 | `Check Merged Lot` | 8 | 36.4% |
| 2 | `Get Linked Eqp Status` | 2 | 9.1% |
| 3 | `Get ASD Flag` | 1 | 4.5% |
| 4 | `DataCache_1_1` | 1 | 4.5% |
| 5 | `GetMarking Data_1` | 1 | 4.5% |
| 6 | `New  VCLOG copy` | 1 | 4.5% |
| 7 | `Get Trackin/out flag` | 1 | 4.5% |
| 8 | `Get EQP Is LightsOff` | 1 | 4.5% |
| 9 | `Get Next Step` | 1 | 4.5% |
| 10 | `Send used setting strip U` | 1 | 4.5% |
| 11 | `AppCmd_1_1` | 1 | 4.5% |
| 12 | `GetCurrentStatus` | 1 | 4.5% |
| 13 | `Get File Para` | 1 | 4.5% |
| 14 | `AppCmd` | 1 | 4.5% |

消息形态分布：

| 消息前缀 | 条目数 |
|---|---:|
| `Execute - Execution Failed` | 21 |
| `Start Execute Action` | 1 |

## 七、明细清单（结构化日志条目 22 条）

| # | 服务器 | 日期 | 时间 | 日志类型 | 警告级别 | 进程ID | 实例 | 内容编号/模块/方法/行号 | 目标地址 |
|---:|---|---|---|---|---|---:|---|---|---|
| 1 | CSJ-MP-EES105 | 2026/11/23 | 12:47:36.2994 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2846297][Sub][EQP_HITACHI_RDB_TrackOutPreviousForLinkEQP][Get Linked Eqp Status][185]` | `10.71.88.91:61101` |
| 2 | CSJ-MP-EES105 | 2026/11/24 | 03:44:42.6110 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2885807][EAPClient_TrackOutLot][Get Trackin/out flag][445]` | `10.71.88.91:61101` |
| 3 | CSJ-MP-EES105 | 2026/11/24 | 03:44:42.6266 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2885807][EAPClient_TrackOutLot][Get EQP Is LightsOff][279]` | `10.71.88.91:61101` |
| 4 | CSJ-MP-EES105 | 2026/11/24 | 03:44:42.7203 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2885807][Sub][ASD_DA_Sub_AutoMove2082][Get Next Step][86]` | `10.71.88.91:61101` |
| 5 | CSJ-MP-EES105 | 2026/11/25 | 12:20:05.8485 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2973300][Sub][Sub_E3toMES_GetLotProcessInfoWithRetry][Check Merged Lot][457]` | `10.71.88.91:61101` |
| 6 | CSJ-MP-EES105 | 2026/11/25 | 12:20:06.0204 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[2973301][Sub][Sub_E3toMES_GetLotProcessInfoWithRetry][Check Merged Lot][442]` | `10.71.88.91:61101` |
| 7 | CSJ-MP-EES105 | 2026/11/26 | 16:44:04.5750 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3054752][Sub][Sub_E3toMES_GetLotProcessInfoWithRetry][Check Merged Lot][330]` | `10.71.88.91:61102` |
| 8 | CSJ-MP-EES105 | 2026/11/26 | 16:44:24.8725 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3054763][EQP_TOWA_PMC2030_CureStart][Send used setting strip U][206]` | `10.71.88.91:61102` |
| 9 | CSJ-MP-EES105 | 2026/11/27 | 01:57:29.1405 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3081976][Sub][EAP_Sub_GetMergeLots][Check Merged Lot][106]` | `10.71.88.91:61102` |
| 10 | CSJ-MP-EES105 | 2026/11/27 | 08:11:28.9322 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3098885][Sub][ASD_ST_HANDLER_Sub_SendStackerCmd][AppCmd_1_1][327]` | `10.71.88.91:61102` |
| 11 | CSJ-MP-EES105 | 2026/11/27 | 23:07:22.7985 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3139135][RTI_GetEquipmentStatus][GetCurrentStatus][170]` | `10.71.88.91:61101` |
| 12 | CSJ-MP-EES105 | 2026/11/28 | 00:20:08.8021 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3142689][EAP_E3_RecipeParaCompare][Get File Para][388]` | `10.71.88.91:61101` |
| 13 | CSJ-MP-EES105 | 2026/11/29 | 03:35:07.0128 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3219037][Sub][EAP_Sub_GetMergeLots][Check Merged Lot][501]` | `10.71.88.91:61101` |
| 14 | CSJ-MP-EES105 | 2026/11/30 | 23:13:47.6630 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3336149][EQP_DISCO_DFG876X_PortUpdate][AppCmd][379]` | `10.71.88.91:61101` |
| 15 | CSJ-MP-EES105 | 2026/11/30 | 23:54:52.4513 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3338143][Sub][EQP_HITACHI_RDB_TrackOutPreviousForLinkEQP][Get Linked Eqp Status][491]` | `10.71.88.91:61101` |
| 16 | CSJ-MP-EES105 | 2026/12/01 | 00:34:00.5045 | AppCmdBE | AuditError | 2220 | SEE.1 | `#[3339256][Sub][ASD_Sub_GetAutoFlag][Get ASD Flag][263]` | `10.71.88.91:61101` |
| 17 | CSJ-MP-EES105 | 2026/12/01 | 00:34:00.5045 | SEE | AuditInfo | 2220 | SEE.1 | `#[3339256][Sub][ASD_Sub_GetAutoFlag][DataCache_1_1][263]` | `10.71.88.91:61101` |
| 18 | CSJ-MP-EES105 | 2026/12/01 | 05:00:04.4372 | AppCmdBE | AuditError | 4672 | SEE.3 | `#[3349923][Sub][EQP_JEC_JECXXXX_ACK_Sub_VCCopy_v1][New  VCLOG copy][403]` | `10.71.88.91:61102` |
| 19 | CSJ-MP-EES105 | 2026/12/01 | 09:37:23.5061 | AppCmdBE | AuditError | 5912 | SEE.2 | `#[3362824][EAPClient_BOP_GetLot_MGZ_Info][GetMarking Data_1][156]` | `10.71.88.91:61101` |
| 20 | CSJ-MP-EES105 | 2026/12/01 | 09:38:00.3151 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3364837][Sub][EAPtoMES_Sub_GetMergedLotInfoSummary][Check Merged Lot][106]` | `10.71.88.91:61101` |
| 21 | CSJ-MP-EES105 | 2026/12/01 | 09:38:01.5494 | AppCmdBE | AuditError | 8420 | SEE.4 | `#[3364837][Sub][EAPtoMES_Sub_GetMergedLotInfoSummary][Check Merged Lot][214]` | `10.71.88.91:61101` |
| 22 | CSJ-MP-EES105 | 2026/12/01 | 10:00:50.7094 | AppCmdBE | AuditError | 5912 | SEE.2 | `#[3364015][Sub][PORTABLE_Sub_GetLotMaxTrackOutQty][Check Merged Lot][200]` | `10.71.88.91:61101` |

## 八、典型日志原文

`AppCmdBE` 模块（首条命中，CSJ-MP-EES105 00:34:00.5045）：

```text
Execute - Execution Failed: Could not connect to net.tcp://10.71.88.91:61101/Discovery.svc/IDiscovery. The connection attempt lasted for a time span of 00:00:01.0191812. TCP error code 10061: No connection could be made because the target machine actively refused it 10.71.88.91:61101.
```

## 九、统计口径说明

- **结构化日志条目**：`行内容` 以 `日期\t时间` 开头的行，可完整解析出服务器、类型、警告级别与内容编号；共 22 条。
- **续行片段**：以 `<Message>` / `&lt;Message&gt;` 开头、没有时间戳的行，属于上一条日志的嵌套回显（同一错误被多层封装重复打印），共 21 条，不计入条目统计。
- **重复回显**：同一事件常被打印多次，封装层越深转义越多（`&lt;Message&gt;` → `&amp;amp;lt;Message&amp;amp;gt;`），这部分已归入续行片段；另有同一事件以不同模块重复记录的情况，可在明细中按时间戳对齐。
- **已知局限**：扫描目录按 2026-12-01 ~ 2026-12-02 归档，压缩包内日志正文时间范围 2026/11/23 ~ 2026/12/01，两者不一致时以匹配明细为准。
- **目标地址**从消息中的 `net.tcp://IP:端口` 提取，具体服务含义以消息上下文为准（如 DSP/Discovery）。
- 第 5 列按日志惯例视为**进程ID**；`SEE`/`SEE.1` 等为实例名。
