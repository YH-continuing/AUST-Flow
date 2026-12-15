package cn.austflow.mobile;

import java.util.Locale;

final class LockGuide {
    static final String[] names={
        "小米 / Redmi / POCO","OPPO / 一加 / realme","vivo / iQOO",
        "华为 / 荣耀","三星","其他品牌"
    };
    static final String[] steps={
        "找到 AUST-Flow，长按任务卡片并点锁形图标。部分版本可在卡片顶部菜单选择「锁定」。",
        "点击 AUST-Flow 卡片顶部的菜单或小箭头，选择「锁定」。部分机型可下拉卡片。",
        "轻点 AUST-Flow 名称旁的小箭头或顶部菜单，选择「锁定」。部分机型可下拉卡片。",
        "找到 AUST-Flow，向下轻拉任务卡片后松手。部分版本可点顶部菜单中的锁定图标。",
        "轻点最近任务中 AUST-Flow 卡片上方的应用图标，查找「保持打开」或「锁定此应用」。",
        "点击 AUST-Flow 名称旁的小箭头或卡片顶部菜单，选择「锁定」。也可尝试长按或下拉卡片。"
    };
    static int match(String brand,String manufacturer){
        for(String raw:new String[]{brand,manufacturer}){
            if(raw==null)continue;
            String s=raw.trim().toLowerCase(Locale.ROOT);
            if(s.matches("xiaomi|redmi|poco"))return 0;
            if(s.matches("oppo|oneplus|realme"))return 1;
            if(s.matches("vivo|iqoo"))return 2;
            if(s.matches("huawei|honor"))return 3;
            if(s.equals("samsung"))return 4;
        }
        return names.length-1;
    }
}
