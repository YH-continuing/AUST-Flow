package cn.austflow.mobile;

import android.content.*;
import android.os.Build;

final class History {
    static SharedPreferences store(Context c){return c.getSharedPreferences("diagnostics",0);}
    static synchronized void log(Context c,String event){
        SharedPreferences p=store(c);
        p.edit().putString("lines",Events.append(p.getString("lines",""),event)).apply();
    }
    static synchronized void clear(Context c){store(c).edit().clear().apply();}
    static synchronized String read(Context c){
        return "AUST-Flow 1.4.1  /  Android API "+Build.VERSION.SDK_INT+"\n最近 300 条 · 手机本地时间\n\n"
            +store(c).getString("lines","暂无记录。请启动守护或保存并检测。");
    }
}
