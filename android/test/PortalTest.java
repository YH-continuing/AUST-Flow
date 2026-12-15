package cn.austflow.mobile;
public class PortalTest {
 public static void main(String[] args)throws Exception{
    assert Policy.matches("AUST_Student") && !Policy.matches("Carrow") && !Policy.matches("AUST_Faculty");
    assert Policy.usable(true,true,false,true);
    assert !Policy.usable(true,false,true,true);
    assert !Policy.usable(true,true,false,false);
    assert Policy.skip(true,true,false) && Policy.skip(true,false,true);
    assert !Policy.skip(false,true,false) && !Policy.skip(true,false,false);
    assert Policy.delay(0)==0 && Policy.delay(1)==30000 && Policy.delay(2)==120000;
    assert Portal.credentialError(Portal.parse("{\"result\":0,\"msga\":\"error1\"}","dr1003"));
    assert Portal.credentialError(Portal.parse("{\"result\":0,\"msg\":\"ldap auth error\"}","dr1003"));
    org.json.JSONObject denial=Portal.parse("{\"result\":0,\"ret_code\":9,\"msga\":\"unrecognized\"}","dr1003");
    assert !Portal.credentialError(denial);
    assert Portal.diagnostic(denial).equals(" result=0 ret_code=9");
    System.out.println("PASS: SSID, mobile data, skip choice, offline retry timing, credential stop, safe error codes");
    String history="";
    for(int j=0;j<305;j++)history=Events.append(history,"item-"+j);
    assert history.split("\n").length==300 && !history.contains("item-4\n") && history.endsWith("item-304\n");
    assert !Events.failure(new java.io.IOException("dummy-password")).contains("dummy");
    assert !Portal.diagnostic(Portal.parse("{\"result\":0,\"msga\":\"dummy-secret\",\"uid\":\"fake\"}","dr1003")).contains("dummy");
    System.out.println("PASS: log rotation and exclusion of raw errors");
    assert Policy.cooldown(61000,1000)==60000 && Policy.cooldown(1000,61000)==0;
    assert Portal.reason(new org.json.JSONObject().put("msg","please change password")).contains("未确定");
    assert Portal.reason(new org.json.JSONObject().put("msg","ldap auth error")).startsWith("LDAP");
    assert Portal.reason(new org.json.JSONObject().put("msg","密码错误次数过多")).contains("受限");
    assert Portal.reason(new org.json.JSONObject().put("msg","密码错误")).contains("账号或密码错误");
    assert Portal.reason(new org.json.JSONObject().put("msga","error2")).contains("终端");
    System.out.println("PASS: denial categories and cooldown");
    org.json.JSONObject sample=new org.json.JSONObject().put("result",0).put("v6ip",org.json.JSONObject.NULL);
    assert !Portal.ok(sample) && Portal.ipv6(sample).isEmpty();
    assert Portal.ipv6(new org.json.JSONObject()).isEmpty();
    assert Portal.ipv6(sample.put("v6ip"," 2001:db8::1 ")).equals("2001:db8::1");
    assert Portal.decode("密码错误".getBytes("GBK"),"text/plain;charset=gbk").equals("密码错误");
    assert Portal.decode("密码错误".getBytes("GBK"),null).equals("密码错误");
    assert Portal.decode("密码错误".getBytes("UTF-8"),null).equals("密码错误");
    assert Portal.credentialError(new org.json.JSONObject().put("msg","账号锁定"));
    System.out.println("PASS: IPv6 null, status, GBK/UTF8 and lock notices");
    assert SiteRule.allowed("http://10.255.0.19/");
    assert SiteRule.allowed("http://10.255.0.19:80/a40.js");
    assert !SiteRule.allowed("http://10.255.0.19.other/");
    assert !SiteRule.allowed("http://10.255.0.19@other/");
    assert !SiteRule.allowed("http://example.org@10.255.0.19/");
    assert !SiteRule.allowed("file:///etc/test");
    for(int n=0;n<32;n++){
        assert SiteRule.load((n&1)!=0,(n&2)!=0,(n&4)!=0,(n&8)!=0,(n&16)!=0)==(n==7);
    }
    System.out.println("PASS: gateway origin restrictions and all 32 reload combinations");
    assert HomeState.mask("1234567890").equals("12••••90");
    assert !HomeState.mask("123").contains("1");
    assert HomeState.action(false,false,false).equals("设置校园网账号");
    assert HomeState.action(true,true,true).equals("切回自动登录");
    assert HomeState.action(false,false,true).equals("开启自动登录");
    assert HomeState.action(true,false,true).equals("停止守护");
    assert HomeState.mode(true,false,false,false).equals("单次检测");
    assert HomeState.mode(true,true,true,true).equals("校方页面守护");
    assert HomeState.mode(true,false,false,true).equals("自动重连已开启");
    assert HomeState.heading("检测到校园网已在线",false,true).equals("校园网已在线");
    System.out.println("PASS: home actions, status, masking");
    assert LockGuide.steps.length==LockGuide.names.length;
    assert LockGuide.match("Redmi","Xiaomi")==0;
    assert LockGuide.match("OnePlus","OPPO")==1;
    assert LockGuide.match("iQOO","vivo")==2;
    assert LockGuide.match("HONOR","Huawei")==3;
    assert LockGuide.match("unknown","SAMSUNG")==4;
    assert LockGuide.match("Other",null)==5;
    System.out.println("PASS: lock guides and fallback");
    int i=0;
    for(String suffix:new String[]{"cmcc","aust","unicom","jzg","guest"}){
        String s=Portal.login("123","a+& %=密",i,"::1");
        assert s.startsWith("http://10.255.0.19/drcom/login?callback=dr1003&DDDDD=123%40"+suffix+"&upass=a%2B%26%20%25%3D%E5%AF%86&");
        assert s.contains("&R6=1&R7=0&para=00&v6ip=%3A%3A1&terminal_type=2&lang=zh-cn&mac_type=1&operate=portal_login&business_type="+(i==4?2:1)+"&jsVersion=");
        assert !s.contains("&terminal_type=1") && !s.contains("&R6=0");
        assert s.indexOf("&upass=")==s.lastIndexOf("&upass=");
        i++;
    }
    String mobile=Portal.login("123","demo",0,"");
    assert mobile.contains("&v6ip=&terminal_type=2") && mobile.contains("123%40cmcc&upass=demo&");
    System.out.println("PASS: mobile form, cmcc, empty IPv6");
    assert Portal.ok(Portal.parse("dr1002({\"result\":1});","dr1002"));
    assert Portal.ok(Portal.parse("{\"result\":\"ok\"}","dr1003"));
    assert !Portal.ok(Portal.parse("dr1002({\"result\":\"0\"})","dr1002"));
    assert Portal.failure(Portal.parse("dr1003({\"result\":0,\"msga\":\"error1\"})","dr1003")).contains("代码 1");
    assert Portal.failure(Portal.parse("{\"result\":0,\"msga\":2}","dr1003")).contains("上限");
    for(String bad:new String[]{"<html>{\"result\":0}</html>","dr1003({\"result\":0})","{}",""}){
        boolean rejected=false;
        try{Portal.parse(bad,"dr1002");}catch(Exception e){rejected=true;}
        assert rejected;
    }
    System.out.println("PASS: 5 routes, UTF-8, online/offline, failures and invalid responses");
 }
}
