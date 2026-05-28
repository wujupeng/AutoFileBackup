# AutoFileBackupSystem v2.3 BackupEngine 性能优化需求规格

> **文档版本**：v1.0  
> **项目版本**：v2.3  
> **编写日期**：2026-05-26  
> **核心主题**：事件驱动 + 并发IO  
> **规范格式**：EARS（Easy Approach to Requirements Syntax）

---

# **1. 组件定位**

## **1.1 核心职责**

本组件负责优化客户端增量备份引擎的性能，实现从"定时轮询扫描→串行比较→串行复制"到"事件驱动→并发IO→智能缓存"的架构升级。

## **1.2 核心输入**

1. **文件系统变更事件**：FileSystemWatcher推送的Created/Changed/Renamed/Deleted事件
2. **定时全量校验触发信号**：定时器触发的全量目录扫描校验请求
3. **备份任务配置**：BackupEngineOptions（源路径、目标路径、备份模式、比较策略等）
4. **已有Manifest数据**：.backup-manifest.json中保存的上次备份文件清单
5. **已有Hash缓存数据**：.hashcache.json中保存的文件Hash缓存记录

## **1.3 核心输出**

1. **增量备份执行结果**：BackupReport（新增/更新/跳过/失败文件统计与明细）
2. **更新后的Manifest**：.backup-manifest.json（备份完成后的最新文件清单）
3. **更新后的Hash缓存**：.hashcache.json（备份完成后的Hash缓存数据）
4. **备份进度通知**：实时推送备份进度（已处理字节数/文件数、当前处理文件等）
5. **备份告警**：BackupAlarm（路径丢失、网络失败等异常告警）

## **1.4 职责边界**

1. 本组件不负责UI呈现逻辑（进度条、状态展示由WPF客户端负责）
2. 本组件不负责网络传输层优化（SignalR通信由现有通信模块负责）
3. 本组件不负责服务端存储逻辑（ASP.NET Core服务端独立负责）
4. 本组件不负责v3.0的USN Journal实现（仅预留接口，v3.0版本再做）
5. 本组件不负责分块传输和智能冷热路径（v3.0预留接口）

---

# **2. 领域术语**

**事件队列（Event Queue）**
: FileSystemWatcher捕获的文件变更事件进入的缓冲队列，用于解耦事件产生与事件消费，防止事件丢失和背压问题。

**防抖（Debounce）**
: 对短时间内同一文件的多条变更事件进行合并，只保留最终状态，避免重复备份同一文件。防抖窗口为1~3秒可配置。

**增量任务队列（Incremental Task Queue）**
: 经过防抖合并后的文件变更任务进入的执行队列，由Worker Pool并发消费执行。

**双保险机制（Dual-Safety Mechanism）**
: 实时监听（FileSystemWatcher）+ 定时全量校验（Periodic Full Scan）并行的可靠性保障机制，防止实时监听丢事件导致文件遗漏。

**Hash缓存（Hash Cache）**
: 存储文件路径/大小/最后修改时间/Hash值的持久化缓存（.hashcache.json），用于在文件元数据未变更时跳过Hash计算。

**流式枚举（Stream Enumeration）**
: 使用Directory.EnumerateFiles()替代Directory.GetFiles()的惰性枚举方式，避免一次性加载全部文件路径到内存。

**并发复制（Concurrent Copy）**
: 使用Channel<T> + Worker Pool模式替代foreach串行复制，实现多文件并行IO写入。

**Worker Pool**
: 基于Environment.ProcessorCount动态创建的工作线程池，用于并发执行文件复制任务。

**USN Journal**
: Windows NTFS卷的更新序列号日志，可无需扫描目录直接获取文件变更记录。v3.0预留接口。

**元数据判断（Metadata Check）**
: 通过比较文件大小（Size）和最后修改时间（LastWriteTimeUtc）判断文件是否变更，无需计算Hash。

---

# **3. 角色与边界**

## **3.1 核心角色**

- **系统管理员**：配置备份任务参数（源路径、目标路径、备份模式、防抖窗口、并发度等），监控备份执行状态
- **终端用户**：触发手动备份，查看备份进度和结果报告

## **3.2 外部系统**

- **Windows文件系统（NTFS）**：提供FileSystemWatcher事件源、目录枚举、文件读写能力
- **网络共享存储（SMB/CIFS）**：接收备份文件的目标存储位置
- **SignalR服务端**：接收备份进度上报和告警推送

## **3.3 交互上下文**

```plantuml
@startuml
left to right direction

actor "系统管理员" as Admin
actor "终端用户" as User

rectangle "BackupEngine v2.3" as Engine {
  usecase "事件驱动增量备份" as UC1
  usecase "并发文件复制" as UC2
  usecase "Hash缓存管理" as UC3
  usecase "定时全量校验" as UC4
}

rectangle "外部系统" as External {
  usecase "Windows NTFS" as FS
  usecase "网络共享存储" as SMB
  usecase "SignalR服务端" as SR
}

Admin --> UC1 : 配置备份参数
Admin --> UC4 : 配置校验周期
User --> UC1 : 触发手动备份
User --> UC2 : 查看进度

UC1 --> FS : 监听变更事件
UC1 --> FS : 流式枚举目录
UC2 --> FS : 读取源文件
UC2 --> SMB : 写入目标文件
UC3 --> FS : 读写Hash缓存
UC4 --> FS : 全量扫描校验
UC1 --> SR : 上报进度/告警
UC2 --> SR : 上报进度
@enduml
```

---

# **4. DFX约束**

## **4.1 性能**

1. **增量备份启动延迟**：文件变更事件发生后，备份任务启动延迟不超过3秒（防抖窗口上限）
2. **并发复制吞吐量**：10,000个小文件（平均10KB）的增量备份耗时相比v2.2.4降低至少60%
3. **Manifest查找性能**：单次Manifest条目查找耗时不超过0.01ms（O(1)哈希表查找）
4. **Hash缓存命中率**：元数据未变更文件的Hash计算跳过率不低于90%
5. **大文件异步复制**：单个1GB文件的复制过程不阻塞其他文件的并发复制
6. **流式枚举内存占用**：扫描1,000,000个文件的目录时，枚举阶段内存增量不超过100MB
7. **Worker Pool并发度**：默认并发线程数为Environment.ProcessorCount，最小2，最大16

## **4.2 可靠性**

1. **双保险覆盖度**：实时监听 + 定时全量校验必须同时启用，不允许单独关闭定时全量校验
2. **事件不丢失**：FileSystemWatcher内部缓冲区溢出时，系统必须通过定时全量校验补偿丢失的事件
3. **数据一致性**：并发复制过程中，单个文件的写入必须保证原子性（文件级完整写入，不允许部分写入）
4. **Manifest一致性**：备份完成后Manifest必须准确反映目标目录的实际文件状态
5. **Hash缓存一致性**：Hash缓存记录必须与对应文件的实际Hash一致，文件变更后缓存必须失效

## **4.3 安全性**

1. **Hash算法**：继续使用SHA256，不低于当前安全强度
2. **文件访问权限**：并发复制时必须正确处理FileShare.ReadWrite，不独占锁文件
3. **网络凭证安全**：网络共享的用户名/密码不写入Hash缓存或Manifest文件

## **4.4 可维护性**

1. **备份日志**：所有性能优化模块必须记录关键操作日志（事件入队、防抖合并、任务执行、缓存命中/未命中）
2. **性能指标日志**：每次备份完成时记录耗时明细（扫描耗时、比较耗时、复制耗时、Hash计算耗时）
3. **配置可观测**：防抖窗口、并发度、校验周期等参数必须可通过配置文件调整，无需重新编译

## **4.5 兼容性**

1. **Manifest格式兼容**：v2.3的Manifest必须向后兼容v2.2.4格式，旧Manifest可正常加载和升级
2. **Hash缓存文件**：.hashcache.json为新增文件，不影响现有备份目录结构
3. **备份模式兼容**：Full Backup和Incremental Backup的现有行为不因性能优化而改变
4. **CompareMode兼容**：Auto/TimeSize/Hash三种比较模式的行为语义不变，仅优化执行性能
5. **操作系统兼容**：必须支持Windows 7+（netstandard2.0兼容）和Windows 10+（.NET 8优化路径）

---

# **5. 核心能力**

## **5.1 实时目录监控（FileSystemWatcher事件驱动）**

### **5.1.1 业务规则**

1. **事件捕获规则**：当源目录下文件发生创建、修改、重命名事件时，BackupEngine必须将变更事件推入事件队列
   - 验收条件：[源目录新建文件test.txt] → [事件队列中出现Created事件]

2. **事件队列规则**：当FileSystemWatcher产生变更事件时，BackupEngine必须将事件入队而非直接执行备份
   - 验收条件：[FileSystemWatcher触发Changed事件] → [事件入队，备份不在事件回调线程中执行]

3. **防抖合并规则**：当同一文件在防抖窗口（1~3秒可配置）内产生多条变更事件时，BackupEngine必须合并为一条增量任务
   - 验收条件：[文件A在1秒内被修改3次] → [仅生成1条增量备份任务]

4. **防抖窗口配置规则**：防抖窗口默认值为2秒，必须支持通过配置文件在1~3秒范围内调整
   - 验收条件：[配置DebounceWindowMs=3000] → [防抖窗口生效为3秒]

5. **事件队列容量规则**：事件队列必须设置容量上限（默认10,000条），超限后丢弃最旧事件并记录告警日志
   - 验收条件：[队列已满时新事件入队] → [丢弃最旧事件，记录Warn级别日志]

6. **禁止项**：禁止在FileSystemWatcher事件回调中直接执行文件复制操作
   - 验收条件：[FileSystemWatcher事件回调执行中] → [不调用File.Copy或CopyToAsync]

### **5.1.2 交互流程**

```plantuml
@startuml
actor "文件系统" as FS
participant "FileSystemWatcher" as FSW
participant "事件队列" as EQ
participant "防抖处理器" as Debounce
participant "增量任务队列" as TQ
participant "Worker Pool" as WP
participant "目标存储" as Dest

FS -> FSW : 文件变更
FSW -> EQ : 推入变更事件
EQ -> Debounce : 消费事件
Debounce -> Debounce : 合并同文件事件（等待防抖窗口）
Debounce -> TQ : 推入合并后的增量任务
TQ -> WP : 消费增量任务
WP -> Dest : 执行文件复制
@enduml
```

### **5.1.3 异常场景**

1. **FileSystemWatcher缓冲区溢出**
   - 触发条件：[短时间内大量文件变更超过FileSystemWatcher内部缓冲区容量]
   - 系统行为：[记录Error级别日志，触发定时全量校验补偿]
   - 用户感知：[日志中出现"Watcher buffer overflow, full scan scheduled"告警]

2. **事件队列满**
   - 触发条件：[事件队列中的待处理事件数超过容量上限]
   - 系统行为：[丢弃最旧事件，记录Warn级别日志，不中断后续事件入队]
   - 用户感知：[日志中出现"Event queue overflow, oldest events dropped"告警]

3. **源目录不可访问**
   - 触发条件：[FileSystemWatcher监控的源目录被删除或权限丢失]
   - 系统行为：[记录Error级别日志，定时全量校验时报告PATH_NOT_FOUND告警]
   - 用户感知：[UI显示路径丢失告警，备份任务标记为异常]

---

## **5.2 定时全量校验（双保险机制）**

### **5.2.1 业务规则**

1. **双保险并行规则**：当增量备份模式启用时，BackupEngine必须同时运行实时监听和定时全量校验
   - 验收条件：[增量备份模式启动] → [FileSystemWatcher和定时校验定时器同时运行]

2. **校验周期规则**：定时全量校验的周期必须可配置，默认为30分钟，最小不低于5分钟
   - 验收条件：[配置FullScanIntervalMinutes=30] → [每30分钟执行一次全量校验]

3. **校验执行规则**：当定时全量校验触发时，BackupEngine必须执行完整的目录扫描+Manifest比较，找出实时监听可能遗漏的变更文件
   - 验收条件：[有文件变更未被实时监听捕获] → [定时全量校验能发现并备份该文件]

4. **校验结果合并规则**：当定时校验发现遗漏文件时，必须将遗漏文件加入增量任务队列执行备份，并记录告警日志
   - 验收条件：[定时校验发现3个遗漏文件] → [3个文件加入增量任务队列，记录Warn日志]

5. **禁止项**：禁止在增量备份模式下关闭定时全量校验
   - 验收条件：[增量备份模式运行中] → [定时全量校验定时器不可被停止]

### **5.2.2 交互流程**

```plantuml
@startuml
actor "定时器" as Timer
participant "文件扫描器" as Scanner
participant "Manifest" as Manifest
participant "增量任务队列" as TQ
participant "Worker Pool" as WP
participant "目标存储" as Dest

Timer -> Scanner : 触发全量校验
Scanner -> Scanner : 流式枚举源目录所有文件
Scanner -> Manifest : 逐文件比较Manifest
Manifest -> TQ : 推入遗漏的变更文件
TQ -> WP : 消费增量任务
WP -> Dest : 执行文件复制
@enduml
```

### **5.2.3 异常场景**

1. **定时校验与实时备份并发冲突**
   - 触发条件：[定时全量校验正在扫描时，实时监听触发同一文件的备份]
   - 系统行为：[文件级别互斥，后到任务等待先到任务完成；或Manifest去重，跳过已备份文件]
   - 用户感知：[无感知，最终目标文件与源文件一致]

2. **定时校验源目录不可访问**
   - 触发条件：[校验触发时源目录不存在或无权限]
   - 系统行为：[记录Error日志，跳过本次校验，不中断实时监听]
   - 用户感知：[日志中出现校验失败告警，实时监听继续运行]

---

## **5.3 文件扫描器重构（流式枚举 + 并行扫描）**

### **5.3.1 业务规则**

1. **流式枚举规则**：当扫描源目录文件时，BackupEngine必须使用流式枚举（EnumerateFiles），禁止一次性加载全部文件路径到内存
   - 验收条件：[扫描包含1,000,000文件的目录] → [不出现大量string数组内存分配，内存增量≤100MB]

2. **并行扫描规则**：当源目录包含多个子目录时，BackupEngine必须支持并行扫描子目录
   - 验收条件：[源目录包含10个子目录各100,000文件] → [子目录并行扫描，总扫描时间接近单子目录扫描时间]

3. **并行度控制规则**：并行扫描的最大并行度必须不超过Environment.ProcessorCount，且支持配置上限
   - 验收条件：[8核CPU机器] → [最大并行扫描线程数≤8]

4. **取消支持规则**：当用户取消备份任务时，流式枚举和并行扫描必须立即停止
   - 验收条件：[扫描进行中触发取消] → [扫描在1秒内停止，不继续枚举新文件]

### **5.3.2 交互流程**

```plantuml
@startuml
participant "BackupEngine" as BE
participant "并行扫描器" as Scanner
participant "文件系统" as FS
participant "Manifest" as Manifest

BE -> Scanner : 启动扫描（源目录，取消令牌）
Scanner -> FS : EnumerateFiles（流式枚举）
Scanner -> Scanner : Parallel.ForEach处理子目录
Scanner -> Manifest : 逐文件比较判断
Scanner -> BE : 返回变更文件列表
@enduml
```

### **5.3.3 异常场景**

1. **目录权限不足**
   - 触发条件：[枚举到无访问权限的子目录]
   - 系统行为：[跳过该子目录，记录Warn日志，继续枚举其他目录]
   - 用户感知：[日志中出现"Access denied"告警，其他文件正常备份]

2. **符号链接循环**
   - 触发条件：[源目录包含循环符号链接]
   - 系统行为：[检测并跳过符号链接，不递归进入]
   - 用户感知：[日志中记录符号链接跳过信息]

---

## **5.4 Manifest索引优化（Dictionary哈希表查找）**

### **5.4.1 业务规则**

1. **索引结构规则**：当加载Manifest时，BackupEngine必须将文件列表构建为Dictionary<string, ManifestEntry>哈希表索引，以RelativePath为键
   - 验收条件：[Manifest包含100,000条记录] → [查找特定文件耗时≤0.01ms]

2. **大小写兼容规则**：在Windows平台下，Manifest索引键必须使用大小写不敏感比较（StringComparer.OrdinalIgnoreCase）
   - 验收条件：[查找"Readme.txt"且Manifest中存储为"README.TXT"] → [能正确匹配]

3. **索引一致性规则**：Manifest索引必须在备份开始时一次性构建，备份过程中不可变，备份完成后整体替换
   - 验收条件：[备份过程中新写入的文件] → [不在当前Manifest索引中，标记为New]

4. **增量更新规则**：备份完成后，新Manifest必须基于旧Manifest + 本次变更文件合并生成，而非全量重建
   - 验收条件：[增量备份仅变更3个文件] → [Manifest更新仅涉及3条记录变更]

### **5.4.2 交互流程**

```plantuml
@startuml
participant "BackupEngine" as BE
participant "Manifest索引" as MI

BE -> MI : 加载旧Manifest文件
MI -> MI : 构建Dictionary<string, ManifestEntry>
BE -> MI : 查找文件relativePath
MI -> BE : 返回ManifestEntry或null
BE -> MI : 备份完成，合并变更记录
MI -> MI : 构建新Manifest并持久化
@enduml
```

### **5.4.3 异常场景**

1. **Manifest文件损坏**
   - 触发条件：[.backup-manifest.json文件内容格式错误或损坏]
   - 系统行为：[记录Warn日志，按全量备份模式执行，重建Manifest]
   - 用户感知：[日志提示Manifest加载失败，自动降级为全量备份]

2. **Manifest条目重复键**
   - 触发条件：[Manifest中存在两条相同RelativePath的记录]
   - 系统行为：[保留后加载的条目，记录Warn日志]
   - 用户感知：[日志提示重复条目已合并]

---

## **5.5 并发文件复制（Channel + Worker Pool）**

### **5.5.1 业务规则**

1. **任务通道规则**：当增量备份任务生成后，必须推入Channel<T>任务通道，由Worker Pool并发消费执行
   - 验收条件：[生成10个文件复制任务] → [任务推入Channel，Worker Pool并发拉取执行]

2. **Worker Pool线程数规则**：Worker Pool的工作线程数必须等于Environment.ProcessorCount，且支持配置覆盖（最小2，最大16）
   - 验收条件：[8核CPU，未配置覆盖] → [创建8个工作线程并发复制]

3. **文件级原子性规则**：当并发复制多个文件时，单个文件的复制必须保证原子性，目标文件写入完成前不可被其他任务读取部分内容
   - 验收条件：[并发复制文件A和文件B] → [文件A写入完成前，目标路径不存在不完整内容]

4. **任务优先级规则**：小文件（<1MB）任务必须优先于大文件（≥1MB）任务执行，减少长尾延迟
   - 验收条件：[队列中同时有1MB文件和100MB文件] → [1MB文件先被Worker拉取执行]

5. **背压控制规则**：当Channel中积压任务数超过阈值（默认2 × ProcessorCount）时，事件队列必须暂停推入新任务，等待积压消化
   - 验收条件：[Channel积压任务超过阈值] → [事件队列暂停推入，Worker消化后恢复]

6. **禁止项**：禁止使用ThreadPool.UnsafeQueueUserWorkItem或无限制的Task.Run来执行并发复制，必须通过Worker Pool控制并发度
   - 验收条件：[备份执行中] → [并发复制线程数始终≤配置的Worker Pool大小]

### **5.5.2 交互流程**

```plantuml
@startuml
participant "增量任务队列" as TQ
participant "Channel<T>" as CH
participant "Worker Pool" as WP
participant "源文件系统" as Src
participant "目标存储" as Dest

TQ -> CH : 推入复制任务
CH -> WP : Worker拉取任务
WP -> Src : 读取源文件
WP -> Dest : 写入目标文件
WP -> CH : 拉取下一个任务
@enduml
```

### **5.5.3 异常场景**

1. **单个文件复制失败**
   - 触发条件：[Worker复制文件时目标磁盘空间不足]
   - 系统行为：[记录该文件失败原因，继续执行其他文件复制任务，不中断整个Worker Pool]
   - 用户感知：[备份报告中该文件标记为Failed，其他文件正常完成]

2. **Worker Pool全部阻塞**
   - 触发条件：[所有Worker线程被大文件IO阻塞]
   - 系统行为：[Channel任务积压，触发背压控制暂停事件入队，记录Warn日志]
   - 用户感知：[日志中出现背压告警，事件暂停入队直到Worker释放]

3. **目标路径并发写入冲突**
   - 触发条件：[两个任务同时写入同一目标路径]
   - 系统行为：[文件级锁保证串行写入，后到任务等待先到任务完成]
   - 用户感知：[最终目标文件与源文件一致，无数据损坏]

---

## **5.6 Hash缓存（.hashcache.json）**

### **5.6.1 业务规则**

1. **缓存记录规则**：当文件Hash被计算后，BackupEngine必须将{RelativePath, Size, LastWriteUtc, Hash}写入Hash缓存
   - 验收条件：[文件A的SHA256被计算] → [.hashcache.json中新增文件A的缓存记录]

2. **缓存命中规则**：当需要判断文件是否变更时，如果文件的Size和LastWriteUtc与Hash缓存记录一致，BackupEngine必须跳过Hash计算，直接使用缓存中的Hash值
   - 验收条件：[文件A的Size和LastWriteUtc未变且缓存存在] → [跳过SHA256计算，使用缓存Hash]

3. **缓存失效规则**：当文件的Size或LastWriteUtc与Hash缓存记录不一致时，BackupEngine必须标记该缓存记录失效，重新计算Hash
   - 验收条件：[文件A的Size变更] → [缓存失效，重新计算SHA256并更新缓存]

4. **缓存持久化规则**：当备份完成时，Hash缓存必须持久化到目标目录的.hashcache.json文件
   - 验收条件：[备份完成后检查目标目录] → [存在.hashcache.json文件且内容与内存缓存一致]

5. **缓存清理规则**：Hash缓存中不存在于当前Manifest的记录必须在备份完成后清理
   - 验收条件：[文件D已从Manifest删除] → [.hashcache.json中不包含文件D的缓存记录]

6. **Auto模式优先规则**：当CompareMode为Auto时，必须先进行元数据判断（Size+LastWriteUtc），元数据未变时再查Hash缓存，缓存命中时跳过Hash计算，缓存未命中时才计算Hash
   - 验收条件：[Auto模式，文件元数据变更但Hash缓存存在] → [使用缓存Hash与Manifest中的Hash比较]

### **5.6.2 交互流程**

```plantuml
@startuml
participant "BackupEngine" as BE
participant "Hash缓存" as HC
participant "文件系统" as FS

BE -> HC : 查询文件A的缓存记录
HC -> BE : 返回缓存记录（Size, LastWriteUtc, Hash）
BE -> BE : 比较当前文件元数据与缓存
alt 元数据一致
    BE -> BE : 使用缓存Hash，跳过计算
else 元数据不一致
    BE -> FS : 计算SHA256
    BE -> HC : 更新缓存记录
end
@enduml
```

### **5.6.3 异常场景**

1. **Hash缓存文件损坏**
   - 触发条件：[.hashcache.json文件格式错误或损坏]
   - 系统行为：[记录Warn日志，按无缓存模式执行（所有文件重新计算Hash），备份完成后重建缓存]
   - 用户感知：[日志提示缓存加载失败，本次备份Hash计算耗时增加]

2. **Hash缓存版本不兼容**
   - 触发条件：[.hashcache.json版本号高于当前BackupEngine支持版本]
   - 系统行为：[记录Warn日志，忽略缓存，按无缓存模式执行]
   - 用户感知：[日志提示缓存版本不兼容，自动降级]

---

## **5.7 异步大文件复制（CopyToAsync + 分块）**

### **5.7.1 业务规则**

1. **异步复制规则**：当复制大文件（≥64MB）时，BackupEngine必须使用CopyToAsync异步复制，不阻塞调用线程
   - 验收条件：[复制1GB文件] → [调用线程不阻塞，可同时处理其他小文件复制]

2. **顺序扫描优化规则**：当打开源文件进行复制时，必须使用FileOptions.SequentialScan标志，提示操作系统优化顺序读取
   - 验收条件：[打开源文件流] → [FileStream构造参数包含FileOptions.SequentialScan]

3. **分块大小规则**：异步复制的缓冲区大小必须为4MB，不使用默认的81920字节
   - 验收条件：[调用CopyToAsync] → [bufferSize参数为4 × 1024 × 1024]

4. **小文件同步快速路径规则**：当复制小文件（<64MB）时，优先使用File.Copy同步快速路径，减少异步状态机开销
   - 验收条件：[复制1MB文件] → [使用File.Copy而非CopyToAsync]

5. **进度报告规则**：大文件异步复制过程中，必须定期报告复制进度（每64MB报告一次）
   - 验收条件：[正在复制2GB文件] → [每复制64MB报告一次进度更新]

### **5.7.2 交互流程**

```plantuml
@startuml
participant "Worker" as W
participant "源文件系统" as Src
participant "目标存储" as Dest

alt 文件 < 64MB
    W -> Src : File.Copy（同步快速路径）
else 文件 ≥ 64MB
    W -> Src : OpenRead + SequentialScan
    W -> Dest : OpenWrite
    W -> W : CopyToAsync（4MB分块循环）
    W -> W : 每64MB报告进度
end
@enduml
```

### **5.7.3 异常场景**

1. **大文件复制中断**
   - 触发条件：[1GB文件复制到50%时用户取消]
   - 系统行为：[立即停止CopyToAsync，删除不完整目标文件，记录取消日志]
   - 用户感知：[目标目录不存在不完整文件，备份报告标记该文件为Cancelled]

2. **源文件被占用**
   - 触发条件：[复制时源文件被其他进程独占锁定]
   - 系统行为：[标记该文件复制失败，记录错误原因，继续处理其他文件]
   - 用户感知：[备份报告中该文件标记为Failed，原因为"sharing violation"]

---

## **5.8 v3.0预留接口（USN Journal / 分块传输 / 冷热路径）**

### **5.8.1 业务规则**

1. **USN Journal接口预留规则**：BackupEngine必须定义IChangeDetector接口，当前实现为FileSystemWatcherChangeDetector，v3.0可替换为UsnJournalChangeDetector
   - 验收条件：[代码中存在IChangeDetector接口定义] → [FileSystemWatcher实现该接口]

2. **分块传输接口预留规则**：文件复制流程必须抽象为IFileTransferStrategy接口，当前实现为LocalFileTransferStrategy，v3.0可扩展为ChunkedFileTransferStrategy
   - 验收条件：[代码中存在IFileTransferStrategy接口定义] → [本地复制实现该接口]

3. **冷热路径接口预留规则**：文件选择策略必须抽象为IFileSelectionStrategy接口，当前实现为AllFilesSelectionStrategy，v3.0可扩展为HotColdSelectionStrategy
   - 验收条件：[代码中存在IFileSelectionStrategy接口定义] → [全量选择实现该接口]

4. **禁止项**：v2.3禁止实现USN Journal、分块传输、冷热路径的具体业务逻辑
   - 验收条件：[v2.3代码中] → [不存在USN Journal P/Invoke调用、分块传输协议实现、冷热分类算法]

---

# **6. 数据约束**

## **6.1 BackupEngineOptions（备份引擎选项）**

1. **SourcePath**：必填，源文件或目录路径，支持分号分隔的多路径
2. **TargetPath**：必填，目标目录路径
3. **Mode**：备份模式，取值范围{Full, Incremental}，默认Incremental
4. **CompareMode**：比较策略，取值范围{Auto, TimeSize, Hash}，默认Auto
5. **DebounceWindowMs**：防抖窗口毫秒数，取值范围[1000, 3000]，默认2000
6. **MaxConcurrency**：最大并发线程数，取值范围[2, 16]，默认Environment.ProcessorCount
7. **FullScanIntervalMinutes**：定时全量校验周期分钟数，取值范围[5, 1440]，默认30
8. **LargeFileThresholdBytes**：大文件阈值字节数，默认67108864（64MB）
9. **AsyncCopyBufferSize**：异步复制缓冲区字节数，默认4194304（4MB）
10. **EnableHashWhenUncertain**：Auto模式下元数据变更时是否启用Hash二次确认，默认true

## **6.2 HashCacheEntry（Hash缓存条目）**

1. **RelativePath**：必填，文件相对路径，作为缓存查找的键
2. **Size**：必填，文件大小（字节），非负整数
3. **LastWriteUtc**：必填，文件最后修改时间（UTC），精确到秒
4. **Hash**：必填，SHA256哈希值，64字符十六进制大写字符串

## **6.3 HashCacheFile（Hash缓存文件）**

1. **Version**：缓存文件格式版本，当前为"1.0"
2. **SourceRoot**：源目录根路径
3. **LastUpdatedUtc**：最后更新时间（UTC）
4. **Entries**：HashCacheEntry列表，以RelativePath为键的Dictionary索引

## **6.4 EventQueueEntry（事件队列条目）**

1. **FilePath**：必填，变更文件的完整路径
2. **ChangeType**：必填，变更类型，取值范围{Created, Changed, Renamed, Deleted}
3. **Timestamp**：必填，事件发生时间（UTC），精确到毫秒
4. **SourcePath**：必填，该文件所属的备份源路径

## **6.5 IncrementalTask（增量备份任务）**

1. **SourceFilePath**：必填，源文件完整路径
2. **TargetFilePath**：必填，目标文件完整路径
3. **RelativePath**：必填，文件相对路径
4. **FileSize**：必填，文件大小（字节），用于优先级排序
5. **Decision**：必填，备份决策，取值范围{New, Updated}

---

# **7. 验收标准**

## **7.1 第一阶段验收标准（必做，收益最高）**

| 编号 | 验收项 | EARS格式验收条件 | 优先级 |
|------|--------|-------------------|--------|
| AC-1.1 | FileSystemWatcher事件驱动 | When 源目录文件发生变更事件, the BackupEngine shall 将事件推入事件队列而非直接执行备份 | P0 |
| AC-1.2 | 事件防抖合并 | When 同一文件在防抖窗口内产生多条变更事件, the BackupEngine shall 合并为一条增量任务 | P0 |
| AC-1.3 | 双保险机制启用 | While 增量备份模式运行, the BackupEngine shall 同时运行实时监听和定时全量校验 | P0 |
| AC-1.4 | 定时全量校验补偿 | If FileSystemWatcher丢失事件, the BackupEngine shall 通过定时全量校验发现并备份遗漏文件 | P0 |
| AC-1.5 | 流式枚举 | When 扫描源目录, the BackupEngine shall 使用EnumerateFiles流式枚举而非GetFiles全量加载 | P0 |
| AC-1.6 | 并行目录扫描 | When 源目录包含多个子目录, the BackupEngine shall 并行扫描子目录 | P1 |
| AC-1.7 | Manifest哈希表查找 | When 查找Manifest中的文件记录, the BackupEngine shall 使用Dictionary O(1)查找而非线性遍历 | P0 |

## **7.2 第二阶段验收标准（性能提升）**

| 编号 | 验收项 | EARS格式验收条件 | 优先级 |
|------|--------|-------------------|--------|
| AC-2.1 | Channel并发复制 | When 增量备份任务生成, the BackupEngine shall 推入Channel由Worker Pool并发执行 | P0 |
| AC-2.2 | Worker Pool并发度 | The Worker Pool shall 创建Environment.ProcessorCount个工作线程（最小2，最大16） | P1 |
| AC-2.3 | Hash缓存命中跳过 | When 文件Size和LastWriteUtc与Hash缓存一致, the BackupEngine shall 跳过Hash计算使用缓存值 | P0 |
| AC-2.4 | Hash缓存持久化 | When 备份完成, the BackupEngine shall 将Hash缓存持久化到.hashcache.json | P1 |
| AC-2.5 | 大文件异步复制 | When 复制≥64MB文件, the BackupEngine shall 使用CopyToAsync不阻塞调用线程 | P1 |
| AC-2.6 | SequentialScan优化 | When 打开源文件流, the BackupEngine shall 使用FileOptions.SequentialScan标志 | P2 |
| AC-2.7 | 4MB分块复制 | When 执行异步复制, the BackupEngine shall 使用4MB缓冲区大小 | P2 |

## **7.3 第三阶段验收标准（v3.0预留接口）**

| 编号 | 验收项 | EARS格式验收条件 | 优先级 |
|------|--------|-------------------|--------|
| AC-3.1 | IChangeDetector接口 | Where USN Journal功能被纳入v3.0, the BackupEngine shall 提供IChangeDetector接口供替换变更检测实现 | P2 |
| AC-3.2 | IFileTransferStrategy接口 | Where 分块传输功能被纳入v3.0, the BackupEngine shall 提供IFileTransferStrategy接口供扩展传输策略 | P2 |
| AC-3.3 | IFileSelectionStrategy接口 | Where 冷热路径功能被纳入v3.0, the BackupEngine shall 提供IFileSelectionStrategy接口供扩展文件选择策略 | P3 |

## **7.4 非功能验收标准**

| 编号 | 验收项 | EARS格式验收条件 | 优先级 |
|------|--------|-------------------|--------|
| AC-NF.1 | 小文件性能提升 | The v2.3增量备份 shall 对10,000个10KB小文件的备份耗时比v2.2.4降低至少60% | P0 |
| AC-NF.2 | Manifest查找性能 | The Manifest单次查找 shall 耗时不超过0.01ms | P0 |
| AC-NF.3 | Hash缓存命中率 | The Hash缓存对未变更文件的跳过率 shall 不低于90% | P1 |
| AC-NF.4 | 流式枚举内存 | The 流式枚举扫描1,000,000文件 shall 内存增量不超过100MB | P1 |
| AC-NF.5 | 事件启动延迟 | The 文件变更事件到备份任务启动的延迟 shall 不超过3秒 | P0 |
| AC-NF.6 | 向后兼容 | The v2.3 BackupEngine shall 能正常加载v2.2.4格式的Manifest | P0 |
| AC-NF.7 | 并发度可控 | The Worker Pool并发线程数 shall 始终不超过配置的MaxConcurrency | P0 |

---

# **8. 实施优先级与阶段划分**

| 阶段 | 优化项 | 预期收益 | 风险等级 |
|------|--------|-----------|----------|
| **第一阶段（必做）** | FileSystemWatcher事件驱动 + 防抖队列 + 双保险 | 消除定时轮询开销，变更秒级响应 | 中（事件丢事件需双保险补偿） |
| **第一阶段（必做）** | 流式枚举 + 并行扫描 | 大目录内存占用降低90%+，扫描速度提升 | 低 |
| **第一阶段（必做）** | Manifest Dictionary索引 | 查找从O(N)降至O(1)，大Manifest性能质变 | 低 |
| **第二阶段** | Channel + Worker Pool并发复制 | 小文件吞吐量提升3~8倍 | 中（需处理并发安全） |
| **第二阶段** | Hash缓存 | 跳过90%+未变更文件的Hash计算 | 低 |
| **第二阶段** | 异步大文件复制 + SequentialScan | 大文件不阻塞Worker，IO吞吐提升 | 低 |
| **第三阶段（v3.0）** | USN Journal | 几十万文件秒级增量判断 | 高（仅限Windows NTFS） |

---

# **9. 关键避坑提醒**

1. **FileSystemWatcher会丢事件**：必须实时监听+定时全量校验双保险，不可仅依赖实时监听
2. **Hash是CPU黑洞**：先元数据判断→再Hash缓存→最后才计算Hash，Auto模式方向正确
3. **小文件比大文件更慢**：并发是真正优化，单线程下1000个1KB文件比1个1MB文件慢得多
4. **不要一次全重构**：分阶段推进，每阶段独立可验证
5. **禁止在事件回调中直接备份**：事件→Queue→合并→延迟执行，绝不直接在FileSystemWatcher事件中执行IO操作
