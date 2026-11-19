# Finds the SQL connection string (ConnectionStrings:ConnString) the Event end-to-end scripts use against optionccom_ed. It is no longer committed in
# appsettings.Development.json (security review L1): it comes from the environment variable ConnectionStrings__ConnString, else from the user-secrets store of the
# Event API project (dotnet user-secrets set "ConnectionStrings:ConnString" "<value>" --project Source\Backend\src\Services\Event\CatholicConnect.Event.API).
# The value is returned to the caller only: never print it, write it to a file or log it.
function Get-EventConnectionString([string]$repo)
{
    if ($env:ConnectionStrings__ConnString) { return $env:ConnectionStrings__ConnString }
    $project = Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\CatholicConnect.Event.API.csproj'
    $id = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.UserSecretsId | Where-Object { $_ } | Select-Object -First 1
    $file = if ($id) { Join-Path $env:APPDATA "Microsoft\UserSecrets\$id\secrets.json" } else { '' }
    if ($file -and (Test-Path $file))
    {
        $value = (Get-Content $file -Raw | ConvertFrom-Json).'ConnectionStrings:ConnString'
        if ($value) { return $value }
    }
    throw 'ConnectionStrings:ConnString is neither in the environment variable ConnectionStrings__ConnString nor in the user-secrets of the Event API project.'
}
