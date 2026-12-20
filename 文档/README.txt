AI 记账本系统

一、项目说明
本项目是一个基于 .NET Windows Forms 和 C# 开发的AI记账本，可以在 Windows 10 / Windows 11 中作为独立桌面应用运行。系统使用 SQLite 本地数据库保存收支、预算和分类数据，支持收支记录管理、预算提醒、统计图表、任意时间段对比、周/月财务报告，以及 DeepSeek 在线助手和本地 Finance Agent 兜底咨询。

当前系统已经将 AI 咨询从“财务报告”页面中拆分为独立窗口。财务报告页面只负责查看月报、周报和刷新报告；用户点击“AI助手”后，可以在单独窗口中进行左右气泡式对话，这样报告和聊天不会互相压缩。

当前系统已经新增注册与登录模块。程序启动后会先显示“AI 记账本 - 账号登录”窗口；首次使用时需要注册本地账号，之后通过用户名和密码登录。密码不会明文保存，系统会使用随机盐和 PBKDF2-SHA256 哈希后写入 SQLite 的 Users 表。

二、技术要求对应
1. Windows 应用程序：项目类型为 WinForms 桌面程序，输出类型为 WinExe。
2. .NET 与 C#：项目目标框架为 net10.0-windows，全部业务代码使用 C# 编写。
3. 数据库：使用 System.Data.SQLite.Core 操作 SQLite，本地自动创建 finance.db。
4. 代码质量：核心代码包含 Program.cs、LoginForm.cs、MainForm.cs、AIAssistantForm.cs、FinanceDatabase.cs、FinanceAgent.cs、DeepSeekFinanceAssistant.cs、AIAnalyzer.cs、Models.cs。当前 C# 源码约 5200 行，其中注释约 1300 行，注释比例约 25.7%，满足“代码不少于 500 行、注释不少于 1/5”的课程要求。


三、主要功能
1. 用户注册与登录
   - 程序启动后先进入账号登录窗口，登录成功后才能打开主系统。
   - 首次使用时可以在注册页创建本地账号。
   - 用户名唯一，密码至少 6 个字符。
   - 密码采用随机盐和 PBKDF2-SHA256 哈希保存，不在数据库中保存明文密码。
   - 登录成功后主窗口标题会显示当前用户。

2. 收支记录管理
   - 支持新增、修改、删除、查询收支记录。
   - 每条记录包含金额、类型、日期、分类和备注。
   - 支持按开始日期、结束日期、收入/支出类型和具体分类筛选。
   - 支持根据备注进行自动分类，例如餐饮、交通、娱乐、购物、住房、医疗、学习、日用等。

3. 预算管理
   - 支持新增、修改、删除分类预算。
   - 支持查看预算金额、本月已用金额、剩余金额、使用率和状态。
   - 新增或修改支出后，如果对应分类超过预算，系统会弹出超预算提醒。

4. 统计分析
   - 支持月度统计和季度统计切换。
   - 图表展示周期收入、支出和结余。
   - 支持任意两个时间段 A / B 对比，不局限于固定月份，可对比收入、支出和结余变化。

5. 财务报告
   - 支持生成月度财务总结报告。
   - 支持生成周总结财政报告，按周一到周日统计。
   - 报告包含收支概况、储蓄率、分类支出结构、预算状态和 Finance Agent 建议。
   - 报告页提供“AI助手”按钮，点击后打开独立 AI 咨询窗口。

6. DeepSeek / Finance Agent 财务咨询
   - 独立窗口支持选择“本地 Agent”或“DeepSeek”模式。
   - 选择 DeepSeek 时弹出 API Key 输入窗口，Key 只保存在本次运行的内存中，不写入代码、数据库、配置文件或文档。
   - DeepSeek 会基于账本摘要、预算状态、分类 Top5 和最近流水生成更自然的财务建议。
   - 未输入 Key、取消输入、网络异常、余额不足或接口失败时，系统自动使用本地 Finance Agent 兜底回答。
   - FinanceAgent.cs 负责本地 Agent 的意图识别、工具调度和回答生成。
   - Agent 能识别周报、月报、趋势对比、预算检查、行动建议、分类查询和追问展开。
   - 聊天界面采用左右气泡式显示，用户消息在右侧，AI 回复在左侧。
   - 独立咨询窗口每次发送问题时都会读取最新账本和预算数据。

四、数据库设计
1. Records 收支表
   - Id：主键。
   - Amount：金额。
   - Type：收入或支出。
   - Category：分类名称。
   - Date：交易日期。
   - Note：备注。
   - IsIncome：是否收入。

2. Budgets 预算表
   - Id：主键。
   - Category：预算分类。
   - BudgetLimit：预算限额。
   - IsIncome：是否收入预算，目前界面主要使用支出预算。

3. Categories 分类表
   - Id：主键。
   - Name：分类名称。
   - IsIncome：是否收入分类。

4. Users 用户表
   - Id：主键。
   - UserName：用户名，唯一。
   - PasswordHash：密码哈希值。
   - PasswordSalt：密码随机盐。
   - CreatedAt：账号创建时间。
   - LastLoginAt：最近登录时间。

五、项目结构
- FinanceManager.sln：Visual Studio 解决方案文件。
- FinanceManager.csproj：项目配置，目标框架、WinForms 和 SQLite 依赖在此声明。
- Program.cs：程序入口，负责初始化数据库、打开 LoginForm，并在登录成功后进入主系统。
- LoginForm.cs：注册与登录窗体，负责账号注册、密码校验和登录状态返回。
- MainForm.cs：主窗体、界面布局、事件绑定、收支记录、预算管理、统计图表、财务报告和打开 AI 助手窗口。
- AIAssistantForm.cs：独立 AI 财务助手窗口，负责模式切换、Key 输入、左右气泡聊天、快捷问题和咨询交互。
- FinanceDatabase.cs：数据库初始化、默认数据、CRUD、分类、预算和用户账号读写。
- FinanceAgent.cs：本地财务 Agent，负责理解问题、选择本地分析工具并组织回答。
- DeepSeekFinanceAssistant.cs：DeepSeek 在线助手，负责整理账本摘要、调用接口和解析回答。
- AIAnalyzer.cs：财务分析工具类，负责自动分类、周/月周期报告、统计聚合和预算状态。
- Models.cs：收支记录、预算、分类和统计模型。
- InstallGuide.txt：安装、编译、运行和常见问题说明。
- UserGuide.txt：软件使用说明。
- hxdm.txt：系统部分核心代码摘录和功能说明。
- SystemDesignDocument.txt：系统设计与实现文档源文件。

六、运行说明
推荐使用 Visual Studio 2022 打开 FinanceManager.sln 运行，也可以使用命令行执行：

dotnet restore
dotnet build FinanceManager.csproj
dotnet run --project FinanceManager.csproj

程序启动后请先注册或登录账号。登录成功后才会进入“AI 记账本 - 个人财务管理系统”主窗口。

如果 Windows 应用程序控制策略拦截普通 Debug DLL，可按 InstallGuide.txt 中的“单文件发布运行方式”发布到 run-single 文件夹后运行 FinanceManager.exe。

七、DeepSeek 使用说明
DeepSeek 模式需要用户在界面弹窗中输入自己的 API Key。项目不会内置任何 Key，也不会保存 Key；别人运行程序时必须输入自己的 Key。没有 Key 时可以继续使用本地 Agent。

如果 DeepSeek 返回 402，通常表示账号余额不足、额度不可用或计费状态未开启，不是程序代码错误。处理方式是登录 DeepSeek 平台检查余额、额度和 API 计费状态。

八、当前验证情况
项目已完成构建和运行验证：dotnet build 结果为 0 个警告、0 个错误；运行后可以正常打开注册登录窗口，注册或登录成功后进入主系统，并能自动生成 finance.db、finance.db-wal、finance.db-shm 数据库文件。
