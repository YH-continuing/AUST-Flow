package cn.austflow.mobile;
final class Policy {
    static final String CAMPUS="AUST_Student";
    static boolean matches(String name){return CAMPUS.equals(name);}
    static boolean usable(boolean internet, boolean validated, boolean captive, boolean active){
        return internet && validated && !captive && active;
    }
    static boolean skip(boolean skipOnline,boolean active,boolean wifi){
        return skipOnline && (active || wifi);
    }
    static long cooldown(long until,long now){
        return Math.max(0,Math.min(60000L,until-now));
    }
    static long delay(int attempts){
        return attempts==0?0:attempts==1?30000L:120000L;
    }
}
