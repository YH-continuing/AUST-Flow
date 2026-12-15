param(
 [string]$Jdk=$env:JAVA_HOME,
 [string]$Tools="$env:ANDROID_HOME\build-tools\35.0.0",
 [string]$Platform="$env:ANDROID_HOME\platforms\android-35",
 [string]$SigningDir="$PSScriptRoot\signing"
)
$ErrorActionPreference="Stop"
function Invoke-Checked([string]$File, [string[]]$Arguments){
 & $File @Arguments
 if($LASTEXITCODE -ne 0){throw "$File failed: $LASTEXITCODE"}
}
Push-Location $PSScriptRoot
try {
 $jar="$Platform\android.jar"
 $out="build\"+[guid]::NewGuid().ToString('N')
 New-Item -Type Directory "$out\classes","$out\dex" -Force | Out-Null
 Invoke-Checked "$Tools\aapt2.exe" @("compile","--dir","res","-o","$out\res.zip")
 Invoke-Checked "$Tools\aapt2.exe" @("link","-o","$out\base.apk","-I",$jar,"--manifest","AndroidManifest.xml","--java","$out","$out\res.zip")
 $files=(Get-ChildItem src,$out -Recurse -Filter *.java).FullName
 Invoke-Checked "$Jdk\bin\javac.exe" (@("-encoding","UTF-8","-source","8","-target","8","-bootclasspath","$Tools\core-lambda-stubs.jar;$jar","-d","$out\classes")+$files)
 Invoke-Checked "$Jdk\bin\jar.exe" @("cf","$out\code.jar","-C","$out\classes",".")
 Invoke-Checked "$Jdk\bin\java.exe" @("-cp","$Tools\lib\d8.jar","com.android.tools.r8.D8","--release","--lib",$jar,"--min-api","26","--output","$out\dex","$out\code.jar")
 Invoke-Checked "$Jdk\bin\jar.exe" @("uf","$out\base.apk","-C","$out\dex","classes.dex")
 Invoke-Checked "$Tools\zipalign.exe" @("-f","4","$out\base.apk","$out\aligned.apk")
 $key="$SigningDir\mobile.p12"
 $pw="$SigningDir\password.txt"
 if(!(Test-Path $key)){
    New-Item -Type Directory $SigningDir -Force | Out-Null
    $random=New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($random)
    [Convert]::ToBase64String($random) | Set-Content $pw -Encoding ascii
    Invoke-Checked "$Jdk\bin\keytool.exe" @("-genkeypair","-alias","mobile","-keystore",$key,"-storetype","PKCS12","-storepass:file",$pw,"-keypass:file",$pw,"-keyalg","RSA","-keysize","3072","-validity","10000","-dname","CN=AUST-Flow Personal Android")
 }
 $signer="$Tools\lib\apksigner.jar"
 Invoke-Checked "$Jdk\bin\java.exe" @("-jar",$signer,"sign","--ks",$key,"--ks-pass","file:$pw","--out","build\AUST-Flow.apk","$out\aligned.apk")
 Invoke-Checked "$Jdk\bin\java.exe" @("-jar",$signer,"verify","--verbose","--print-certs","build\AUST-Flow.apk")
} finally {Pop-Location}
