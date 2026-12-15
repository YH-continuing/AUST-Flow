package cn.austflow.mobile;

import java.util.*;
import java.text.SimpleDateFormat;

final class Events {
    static String append(String old,String event){
        String time=new SimpleDateFormat("yyyy-MM-dd HH:mm:ss",Locale.US).format(new Date());
        String all=old+time+"  "+event+"\n";
        int count=0;
        for(int i=all.length()-1;i>=0;i--){
            if(all.charAt(i)=='\n' && ++count>300)return all.substring(i+1);
        }
        return all;
    }
    static String failure(Throwable t){
        if(t instanceof java.net.SocketTimeoutException)return "连接或读取超时";
        if(t instanceof java.net.ConnectException)return "无法连接";
        if(t instanceof java.net.NoRouteToHostException)return "无网络路由";
        if(t instanceof SecurityException)return "权限受限";
        if(t instanceof java.io.IOException)return "网络读写异常";
        if(t instanceof IllegalArgumentException||t instanceof org.json.JSONException)return "响应格式异常";
        return "处理异常";
    }
}
