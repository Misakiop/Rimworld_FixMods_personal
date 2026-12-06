# VEF 配置专用精简版 v2

适用于本机 Waylith / RimWorld 1.7.5014 rev1195 与当前 612 个启用模组。已移除 Alpha Animals、Vanilla Weapons Expanded - Non-Lethal 的依赖来源，并重新求全部框架程序集的联合依赖闭包。

主 DLL 从 2,147 个类型降到 1,603 个类型（其中新增一个极小兼容入口），文件从 1,612,288 字节降到 1,255,424 字节，减少约 22.1%。全部 DLL 从 8 个降到 5 个，辅助库也裁掉了无引用类型。

保留的 DLL 为 VEF、KCSG、MVCF、PipeSystem、0ModSettingsFramework，均有当前内容、共享实现或兼容调用依据。浮空、再生、复活、文化模组的 Untameable 仍在使用，已保留。

移除 Outposts.dll、System.Buffers.dll、0PrepatcherAPI.dll。BetterArchitect 反射所需的一个 Outposts 方法目标已内嵌主 DLL；无 Outposts 功能初始化。Prepatcher 属性由本机游戏的明确运行时重定向供应，因此此构建限定用于本机 Waylith 1.7，不能直接移植至其他运行时。

进一步移除了未启用的动物基因业务与可选功能注册、无供给的动物 WorkGiver、无引用的动物 ThinkTree 和 Def/DefOf 字段。保留了旧存档读取需要的空 WorldComponent_AnimalGenes；健康倍率仍被共享身体缩放逻辑使用。

包 ID 和显示名保持原版，以兼容现有依赖与按名称查找。RimCrow 中以文件夹 VEF-ProfileLite-1.7 / 本地来源识别此版本，禁用 Workshop 原版，精简版保持原 VEF 加载位置：Harmony/本体/DLC 后、所有 VEF 消费者前。

裁剪采用完整类型依赖图，保留成员的签名和方法 IL 经独立比对。静态检查不能穷尽运行时拼接的类型名和动态生成定义；不要把“静态未引用已删除”理解为对所有潜在运行分支的绝对证明。实机测试结果见 ProfileLite-runtime-test.md。

增删或更新模组、更新游戏/VEF 后需要重新分析。原作者 README 和 LICENSE 保留；此包为个人本地试验构建。
