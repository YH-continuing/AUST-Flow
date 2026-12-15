package cn.austflow.mobile;

import android.content.*;
import android.security.keystore.*;
import android.util.Base64;
import java.security.KeyStore;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;
import org.json.JSONObject;

final class Vault {
    static final String KEY="flow1";
    static SharedPreferences prefs(Context c){
        return c.getSharedPreferences("private",0);
    }
    static synchronized SecretKey key() throws Exception {
        KeyStore store=KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        if(store.containsAlias(KEY)) return (SecretKey)store.getKey(KEY,null);
        KeyGenerator g=KeyGenerator.getInstance("AES","AndroidKeyStore");
        g.init(new KeyGenParameterSpec.Builder(KEY,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes("GCM").setEncryptionPaddings("NoPadding").build());
        return g.generateKey();
    }
    static void save(Context c,JSONObject data) throws Exception {
        Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE,key());
        String body=Base64.encodeToString(cipher.doFinal(data.toString().getBytes("UTF-8")),2);
        prefs(c).edit().putString("data",body).putString("iv",Base64.encodeToString(cipher.getIV(),2)).apply();
    }
    static JSONObject read(Context c) throws Exception {
        SharedPreferences p=prefs(c);
        if(!p.contains("data")) return null;
        Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.DECRYPT_MODE,key(),new GCMParameterSpec(128,Base64.decode(p.getString("iv",""),2)));
        return new JSONObject(new String(cipher.doFinal(Base64.decode(p.getString("data",""),2)),"UTF-8"));
    }
}
