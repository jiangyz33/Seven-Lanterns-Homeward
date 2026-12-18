# 七灯归途 · Seven Lanterns Homeward

面向 **VRChat PC VR 与桌面端**的 1—4 人合作动作冒险世界。设计原稿保存在 [Docs/original-design.md](Docs/original-design.md)。七关位于同一个 World ID 内，围绕战斗、锻造、新武器机关、Boss 与界灯修复推进。

**当前交付是由 Unity 2022.3.22f1 实际生成并通过场景结构校验的七关灰盒原型。** 已完成 ClientSim 初始化、真实座椅进站／离站、个人 PlayerData 恢复、真实入队、章节状态保存和再次进入 Play Mode 后的存档恢复验证，以及 SDK 本地 Build-only。`WorldAuthority` 序列化失败的根因已从 SDK／UdonSharp 源码确认：手动同步的 `SLHGame` 与 `NoVariableSync` 的 `SLHCombat` 共用 GameObject，构建预处理会把两者都改为 Continuous。生成器源码已将 `SLHCombat` 移到独立 `WorldCombat` 对象；该修正已在干净隔离副本生成、验证，并同步到主工程的生成场景和运行时编译程序。随后本地 SDK Build & Test 的单客户端验证运行约 3 分 50 秒，没有 `WorldAuthority` 序列化失败。主工程默认场景的既有未保存编辑在本轮未保存、丢弃或替换。多人客户端、Photon、最终 VR 输入、美术、动画、音效、游玩时长和平衡仍待实际测试与制作。

## 环境

| 项目 | 固定版本／要求 |
|---|---|
| Unity | **2022.3.22f1**，revision `887be4894c44`，官方国际版 |
| VRChat Base / Worlds SDK | **3.10.7**，由官方 VPM 源恢复 |
| UdonSharp | 使用 Worlds SDK 随附版本 |
| 渲染管线 | Built-in Render Pipeline |
| 发布目标 | Windows PC VR 与桌面，暂未实现 Quest／Android 验收 |
| 无 Unity 流程测试 | .NET SDK 7.0 或兼容的已安装 SDK |

不要为了使用 Unity 6 的 Pipeline 功能升级本工程。也不要使用 `2022.3.62f2c1` 代替 VRC 所要求的版本。

Unity Hub 已安装在 `D:\Unity Hub`。固定版本 Unity `2022.3.22f1`（revision `887be4894c44`）位于 `D:\Unity 2022.3.22f1\Editor\Unity.exe`，已由使用者完成授权并实际打开本工程。项目 Active Input Handling 使用 **Both**，让 ClientSim 输入系统和游戏现有 `UnityEngine.Input` 桌面按键同时可用。脚本不会代替使用者接受条款、选择付费方案或登录账户。

## 首次打开

1. 在 Unity Hub 安装并激活 **2022.3.22f1**，以项目根目录添加本工程。
2. 在项目根目录运行依赖恢复命令。SDK 文件被忽略，不会提交到仓库；新检出需要恢复。
3. 等待 Unity 完成 Unity Package Manager 依赖解析和 C# 编译。
4. 执行菜单 **Seven Lanterns → Build Playable World**。生成器创建场景、原始低多边形模型、材质、交互和 UdonSharp 引用，并在保存前检查场景引用、代理程序、交互碰撞体、七关房间和主路线地面。
5. 生成场景保存在 `Assets/SevenLanterns/Scenes/Generated/SevenLanternsHomeward.unity`；首次创建 UdonSharp 程序资产时，生成器会等待 SDK 升级与同步编译完成，再创建代理并运行场景检查。打开该场景后进行 ClientSim／Play Mode 和 SDK Build & Test。

```powershell
# 检查编辑器和依赖，不安装／登录／发布
powershell.exe -NoProfile -File .\Tools\bootstrap.ps1 -Action Check

# 恢复并校验官方 Base + Worlds SDK；首次打开 Unity 后解析 Unity 依赖
powershell.exe -NoProfile -File .\Tools\bootstrap.ps1 -Action Restore

# 下载官方编辑器安装程序；不会接受安装条款
powershell.exe -NoProfile -File .\Tools\bootstrap.ps1 -Action DownloadEditor

# 打开交互式安装界面，由使用者确认条款与安装位置
powershell.exe -NoProfile -File .\Tools\bootstrap.ps1 -Action InstallEditor
```

如果 PowerShell 阻止运行本地脚本，请先检查脚本，再按组织／设备策略批准运行；不需要永久降低系统执行策略。脚本下载使用独立暂存目录，官方 SDK 通过官方 VPM 索引的 SHA-256 校验，编辑器安装程序验证 Unity 数字签名。

首次导入工程请先在打开的 Unity 中使用 **Seven Lanterns → Build Playable World**，生成器会等待新 UdonSharp 资产完成 SDK 升级。程序资产已升级并编译后，也可以关闭 Unity 编辑器再从命令行重新生成：

```powershell
powershell.exe -NoProfile -File .\Tools\bootstrap.ps1 `
  -Action Generate `
  -UnityEditor "D:\Unity 2022.3.22f1\Editor\Unity.exe" `
  -ExecuteMethod SevenLanternsWorldBuilder.BuildBatch
```

`-UnityEditor` 请改成自己的实际路径。生成器遇到未保存场景时会停止，避免覆盖未保存的编辑。重新生成会替换其拥有的 `Scenes/Generated` 场景和 `Art/Generated` 资源；自制场景与手工资源请放在其他目录。

## 原型内容

- 营地、七座章节传送灯、锻造／精炼／配装板、练习与说明区域。
- 七关各八个房间的场景生成源码，包括道路、普通与精英遭遇、锻造台、能力机关、安全圣所、Boss 场地、回访收藏与捷径。
- 旅者短剑、圆盾，以及芽纹剑、回风环、潮汐杖、炉心锤、照影弓、雷索枪、归火灯的技能和可切换模型。
- 三个快捷武器位、固定机关点的回响护符、专注恢复、治疗瓶、格挡、架势破绽、倒地救援与检查点重试。
- 七个 Boss 的机制分支：断根引导冲撞、风闸坠落、冻结抽水、冷却破甲、辨认镜影、避雷柱导电、终章三阶段回响与安全灯。
- 四人队伍与主机控制、按最低进度解锁章节、Boss 参战名单锁定、人数生命倍率、晚加入快照与控制权交接逻辑。
- `PlayerData` 个人进度；等待 `OnPlayerRestored` 后读取，加入令牌匹配权威快照后写入。无法识别的存档受到保护，不直接用默认数据覆盖。

这些是源码实现范围，不代表所有功能都已通过同等层级的实机验证。下方分别列出逻辑替身、Unity 场景结构、ClientSim 与尚未完成的 SDK／多人／正式客户端验证；某一层通过不能替代其他层。

## 游玩流程与操作

等待个人存档恢复 → 在营地加入冒险队 → 主机选择章节或恢复共同检查点 → 开始必经遭遇 → 击败精英 → 每人锻造本关武器 → 主机进入机关阶段 → 完成节点 → 圣所准备 → 主机开始 Boss → 击败后交互修复界灯 → 精炼或返回营地。

| 桌面按键 | 行为 |
|---|---|
| `J` | 普通攻击 |
| `K` | 武器技能 |
| `L` | 切换格挡，需面向攻击来源 |
| `H` | 使用治疗瓶 |
| `1` / `2` / `3` | 选择快捷武器位 |
| `Q` / `E` | 切换前／后快捷位 |
| `R` | 救援附近倒地队员；松开取消 |
| `F` | 召回武器 |

VR 玩家使用拾取与使用键、有效挥击，以及场景中的辅助按钮。原型包含按键辅助，不要求现实跳跃或强制转动视角。当前 HUD 和输入舒适性需要实际 VR 测试。

主线材料采用固定保底：八只必经敌人各 2 材料，精英 3 精粹；首次锻造花费 12 材料与 3 精粹；Boss 首次结算奖励 8 材料；精炼花费 8 材料。个人收据用于防止失败重试和补发重复领取。Boss 名单成员掉线时会在本实例同步快照中保留离线前记录；界灯只给结算时仍在线的本轮成员发首通奖励，以避免房主替远端写入 `PlayerData`。掉线成员重返后可依据本机已保存的检查点继续本章。

## 工程结构

```text
Assets/SevenLanterns/
  Runtime/                 UdonSharp 游戏与联机逻辑
  Editor/                  场景、几何、角色、界面生成与引用／路线验证源码
  Art/Fonts/               Noto 中文字体与 OFL 许可
  Art/Generated/           Unity 执行生成器后创建
  Scenes/Generated/        Unity 执行生成器后创建
Docs/original-design.md    原始企划
Packages/manifest.json     固定 Unity 依赖
Packages/vpm-manifest.json 固定 VRChat 依赖
ProjectSettings/           Unity 版本和工程设置
Tools/bootstrap.ps1        环境检查、依赖恢复、编辑器下载与场景生成
Tools/Verification/        链接真实运行时源码的独立逻辑验证
.bootstrap/                本地下载、校验结果与日志，不入库
```

`SLHGame` 持有手动同步的权威状态；`SLHCombat` 在独立的 `WorldCombat` 对象上结算战斗，并通过 `game` 引用检查权威对象的所有权；`SLHPlayer` 管理本地输入、HUD 与存档；`SLHWeapon` 管理本地武器；`SLHEnemyView` 根据快照显示敌人；`SLHInteraction` 将按钮、触发器和固定传送点连接到游戏。

存档键为 `slh.v1.record`，记录版本、章节、武器、精炼、特性、收藏、材料、检查点和奖励收据。保存范围限定在同一个 VRChat World ID；复制并发布为另一个世界不会自动共享存档。不要在更新版本时随意更改存档键或记录格式。

## 验证

无 Unity 的回归测试链接 `Assets/SevenLanterns/Runtime` 中的真实源码，通过明确受限的 Unity／VRC 替身运行逻辑场景：

```powershell
dotnet run --project .\Tools\Verification\Verification.csproj --configuration Release
```

当前结果：6/6 个逻辑情景通过，共 2,188 个断言；运行时兼容审计 0 个阻塞项，9 个 Editor 脚本的 C# 语法检查也无错误。结果文件 `Tools/Verification/.artifacts/results.json` 已按当前 Runtime 源码重新生成并记录源文件哈希。覆盖存档恢复与损坏保护、RPC 身份与队伍上限、非队伍权威者区域视图／打乱顺序的章节状态板／锻台门阈值、Boss 掉线结算，以及七章单人通关、Boss 机制、奖励和精炼。Editor 语法检查不解析 Unity／VRChat SDK 类型，也不执行场景几何检查。

2026-12-18 的本机 Unity 2022.3.22f1 验证：Unity Runtime／Editor 程序集成功导入；六个游戏 UdonSharp 资产均指向对应源码、`ScriptVersion` 与 `CompiledVersion` 均为 2，SDK 编译日志报告 14 个脚本完成且无程序集错误；场景生成器验证通过并保存了 8 个区域、56 个房间和 317 个序列化代理。ClientSim 已初始化；场景结构校验确认四个营地座椅有有效 StationGraph 绑定，实际运行日志验证了座椅进站与离站。PlayerData 已完成 `OnPlayerRestored` 恢复、真实 `JoinParty` 入队、章节选择后的检查点保存，以及退出 Play Mode 后再次恢复同一非空记录。随后在保留有效备份的前提下将本地 ClientSim 记录替换为无效值，真实 Udon VM 读取到 `storageError=True`、`accepted=False`、`localSlot=-1` 且 `lastSaved` 为空，原文件未被默认值覆盖；验证后已恢复有效备份。期间修复了 Udon VM 中 `int.TryParse(..., out array[index])` 不回写数组元素的问题。SDK 本地 Build-only 已在 Layers 与 Collision Matrix 配置完成、UdonSharp 编译稳定后的最终场景上通过 `IVRCSdkWorldBuilderApi.Build()` 完成；导出文件为 `C:\Users\Administrator\AppData\LocalLow\VRChat\VRChat\Worlds\scene-standalonewindows64-sevenlanternshomeward-195250e1-a267-4e6e-b7dc-cad3c3ac0de6.vrcw`，大小 12,178,331 bytes，SHA-256 为 `0F48E58A2152B1E578315E64C1CC8D468D0F74CC65F2FF1C7BD1819B98FAF338`。随后执行 SDK Build & Test：通过专用 `IVRCSdkWorldBuilderApi.BuildAndTest()` 入口导出并启动本地 VRChat 客户端，没有调用上传 API。客户端加载本轮新包 `scene-standalonewindows64-sevenlanternshomeward-d80815fd-aaa6-423e-aaee-88495d9519da.vrcw`（12,178,409 bytes，SHA-256 `EA6BEDE7CED364EA8A4D250F186298A572953E8566C519B36731B7D53883A842`），日志记录世界加载耗时 2,714.7 ms。Unity 的 `Build Finished, Result: Failure` 标记出现在 AssetBundle 导出调用栈中；SDK 的 `BuildAndTest()` 正常返回，新 bundle 被客户端载入，因此该标记不代表本次 SDK 导出／启动失败。客户端运行时验收仍未通过：`output_log_2026-12-18_08-40-10.txt` 记录 4,325 次 `Serialization failed for WorldAuthority`，从 `OnPlayerJoined` 后开始；测试客户端已关闭并保留本机日志供排查。未上传或发布。Photon 多人、晚加入／掉线／控制权交接和完整正式 VRChat 游戏流程仍未完成。

2026-12-18 09:28 的追加 SDK Build & Test：前两次请求在 UdonSharp 检查时因 Unity 正在编译 `SLHGame.cs` 而中止；等待编译完成后，第三次专用 `BuildAndTest()` 成功导出并启动本地客户端。包 `scene-standalonewindows64-sevenlanternshomeward-8a97249f-ae19-436c-8280-e8c8e80c0255.vrcw` 为 12,179,655 bytes，SHA-256 `2FEB5378FB7D74E0CB2B53B4172AF3953F0015C07F3B9ABF4215A5B477C4F7F0`；世界加载耗时 2,604.6 ms。日志 `output_log_2026-12-18_09-28-44.txt` 记录 1,162 次 `Serialization failed for WorldAuthority`，从玩家加入时立即开始；约 83 秒后测试客户端已正常关闭。限频 `OnPostSerialization` 诊断 17 次均为 `success=False bytes=0`；该值不能说明实际序列化载荷大小。尚未拆分同步字段。未上传或发布。

2026-12-18 15:09 的序列化根因修复复测：SDK `UdonBehaviour.SyncMethod` setter 会把同步模式传播到同一 GameObject 上其他非 `None` 的 UdonBehaviour；UdonSharp 构建更新会把 `NoVariableSync` backing 调整为 Continuous，因此原先共置的 `SLHGame` 从 Manual 被改为 Continuous。生成器源码已将 `SLHCombat` 移到独立 `WorldCombat` 对象。干净隔离副本使用当前 Runtime／Editor 源码完成 UdonSharp 编译（14 个脚本）和场景生成／校验（8 个区域、56 个房间、317 个序列化代理）；UdonSharp 编译后检查确认 `SLHGame` backing 仍为 Manual、战斗对象分离且双向引用有效。SDK `BuildAndTest()` 随后完成构建并启动本地测试客户端；构建后的场景仍保留 `SLHGame` 的 Manual 模式，`output_log_2026-12-18_15-09-07.txt` 记录本地世界已加载，约 3 分 50 秒运行中 `Serialization failed for WorldAuthority` 为 0 次，之后正常关闭客户端。构建日志中的 `Build Finished, Result: Failure` 出现在 AssetBundle 导出调用栈中；`BuildAndTest()` 正常返回且测试客户端确实加载了本地包。未调用上传 API。此结果只验证单客户端本地场景，不代表多人、Photon 或最终 VR 输入通过。随后已在没有活动 Unity 编辑器时，将经过验证的生成场景和六个运行时 SerializedUdonPrograms 同步到主工程，并保留同步前文件备份；默认场景的未保存编辑未被保存、丢弃或替换。主工程的 `SLHGame.asset` 已由脚本刷新更新为 `ScriptVersion=2`、`CompiledVersion=2`，不再包含 `nextSerializationDiagnostic`。

2026-12-18 22:55 的 ClientSim 第一章单人通关演示（已录成带中文字幕的视频，文件只保存在本机 `D:\SevenLanternsDemo\SevenLanternsDemo-Chapter1.mp4`，不入库）：临时驱动脚本只负责走位、字幕和录制；入队、选章、开始遭遇、锻造、机关、圣所、修灯、返回营地全部通过场景按钮的 `UdonBehaviour.Interact()`，攻击、技能与换槽通过与桌面按键完全相同的 `SLHGame.LocalAction` 入口（UdonSharp 导出为 `__0_LocalAction` 事件）触发，没有直接调用任何网络入口，也没有从脚本写入同步字段。真实 Udon VM 日志：营地座椅进站 / 离站成立；必经遭遇 36.3 秒、46 次攻击；精英 10.9 秒；Boss 缠根鹿王 38.5 秒、115 次攻击（两次引导冲撞撞根，全程未倒地）；界灯修复后 `clearMasks=1`，ClientSim 存档实际写入 `1|1|1|0|0|0|0|0|0|1|0|0|12|0|0|0|0|0|0|511|0|0|0|0|0|0`（界灯 1/7、芽纹剑、精英收据 511、材料 12）。演示后已把本机 ClientSim 存档还原为演示前的记录。这只是单人 ClientSim 结果，不代表多人、Photon 或 VR 输入通过。期间确认的两个使用提示：ClientSim 每次进入 Play Mode 都会先显示警告页，需要点击 Accept；HUD 与场景标牌使用旧版 `UI.Text`＋动态字体，在最大化的 Game 视图或同屏标签很多时会因字体图集反复重建而缺字，调低 Game 视图渲染比例可以缓解，后续应改用 TextMeshPro 或调整字号／图集。

也可以运行 `Tools/Verification/run.ps1`，结果写入其忽略的 `.artifacts` 目录。替身不模拟 Unity 物理、Udon VM、Photon 网络、SDK 打包、真实持久化服务或 VR 输入；这些测试通过也不等于世界可以发布。

发布前必须在合法激活的正确版本编辑器中完成：C# 导入 → UdonSharp 编译 → 场景生成与验证 → Play Mode／ClientSim → Windows SDK Build & Test → VRC 内单人及 2—4 人实测。联机实测应包含退出重进、晚加入、控制者离开、Boss 全队失败、立即锻造后离队和队员跌落。

## 资源与仓库

程序化灰盒几何与材质由本项目的生成器创建。中文字体为官方 Noto Sans CJK SC，随附 [OFL 许可](Assets/SevenLanterns/Art/Fonts/NotoSansCJKsc/OFL.txt)；不要删除其许可。VRChat SDK 从官方来源恢复，不作为项目原创资源重新分发。

仓库地址：<https://github.com/jiangyz33/Seven-Lanterns-Homeward>。当前开发在本地进行；提交、推送或发布 VRC 世界需另行明确授权。项目尚未选择整体开源许可证，字体许可不代表整个项目的许可。
