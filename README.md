<div align="center">

# AUST-Flow

**安徽理工大学校园网登录与掉线重连工具**

[![Android](https://img.shields.io/badge/Android-8.0%2B-00796B?style=flat-square&logo=android&logoColor=white)](https://github.com/YH-continuing/AUST-Flow/releases/tag/android-v1.4.1)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D6?style=flat-square)](https://github.com/YH-continuing/AUST-Flow/releases/tag/v2.1.1)
[![License](https://img.shields.io/badge/License-MIT-2563EB?style=flat-square)](LICENSE)

[**下载 Android APK**](https://github.com/YH-continuing/AUST-Flow/releases/download/android-v1.4.1/AUST-Flow-1.4.1.apk) · [**下载 Windows 安装包**](https://github.com/YH-continuing/AUST-Flow/releases/download/v2.1.1/AUST-Flow-Setup.exe) · [所有版本](https://github.com/YH-continuing/AUST-Flow/releases)

</div>

## 选择平台

| 平台 | 下载 | 使用说明 |
| --- | --- | --- |
| Android 8.0 及以上 | [AUST-Flow 1.4.1 APK](https://github.com/YH-continuing/AUST-Flow/releases/download/android-v1.4.1/AUST-Flow-1.4.1.apk) | [安装、权限与后台锁定](android/README.md) |
| Windows 10 / 11 | [2.1.1 安装版](https://github.com/YH-continuing/AUST-Flow/releases/download/v2.1.1/AUST-Flow-Setup.exe) · [便携版](https://github.com/YH-continuing/AUST-Flow/releases/download/v2.1.1/AUSTFlow.exe) | [Windows 快速开始](#快速开始) |

## 安卓版

1. 连接可信的 `AUST_Student`，安装 APK。允许精确位置并开启系统定位，供安卓识别 Wi-Fi 名称。
2. 点「设置校园网账号」，选择认证出口，填写账号和密码，点「保存并检测」。
3. 在「重连策略」打开「后台自动重连」。若手机仍有流量但希望恢复校园网，选「网关离线就重连」。希望优先沿用当前网络时，选「已有网络可用时跳过认证」。

首页会区分「检测到在线」和「自动登录成功」。守护期间约每 30 秒检查一次，系统休眠可能延迟检测。停止守护不会注销当前连接。

> **安全提示**　学校网关使用 HTTP 明文认证。请核实网络来源，避免在其他服务复用校园网密码。反馈问题时请勿上传账号、密码或未打码的截图。

[安卓发布说明与校验值](https://github.com/YH-continuing/AUST-Flow/releases/tag/android-v1.4.1) · [安卓源码](android/) · [安卓构建说明](android/README.md#windows-构建)

---

## Windows 版

在校园网环境中，频繁弹出的认证页、休眠唤醒后的短暂断网、开启系统代理后无法访问 `10.255.0.19` 认证网关、或是多开进程占满托盘，都是极其消耗注意力的日常摩擦。

**AUST-Flow** 采用原生 Windows C# 编写，**不依赖任何第三方运行库，编译后主程序仅 ~75 KB**：

- **事件驱动，毫秒级响应**：直接订阅 Windows 网卡状态变更、IP 分配变更与系统休眠/睡眠唤醒事件；插上网线或掀开笔记本盖子的瞬间即完成认证。
- **代理免疫，直连网关**：对校园网网关的所有状态查询与认证请求强制 `Proxy = null` 直连，彻底解决开启 VPN / 代理软件后内网认证被劫持的顽疾。
- **极度克制，绝不误断**：全程序不包含任何主动注销（Logout）行为，不修改系统代理、DNS 或任何网卡配置；遭遇密码错误自动熔断重试，防止网关锁号。
- **原生体验，开箱即用**：高 DPI（100%~200%）清晰自适应布局、自由缩放窗口、托盘安静模式、单实例互斥防双开，并配备免管理员权限的图形化安装向导与标准卸载入口。

---

## 全出口适配矩阵

深度适配安徽理工大学新版 `10.255.0.19`（Dr.COM 4.3）认证网关，全面覆盖校内所有身份与运营商：

| 认证出口 / 身份 | 网关真实后缀 | 业务类型 (`business_type`) | 账号要求 | 适用人群 |
| :--- | :---: | :---: | :--- | :--- |
| **学生移动出口** | `@cmcc` | `1` | 学号 + 校园网密码 | 办理中国移动校园网的学生 |
| **学生电信出口** | `@aust` | `1` | 学号 + 校园网密码 | 办理中国电信校园网的学生 |
| **学生联通出口** | `@unicom` | `1` | 学号 + 校园网密码 | 办理中国联通校园网的学生 |
| **教职工出口** | `@jzg` | `1` | 工号 + 认证密码 | 安徽理工大学教职工 |
| **访客 / 游客登录** | `@guest` | `2` | 手机号 + 短信访客密码 | 校外访客（支持一键直达认证页获取短信密码） |

> 亦支持在界面中自定义认证网关 IP（默认 `10.255.0.19`），从容应对未来多校区或网关变更。

---

## 快速开始

### 方式一：安装版（推荐绝大多数用户）

1. 前往 [**Releases**](https://github.com/YH-continuing/AUST-Flow/releases/tag/v2.1.1) 页面下载 **`AUST-Flow-Setup.exe`**。
2. 双击运行安装向导（默认安装到 `%LocalAppData%\Programs\AUST-Flow`，**无需管理员权限**）：
   - 可自由选择是否创建桌面/开始菜单快捷方式、开启**开机静默自启**。
   - 自动注册 Windows「设置 → 应用 → 已安装的应用」，随时可一键干净卸载。
3. 打开 **AUST-Flow**，选择你的**认证出口**，填写学(工)号与密码，点击 **「保存配置并立即检测」** 即可享受全程无感连网。

### 方式二：绿色便携版

在 [**Releases**](https://github.com/YH-continuing/AUST-Flow/releases/tag/v2.1.1) 下载单文件 **`AUSTFlow.exe`**，放到任意文件夹双击即可运行，无需安装。

---

## 架构与状态机

```mermaid
flowchart TD
    E1["启动自检 / 定时心跳 (30s)"] --> D["防抖与并发互斥锁"]
    E2["网卡通断 / IP 变更事件"] --> D
    E3["系统休眠 / 睡眠唤醒事件"] --> D

    D --> Q["直连查询 10.255.0.19/drcom/chkstatus<br/>(强制绕过系统代理)"]
    Q -->|"result == 1"| OK["确认在线 · 刷新 IP / 时长<br/>进入低耗心跳"]
    Q -->|"网关不可达"| EXT["探测外网连通性"]
    EXT -->|"外网已通 (校外/热点)"| OK
    EXT -->|"外网不通"| RETRY["阶梯快重连<br/>5s → 15s → 30s → 60s"]

    Q -->|"网关可达且未登录"| LOGIN["直连提交 /drcom/login<br/>自动拼接对应出口后缀"]
    LOGIN -->|"result == 1"| OK
    LOGIN -->|"密码/出口错误"| STOP["自动熔断暂停重试<br/>气泡提醒人工核对"]
    LOGIN -->|"终端超限 / 临时异常"| RETRY
```

### 目录结构

```text
AUST-Flow/
├── android/                 # Android 客户端、测试与独立构建脚本
├── src/
│   ├── Program.cs           # 单实例互斥锁与窗口唤起消息
│   ├── CarrierProfile.cs    # 全出口（移动/电信/联通/教职工/访客）定义
│   ├── ConfigManager.cs     # XML 配置、DPAPI 密码加密、开机自启与滚动日志
│   ├── GatewayClient.cs     # Dr.COM 4.3 直连协议客户端与 JSONP 解析
│   ├── NetworkMonitor.cs    # 事件驱动 + 阶梯快重连守护引擎
│   ├── MainForm.cs          # 高 DPI 自适应可缩放卡片式界面与系统托盘
│   └── app.manifest         # PerMonitorV2 DPI 感知清单
├── installer/
│   └── Installer.cs         # 零依赖图形化安装/卸载向导（内嵌主程序资源）
├── assets/
│   └── austflow.ico         # 应用图标
└── build.ps1                # Windows 一键编译打包脚本
```

---

## 隐私与安全设计

- **本地强加密存储**：校园网密码通过 Windows 原生 **DPAPI (`ProtectedData`, `CurrentUser`)** 加密保存于 `%LocalAppData%\AUST-Flow\secret.dat`，仅当前 Windows 登录用户可解密，绝不明文落盘。
- **零遥测与纯直连**：除校园网认证网关（`10.255.0.19`）与标准系统连通性探测端点（`msftconnecttest.com` / `baidu.com`）外，不向任何第三方服务器发送任何数据。
- **日志自动脱敏**：运行日志（`%LocalAppData%\AUST-Flow\austflow.log`）仅记录脱敏账号与连接状态，永不记录密码，并在超过 512 KB 时自动轮转清理。
- **源码完全透明**：无混淆、无壳、无第三方闭源 DLL，任何人都可以在本地 2 秒内用 Windows 自带编译器验证并复现二进制文件。

---

## 从源码构建

无需安装 Visual Studio，仅需任意 Windows 10 / 11 系统自带的 .NET Framework 4.x 编译器即可一键完成构建：

```powershell
git clone https://github.com/YH-continuing/AUST-Flow.git
cd AUST-Flow
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

构建产物将生成在 `dist/` 目录中：
- `dist/AUSTFlow.exe` — 绿色单文件便携版（~75 KB）
- `dist/AUST-Flow-Setup.exe` — 图形化安装程序（~140 KB，内嵌主程序与图标）

---

## 常见问题

<details>
<summary><b>1. 为什么我开了代理软件 / VPN 后依然能正常自动认证？</b></summary>
<br/>
AUST-Flow 在向 <code>10.255.0.19</code> 发送状态查询和登录请求时，显式将 HTTP 请求的 <code>Proxy</code> 置为 <code>null</code>，强制直连校园网内网，完全不受系统代理干扰。
</details>

<details>
<summary><b>2. 提示“账号、密码或所选运营商出口不匹配”怎么办？</b></summary>
<br/>
请确认三点：① 是否在下拉框中选对了对应的运营商出口（移动/电信/联通/教职工/访客）；② 学(工)号本身无需手动输入 <code>@cmcc</code> 等后缀（即使输入了程序也会自动去重）；③ 确认该账号在校园网网页端 <code>http://10.255.0.19</code> 可以正常登录。
</details>

<details>
<summary><b>3. 访客 / 游客模式如何使用？</b></summary>
<br/>
在下拉框中选择<b>「访客 / 游客登录 (@guest)」</b>后，可点击右侧的<b>「去网页获取短信密码」</b>在浏览器完成短信验证码获取，随后将手机号与密码填入 AUST-Flow 保存即可自动保活。
</details>

<details>
<summary><b>4. 如何彻底卸载？</b></summary>
<br/>
在 Windows「设置 → 应用 → 已安装的应用」中搜索 <b>AUST-Flow</b> 点击卸载，或在开始菜单点击<b>「卸载 AUST-Flow」</b>即可自动清理程序、快捷方式与开机自启项。
</details>

---

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。欢迎安徽理工大学的同学们提交 Issue 或 Pull Request 共同完善！
