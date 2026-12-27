param([Parameter(Mandatory=$true)][string]$Sample)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:PATH="$(Resolve-Path sdk/jdk-*)\bin;$env:PATH"
$cp='out/test;out/classes;sdk/apksig.jar;sdk/android-35/android.jar'
javac --release 8 -encoding UTF-8 -cp $cp -d out/test tests/UsbDeviceConnection.java tests/UsbInterface.java tests/UsbEndpoint.java tests/SystemClock.java tests/Simulation.java tests/InstallTest.java
if($LASTEXITCODE){throw 'compile'}
java -cp $cp az.mintess.connect735.Simulation
if($LASTEXITCODE){throw 'shell'}
java -cp $cp az.mintess.connect735.InstallTest $Sample
if($LASTEXITCODE){throw 'sign/sync'}
java -jar sdk/android-15/lib/apksigner.jar verify --min-sdk-version 28 --verbose --print-certs out/test-signed.apk |Select-String 'v2 scheme|Signer #1 certificate DN|ERROR'
if($LASTEXITCODE){throw 'verify'}

