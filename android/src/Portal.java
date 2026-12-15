package cn.austflow.mobile;

import org.json.JSONObject;
import java.net.URLEncoder;
import java.util.concurrent.ThreadLocalRandom;

final class Portal {
    static final String HOST="http://10.255.0.19";
    static final String[] SUFFIX={"@cmcc","@aust","@unicom","@jzg","@guest"};
    static String version(){
        return "&jsVersion=4.2.1&v="+ThreadLocalRandom.current().nextInt(1000,10000);
    }
    static String status(){
        return HOST+"/drcom/chkstatus?callback=dr1002"+version();
    }
    static String encode(String s) throws Exception {
        return URLEncoder.encode(s,"UTF-8").replace("+","%20").replace("*","%2A").replace("%7E","~");
    }
    static String login(String id,String pass,int route,String v6) throws Exception {
        return HOST+"/drcom/login?callback=dr1003&DDDDD="+encode(id+SUFFIX[route])
            +"&upass="+encode(pass)+"&0MKKey=123456&R1=0&R2=&R3=0&R6=1&R7=0&para=00&v6ip="
            +encode(v6)+"&terminal_type=2&lang=zh-cn&mac_type=1&operate=portal_login&business_type="+(route==4?2:1)+version();
    }
    static String ipv6(JSONObject status){
        Object value=status.opt("v6ip");
        if(!(value instanceof String))return "";
        String address=((String)value).trim();
        return address.contains(":") && address.matches("[0-9a-fA-F:.]{2,45}")?address:"";
    }
    static String decode(byte[] raw,String type)throws Exception{
        String t=type==null?"":type.toLowerCase(java.util.Locale.ROOT);
        if(t.contains("gbk")||t.contains("gb2312")||t.contains("gb18030"))return new String(raw,"GB18030");
        String text=new String(raw,"UTF-8");
        return text.indexOf(0xfffd)>=0?new String(raw,"GB18030"):text;
    }
    static JSONObject parse(String raw,String cb) throws Exception {
        String s=raw.trim().replaceFirst("^\\uFEFF","").trim();
        if(s.startsWith(cb)) s=s.substring(cb.length()).trim().replaceFirst(";\\s*$","").trim();
        if(s.startsWith("(")&&s.endsWith(")")) s=s.substring(1,s.length()-1).trim();
        if(!s.startsWith("{") || !s.endsWith("}")) throw new IllegalArgumentException();
        JSONObject obj=new JSONObject(s);
        if(!obj.has("result")) throw new IllegalArgumentException();
        return obj;
    }
    static boolean ok(JSONObject o){
        return "1".equals(o.optString("result")) || "ok".equalsIgnoreCase(o.optString("result"));
    }
    static String reason(JSONObject o){
        String code=o.optString("msga").trim().toLowerCase(java.util.Locale.ROOT);
        String m=(code+" "+o.optString("msg")).toLowerCase(java.util.Locale.ROOT);
        if(m.contains("锁定")||m.contains("次数过多")||m.contains("locked")||m.contains("too many"))return "账号受限或尝试次数过多";
        if(code.equals("2")||code.equals("error2")||m.contains("设备上限")||m.contains("终端数")||m.contains("同时在线")||m.contains("在线数量"))return "在线终端限制";
        if(code.equals("3")||code.equals("error3")||m.contains("欠费")||m.contains("停机"))return "账号状态或时段限制";
        if(m.contains("ldap auth error"))return "LDAP 认证失败";
        if(m.contains("密码错误")||m.contains("密码不正确")||m.contains("密码有误")||m.contains("invalid password")||m.contains("wrong password")||m.contains("账号错误"))return "网关提示账号或密码错误";
        if(code.equals("1")||code.equals("error1"))return "账号认证失败（代码 1）";
        if(m.contains("密码")||m.contains("password")||m.contains("认证失败次数"))return "涉及密码的提示，原因未确定";
        return "未分类的网关响应";
    }
    static boolean credentialError(JSONObject o){
        String code=o.optString("msga").toLowerCase(java.util.Locale.ROOT);
        String m=(code+" "+o.optString("msg")).toLowerCase(java.util.Locale.ROOT);
        return reason(o).startsWith("账号受限")||code.equals("1")||code.equals("error1")||m.contains("password")||m.contains("ldap auth error")
            ||m.contains("密码")||m.contains("账号错误")||m.contains("认证失败次数");
    }
    static String diagnostic(JSONObject o){
        String text="";
        for(String key:new String[]{"result","ret_code","msga"}){
            String value=o.optString(key);
            if(value.matches("(error)?-?[0-9]{1,5}")) text+=" "+key+"="+value;
        }
        return text;
    }
    static String failure(JSONObject o){
        String code=o.optString("msga").replace("error","");
        if(credentialError(o)) return reason(o)+"，请核对账号和出口";
        if("2".equals(code)) return "其他设备已登录或终端数已达上限";
        if("3".equals(code))return "请核对账号状态、余额或上网时段";
        return "网关未确认登录";
    }
}
