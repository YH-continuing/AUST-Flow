package cn.austflow.mobile;

import java.net.URI;

final class SiteRule {
    static boolean allowed(String url) {
        try {
            URI u=new URI(url);
            return "http".equalsIgnoreCase(u.getScheme()) && "10.255.0.19".equals(u.getHost())
                && u.getRawUserInfo()==null && (u.getPort()==-1||u.getPort()==80);
        } catch(Exception bad) {return false;}
    }
    static boolean load(boolean trustedDefault,boolean enabled,boolean confirmed,boolean alreadyTried,boolean visible){
        return trustedDefault && enabled && confirmed && !alreadyTried && !visible;
    }
}
