# Prints the hash of a password in the format of CatholicConnect.Unified.HashEncryption.HashPassword
# (v1.<iterations>.<salt base64>.<hash base64>, PBKDF2-SHA256, 600,000 iterations, 16-byte salt, 32-byte hash), for
# 001_dbo_FirstDioceseAdministrator.sql. The password is read without echo and is never written anywhere.
$ErrorActionPreference = 'Stop'
$secure = Read-Host -Prompt 'Password (at least 8 characters)' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    if ($password.Length -lt 8) { throw 'The password must have at least 8 characters.' }
    $iterations = 600000
    $salt = New-Object byte[] 16
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($salt)
    $pbkdf2 = New-Object Security.Cryptography.Rfc2898DeriveBytes($password, $salt, $iterations, [Security.Cryptography.HashAlgorithmName]::SHA256)
    $hash = $pbkdf2.GetBytes(32)
    $pbkdf2.Dispose()
    Write-Output ('v1.{0}.{1}.{2}' -f $iterations, [Convert]::ToBase64String($salt), [Convert]::ToBase64String($hash))
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
}
