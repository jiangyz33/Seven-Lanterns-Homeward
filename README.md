# 七灯归途 · Seven Lanterns Homeward

> 一座没有河的渡口。火塘上的铜钟响过后，脚下又响了一声。

在余灯驿选一把兵器，沿七座失去灯火的河岸追赶最后一艘归船。水位升起会露出新的渡口，后来找到的兵器也能打开早先错过的密室。可以独自解谜，约上朋友守灯，或留在云栖泽等一场月出。

**VRChat Worlds**　·　Windows 桌面 / PC VR　·　1–4 人闯关　·　八种语言  
[从源码试玩](#从源码试玩)　·　[操作手册](Docs/游玩手册.md)　·　[组队与漫游](Docs/云栖泽与组队实测.md)　·　[七位首领](Docs/守护者重塑.md)　·　[构建与验证](Docs/开发与验证.md)

[![云栖泽夜景，渡口的天灯升至月前](Docs/Preview/LakeLights.jpg)](Docs/Preview/LakeTour.mp4)

[看湖上行 · 36 秒](Docs/Preview/LakeTour.mp4)　·　[看七关战斗 · 61 秒](Docs/Preview/Guardians.mp4)　·　[看六岸精英 · 38 秒](Docs/Preview/Coast.mp4)

*Seven Lanterns Homeward is a VRChat adventure for Windows desktop and PC VR. Explore a lakeside hub, solve seven interconnected areas and challenge their guardians solo or in a party of up to four. Choose your language at spawn. The Unity scene ships without a published world ID.*

## 第一次到余灯驿

| 想先试什么 | 从哪里开始 |
| --- | --- |
| 探索与解谜 | 敲火塘前的铜钟，穿过青色灯门，去苔铃林庭找第一盏界灯。留意靠近才显现的悬浮符号。卡住时找纸鸟。 |
| 刀剑和弹反 | 打开右前方的入门书，再去「听铃」台。等横扫杆快碰到自己时格挡，看到星芒就反击。[五步练习](Docs/职业与召唤.md#先用五步学会攻防) |
| 漫游与摄影 | 从青环去云栖泽，沿桥找五处赏景点。可以换天色、放天灯、听《五景曲》，也能在四处猎场邀战。[湖畔游记](Docs/云栖泽游记.html) |
| 连续战斗 | 到左侧灯船开启夜航，三波一靠岸，挑选下一程的祝福。想一次迎战一百只异兽，选「百面潮」。[巡岸与夜航](Docs/夜航与巡岸.md) |

| 云栖泽 · 日出 | 夜航 · 千灯台 |
| --- | --- |
| [![湖上晨光与塔影](Docs/Preview/LakeDawn.jpg)](Docs/云栖泽与组队实测.md) | [![甲板上的噬灯螭与地面预警](Docs/Preview/Crown3.jpg)](Docs/夜航与巡岸.md) |

### 找队友，或者独自出发

水榭有 **6 张桌，每桌 1–4 人**。队长选关卡与难度，队员点准备，队长点「本局出发」。单人开桌也能走完全程。其他人可以继续候场、练武和逛湖。

**每个实例同时运行一趟主线或夜航。** 六桌共 24 个席位，实际进房人数由发布者在 SDK 设置。若想多队同时闯关，各队先存船票，再用 VRChat 创建 Invite 实例，15 分钟内进新房点「会合」。语音沿用 VRChat 自带功能。

入房后可以选简体中文、English、日本語、한국어、Русский、Español、Français 或 Deutsch，之后在行囊里切换。[八语组队图解](Docs/一起上船.html) 及其他 HTML 图册请下载仓库后在本地浏览器打开。

### 桌面与 VR 操作

| 动作 | 桌面 | VR |
| --- | --- | --- |
| 召唤与换手 | T 召回或收起，长按 F 选武器 | 按住握把键召唤，另一手握住后松开原手。副盾可单独取用 |
| 攻击与蓄力 | 左键或 J，长按后松开 | 挥剑或扣主手扳机，远程武器用前端瞄准 |
| 闪避 | 空格或 Q | 按一次 VRChat 跳跃键 |
| 格挡与弹反 | 右键或 L | 面朝来袭方向，按住副手扳机格挡，快命中时按下可弹反 |
| 行囊与组队 | B 或 M | 上推视角摇杆约半秒，或点腕带 |
| 求提示 | P | 指向纸鸟并点击 |

职业随武器切换。七种职业共有 28 件正式兵器，通关后从本层武库选一把。五档难度会影响首领招式和奖励。等级上限 20，个人收藏、饰章、护具和进度分开保存。

[职业与召唤](Docs/职业与召唤.md)　·　[武库与难度](Docs/武库与难度.md)　·　[等级与护具](Docs/等级与护具.md)　·　[满级七职业对照](Docs/满级实测.md)

## 近看守护者

[![缠根鹿王转身对照，左边为旧版，右边为新版](Docs/Preview/BellTurn.gif)](Docs/守护者重塑.md)

重塑了 **38 种造型**。鹿王的角枝下挂着六枚会摆动的铜铃，舞者的折扇有分层扇骨，守灯人的斗笠下能看见竹筋与面罩。七位首领各约 2.35 万至 3.36 万个三角面。冲锋和分身贴近眼前时，本地外观会收起，地面预警和战斗判定保留。

[七位首领新旧对比](Docs/Preview/Seven.jpg)　·　[全员展台](Docs/Preview/GuardianGallery.png)　·　[生成可旋转的三维工坊](Docs/工坊使用.md)　·　[近战遮挡与性能记录](Docs/守护者重塑.md)

<details>
<summary>查看关卡攻略和隐藏地点，含谜底</summary>

[第一关试玩路线](Docs/试玩路线.md)　·　[第二至七关与隐藏地点](Docs/六岸航路.md)　·　[六枚船印](Docs/六枚船印.md)　·　[守护者招式图鉴](Docs/守护者图鉴.md)

![七关、雷塔小队与夜航甲板](Docs/Preview/Chapters.jpg)

</details>

## 从源码试玩

1. 用 Git 克隆仓库。用 VRChat Creator Companion 恢复 [VPM 清单](Packages/vpm-manifest.json)中的 Base 和 Worlds **3.10.7**，也可在仓库根目录用 PowerShell 运行下方恢复命令。SDK 包含 UdonSharp 和 ClientSim。
2. 用 **Unity 2022.3.22f1** 打开工程，选择 Windows / Standalone。等导入和脚本编译结束后，双击 [Homeward.unity](Assets/Dawn/World/Homeward.unity)。主场景已生成，正常试玩无需重建。
3. 按 **Play** 进入 ClientSim。在 VRChat 客户端本地试用时，打开 **VRChat SDK → Show Control Panel → Builder**，选择 **Build & Test**。

```powershell
git clone --branch development/seven-lanterns https://github.com/jiangyz33/Seven-Lanterns-Homeward.git
Set-Location Seven-Lanterns-Homeward
.\Tools\bootstrap.ps1 -Action Restore
```

**公开场景未绑定任何世界。** 仓库不含 SDK 安装包、个人存档、账号配置、Unity 缓存或可上传的世界包。开发验证使用 ClientSim 和本地 Windows 构建，实际头显表现及多人网络体验需要在 VRChat 中复测。

[开发与验证](Docs/开发与验证.md)　·　[历史测试](Docs/验证记录.md)　·　[美术实测](Docs/美术实测.md)　·　[素材来源与授权](Docs/美术资源与授权.md)　·　[重制前版本](https://github.com/jiangyz33/Seven-Lanterns-Homeward/tree/ca64373281e35a38c1b7a18006bd052949926937)
