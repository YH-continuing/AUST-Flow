# AUST-Flow Android 1.4.1

适用于 Android 8.0 及以上。在安徽理工大学的 AUST_Student 网络上使用。安卓端和 Windows 端分别构建，配置仅保存在各自设备上。

## 安装与升级

[下载签名 APK](https://github.com/YH-continuing/AUST-Flow/releases/download/android-v1.4.1/AUST-Flow-1.4.1.apk) · [发布说明及 SHA-256](https://github.com/YH-continuing/AUST-Flow/releases/tag/android-v1.4.1)

在手机文件管理器中打开 `AUST-Flow-1.4.1.apk`。如果系统询问，可临时允许该来源安装应用，完成后再关闭权限。已有同签名版本可直接覆盖安装。自行编译的版本若使用其他签名，无法直接覆盖安装。

## 使用

- 已有账号时，点首页「开启自动登录」。切换至网页登录后，点「切回自动登录」即可恢复直连。
- 首次安装时，点「设置校园网账号」，选择出口，输入学号、工号或访客手机号和密码。点「保存并检测」，首次使用时根据提示选择重连策略。若已提前设置，沿用你的选择。
- 「账号」管理出口、账号和密码。「重连策略」单独设置自动重连和有网时的行为。关闭自动重连时只检测一次。取消会丢弃未保存的编辑。清除本机数据需二次确认。
- 「有网时跳过」会参考系统的网络验证结果，移动数据可用时也可能跳过。「离线就重连」以学校网关的状态为准。两者都不会切换 Wi-Fi。
- 守护期间约每 30 秒检测一次。收到登录成功响应后会复查状态。仅检测到在线时不标记为自动登录成功。停止守护不会注销已有连接。
- 「网页登录」包含校方页面守护及 Chrome 手动登录。启用这两种模式会暂停直连。应用内网页与 Chrome 不共享登录数据。校方页面可选择在离线后重载一次，是否自动登录由学校网页决定。
- 在「诊断日志」中可查看、导出或清空最近 300 条记录。日志保存在本机。请勿分享账号、密码和未打码的敏感截图。

## 后台锁定与常见问题

- **一键清理后守护停止**　打开「后台运行 → 后台锁定」，查看当前品牌的操作提示。若系统版本不同可切换品牌参考。实际锁定需要在手机最近任务界面完成。
- **系统显示有网，校园网仍离线**　系统可能正在使用移动数据。请检查「重连策略」，也可以在跳过认证后仅尝试本次登录。
- **网页登录成功后无法自动重连**　首页若显示网页模式，点「切回自动登录」恢复直连。Chrome 手动登录和应用直连独立运行。
- **认证被拒绝**　请核对账号、密码和运营商出口，避免反复提交。可在「诊断日志」导出 TXT，分享前检查内容。

## 权限与安全

安卓要求开启系统定位并授予精确位置权限才能识别 Wi-Fi 名称。应用不读取坐标。开启通知可从通知栏停止守护。在「后台运行 → 后台锁定」查看适用于当前品牌的提示，也可以手动切换品牌。最近任务锁定需手动完成，不保证进程始终常驻。系统省电和休眠可能延迟检测，重启或强行停止后需重新启动守护。

账号使用 Android Keystore 保护的密钥加密保存。学校网关 10.255.0.19 使用 HTTP 明文认证，同名 Wi-Fi 可能被冒充。仅在可信校园网络下使用。APK 和源码均不包含预填账号、密码或签名私钥。

## Windows 构建

安装 PowerShell 7、JDK 17、Android SDK Platform 35 和 Build Tools 35.0.0。设置 JAVA_HOME 和 ANDROID_HOME，在本目录运行以下命令。

```powershell
./build.ps1
```

输出位于 `build/AUST-Flow.apk`。可用 -Jdk、-Tools、-Platform 分别指定 JDK、Build Tools 和平台目录。首次本地构建会在本目录被 Git 忽略的 signing/ 下新建密钥，或用 -SigningDir 指向已有的独立签名目录。请妥善保管密钥及对应密码文件。更新安装必须使用原签名。

## 单元测试

测试依赖 org.json:json:20240303。将相应 JAR 放在本目录的 build/json.jar 后运行。

```powershell
javac -encoding UTF-8 -cp build/json.jar -d build/tests src/Portal.java src/Policy.java src/Events.java src/SiteRule.java src/HomeState.java src/LockGuide.java test/PortalTest.java
java -ea -cp "build/json.jar;build/tests" cn.austflow.mobile.PortalTest
```
