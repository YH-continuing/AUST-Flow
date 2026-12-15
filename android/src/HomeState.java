package cn.austflow.mobile;

final class HomeState {
    static String mask(String value) {
        if (value == null || value.isEmpty()) return "尚未设置";
        if (value.length() < 6) return "••••";
        return value.substring(0,2)+"••••"+value.substring(value.length()-2);
    }
    static String action(boolean running, boolean web, boolean saved) {
        if (running && !web) return "停止守护";
        if (!saved) return "设置校园网账号";
        return web ? "切回自动登录" : "开启自动登录";
    }
    static String mode(boolean running,boolean web,boolean site,boolean auto) {
        if (!running) return "守护已关闭";
        if (web) return site ? "校方页面守护" : "Chrome · 仅检测";
        return auto ? "自动重连已开启" : "单次检测";
    }
    static String heading(String raw,boolean fresh,boolean saved) {
        if (fresh) return saved ? "准备就绪" : "欢迎使用";
        if (raw.equals("检测到校园网已在线")||raw.equals("校方网关确认在线")) return "校园网已在线";
        if (raw.startsWith("等待 AUST_")) return "等待校园 Wi-Fi";
        if (raw.equals("网关离线 · 已跳过认证")) return "已跳过认证";
        return raw;
    }
}
