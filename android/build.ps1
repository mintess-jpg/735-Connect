$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:JAVA_HOME=(Resolve-Path 'sdk/jdk-*').Path
$env:PATH="$env:JAVA_HOME\bin;$env:PATH"
$bt=(Resolve-Path 'sdk/android-15').Path
$api=(Resolve-Path 'sdk/android-35/android.jar').Path
function CheckResult {if($LASTEXITCODE){throw "Build failed $LASTEXITCODE"}}
New-Item -Type Directory -Force out/classes|Out-Null
if(!(Test-Path assets/cert.jks)){Write-Warning 'Optional Changan signing key not provided'}
if((Get-FileHash sdk/apksig.jar).Hash -ne '632690BF641B429DCB31650E6B2F6A2E87C4AC8AFD45A6BA3CBC99FB1612178F'){throw 'Check apksig 4.2.2'} 
& "$bt/aapt.exe" package -f -m -J out -M AndroidManifest.xml -S res -A assets -I $api -F out/base.apk
CheckResult
javac -encoding UTF-8 --release 8 -classpath "$api;sdk/apksig.jar" -d out/classes src/ApkPull.java src/Popup.java src/Controls.java src/Lang.java src/Updates.java src/ZonePicker.java src/Safezone.java src/Catalog.java src/Store.java src/Installer.java src/SignPage.java src/Signer.java src/Main.java src/Bridge.java out/az/mintess/connect735/R.java
CheckResult
jar cf out/code.jar -C out/classes .
CheckResult
java -cp "$bt/lib/d8.jar" com.android.tools.r8.D8 --min-api 28 --lib $api --output out out/code.jar sdk/apksig.jar
CheckResult
Push-Location out
& "$bt/aapt.exe" add base.apk classes.dex
CheckResult
Pop-Location
& "$bt/zipalign.exe" -f 4 out/base.apk out/aligned.apk
CheckResult
if(!(Test-Path sdk/alpha.jks)){
 $env:STORE_PASS=[guid]::NewGuid().ToString('N')
 Set-Content sdk/alpha.pass $env:STORE_PASS -Encoding ascii
 keytool -genkeypair -keystore sdk/alpha.jks -storepass:env STORE_PASS -alias mobile -keyalg RSA -keysize 3072 -validity 10000 -dname 'CN=735 Connect Mobile Alpha'
 CheckResult
}
$apk='735-Connect-Mobile-v2.3.0-beta.3.apk'
java -jar "$bt/lib/apksigner.jar" sign --ks sdk/alpha.jks --ks-pass file:sdk/alpha.pass --out $apk out/aligned.apk
CheckResult
java -jar "$bt/lib/apksigner.jar" verify --verbose $apk
CheckResult
& "$bt/aapt.exe" dump badging $apk|Select-String '^package:|^sdkVersion|^launchable-activity'
