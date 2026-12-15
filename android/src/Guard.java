package cn.austflow.mobile;

import android.app.*;
import android.content.*;
import android.net.*;
import android.net.wifi.*;
import android.os.*;
import java.io.*;
import java.net.*;
import java.util.concurrent.*;
import org.json.JSONObject;

public class Guard extends Service {
    static volatile String title="尚未检测", detail="连接校园 Wi-Fi 后，保存账号并登录。";
    static volatile boolean running,web,site,continuous;
    static final String NEED="请打开校方页面";
    android.webkit.WebView pendingPage;
    void closeSite(){
        if(pendingPage!=null){pendingPage.stopLoading();pendingPage.destroy();pendingPage=null;}
    }
    void siteOffline(int g,Network n){
        ui.post(()->{
            if(g!=generation||!site||!running)return;
            SharedPreferences p=Vault.prefs(this);
            boolean enabled=p.getBoolean("siteRefresh",false);
            boolean confirmed=p.getBoolean("siteOnline",false);
            boolean tried=p.getBoolean("siteTried",false);
            if(pendingPage!=null)return;
            boolean ready=School.ready(this)&&n.equals(cm.getActiveNetwork());
            if(!SiteRule.load(ready,enabled,confirmed,tried,School.showing)){
                report(g,NEED,!ready?"需让学生 Wi-Fi 成为默认网络。":School.showing?"等待学校网页完成登录。":
                    !enabled?"已关闭掉线重载。":!confirmed?"请先在应用内打开学校页面，完成首次登录。":"本次离线已重载一次，尚未确认在线。请打开学校页面。",false);
                return;
            }
            p.edit().putBoolean("siteTried",true).apply();
            try{
                pendingPage=School.browser(this);
                final android.webkit.WebView current=pendingPage;
                report(g,"正在重载校方页面","已检测到离线，等待学校网页处理。",false);
                current.loadUrl(Portal.HOST+"/");
                ui.postDelayed(()->{if(site&&generation==g&&pendingPage==current)enqueue(g);},7000);
                ui.postDelayed(()->{if(site&&generation==g&&pendingPage==current){closeSite();enqueue(g);}},20000);
            }catch(Exception e){closeSite();report(g,NEED,"网页加载失败，请检查系统 WebView。",false);}
        });
    }
    static final String WEB="请在 Chrome 登录";
    static final String RECHECK="cn.austflow.mobile.RECHECK";
    static final String SKIPPED="网关离线 · 已跳过认证";
    static final String CHANNEL="guard";
    final ScheduledExecutorService worker=Executors.newSingleThreadScheduledExecutor();
    ConnectivityManager cm;
    NotificationManager nm;
    volatile int generation;
    boolean registered,defaultRegistered,scheduled;
    final ConnectivityManager.NetworkCallback defaults=new ConnectivityManager.NetworkCallback(){
        public void onAvailable(Network n){wake();}
        public void onLost(Network n){wake();}
        public void onCapabilitiesChanged(Network n,NetworkCapabilities caps){wake();}
    };
    static void disarm(Context context){
        Vault.prefs(context).edit().remove("armed").apply();
    }
    long lastLogin;
    int attempts;
    String lastError="";
    volatile int ended=-1;
    final ConnectivityManager.NetworkCallback callback=new ConnectivityManager.NetworkCallback(){
        public void onAvailable(Network n){ wake(); }
        public void onLost(Network n){ wake(); }
        public void onLinkPropertiesChanged(Network n,LinkProperties l){ wake(); }
    };
    final Handler ui=new Handler(Looper.getMainLooper());
    final Runnable refresh=()->enqueue(generation);
    void wake(){
        ui.removeCallbacks(refresh);
        ui.postDelayed(refresh,1600);
    }
    void enqueue(int g){
        if(!worker.isShutdown()) worker.execute(()->check(g));
    }
    static WifiManager wifi(Context c){return c.getApplicationContext().getSystemService(WifiManager.class);}
    static String ssid(Context c){
        try {
            String s=wifi(c).getConnectionInfo().getSSID();
            if(s==null||s.equals(WifiManager.UNKNOWN_SSID)||s.equals("0x")) return "";
            if(s.length()>1 && s.startsWith("\"") && s.endsWith("\"")) s=s.substring(1,s.length()-1);
            return s;
        } catch(Exception e){return "";}
    }
    Notification notice(String message){
        int flags=PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT;
        Notification.Builder builder=new Notification.Builder(this,CHANNEL).setSmallIcon(R.drawable.signal)
            .setContentTitle("AUST-Flow · 校园网守护").setContentText(message)
            .setOngoing(true).setOnlyAlertOnce(true).setVisibility(Notification.VISIBILITY_PRIVATE)
            .setContentIntent(PendingIntent.getActivity(this,0,new Intent(this,Main.class),flags))
            .addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"停止守护",
                PendingIntent.getService(this,1,new Intent(this,Guard.class).setAction("stop"),flags)).build());
        if(site && NEED.equals(message)){
            PendingIntent open=PendingIntent.getActivity(this,3,new Intent(this,School.class),flags);
            builder.setContentIntent(open).addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"校方页面",open).build());
        }
        if(web && WEB.equals(message)){
            PendingIntent open=PendingIntent.getActivity(this,2,new Intent(this,Main.class).setAction("cn.austflow.mobile.OPEN_WEB"),flags);
            builder.setContentIntent(open).addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"打开认证页",open).build());
        }
        return builder.build();
    }
    public void onCreate(){
        super.onCreate();
        cm=getSystemService(ConnectivityManager.class);
        nm=getSystemService(NotificationManager.class);
        nm.createNotificationChannel(new NotificationChannel(CHANNEL,"联网守护",NotificationManager.IMPORTANCE_LOW));
    }
    public IBinder onBind(Intent i){return null;}
    public int onStartCommand(Intent i,int flags,int start){
        if(i!=null && "stop".equals(i.getAction())){
            History.log(this,"通知栏停止守护");disarm(this);title="已停止守护"; detail="当前连接不会被注销。";stopSelf();return START_NOT_STICKY;
        }
        if(i!=null && RECHECK.equals(i.getAction())){
            if(running&&web)wake();
            if(!running)stopSelf();
            return running?START_STICKY:START_NOT_STICKY;
        }
        boolean auto=i==null ? Vault.prefs(this).getBoolean("armed",false) : i.getBooleanExtra("auto",false);
        web=i==null?Vault.prefs(this).getBoolean("webOnly",false):i.getBooleanExtra("webOnly",false);
        closeSite();
        site=web&&(i==null?Vault.prefs(this).getBoolean("site",false):i.getBooleanExtra("site",false));
        History.log(this,site?"启用校方页面守护":web?"开启网页模式，仅查询状态":i==null?"系统请求恢复守护":auto?"启动自动守护":"启动单次检测");
        if(i==null && !auto){stopSelf();return START_NOT_STICKY;}
        try {
            startForeground(11,notice("正在检查 Wi-Fi"));
        } catch(RuntimeException e){
            History.log(this,"启动失败 "+Events.failure(e));disarm(this);title="无法启动守护"; detail="请打开系统定位并允许精确位置权限。";
            stopSelf();return START_NOT_STICKY;
        }
        Vault.prefs(this).edit().putBoolean("armed",auto).putBoolean("webOnly",web).putBoolean("site",site).apply();
        continuous=auto;running=true;
        int g=++generation;
        title="正在检测";detail="正在确认 Wi-Fi 和校园网状态…";
        boolean manual=i!=null&&i.getBooleanExtra("manual",false);
        worker.execute(()->{
            if(!manual){attempts=0;lastLogin=0;lastError="";}
            else History.log(this,"用户选择本次认证，保留原策略");
            check(g,manual,!auto);
        });
        if(!scheduled){
            scheduled=true;
            try{cm.registerDefaultNetworkCallback(defaults);defaultRegistered=true;}catch(RuntimeException ignored){}
            try {
                cm.registerNetworkCallback(new NetworkRequest.Builder().addTransportType(NetworkCapabilities.TRANSPORT_WIFI).build(),callback);
                registered=true;
            }catch(RuntimeException ignored){}
            worker.scheduleWithFixedDelay(()->check(generation),30,30,TimeUnit.SECONDS);
        }
        return auto ? START_STICKY : START_NOT_STICKY;
    }
    public void onDestroy(){
        closeSite();site=false;History.log(this,"服务结束");generation++;running=false;
        if(defaultRegistered)cm.unregisterNetworkCallback(defaults);
        if(registered) cm.unregisterNetworkCallback(callback);
        ui.removeCallbacksAndMessages(null);
        worker.shutdownNow();
        stopForeground(STOP_FOREGROUND_REMOVE);
        super.onDestroy();
    }
    void report(int g,String t,String d,boolean end){
        if(end)ended=g;
        ui.post(()->{
            if(!running || generation!=g)return;
            History.log(this,t+(end?" · 本次服务结束":""));
            title=t;detail=d;
            if(end){disarm(this);generation++;stopSelf();}
            else nm.notify(11,notice(t));
        });
    }
    Network currentWifi(){
        Network found=null;
        for(Network candidate:cm.getAllNetworks()){
            NetworkCapabilities caps=cm.getNetworkCapabilities(candidate);
            if(caps==null || !caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)
                    || !caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_VPN))continue;
            if(found!=null)return null;
            found=candidate;
        }
        return found;
    }
    boolean trusted(Network n,String name){
        NetworkCapabilities caps=cm.getNetworkCapabilities(n);
        return Policy.matches(name) && name.equals(ssid(this)) && n.equals(currentWifi())
            && caps!=null && caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI) && caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_VPN);
    }
    JSONObject get(Network n,String url,String callbackName) throws Exception {
        HttpURLConnection c=(HttpURLConnection)n.openConnection(new URL(url),java.net.Proxy.NO_PROXY);
        c.setConnectTimeout(4000);c.setReadTimeout(6000);
        c.setUseCaches(false);c.setInstanceFollowRedirects(false);
        c.setRequestProperty("Connection","close");
        try {
            int code=c.getResponseCode();
            if(code!=200){History.log(this,"网关 HTTP "+code);throw new IOException();}
            try(InputStream in=c.getInputStream(); ByteArrayOutputStream out=new ByteArrayOutputStream()){
                byte[] buf=new byte[2048];int len;
                while((len=in.read(buf))!=-1){
                    if(out.size()+len>65536)throw new IOException();
                    out.write(buf,0,len);
                }
                return Portal.parse(Portal.decode(out.toByteArray(),c.getContentType()),callbackName);
            }
        }finally{c.disconnect();}
    }
    boolean skipOnline(int g,boolean once,Network wifi,boolean enabled){
        if(!enabled)return false;
        Network active=cm.getActiveNetwork();
        NetworkCapabilities a=active==null?null:cm.getNetworkCapabilities(active);
        NetworkCapabilities w=wifi==null?null:cm.getNetworkCapabilities(wifi);
        if(!Policy.skip(enabled,usable(a),usable(w)))return false;
        boolean mobile=usable(a) && a.hasTransport(NetworkCapabilities.TRANSPORT_CELLULAR);
        String source=mobile?"移动数据":usable(w)?"Wi-Fi":"默认网络";
        History.log(this,source+"可用，按设置跳过认证");
        report(g,SKIPPED,"安卓显示"+source+"可用，学校网关显示离线。按设置未提交密码。"+(mobile?"可能消耗手机流量。":""),once);
        return true;
    }
    boolean usable(NetworkCapabilities c){
        return c!=null && Policy.usable(c.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET),
            c.hasCapability(NetworkCapabilities.NET_CAPABILITY_VALIDATED),
            c.hasCapability(NetworkCapabilities.NET_CAPABILITY_CAPTIVE_PORTAL),
            Build.VERSION.SDK_INT<28 || c.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_SUSPENDED));
    }
    void check(int g){check(g,false,false);}
    void check(int g,boolean manual,boolean single){
        if(g!=generation||!running||ended==g)return;
        JSONObject data;
        final boolean webOnly=web;
        final boolean school=site;
        try {data=webOnly?new JSONObject().put("wifi",Policy.CAMPUS).put("auto",true).put("skip",false):Vault.read(this);if(data==null)throw new Exception();}
        catch(Exception e){report(g,"无法读取账号","请重新保存账号。",true);return;}
        boolean once=single||!data.optBoolean("auto");
        String name=data.optString("wifi");
        if(!Policy.matches(name)||!data.has("skip")){
            report(g,"请选择重连方式","请保存 AUST_Student 的重连设置。",true);return;
        }
        boolean skip=!manual&&data.optBoolean("skip");
        String phase="网络检查";
        try {
            Network n=currentWifi();
            String visible=ssid(this);
            History.log(this,(school?"官方网页守护":webOnly?"网页模式":skip?"有网跳过":"校园网优先")+" · "+(n==null?"无唯一 Wi-Fi 接口":visible.isEmpty()?"无法识别 Wi-Fi 名称":Policy.matches(visible)?"已连接学生网":"其他 Wi-Fi"));
            if(n==null||!trusted(n,name)){
                String current=ssid(this);
                report(g,"等待 "+name,current.isEmpty()?"请检查 Wi-Fi、系统定位及权限。":
                    current.equals(name)?"正在等待可用的校园 Wi-Fi 接口。":"当前连接 "+current+"，不会切换网络或提交密码。",once);return;
            }
            phase="状态查询";
            JSONObject s=get(n,Portal.status(),"dr1002");
            if(g!=generation||!running||!trusted(n,name)){
                report(g,"网络已变化","未提交认证，请检查校园 Wi-Fi。",once);return;
            }
            Network current=cm.getActiveNetwork();
            History.log(this,phase+Portal.diagnostic(s)+" · Wi-Fi 已验证="+usable(cm.getNetworkCapabilities(n))
                +" · 默认网络为学生网="+n.equals(current)+" · IPv6 非空="+!Portal.ipv6(s).isEmpty());
            if(Portal.ok(s)){
                if(school){
                    boolean after=Vault.prefs(this).getBoolean("siteTried",false);
                    Vault.prefs(this).edit().putBoolean("siteOnline",true).putBoolean("siteTried",false).apply();
                    ui.post(()->{if(generation==g)closeSite();});
                    report(g,after?"页面重载后检测到在线":"校方网关确认在线","官方网页守护中 · "+(Vault.prefs(this).getBoolean("siteRefresh",false)?"下次离线重载一次":"仅提醒，不自动重载"),false);
                    return;
                }
                Vault.prefs(this).edit().remove("holdUntil").apply();
                attempts=0;lastLogin=0;lastError="";
                String ip=s.optString("v4ip","");
                if(ip.isEmpty())ip=s.optString("v46ip","");
                if(!ip.matches("[0-9.]{7,15}"))ip="";
                report(g,"检测到校园网已在线",name+(ip.isEmpty()?"":"  ·  "+ip)+(s.has("time")?"  ·  "+s.optInt("time")+" 分钟":""),once);return;
            }
            if(!"0".equals(s.optString("result"))){
                report(g,"状态未知","网关未明确返回离线，未提交密码。",once);return;
            }
            if(school){
                if(Vault.prefs(this).getBoolean("siteSkip",false)&&skipOnline(g,false,n,true))return;
                siteOffline(g,n);return;
            }
            if(webOnly){
                report(g,WEB,"门户显示离线。点「打开认证页」或使用系统弹出的学校页面，登录后返回此处复查。",false);
                return;
            }
            if(skipOnline(g,once,n,skip))return;
            long hold=Policy.cooldown(Vault.prefs(this).getLong("holdUntil",0),System.currentTimeMillis());
            if(hold>0){
                String wait="上次认证未通过，"+((hold+999)/1000)+" 秒后可再次提交。";
                History.log(this,wait);
                report(g,"暂缓认证",wait+(once?"请稍后再试。":"守护中，稍后自动检查。"),once);return;
            }
            long now=SystemClock.elapsedRealtime();
            if(attempts>=3){report(g,"已暂停提交密码",lastError+" 连续三次未确认，仍检测在线状态。请核对后重新保存。",once);return;}
            long remaining=Policy.delay(attempts)-(now-lastLogin);
            if(remaining>0){
                History.log(this,"重试等待 "+((remaining+999)/1000)+" 秒");
                report(g,"等待重试",lastError+" 约 "+((remaining+999)/1000)+" 秒后可重试。",once);return;
            }
            if(g!=generation||!running||!trusted(n,name))return;
            if(skipOnline(g,once,n,skip))return;
            if(web||webOnly||g!=generation||!running)return;
            phase="登录";
            History.log(this,"手机直连 · "+(manual?"本次授权":once?"单次检测":"自动守护")+" · 提交认证 第 "+(attempts+1)+" 次 · 出口 "+Portal.SUFFIX[data.getInt("route")]);
            attempts++;lastLogin=now;lastError="未确认登录。";
            JSONObject r=get(n,Portal.login(data.getString("id"),data.getString("pass"),data.getInt("route"),Portal.ipv6(s)),"dr1003");
            History.log(this,"认证响应"+Portal.diagnostic(r)+(Portal.ok(r)?" 成功":" "+Portal.reason(r)));
            if(!Portal.ok(r)){
                lastError=Portal.failure(r)+Portal.diagnostic(r);
                if(Portal.credentialError(r)){
                    Vault.prefs(this).edit().putLong("holdUntil",System.currentTimeMillis()+60000L).apply();
                    report(g,"认证已暂停",lastError+"。为避免锁号已停止提交，请核对后重新保存。",true);return;
                }
                if(!once && attempts>=3)Vault.prefs(this).edit().putLong("holdUntil",System.currentTimeMillis()+60000L).apply();
                report(g,"认证未通过",lastError+(once?"。本次检测结束。":attempts>=3?"。已暂停提交密码，仍检测在线状态。":"。约 "+Policy.delay(attempts)/1000+" 秒后重试。"),once);
                return;
            }
            phase="登录后复查";
            report(g,"网关已接受请求","正在复查校园网在线状态…",false);
            Thread.sleep(1500);
            if(g!=generation||!running)return;
            if(!trusted(n,name)){report(g,"网络已变化","认证后未能确认在线状态。",once);return;}
            JSONObject verified=get(n,Portal.status(),"dr1002");
            History.log(this,phase+Portal.diagnostic(verified));
            if(Portal.ok(verified)){
                attempts=0;lastLogin=0;lastError="";
                String done=manual?"本次授权登录成功":once?"单次登录成功":"自动登录成功";
                History.log(this,done+" · 本次直连已获成功响应且复查在线");
                report(g,done,name+" · 登录后已确认在线",once);
            }else{
                report(g,"登录尚未确认","网关接受了请求，但复查时未显示在线。"+(once?"":"将按原策略继续检测。"),once);
            }
        } catch(Exception e){
            if(g!=generation||!running||ended==g)return;
            History.log(this,phase+" · "+Events.failure(e));
            report(g,"网关未响应","请检查校园 Wi-Fi 和认证页。"+(once?"":"稍后会自动检测。"),once);
        }
    }
}


