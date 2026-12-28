# 方糖工坊

适用于 Windows x64 的《地渊珠宝匠》方糖系列模组与存档管理器。当前索引针对 Steam 1.0.8。

[下载 v0.1.3 公开测试版](https://github.com/ashdsd/Fangtang-Mod-Manager/releases/download/v0.1.3/FangtangWorkshop.exe) · [模组与更新索引](https://github.com/ashdsd/Fangtang-Mods)

## 使用

1. 将 EXE 放在可写目录并双击打开。无需登录或额外安装 .NET。测试版没有 Windows 代码签名。
2. 工坊会检查自身更新，检测 Steam 游戏目录、UE4SS 和 BaseMod，并同步模组列表。目录错误时在设置里选择包含 GCMC.exe 的文件夹。
3. 模组管理页的「查看简介」可展开功能介绍、使用步骤和注意事项。启动或点击「检查更新」时从 GitHub 获取签名索引，断网时使用本地缓存或内置版本。
4. 退出游戏，等 Steam 云同步完成。先在存档页创建备份，再到模组页安装、更新、停用或卸载。离线时可以导入与当前索引哈希一致的 ZIP。
5. 除猫叫替换，其他模组需自行安装并启用 UE4SS 和 BaseMod。可在官方 QQ 群下载「行光的 BaseMod 一键安装包」，一次安装两项前置。随附的便利模组可按需勾选。前置程序不随工坊分发。数字化存储复用校验通过的现有资源。首次安装由工坊内置的解压器读取本机游戏文件并生成补丁，无需安装 Oodle 或 Python。

停用或卸载含存档数据的模组可能影响进度。先取空数字仓、处理设备与在制品，保留安装前备份。手动安装的模组通过目录、清单和资源识别，接管时备份已知文件。请先单独保存自行修改的脚本。

## 存档

无需安装游戏、BaseMod 或联网。整套备份 %LOCALAPPDATA%\GCMC\Saved\SaveGames，包括各角色、自动存档、每日存档与模组配套文件。恢复会替换整套存档，恢复之前自动备份。仅导入自己可信的工坊 ZIP。同一台电脑上的备份不能代替异地备份。工坊不操作 Steam 云端文件，发生云冲突时需自行核对时间。

工坊数据在 %LOCALAPPDATA%\FangtangWorkshop。Backups 为存档，Rollback 为修改前的文件，Installed 存放安装记录及停用内容。备份不会自动过期，请留意剩余空间。工坊只向 GitHub 请求公开索引和发布文件，不上传存档。

## 构建和验证

Windows，.NET 8 或更新 SDK，PowerShell 7、Rust 和 MinGW-w64，见 [解压器构建说明](decoder/README.md)。按说明设置 RUSTFLAGS 后运行 `dotnet publish -c Release -r win-x64 --self-contained true`。内置 catalog.json 用于离线启动。下载前验证 ECDSA P-256 签名，安装前校验 SHA-256。自更新需用户点击确认，旧程序保留为 .bak。

维护者可通过 `./Sign.ps1 ./manager.json` 签名。私钥由本机 Windows DPAPI 保护，不在仓库内。自行分发时必须更换公钥、更新源及签名，更新 Known.cs 的手动安装识别表。JSON 文件须保留原始字节。

`--check 游戏目录 日志文件` 是维护者的集成测试入口，需要本机已安装匹配版数字仓作为比对基准。测试在独立临时目录模拟安装、修复、停用、恢复、卸载及存档读写。关闭游戏后运行。测试未覆盖所有游戏内交互。

工坊主程序采用 MIT 许可。内置的独立解压器 ftkraken 采用 GPL-3.0-or-later，见 [第三方声明](decoder/NOTICES.txt) 和发布页的解压器源码包。模组和第三方程序各自适用其原有许可。

