package cn.austflow.mobile;

import android.app.*;
import android.content.*;
import android.net.*;
import android.os.*;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import java.io.ByteArrayInputStream;

public final class School extends Activity {
    static volatile boolean showing;
    WebView page;
    TextView info;
    Handler handler=new Handler(Looper.getMainLooper());
    static boolean ready(Context c){
        try{
            ConnectivityManager cm=c.getSystemService(ConnectivityManager.class);
            Network n=cm.getActiveNetwork();
            NetworkCapabilities caps=n==null?null:cm.getNetworkCapabilities(n);
            return caps!=null && caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)
                && caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_VPN)
                && Policy.matches(Guard.ssid(c));
        }catch(Exception e){return false;}
    }
    static WebView browser(Context c){
        WebView v=new WebView(c);
        WebSettings s=v.getSettings();
        s.setAllowContentAccess(false);s.setAllowFileAccess(false);
        s.setJavaScriptEnabled(true);s.setDomStorageEnabled(true);
        s.setGeolocationEnabled(false);s.setSaveFormData(false);
        s.setCacheMode(WebSettings.LOAD_NO_CACHE);
        CookieManager.getInstance().setAcceptThirdPartyCookies(v,false);
        v.setWebViewClient(new WebViewClient(){
            public boolean shouldOverrideUrlLoading(WebView view,WebResourceRequest r){
                return !SiteRule.allowed(r.getUrl().toString())||!ready(c);
            }
            public WebResourceResponse shouldInterceptRequest(WebView view,WebResourceRequest r){
                if(SiteRule.allowed(r.getUrl().toString()) && ready(c))return null;
                return new WebResourceResponse("text/plain","UTF-8",new ByteArrayInputStream(new byte[0]));
            }
            public void onPageFinished(WebView view,String url){
                if(SiteRule.allowed(url)){
                    History.log(c,"官方页面加载结束，等待网关复查");
                    if(Guard.running&&Guard.site){
                        try{c.startService(new Intent(c,Guard.class).setAction(Guard.RECHECK));}catch(Exception ignored){}
                    }
                }
            }
            public void onReceivedError(WebView view,WebResourceRequest r,WebResourceError e){
                if(r.isForMainFrame())History.log(c,"官方页面加载错误 "+e.getErrorCode());
            }
        });
        return v;
    }
    public void onCreate(Bundle state){
        super.onCreate(state);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        LinearLayout box=new LinearLayout(this);box.setOrientation(LinearLayout.VERTICAL);
        int p=(int)(getResources().getDisplayMetrics().density*12);
        box.setPadding(p,p,p,p);
        if(Build.VERSION.SDK_INT>=35)box.setOnApplyWindowInsetsListener((v,w)->{
            android.graphics.Insets a=w.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());
            v.setPadding(p+a.left,p+a.top,p+a.right,p+a.bottom);return w;
        });
        info=new TextView(this);info.setTextSize(15);info.setTextColor(0xff006b59);box.addView(info);
        Button done=new Button(this);done.setText("返回并复查在线状态");done.setOnClickListener(v->finish());box.addView(done);
        setContentView(box);
        showing=true;
        try{
            if(!ready(this))throw new IllegalStateException();
            page=browser(this);box.addView(page,new LinearLayout.LayoutParams(-1,0,1));
            page.loadUrl(Portal.HOST+"/");
        }catch(Exception e){info.setText("请确认系统 WebView 可用，且默认网络为 AUST_Student。");}
    }
    final Runnable watch=new Runnable(){
        public void run(){
            if(page==null)return;
            if(!ready(School.this)){
                page.stopLoading();page.setVisibility(View.GONE);info.setText("网络已变化。请返回并重新打开。");return;
            }
            info.setText("10.255.0.19  ·  HTTP  ·  "+Guard.title+"\n如果学校提供「自动登录」，请在下方页面自行选择。");
            handler.postDelayed(this,1600);
        }
    };
    protected void onResume(){super.onResume();showing=true;watch.run();}
    protected void onPause(){handler.removeCallbacks(watch);super.onPause();}
    protected void onStop(){showing=false;super.onStop();}
    protected void onDestroy(){
        showing=false;
        if(page!=null){
            page.stopLoading();((ViewGroup)page.getParent()).removeView(page);page.destroy();page=null;
        }
        super.onDestroy();
    }
}
