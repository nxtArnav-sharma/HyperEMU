param([string]$Folder="App")
$ErrorActionPreference="Stop"
$key=[System.Security.Cryptography.RSA]::Create(3072)
try {
 $req=[System.Security.Cryptography.X509Certificates.CertificateRequest]::new("CN=HyperEmu Local Build",$key,[System.Security.Cryptography.HashAlgorithmName]::SHA256,[System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
 $oids=[System.Security.Cryptography.OidCollection]::new()
 [void]$oids.Add([System.Security.Cryptography.Oid]::new("1.3.6.1.5.5.7.3.3"))
 $req.CertificateExtensions.Add([System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($oids,$true))
 $req.CertificateExtensions.Add([System.Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new([System.Security.Cryptography.X509Certificates.X509KeyUsageFlags]::DigitalSignature,$true))
 $cert=$req.CreateSelfSigned([DateTimeOffset]::Now.AddMinutes(-10),[DateTimeOffset]::Now.AddYears(2))
 $temp=Join-Path $env:TEMP ([guid]::NewGuid().ToString()+".pfx")
 $password=[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
 [IO.File]::WriteAllBytes($temp,$cert.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx,$password))
 $sign="C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\signtool.exe"
 & $sign sign /fd SHA256 /f $temp /p $password "$Folder\HyperEmu.exe" "$Folder\HyperEmu.dll"
 if($LASTEXITCODE -ne 0){throw "Signature failed"}
 foreach($file in @("HyperEmu.exe","HyperEmu.dll")){
 $a=Get-AuthenticodeSignature -LiteralPath (Join-Path $Folder $file)
 if($a.SignerCertificate.Thumbprint -ne $cert.Thumbprint){throw "Signer mismatch"}
 "$file $($a.Status) $($a.SignerCertificate.Subject)"
 }
} finally {
 if($temp -and (Test-Path -LiteralPath $temp)){Remove-Item -LiteralPath $temp}
 if($cert){$cert.Dispose()}
 $key.Dispose()
}
