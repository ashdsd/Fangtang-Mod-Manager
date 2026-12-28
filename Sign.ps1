param([Parameter(Mandatory=$true)][string]$File)
$ErrorActionPreference='Stop'
$keyFile=Join-Path $env:LOCALAPPDATA 'FangtangSigning/author.bin'
$ecdsa=[Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
$scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
if(Test-Path $keyFile){
 $plain=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($keyFile),$null,$scope)
 $used=0
 $ecdsa.ImportPkcs8PrivateKey($plain,[ref]$used)
}else{
 if(Test-Path "$PSScriptRoot/public.key"){throw '原发布密钥不可用'}
 New-Item -ItemType Directory -Force (Split-Path $keyFile) | Out-Null
 [IO.File]::WriteAllBytes($keyFile,[Security.Cryptography.ProtectedData]::Protect($ecdsa.ExportPkcs8PrivateKey(),$null,$scope))
 [IO.File]::WriteAllBytes("$PSScriptRoot/public.key",$ecdsa.ExportSubjectPublicKeyInfo())
}
$bytes=[IO.File]::ReadAllBytes((Resolve-Path $File).Path)
$sig=$ecdsa.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256)
[IO.File]::WriteAllText((Resolve-Path $File).Path+'.sig',[Convert]::ToBase64String($sig))
$ecdsa.Dispose()