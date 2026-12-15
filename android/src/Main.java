package cn.austflow.mobile;

import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.*;
import android.provider.Settings;
import android.text.InputType;
import android.view.*;
import android.widget.*;
import org.json.JSONObject;

public class Main extends Activity {
    final int ink=0xff142e32,green=0xff006b59,muted=0xff546969,pale=0xffe3f3ee;
    LinearLayout root;
    TextView status,summary,badge;
    EditText id,pass;
    Spinner route;
    Switch auto;
    RadioGroup mode;
    RadioButton skip,priority;
    Button stop,connect,manual;
    String saved="";
    Button primary;
    TextView accountLine,strategyLine,modeHint;
    Dialog editor,policyDialog;
    TextView policyHelp;
    boolean fromAccount;
    ScrollView form;
    boolean hasStrategy;
    final Handler handler=new Handler(Looper.getMainLooper());
    final Runnable render=new Runnable(){
        public void run(){
            boolean running=Guard.running,web=running&&Guard.web,site=web&&Guard.site;
            boolean has=!saved.isEmpty();
            String raw=Guard.title;
            boolean fresh=!running&&(raw.equals("尚未检测")||raw.equals("已载入本机账号"));
            badge.setText("●  "+HomeState.mode(running,web,site,Guard.continuous));
            badge.setTextColor(running?0xff89f1cb:0xffd5e8e5);
            status.setText(HomeState.heading(raw,fresh,has));
            summary.setText(fresh?(has?"仅在学生网下认证，开启后持续守护。":"添加账号，连接学生网后即可登录。"):Guard.detail);
            primary.setText(HomeState.action(running,web,has));
            manual.setVisibility(!web&&Guard.SKIPPED.equals(raw)&&has?View.VISIBLE:View.GONE);
            stop.setVisibility(web?View.VISIBLE:View.GONE);
            modeHint.setText(web?"网页模式运行中，直连设置暂不生效":running&&Guard.continuous?"每 30 秒检查一次，停止守护不会注销":"仅在 AUST_Student 下认证");
            handler.postDelayed(this,900);
        }
    };
    void updateAccount(){
        accountLine.setText(saved.isEmpty()?"添加账号":route.getSelectedItem().toString().split("  ")[0]+" · "+HomeState.mask(clean()));
        strategyLine.setText(!hasStrategy?"请选择":skip.isChecked()?"有网时跳过":"离线就重连");
    }
    void refreshFields(){
        try{
            JSONObject data=Vault.read(this);
            saved=data==null?"":data.getString("wifi");
            id.setText(data==null?"":data.getString("id"));
            pass.setText(data==null?"":data.getString("pass"));
            route.setSelection(data==null?0:data.getInt("route"));
            SharedPreferences prefs=Vault.prefs(this);
            hasStrategy=data!=null?data.has("skip"):prefs.contains("draftSkip");
            mode.clearCheck();
            if(hasStrategy){
                boolean useSkip=data==null?prefs.getBoolean("draftSkip",false):data.optBoolean("skip");
                mode.check(useSkip?skip.getId():priority.getId());
            }
            auto.setChecked(data==null?prefs.getBoolean("draftAuto",false):data.optBoolean("auto"));
        }catch(Exception e){
            saved="";id.setText("");pass.setText("");hasStrategy=false;
            mode.clearCheck();toast("无法读取旧账号，请重新设置");
        }
        updateAccount();
    }
    void editAccount(){
        refreshFields();
        if(Guard.running&&!Guard.web)auto.setChecked(Guard.continuous);
        editor.show();
        editor.getWindow().setLayout(Math.min(getResources().getDisplayMetrics().widthPixels-dp(24),dp(520)),-2);
        form.post(()->form.scrollTo(0,0));
    }
    void editPolicy(boolean onboarding){
        fromAccount=onboarding;
        if(!onboarding)refreshFields();
        policyHelp.setText(onboarding?"选择策略后返回账号确认。":saved.isEmpty()?"可先保存偏好，添加账号后生效。":
            Guard.running&&Guard.web?"保存偏好不会退出网页模式。":
            Guard.running?"保存后更新当前守护。关闭开关会停止守护，不会注销。":"保存后可在首页开启直连。");
        policyDialog.show();
        policyDialog.getWindow().setLayout(Math.min(getResources().getDisplayMetrics().widthPixels-dp(24),dp(520)),-2);
    }
    void applyPolicy(){
        if(mode.getCheckedRadioButtonId()==-1){toast("请选择校园网离线时的处理方式");return;}
        if(fromAccount){
            policyDialog.dismiss();
            begin();
            return;
        }
        try {
            boolean enabled=auto.isChecked(),useSkip=skip.isChecked();
            JSONObject data=Vault.read(this);
            if(data==null){
                Vault.prefs(this).edit().putBoolean("draftSkip",useSkip).putBoolean("draftAuto",enabled).apply();
            }else{
                Vault.save(this,data.put("auto",enabled).put("skip",useSkip));
                if(Guard.running&&!Guard.web&&!enabled)stopGuard();
            }
            policyDialog.dismiss();
            toast("已保存重连策略");
        }catch(Exception e){toast("无法保存策略，请检查账号设置");}
    }
    void background(){
        new AlertDialog.Builder(this).setTitle("后台运行")
            .setItems(new String[]{"后台锁定　·　最近任务","通知与省电设置"},(d,i)->{
                if(i==0)lockGuide();
                else new AlertDialog.Builder(this).setTitle("通知与省电设置")
                    .setMessage("允许通知和后台运行。如守护经常中断，请在电池设置中选择「无限制」。手机重启或强行停止后需重新开启守护。")
                    .setPositiveButton("应用信息",(a,w)->startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName()))))
                    .setNegativeButton("关闭",null).show();
            }).setNegativeButton("关闭",null).show();
    }
    void lockGuide(){
        LinearLayout panel=new LinearLayout(this);panel.setOrientation(LinearLayout.VERTICAL);
        panel.setPadding(dp(22),dp(8),dp(22),dp(16));
        label(panel,"手机品牌（可切换）",14,muted,false,0);
        Spinner brands=new Spinner(this);
        brands.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_spinner_dropdown_item,LockGuide.names));
        brands.setMinimumHeight(dp(48));add(panel,brands,4);
        int selected=LockGuide.match(Build.BRAND,Build.MANUFACTURER);
        brands.setSelection(selected);
        label(panel,"1   从屏幕底部上滑停顿，或点最近任务键。",15,ink,false,12);
        TextView steps=label(panel,"2   "+LockGuide.steps[selected],15,ink,false,12);
        brands.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener(){
            public void onItemSelected(AdapterView<?> a,View v,int i,long rowId){steps.setText("2   "+LockGuide.steps[i]);}
            public void onNothingSelected(AdapterView<?> a){}
        });
        label(panel,"3   查看卡片是否出现锁标记，或菜单是否变成「解锁」「停止保持打开」。",15,ink,false,12);
        label(panel,"不同系统版本入口可能不同。若没有锁定选项，可改用后台运行权限。锁定可减少一键清理的影响，无法保证一直运行。",13,muted,false,16);
        ScrollView list=new ScrollView(this);list.addView(panel);
        new AlertDialog.Builder(this).setTitle("后台锁定").setView(list).setPositiveButton("知道了",null).show();
    }
    void otherModes(){
        new AlertDialog.Builder(this).setTitle("网页登录")
            .setItems(new String[]{Guard.running&&Guard.site?"校方页面与守护设置":"校方页面守护",Guard.running&&Guard.web&&!Guard.site?"打开 Chrome 认证页":"Chrome 手动登录"},(d,i)->{
                if(i==0)setupSchool();else startWeb();
            }).setNegativeButton("取消",null).show();
    }
    void line(LinearLayout box){
        View v=new View(this);v.setBackgroundColor(0xffedf2f1);
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,dp(1));lp.leftMargin=dp(44);box.addView(v,lp);
    }
    TextView row(LinearLayout box,int symbol,String title,String detail,View.OnClickListener click){
        LinearLayout r=new LinearLayout(this);r.setGravity(Gravity.CENTER_VERTICAL);r.setMinimumHeight(dp(60));
        r.setPadding(0,dp(9),0,dp(9));r.setOnClickListener(click);r.setFocusable(true);
        r.setBackgroundResource(android.R.drawable.list_selector_background);
        Mark mark=new Mark(this,symbol,green);
        FrameLayout tile=new FrameLayout(this);tile.setBackground(bg(pale,11));
        tile.addView(mark,new FrameLayout.LayoutParams(dp(21),dp(21),Gravity.CENTER));
        r.addView(tile,dp(34),dp(34));
        TextView name=new TextView(this);name.setText(title);name.setTextColor(ink);name.setTextSize(16);
        name.setPadding(dp(11),0,dp(3),0);r.addView(name,new LinearLayout.LayoutParams(0,-2,1));
        TextView hint=new TextView(this);hint.setText(detail);hint.setTextSize(13);hint.setTextColor(muted);
        hint.setMaxWidth(dp(146));hint.setGravity(Gravity.END);r.addView(hint);
        r.addView(new Mark(this,6,0xff8ca19f),dp(20),dp(20));add(box,r,0);return hint;
    }
    LinearLayout group(){
        LinearLayout b=card(Color.WHITE);b.setPadding(dp(16),dp(3),dp(13),dp(3));return b;
    }
    int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
    GradientDrawable bg(int color,int radius){
        GradientDrawable d=new GradientDrawable();d.setColor(color);d.setCornerRadius(dp(radius));return d;
    }
    void add(LinearLayout box,View v,int margin){
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);lp.topMargin=dp(margin);box.addView(v,lp);
    }
    TextView label(LinearLayout box,String s,int size,int color,boolean bold,int space){
        TextView t=new TextView(this);t.setText(s);t.setTextSize(size);t.setTextColor(color);
        if(bold)t.setTypeface(Typeface.DEFAULT_BOLD);
        t.setLineSpacing(dp(2),1);add(box,t,space);return t;
    }
    LinearLayout card(int color){
        LinearLayout b=new LinearLayout(this);b.setOrientation(LinearLayout.VERTICAL);
        b.setBackground(bg(color,22));b.setPadding(dp(20),dp(18),dp(20),dp(20));add(root,b,16);return b;
    }
    EditText field(LinearLayout b,String hint,int type){
        EditText e=new EditText(this);e.setInputType(type);e.setSingleLine(true);
        e.setTextColor(ink);e.setTextSize(16);e.setHint(hint);e.setHintTextColor(0xff647879);
        e.setBackground(bg(0xfff1f5f4,12));e.setPadding(dp(14),dp(14),dp(14),dp(14));
        e.setSaveEnabled(false);add(b,e,8);return e;
    }
    Button button(LinearLayout b,String title,boolean filled,View.OnClickListener act){
        Button v=new Button(this);v.setText(title);v.setAllCaps(false);v.setTextSize(16);
        v.setBackground(bg(filled?green:pale,14));v.setTextColor(filled?Color.WHITE:green);
        v.setMinHeight(dp(50));v.setOnClickListener(act);add(b,v,12);return v;
    }
    public void onCreate(Bundle state){
        super.onCreate(state);
        ScrollView scroll=new ScrollView(this);
        if(Build.VERSION.SDK_INT>=35) scroll.setOnApplyWindowInsetsListener((v,w)->{
            android.graphics.Insets a=w.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());
            v.setPadding(a.left,a.top,a.right,a.bottom);return w;
        });
        root=new LinearLayout(this);root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(18),dp(22),dp(18),dp(32));root.setFocusableInTouchMode(true);
        scroll.addView(root);setContentView(scroll);
        LinearLayout top=new LinearLayout(this);top.setGravity(Gravity.CENTER_VERTICAL);add(root,top,0);
        TextView brand=new TextView(this);brand.setText("AUST-Flow");brand.setTextSize(26);brand.setTypeface(Typeface.DEFAULT_BOLD);brand.setTextColor(ink);
        top.addView(brand,new LinearLayout.LayoutParams(0,-2,1));
        TextView tag=new TextView(this);tag.setText("安徽理工大学");tag.setTextSize(13);tag.setTextColor(muted);top.addView(tag);
        LinearLayout hero=card(ink);
        GradientDrawable heroFill=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{0xff102f35,0xff075a51});
        heroFill.setCornerRadius(dp(24));hero.setBackground(heroFill);
        LinearLayout head=new LinearLayout(this);head.setGravity(Gravity.CENTER_VERTICAL);add(hero,head,0);
        badge=new TextView(this);badge.setTextSize(14);badge.setTypeface(Typeface.DEFAULT_BOLD);
        head.addView(badge,new LinearLayout.LayoutParams(0,-2,1));
        head.addView(new Mark(this,0,0xff91f2cb),dp(35),dp(35));
        status=label(hero,"",26,Color.WHITE,true,8);
        summary=label(hero,"",14,0xffcce6e2,false,5);
        primary=button(hero,"",false,v->{
            if(Guard.running&&!Guard.web)stopGuard();
            else if(saved.isEmpty())editAccount();
            else if(!hasStrategy)editPolicy(false);
            else resumeSaved();
        });
        primary.setBackground(bg(0xffadf4d5,16));primary.setTextColor(ink);primary.setTypeface(Typeface.DEFAULT_BOLD);
        manual=button(hero,"仅本次尝试校园网认证",false,v->{
            new AlertDialog.Builder(this).setTitle("使用已保存的账号认证一次？")
                .setMessage("本次忽略安卓的联网判断。仅在 AUST_Student 下且网关仍显示离线时通过 HTTP 提交。不会更改重连偏好。")
                .setNegativeButton("取消",null).setPositiveButton("确认",(d,w)->{
                    try{
                        JSONObject previous=Vault.read(this);
                        if(previous==null||!previous.getString("id").equals(clean())||
                            !previous.getString("pass").equals(pass.getText().toString())||
                            previous.getInt("route")!=route.getSelectedItemPosition()){
                            toast("账号或出口已修改，请先保存");return;
                        }
                        if(!Guard.SKIPPED.equals(Guard.title)){toast("网络状态已变化，请重新检测");return;}
                        startForegroundService(new Intent(this,Guard.class).putExtra("manual",true)
                            .putExtra("auto",Guard.running&&previous.optBoolean("auto")));
                    }catch(Exception e){toast("请重新保存并检测");}
                }).show();
        });
        stop=button(hero,"停止网页守护",false,v->stopGuard());
        modeHint=label(root,"",13,muted,false,10);modeHint.setGravity(Gravity.CENTER);
        LinearLayout personal=group();
        accountLine=row(personal,1,"账号","",v->editAccount());line(personal);
        strategyLine=row(personal,2,"重连策略","",v->editPolicy(false));
        LinearLayout tools=group();
        row(tools,0,"Wi-Fi 设置","AUST_Student",v->startActivity(new Intent(Settings.ACTION_WIFI_SETTINGS)));line(tools);
        row(tools,3,"网页登录","校方页面 / Chrome",v->otherModes());line(tools);
        row(tools,4,"诊断日志","查看与导出",v->showHistory());line(tools);
        editor=new Dialog(this,android.R.style.Theme_Material_Light_Dialog_NoActionBar);
        editor.getWindow().setBackgroundDrawable(new android.graphics.drawable.ColorDrawable(Color.TRANSPARENT));
        editor.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
        editor.getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        editor.getWindow().setElevation(0f);
        form=new ScrollView(this);editor.setContentView(form);
        form.setClipToOutline(true);form.setOverScrollMode(View.OVER_SCROLL_NEVER);
        form.setVerticalScrollBarEnabled(false);
        LinearLayout b=new LinearLayout(this);b.setOrientation(LinearLayout.VERTICAL);b.setPadding(dp(22),dp(20),dp(22),dp(20));
        b.setFocusableInTouchMode(true);form.setBackground(bg(Color.WHITE,24));form.addView(b);
        editor.setOnDismissListener(d->refreshFields());
        label(b,"校园网账号",21,ink,true,0);
        label(b,"保存会切换至应用直连。",13,muted,false,4);
        label(b,"认证出口",15,ink,true,14);
        route=new Spinner(this);
        route.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_spinner_dropdown_item,
            new String[]{"学生移动  @cmcc","学生电信  @aust","学生联通  @unicom","教职工  @jzg","访客  @guest"}));
        route.setMinimumHeight(dp(48));add(b,route,4);
        label(b,"账号",15,ink,true,10);
        id=field(b,"学号、工号或访客手机号",InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
        label(b,"密码",15,ink,true,14);
        pass=field(b,"校园网密码或访客密码",InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_PASSWORD);
        pass.setTransformationMethod(android.text.method.PasswordTransformationMethod.getInstance());
        policyDialog=new Dialog(this,android.R.style.Theme_Material_Light_Dialog_NoActionBar);
        policyDialog.getWindow().setBackgroundDrawable(new android.graphics.drawable.ColorDrawable(Color.TRANSPARENT));
        policyDialog.getWindow().setElevation(0f);
        ScrollView policyScroll=new ScrollView(this);policyScroll.setBackground(bg(Color.WHITE,24));
        policyScroll.setClipToOutline(true);policyDialog.setContentView(policyScroll);
        LinearLayout options=new LinearLayout(this);options.setOrientation(LinearLayout.VERTICAL);
        options.setPadding(dp(22),dp(20),dp(22),dp(22));policyScroll.addView(options);
        label(options,"重连策略",21,ink,true,0);
        policyHelp=label(options,"",13,muted,false,6);
        auto=new Switch(this);auto.setText("后台自动重连");auto.setTextColor(ink);
        auto.setTextSize(16);auto.setMinHeight(dp(48));add(options,auto,10);
        label(options,"开启后约每 30 秒检查一次。关闭时，保存账号只检测一次。",13,muted,false,0);
        label(options,"校园网离线时",15,ink,true,16);
        mode=new RadioGroup(this);add(options,mode,4);
        skip=option("已有网络可用时跳过认证");
        priority=option("网关离线就重连（即使系统显示有网）");
        button(options,"确认策略",true,v->applyPolicy());
        button(options,"取消",false,v->policyDialog.cancel());
        policyDialog.setOnCancelListener(d->{if(fromAccount)mode.clearCheck();});
        policyDialog.setOnDismissListener(d->{if(!fromAccount)refreshFields();});
        label(b,"仅连接 AUST_Student 时生效。学校网关使用 HTTP 明文认证，请确认网络可信。",13,muted,false,6);
        connect=button(b,"保存并检测",true,v->begin());
        row(tools,5,"后台运行","锁定与省电",v->background());
        TextView version=label(root,"AUST-Flow   ·   1.4.1",12,muted,false,18);version.setGravity(Gravity.CENTER);
        handleWebIntent(getIntent());
        button(b,"取消",false,v->editor.dismiss());
        Button clearButton=button(b,"清除本机数据",false,v->new AlertDialog.Builder(this).setTitle("清除账号并停止守护？")
            .setMessage("将清除本机账号、应用内网页数据和日志，不会注销校园网。").setNegativeButton("取消",null)
            .setPositiveButton("清除",(dialog,w)->{
                stopGuard();
                try{
                    android.webkit.CookieManager.getInstance().removeAllCookies(null);
                    android.webkit.WebStorage.getInstance().deleteAllData();
                    android.webkit.WebView empty=new android.webkit.WebView(this);empty.clearCache(true);empty.destroy();
                }catch(Exception ignored){}
                History.clear(this);Vault.prefs(this).edit().clear().apply();id.setText("");pass.setText("");saved="";mode.clearCheck();auto.setChecked(false);route.setSelection(0);editor.dismiss();
            }).show());
        clearButton.setTextColor(0xffaa3b32);
        clearButton.setStateListAnimator(null);
        clearButton.setElevation(0f);clearButton.setTranslationZ(0f);
        clearButton.setOutlineProvider(null);
        clearButton.setBackground(new android.graphics.drawable.RippleDrawable(
            android.content.res.ColorStateList.valueOf(0x20aa3b32),bg(0xfffff3f1,14),bg(Color.WHITE,14)));
        refreshFields();
    }
    void resumeSaved(){
            if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)!=PackageManager.PERMISSION_GRANTED){
                toast("请在应用设置中允许精确位置");
                startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName())));
                return;
            }
            try {
                if(!hasStrategy){editPolicy(false);return;}
                JSONObject previous=Vault.read(this);
                if(previous==null)throw new Exception();
                if(!clean().equals(previous.getString("id")) || !pass.getText().toString().equals(previous.getString("pass"))
                    ||route.getSelectedItemPosition()!=previous.getInt("route")){
                    toast("账号、密码或出口已修改，请在账号设置中保存");return;
                }
                Vault.save(this,previous.put("wifi",Policy.CAMPUS).put("skip",skip.isChecked()).put("auto",true));
                auto.setChecked(true);
                startGuard(true);
            } catch(Exception e){toast("无法恢复，请重新保存配置");}
    }
    void handleWebIntent(Intent intent){
        if("cn.austflow.mobile.OPEN_WEB".equals(intent.getAction()) && Guard.running && Guard.web && Guard.WEB.equals(Guard.title)){
            intent.setAction(null);
            openWeb();
        }
    }
    protected void onNewIntent(Intent i){super.onNewIntent(i);handleWebIntent(i);}
    void openWeb(){
        if(!Policy.matches(Guard.ssid(this))){toast("请先连接 AUST_Student 并开启定位");return;}
        Intent page=new Intent(Intent.ACTION_VIEW,Uri.parse(Portal.HOST+"/"));
        try{startActivity(page.setPackage("com.android.chrome"));}
        catch(ActivityNotFoundException e){
            try{startActivity(page.setPackage(null));}catch(Exception missing){toast("请使用系统弹出的校园网认证页");}
        }catch(Exception e){toast("请使用系统弹出的校园网认证页");}
    }
    void setupSchool(){
        if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)!=PackageManager.PERMISSION_GRANTED){
            requestPermissions(new String[]{Manifest.permission.ACCESS_COARSE_LOCATION,Manifest.permission.ACCESS_FINE_LOCATION},5);return;
        }
        LinearLayout panel=new LinearLayout(this);panel.setOrientation(LinearLayout.VERTICAL);
        panel.setPadding(dp(22),dp(8),dp(22),dp(8));
        label(panel,"开启会暂停应用直连。首次在应用内的学校页面登录。若网页提供「自动登录」，可自行勾选。仅记住密码可能仍需手动点登录。",15,ink,false,0);
        label(panel,"学校页面通过 HTTP 加载，可能在本机保存登录信息。请确认是可信的 AUST_Student。同名热点可能被冒充。",13,muted,false,10);
        SharedPreferences p=Vault.prefs(this);
        CheckBox reload=new CheckBox(this);reload.setText("掉线后在后台重载一次校方页面");
        reload.setChecked(p.getBoolean("siteRefresh",false));add(panel,reload,10);
        CheckBox ifOnline=new CheckBox(this);ifOnline.setText("系统显示有网时跳过重载");
        ifOnline.setChecked(p.getBoolean("siteSkip",false));add(panel,ifOnline,4);
        label(panel,"只加载学校页面，不会点击按钮或填写密码。守护期间约每 30 秒检查一次。",13,muted,false,4);
        ScrollView wrapper=new ScrollView(this);wrapper.addView(panel);
        new AlertDialog.Builder(this).setTitle("校方页面守护").setView(wrapper)
            .setNegativeButton("取消",null).setPositiveButton("启用并打开",(d,w)->{
                p.edit().putBoolean("siteRefresh",reload.isChecked()).putBoolean("siteSkip",ifOnline.isChecked()).apply();
                try{
                    startForegroundService(new Intent(this,Guard.class).putExtra("webOnly",true).putExtra("site",true).putExtra("auto",true));
                    if(Build.VERSION.SDK_INT>=33&&checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)
                        requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS},6);
                    else showSchool();
                }catch(Exception e){toast("无法开启，请检查定位及系统 WebView");}
            }).show();
    }
    void showSchool(){
        if(School.ready(this))startActivity(new Intent(this,School.class));
        else toast("请将 AUST_Student 设为默认网络后打开校方页面");
    }
    void startWeb(){
        if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)!=PackageManager.PERMISSION_GRANTED){
            requestPermissions(new String[]{Manifest.permission.ACCESS_COARSE_LOCATION,Manifest.permission.ACCESS_FINE_LOCATION},3);return;
        }
        if(Guard.running&&Guard.web&&!Guard.site){openWeb();return;}
        new AlertDialog.Builder(this).setTitle("开启网页模式？")
            .setMessage("应用停止直连登录，只在 AUST_Student 下查询状态。若已连接，会打开 Chrome。若系统已弹出学校网页，可直接在该页登录。首页可切回自动登录。")
            .setNegativeButton("取消",null).setPositiveButton("开启",(d,w)->{
                try{
                    startForegroundService(new Intent(this,Guard.class).putExtra("webOnly",true).putExtra("auto",true));
                    if(Build.VERSION.SDK_INT>=33&&checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED){
                        requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS},4);
                    }else if(Policy.matches(Guard.ssid(this)))openWeb();
                }catch(Exception e){toast("无法开启网页模式，请检查定位权限");}
            }).show();
    }
    protected void onResume(){
        super.onResume();render.run();
        if(Guard.running&&Guard.web){
            try{startService(new Intent(this,Guard.class).setAction(Guard.RECHECK));}catch(Exception ignored){}
        }
    }
    protected void onPause(){handler.removeCallbacks(render);super.onPause();}
    protected void onDestroy(){
        if(policyDialog!=null){policyDialog.setOnDismissListener(null);policyDialog.dismiss();}
        if(editor!=null){editor.setOnDismissListener(null);editor.dismiss();}
        super.onDestroy();
    }
    void showHistory(){
        TextView body=new TextView(this);
        body.setText(History.read(this));body.setTextSize(13);body.setTextColor(ink);
        body.setPadding(dp(20),dp(10),dp(20),dp(12));
        ScrollView list=new ScrollView(this);list.addView(body);
        new AlertDialog.Builder(this).setTitle("诊断日志 · 仅保存在本机").setView(list)
            .setPositiveButton("导出 TXT",(d,w)->{
                try {
                    Intent file=new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
                        .setType("text/plain").putExtra(Intent.EXTRA_TITLE,"AUST-Flow-"+System.currentTimeMillis()+".txt");
                    startActivityForResult(file,81);
                }catch(Exception e){toast("无法打开系统文件选择器");}
            })
            .setNegativeButton("关闭",null)
            .setNeutralButton("清空",(d,w)->new AlertDialog.Builder(this).setTitle("清空本机诊断日志？")
                .setNegativeButton("取消",null).setPositiveButton("清空",(a,b)->History.clear(this)).show()).show();
        list.post(()->list.fullScroll(View.FOCUS_DOWN));
    }
    protected void onActivityResult(int request,int result,Intent data){
        super.onActivityResult(request,result,data);
        if(request!=81||result!=RESULT_OK||data==null||data.getData()==null)return;
        Uri destination=data.getData();
        String snapshot=History.read(this);
        new Thread(()->{
            try(java.io.OutputStream stream=getContentResolver().openOutputStream(destination,"wt")){
                stream.write(snapshot.getBytes("UTF-8"));
            }catch(Exception e){runOnUiThread(()->toast("导出失败，请重新选择保存位置"));return;}
            runOnUiThread(()->toast("已导出日志"));
        }).start();
    }
    void stopGuard(){
        History.log(this,"应用内停止守护");
        Guard.disarm(this);
        stopService(new Intent(this,Guard.class));
        Guard.title="已停止守护";Guard.detail="当前连接不会被注销。";
    }
    void toast(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
    String clean(){return id.getText().toString().trim().split("@",-1)[0].trim();}
    RadioButton option(String text){
        RadioButton r=new RadioButton(this);r.setId(View.generateViewId());r.setText(text);
        r.setMinHeight(dp(48));r.setTextColor(ink);r.setTextSize(15);mode.addView(r);return r;
    }
    void begin(){
        if(clean().isEmpty()){id.setError("请输入账号");return;}
        if(pass.length()==0){pass.setError("请输入密码");return;}
        if(mode.getCheckedRadioButtonId()==-1){editPolicy(true);return;}
        if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)!=PackageManager.PERMISSION_GRANTED){
            new AlertDialog.Builder(this).setTitle("允许识别校园 Wi-Fi")
                .setMessage("Android 要求开启定位并允许精确位置才能读取 Wi-Fi 名称。应用仅用它匹配网络，不读取坐标。请选择「使用应用时允许」。")
                .setNegativeButton("取消",null).setPositiveButton("继续",(d,w)->requestPermissions(
                    new String[]{Manifest.permission.ACCESS_COARSE_LOCATION,Manifest.permission.ACCESS_FINE_LOCATION},1)).show();
            return;
        }
        confirm();
    }
    public void onRequestPermissionsResult(int r,String[] p,int[] grants){
        super.onRequestPermissionsResult(r,p,grants);
        if(r==6){showSchool();return;}
        if(r==5){
            if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED)setupSchool();
            else toast("请允许精确位置以核对学生网");return;
        }
        if(r==4){if(Policy.matches(Guard.ssid(this)))openWeb();return;}
        if(r==3){
            if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED)startWeb();
            else toast("请允许精确位置以核对校园 Wi-Fi");return;
        }
        if(r==1){
            if(checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED)confirm();
            else new AlertDialog.Builder(this).setMessage("需允许精确位置才能确认 Wi-Fi 名称。")
                .setPositiveButton("应用设置",(d,w)->startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName()))))
                .setNegativeButton("取消",null).show();
        }
    }
    void confirm(){
        String name=Policy.CAMPUS;
        new AlertDialog.Builder(this).setTitle("确认校园 Wi-Fi")
            .setMessage("网络名称："+name+"\n认证出口："+route.getSelectedItem()+"\n\n请核实这是学校的网络。仅在该 Wi-Fi 下，网关确认离线且符合所选策略时，密码才会通过 HTTP 明文发送至 10.255.0.19。"+(auto.isChecked()?"守护期间会在同名网络自动重连。":"本次只检测一次。"))
            .setNegativeButton("取消",null).setPositiveButton("确认检测",(d,w)->save(name)).show();
    }
    void save(String name){
        if(!Policy.matches(name))return;
        try {
            Vault.save(this,new JSONObject().put("id",clean()).put("pass",pass.getText().toString())
                .put("wifi",name).put("skip",skip.isChecked()).put("route",route.getSelectedItemPosition()).put("auto",auto.isChecked()));
            saved=name;
            startGuard(auto.isChecked());
            editor.dismiss();
        }catch(Exception e){toast("未能保存或启动，请检查系统安全设置和权限。");}
    }
    void startGuard(boolean enabled){
            startForegroundService(new Intent(this,Guard.class).putExtra("auto",enabled));
            if(Build.VERSION.SDK_INT>=33 && enabled && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)
                requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS},2);
    }
}

