# CrossoutSteamCN — 《创世战车》Steam 国际服原生简体中文工具

一个开源、零第三方依赖、纯本地运行的《创世战车》（Crossout）Steam 国际服简体中文解锁与还原工具。

- **不修改任何游戏核心文件**（`Crossout.exe`、`gamedata.pk2`、`ui.pk2`、`strings.pk2` 全部保持原样）
- **启用游戏原生简体中文模式 + 内置思源黑体（Source Han Sans CN）**
- **零第三方二进制 / 零网络请求**：直接调用 Windows 自带 `archiveint.dll` 处理 `TGP2` v5 / Zstd 封包
- **可选词条合并**：若本机同时安装了国服客户端，可一键提取并合并国服最新的少量缺失词条与润色文本
- **支持一键还原**，且更新安全（不会用旧备份覆盖 Steam 新版 `datasources.txt`）

---

## 为什么 Steam 国际服默认没有中文？

经过对游戏客户端的分析确认：

1. Steam 国际服的 `data/strings.pk2` **本身已内置完整的简体中文词库**（`strings/chinese/string.txt`，约 99.7% 覆盖率）；
2. Steam 国际服的 `data/ui.pk2` **本身已内置大陆简中字体** `SourceHanSansCN-Regular/Bold.ttf` 与 `NotoSansCJK`；
3. `Crossout.exe` 也已支持将 Steam 的 `schinese` 映射为 `Chinese`；
4. 唯一阻碍加载中文的是 `data/gamedata.pk2` 中 `config.cfg` 的白名单：
   ```cfg
   set cl_supportedLanguages "english russian german french spanish korean japanese portuguese"
   ```

本工具的做法非常干净：
- 从**你本机的** `gamedata.pk2` 中提取 `config.cfg`，仅在 `cl_supportedLanguages` 中加入 `chinese`；
- （可选）若本机同时安装了国服客户端，则合并双方 `strings/chinese/string.txt` 补齐最新词条；
- 将上述覆盖文件打包为极小的 `data/cn_lang.pk2` + `data/cn_lang.index`，并通过引擎原生 `bin/win64/datasources.txt` 挂载（不改动原版大包）；
- 同步将 `language.blk` 设为 `language:t="Chinese"`，以及将 `%LOCALAPPDATA%\Targem\Crossout\user_config.xml` 中的 `cl_language` 设为 `chinese`；
- 打包后强制执行**逐字节回读校验**，校验通过才替换目标文件。

---

## 使用方法

### 1. 图形界面（推荐）
1. 完全退出《创世战车》。
2. 双击运行 `CrossoutSteamCN.exe`（从 [GitHub Releases](https://github.com/laoda-zhishengji/Crossout-Steam-CN/releases) 下载，或自行运行 `build.bat` 编译）。
3. 工具会自动检测 **Steam 国际服目录**（如未检测到可手动点击“浏览...”选择）。
4. 如本机同时安装了国服客户端，会默认勾选“同时合并本地国服最新词条”；即使没有国服，也可直接使用国际服自带的 99.7% 简体中文。
5. 点击 **“一键汉化”**，等待日志显示校验通过与完成提示。
6. 直接从 **Steam 启动游戏** 即可体验原生简体中文。

### 2. 命令行模式
```bat
CrossoutSteamCN.exe --status
CrossoutSteamCN.exe --apply
CrossoutSteamCN.exe --apply --merge-cn
CrossoutSteamCN.exe --apply --steam-dir "D:\SteamLibrary\steamapps\common\Crossout" --merge-cn --cn-dir "C:\Games\CrossOut"
CrossoutSteamCN.exe --restore
```

### 3. 一键还原原版
退出游戏后运行 `CrossoutSteamCN.exe`，点击 **“一键还原原版”**（或执行 `--restore`）。程序会：
- 从 `bin/win64/datasources.txt` 移除 `../../data/cn_lang.pk2` 行（保留其余所有内容）；
- 删除 `data/cn_lang.pk2` 与 `data/cn_lang.index`；
- 将 `language.blk` 恢复为 `language:t="English"`；
- 将 `user_config.xml` 的 `cl_language` 恢复为 `english`。

---

## 为什么安全透明（不含病毒 / 不包含游戏资源）

- **本仓库不包含任何游戏文件**（不含 `.pk2` / `.index` / 提取的 `string.txt`）。所有文件均在你的电脑上直接从正版客户端实时生成。
- **不联网、无隐藏进程、不注入 DLL、不修改 `.exe`**。
- 源码仅 5 个简洁的 C# 文件（`src/`），使用 Windows 自带 .NET Framework 4.x 编译器即可离线编译核验，无需下载任何 SDK 或第三方库。

### 系统要求
- Windows 10（1903 及以上）或 Windows 11（64 位），系统自带 `C:\Windows\System32\archiveint.dll`（含 `libzstd`）与 .NET Framework 4.x。

---

## 自行从源码编译

在项目根目录双击或运行：

```bat
build.bat
```

脚本会直接调用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 编译输出 `dist\CrossoutSteamCN.exe` 并打印其 SHA256，方便与 GitHub Releases 中的校验值比对。

仓库同时配置了 GitHub Actions（`.github/workflows/build-release.yml`），所有推送和版本标签（`v*`）都会在干净的 `windows-latest` 环境自动编译并生成 `SHA256SUMS.txt`。

---

## 常见问题

**Q：Steam 更新游戏后变回英文怎么办？**  
A：因为每次大更新可能重置 `datasources.txt` 或更新 `config.cfg`，退出游戏后重新运行本工具点击 **“一键汉化”**，工具会基于最新版 `config.cfg`（以及国服最新词条）重新生成覆盖包。

**Q：提示“权限不足”怎么办？**  
A：如果游戏安装在 `C:\Program Files (x86)\Steam\...` 等受保护目录，请右键 `CrossoutSteamCN.exe` 选择 **“以管理员身份运行”**。

**Q：会触发 BattlEye 反作弊或封号吗？**  
A：本工具不修改 `Crossout.exe`、不注入内存、不改动任何官方 `.pk2` 核心包，仅利用引擎原生 `datasources.txt` 挂载文本/语言配置覆盖层。实测 BattlEye 正常初始化进入车库。但任何对客户端目录的改动均存在理论上的策略变更风险，**请自行评估风险**。

---

## 许可与免责声明

- 本项目源码以 [MIT License](LICENSE) 开源。
- 《创世战车》（Crossout）及相关游戏资源版权归 Targem Games / Gaijin Entertainment（及各区域发行商）所有。
- 本项目与官方无任何关联，仅供学习交流与个人本地化使用。
