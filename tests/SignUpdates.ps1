param([string]$Folder,[switch]$Initialize)
$ErrorActionPreference='Stop'
$c=New-Object System.Security.Cryptography.CspParameters(24)
$c.KeyContainerName='735.Connect.Release.2'
$c.Flags=[System.Security.Cryptography.CspProviderFlags]::UseNonExportableKey
if(!$Initialize){$c.Flags=[System.Security.Cryptography.CspProviderFlags]::UseExistingKey}
$r=New-Object System.Security.Cryptography.RSACryptoServiceProvider(3072,$c)
try{
 $public=[Convert]::ToBase64String($r.ExportParameters($false).Modulus)
 if($Initialize){return $public}
 if(!(Get-Content "$PSScriptRoot\..\src\Updates.cs" -Raw).Contains($public)){throw 'Unexpected release key'}
 $zip=@(Get-ChildItem -LiteralPath $Folder -File -Filter '735-Connect-v*-Windows.zip')
 if($zip.Count -ne 1 -or $zip[0].Name -cnotmatch '^735-Connect-(v\d+\.\d+\.\d+(?:-beta\.\d+)?)-Windows\.zip$'){throw 'Expected one 735 Connect Windows ZIP'}
 $tag=$Matches[1]
 $legacy="Changan-App-Installer-$tag.zip"
 $transition=$tag -ceq 'v2.3.0-beta.2'
 $names=@($zip[0].Name,'Changan735-linux-x64.tar.gz',('changan735_'+$tag.Substring(1).Replace('-beta.','-')+'_amd64.deb'))
 $packages=@(Get-ChildItem -LiteralPath $Folder -File | Where-Object Extension -in '.zip','.gz','.deb')
 foreach($file in $packages){
  if($names -cnotcontains $file.Name -and !($transition -and $file.Name -ceq $legacy)){throw "Unexpected package $($file.Name)"}
 }
 foreach($name in $names){if($packages.Name -cnotcontains $name){throw "Missing $name"}}
 # Only the 2.2.5 Windows client requires the old download name for this transition.
 if($transition){
  $aliasPath=Join-Path $Folder $legacy
  if(!(Test-Path -LiteralPath $aliasPath)){[IO.File]::Copy($zip[0].FullName,$aliasPath)}
  if((Get-FileHash -LiteralPath $aliasPath).Hash -ne (Get-FileHash -LiteralPath $zip[0].FullName).Hash){throw 'Windows compatibility ZIP differs from the original'}
  $names+=$legacy
 }
 $lines=@($tag)
 $files=foreach($name in $names){Get-Item -LiteralPath (Join-Path $Folder $name)}
 foreach($f in $files){$lines+=(Get-FileHash $f.FullName).Hash.ToLowerInvariant()+' '+$f.Length+' '+$f.Name}
 $data=[Text.Encoding]::ASCII.GetBytes(($lines -join [char]10))
 [IO.File]::WriteAllBytes((Join-Path $Folder 'updates.txt'),$data)
 [IO.File]::WriteAllBytes((Join-Path $Folder 'updates.sig'),$r.SignData($data,'SHA256'))
}finally{$r.Dispose()}
