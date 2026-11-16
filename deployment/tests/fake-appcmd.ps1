<#
    Test double of appcmd.exe for deployment/tests/run-offserver-tests.sh. IIS state lives in the JSON file named by
    FAKE_IIS. Never used on a server.
#>
$state = Get-Content $env:FAKE_IIS -Raw | ConvertFrom-Json
function Save { $state | ConvertTo-Json -Depth 10 | Set-Content $env:FAKE_IIS }
function X([string]$s) { [System.Security.SecurityElement]::Escape($s) }
$verb = $args[0]; $obj = $args[1]; $rest = @($args | Select-Object -Skip 2)
$hdr = '<?xml version="1.0" encoding="UTF-8"?>'
switch ("$verb $obj") {
 'list site' {
   $name = $rest[0]; $s = $state.sites | Where-Object name -eq $name
   if (-not $s) { if ($name -like '/*' -or -not $name) { $o = "$hdr<appcmd>"; foreach($x in $state.sites){ $o += "<SITE SITE.NAME=`"$(X $x.name)`" SITE.ID=`"$($x.id)`" state=`"Started`" />" }; "$o</appcmd>"; exit 0 }
     "ERROR ( message:Cannot find SITE object with identifier `"$name`". )"; exit 1 }
   $b = ($s.bindings | ForEach-Object { "<binding protocol=`"$($_.protocol)`" bindingInformation=`"$($_.bindingInformation)`" sslFlags=`"None`" />" }) -join ''
   $a = ($s.apps | ForEach-Object { "<application path=`"$($_.path)`" applicationPool=`"$($_.pool)`"><virtualDirectory path=`"/`" physicalPath=`"$(X $_.physicalPath)`" /></application>" }) -join ''
   "$hdr<appcmd><SITE SITE.NAME=`"$(X $s.name)`" SITE.ID=`"$($s.id)`" state=`"Started`"><site name=`"$(X $s.name)`" id=`"$($s.id)`"><bindings>$b</bindings>$a</site></SITE></appcmd>"; exit 0 }
 'list apppool' {
   $name = $rest[0]
   if ($name -like '/*') { $o="$hdr<appcmd>"; foreach($p in $state.pools){ $o+="<APPPOOL APPPOOL.NAME=`"$($p.name)`" state=`"$($p.state)`" />" }; "$o</appcmd>"; exit 0 }
   $p = $state.pools | Where-Object name -eq $name
   if (-not $p) { "ERROR ( message:Cannot find APPPOOL object with identifier `"$name`". )"; exit 1 }
   "$hdr<appcmd><APPPOOL APPPOOL.NAME=`"$($p.name)`" PipelineMode=`"Integrated`" RuntimeVersion=`"`" state=`"$($p.state)`"><add name=`"$($p.name)`"><processModel identityType=`"ApplicationPoolIdentity`" userName=`"`" password=`"SHOULD-NEVER-APPEAR`" /></add></APPPOOL></appcmd>"; exit 0 }
 'list app' {
   $pool = ($rest | Where-Object { $_ -like '/apppool.name:*' }) -replace '^/apppool.name:',''
   $o = "$hdr<appcmd>"
   foreach ($s in $state.sites) { foreach ($a in $s.apps) { if ($a.pool -eq $pool) { $o += "<APP APP.NAME=`"$(X ($s.name + $a.path))`" APPPOOL.NAME=`"$pool`" />" } } }
   "$o</appcmd>"; exit 0 }
 'list module' { "$hdr<appcmd><MODULE MODULE.NAME=`"AspNetCoreModuleV2`" /><MODULE MODULE.NAME=`"RewriteModule`" /></appcmd>"; exit 0 }
 'set vdir' {
   $id = $rest[0]; $pp = ($rest | Where-Object { $_ -like '/physicalPath:*' }) -replace '^/physicalPath:',''
   foreach ($s in $state.sites) { foreach ($a in $s.apps) { if (($s.name + $a.path.TrimEnd('/') + '/') -eq $id) { $a.physicalPath = $pp; Save; "VDIR object `"$id`" changed"; exit 0 } } }
   "ERROR ( message:Cannot find VDIR object with identifier `"$id`". )"; exit 1 }
 'recycle apppool' {
   $pool = ($rest | Where-Object { $_ -like '/apppool.name:*' }) -replace '^/apppool.name:',''
   Add-Content $env:FAKE_IIS_LOG "recycle $pool"; "`"$pool`" successfully recycled"; exit 0 }
 default { "ERROR ( message:unsupported $verb $obj )"; exit 1 }
}
