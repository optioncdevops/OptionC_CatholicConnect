#!/usr/bin/env bash
# Off-server test suite of the OptionC deployment scripts (Linux or macOS with pwsh 7, python3, git, zip, jq).
#
# It exercises the real scripts in deployment/powershell against test doubles:
#   - a synthetic git repository with the same project graph as Source/Backend (change detection)
#   - fake-appcmd.ps1 (IIS configuration in a JSON file) and fake-iis-http.py (HTTP sites that serve the folder IIS
#     points at) for the deployment, health check, rollback and inventory scenarios
# Windows-only steps (icacls, junctions, event log, prerequisites) are skipped by the scripts in this mode and must be
# proven on the real server (Doc/Deployment/TESTING.md, part B).
#
# Usage: deployment/tests/run-offserver-tests.sh        exit code 0 = every test passed
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SRC_DEPLOYMENT="$(cd "$HERE/.." && pwd)"
W="$(mktemp -d)"
PASS=0; FAIL=0
cleanup() { [[ -n "${SERVER_PID:-}" ]] && kill "$SERVER_PID" 2>/dev/null; rm -rf "$W"; }
trap cleanup EXIT

for tool in pwsh python3 git zip jq; do command -v "$tool" >/dev/null || { echo "missing tool: $tool"; exit 2; }; done

check() { # check <name> <expected> <actual>
  if [[ "$2" == "$3" ]]; then PASS=$((PASS+1)); echo "  PASS  $1"; else FAIL=$((FAIL+1)); echo "  FAIL  $1 (expected '$2', got '$3')"; fi
}

# ------------------------------------------------------------------ synthetic repository
REPO="$W/repo"; mkdir -p "$REPO"; cd "$REPO"
git init -q -b master; git config user.email test@example.invalid; git config user.name test
python3 - <<'EOF'
import os
B="Source/Backend/src"
def proj(path, refs):
    os.makedirs(os.path.dirname(path),exist_ok=True); d=os.path.dirname(path)
    items="".join(f'    <ProjectReference Include="{os.path.relpath(r,d).replace("/","\\\\")}" />\n' for r in refs)
    open(path,"w").write(f'<Project Sdk="Microsoft.NET.Sdk">\n  <ItemGroup>\n{items}  </ItemGroup>\n</Project>\n')
    open(os.path.join(d,"Class1.cs"),"w").write("// test\n")
U=f"{B}/Shared/CatholicConnect.Unified/CatholicConnect.Unified.csproj"
P=f"{B}/Shared/CatholicConnect.Persistence/CatholicConnect.Persistence.csproj"
C=f"{B}/Shared/CatholicConnect.Core/CatholicConnect.Core.csproj"
proj(U,[]); proj(P,[U]); proj(C,[U]); cm={}
for c in ["DPCommon","EDCommon"]:
    inf=f"{B}/Shared/Common/{c}/CatholicConnect.{c}.Infrastructure/CatholicConnect.{c}.Infrastructure.csproj"
    app=f"{B}/Shared/Common/{c}/CatholicConnect.{c}.Application/CatholicConnect.{c}.Application.csproj"
    proj(inf,[P]); proj(app,[inf,U]); cm[c]=app
common={"Diocese":"DPCommon","Parish":"DPCommon","Event":"EDCommon","Donor":"EDCommon"}
for S in ["ParishAcutis","EventAcutis","Diocese","Parish","Event","Donor"]:
    b=f"{B}/Services/{S}"
    inf=f"{b}/CatholicConnect.{S}.Infrastructure/CatholicConnect.{S}.Infrastructure.csproj"
    app=f"{b}/CatholicConnect.{S}.Application/CatholicConnect.{S}.Application.csproj"
    api=f"{b}/CatholicConnect.{S}.API/CatholicConnect.{S}.API.csproj"
    proj(inf,[P]); proj(app,[inf,U]+([cm[common[S]]] if S in common else [])); proj(api,[app,C])
proj(f"{B}/Gateway/CatholicConnect.Gateway/CatholicConnect.Gateway.csproj",[C])
os.makedirs("Source/Backend/tests/X",exist_ok=True); open("Source/Backend/tests/X/T.cs","w").write("//\n")
open("Source/Backend/Directory.Build.props","w").write("<Project/>\n")
for a in ["parish-acutis","event-acutis","diocese","parish","event","donor"]:
    os.makedirs(f"Source/Frontend/{a}/src",exist_ok=True); open(f"Source/Frontend/{a}/src/main.tsx","w").write("//\n")
os.makedirs("Source/Database/2.Script",exist_ok=True); open("Source/Database/2.Script/001_dbo_Test.sql","w").write("--\n")
os.makedirs("Doc",exist_ok=True); open("Doc/README.md","w").write("doc\n")
EOF
cp -r "$SRC_DEPLOYMENT" "$REPO/deployment"; rm -rf "$REPO/deployment/tests"
git add -A; git commit -qm base; git tag v20261101.1
S="$REPO/deployment/powershell"

echo "== Change detection"
detect() { # detect <base> -> "components|frontendApps|backendChanged|databaseChanged"
  pwsh -NoProfile -File "$S/Detect-ChangedModules.ps1" -BaseRef "$1" -OutputPath "$W/c.json" >/dev/null 2>&1 || { echo "error"; return; }
  jq -r '[(.changedComponents|join(",")), (.frontendApps|join(",")), (.backendChanged|tostring), (.databaseChanged|tostring)] | join("|")' "$W/c.json"
}
change() { echo "$RANDOM" >> "$1"; git commit -qam "change $1"; }
change Source/Frontend/parish/src/main.tsx;  check "frontend only -> frontend-parish" "frontend-parish|parish|false|false" "$(detect HEAD~1)"
change Source/Backend/src/Gateway/CatholicConnect.Gateway/Class1.cs; check "gateway only -> gateway" "gateway||true|false" "$(detect HEAD~1)"
change Source/Backend/src/Services/Donor/CatholicConnect.Donor.Infrastructure/Class1.cs; check "Donor infrastructure -> api-donor" "api-donor||true|false" "$(detect HEAD~1)"
change Source/Backend/src/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application/Class1.cs; check "DPCommon -> Diocese and Parish APIs" "api-diocese,api-parish||true|false" "$(detect HEAD~1)"
change Source/Backend/src/Shared/Common/EDCommon/CatholicConnect.EDCommon.Infrastructure/Class1.cs; check "EDCommon -> Event and Donor APIs" "api-event,api-donor||true|false" "$(detect HEAD~1)"
change Source/Backend/src/Shared/CatholicConnect.Persistence/Class1.cs; check "Persistence -> six APIs, not the gateway" "api-parish-acutis,api-event-acutis,api-diocese,api-parish,api-event,api-donor||true|false" "$(detect HEAD~1)"
change Source/Backend/src/Shared/CatholicConnect.Core/Class1.cs; check "Core -> gateway and six APIs" "gateway,api-parish-acutis,api-event-acutis,api-diocese,api-parish,api-event,api-donor||true|false" "$(detect HEAD~1)"
change Source/Backend/Directory.Build.props; check "Directory.Build.props -> every backend component" "gateway,api-parish-acutis,api-event-acutis,api-diocese,api-parish,api-event,api-donor||true|false" "$(detect HEAD~1)"
change Source/Backend/tests/X/T.cs; check "tests only -> build, deploy nothing" "||true|false" "$(detect HEAD~1)"
change Source/Database/2.Script/001_dbo_Test.sql; check "database script -> deploy nothing, flagged" "||false|true" "$(detect HEAD~1)"
change Doc/README.md; check "documentation -> nothing" "||false|false" "$(detect HEAD~1)"
check "unknown base -> everything" "13" "$(pwsh -NoProfile -File "$S/Detect-ChangedModules.ps1" -BaseRef deadbeef -OutputPath "$W/c.json" >/dev/null 2>&1; jq '.changedComponents|length' "$W/c.json")"
python3 - "$REPO/deployment/config/modules.json" <<'EOF'
import json,sys; p=sys.argv[1]; d=json.load(open(p))
[c for c in d["components"] if c["name"]=="api-parish"][0]["dependencies"].remove("CatholicConnect.Persistence"); json.dump(d,open(p,"w"))
EOF
pwsh -NoProfile -File "$S/Detect-ChangedModules.ps1" -BaseRef HEAD~1 >/dev/null 2>&1; check "modules.json dependencies out of step with the code -> failure" "1" "$?"
git checkout -q deployment/config/modules.json

# ------------------------------------------------------------------ fake server
echo "== Deployment, health checks and rollback (fake IIS)"
export FAKE_IIS="$W/iis.json" FAKE_IIS_LOG="$W/recycle.log" OPTIONC_APPCMD="$HERE/fake-appcmd.ps1"
SRV="$W/srv"; mkdir -p "$SRV/baseline" "$W/logs" "$W/cfg"; : > "$FAKE_IIS_LOG"
mk_api() { d="$SRV/baseline/$1"; mkdir -p "$d/swagger" "$d/serilogs"; echo '{"docs":["baseline"]}' > "$d/swagger/docs.json"
  echo '<configuration><system.webServer><handlers><add name="aspNetCore" modules="AspNetCoreModuleV2"/></handlers></system.webServer></configuration>' > "$d/web.config"
  echo '{"Environment":"Live"}' > "$d/appsettings.json"; echo '{"ConnectionStrings":{"ConnString":"Server=prod;Password=SERVER-SECRET"}}' > "$d/appsettings.Live.json"; touch "$d/$2"; }
mk_api ParishApi CatholicConnect.Parish.API.dll; mk_api DioceseApi CatholicConnect.Diocese.API.dll; mk_api Gateway CatholicConnect.Gateway.dll
mkdir -p "$SRV/baseline/ParishWeb/assets"; echo '<title>Parish - Catholic Connect</title><div id="root"></div><script src="/assets/old.js"></script>' > "$SRV/baseline/ParishWeb/index.html"
echo old > "$SRV/baseline/ParishWeb/assets/old.js"; echo '<configuration>server copy</configuration>' > "$SRV/baseline/ParishWeb/web.config"
cat > "$FAKE_IIS" <<J
{"sites":[
 {"name":"OptionC Gateway","id":1,"bindings":[{"protocol":"http","bindingInformation":"*:18080:"}],"apps":[{"path":"/","pool":"GatewayPool","physicalPath":"$SRV/baseline/Gateway"}]},
 {"name":"OptionC Parish API","id":2,"bindings":[{"protocol":"http","bindingInformation":"*:18081:"}],"apps":[{"path":"/","pool":"ParishPool","physicalPath":"$SRV/baseline/ParishApi"}]},
 {"name":"OptionC Diocese API","id":3,"bindings":[{"protocol":"http","bindingInformation":"*:18083:"}],"apps":[{"path":"/","pool":"DiocesePool","physicalPath":"$SRV/baseline/DioceseApi"}]},
 {"name":"OptionC Parish Web","id":4,"bindings":[{"protocol":"http","bindingInformation":"*:18090:"}],"apps":[{"path":"/","pool":"ParishWebPool","physicalPath":"$SRV/baseline/ParishWeb"}]},
 {"name":"Unrelated Site","id":9,"bindings":[{"protocol":"http","bindingInformation":"*:18099:"}],"apps":[{"path":"/","pool":"OtherPool","physicalPath":"$SRV/baseline"}]}],
 "pools":[{"name":"GatewayPool","state":"Started"},{"name":"ParishPool","state":"Started"},{"name":"DiocesePool","state":"Started"},{"name":"ParishWebPool","state":"Started"},{"name":"OtherPool","state":"Started"}]}
J
python3 - "$REPO/deployment/config" "$W" <<'EOF'
import json,sys
src,W=sys.argv[1],sys.argv[2]; d=json.load(open(f"{src}/modules.json"))
m={"gateway":("OptionC Gateway","GatewayPool",18080,"Gateway","http://localhost:18080/"),
   "api-parish":("OptionC Parish API","ParishPool",18081,"ParishApi","http://localhost:18081/swagger/docs.json"),
   "api-diocese":("OptionC Diocese API","DiocesePool",18083,"DioceseApi","http://localhost:18083/swagger/docs.json"),
   "frontend-parish":("OptionC Parish Web","ParishWebPool",18090,"ParishWeb","http://localhost:18090/")}
for c in d["components"]:
    if c["name"] in m:
        site,pool,port,folder,url=m[c["name"]]; c["confirmed"]=True
        c["iis"].update(siteName=site,appPoolName=pool,expectedBindings=[{"protocol":"http","bindingInformation":f"*:{port}:"}])
        c["deployment"]["directory"]=f"{W}/srv/{folder}"; c["health"]["url"]=url
json.dump(d,open(f"{W}/cfg/modules.json","w"),indent=2)
e=json.load(open(f"{src}/environment.json"))
e.update(deploymentRoot=f"{W}/srv",logRoot=f"{W}/logs"); e["gateway"]["baseUrl"]="http://localhost:18080"
e["healthCheck"].update(retries=2,delaySeconds=1,warmupSeconds=0,timeoutSeconds=3)
json.dump(e,open(f"{W}/cfg/environment.json","w"),indent=2)
EOF
CFG=(-ModulesConfig "$W/cfg/modules.json" -EnvironmentConfig "$W/cfg/environment.json")
python3 "$HERE/fake-iis-http.py" > "$W/server.log" 2>&1 & SERVER_PID=$!; sleep 1

mkrel() { # mkrel <version> <dir> [broken component]  (manifest for the current HEAD)
  local V=$1 O=$2 B=${3:-} P="$W/pkg-$1"; rm -rf "$P" "$O"; mkdir -p "$P" "$O"
  mk() { local n=$1 d="$P/$1"; shift; mkdir -p "$d/swagger"; echo "{\"docs\":[\"$V\"]}" > "$d/swagger/docs.json"; for f in "$@"; do touch "$d/$f"; done
    echo '{"ConnectionStrings":{"ConnString":"placeholder"}}' > "$d/appsettings.Live.json"; [[ "$B" == "$n" ]] && touch "$d/BROKEN"; (cd "$d" && zip -qr "$O/$n.zip" .); }
  mk api-parish CatholicConnect.Parish.API.dll CatholicConnect.Parish.API.deps.json CatholicConnect.Parish.API.runtimeconfig.json
  mk api-diocese CatholicConnect.Diocese.API.dll CatholicConnect.Diocese.API.deps.json CatholicConnect.Diocese.API.runtimeconfig.json
  mk gateway CatholicConnect.Gateway.dll CatholicConnect.Gateway.deps.json CatholicConnect.Gateway.runtimeconfig.json
  local d="$P/frontend-parish"; mkdir -p "$d/assets"; echo "<title>Parish - Catholic Connect</title><div id=\"root\"></div><script src=\"/assets/index-$V.js\"></script>" > "$d/index.html"
  echo "js" > "$d/assets/index-$V.js"; [[ "$B" == "frontend-parish" ]] && mv "$d/assets/index-$V.js" "$d/assets/other.js"; echo '<configuration>artifact copy</configuration>' > "$d/web.config"; (cd "$d" && zip -qr "$O/frontend-parish.zip" .)
  pwsh -NoProfile -File "$S/Detect-ChangedModules.ps1" -All -OutputPath "$W/det.json" >/dev/null 2>&1
  pwsh -NoProfile -File "$S/Build-Release.ps1" -Mode Manifest -Version "$V" -CommitSha "$(git rev-parse HEAD)" -OutputDirectory "$O" -DetectionJson "$W/det.json" -ModulesConfig "$W/cfg/modules.json" >/dev/null 2>&1
}
deploy() { pwsh -NoProfile -File "$S/Deploy-Release.ps1" "$@" "${CFG[@]}" > "$W/last.log" 2>&1; echo $?; }
served() { jq -r --arg n "$1" '.sites[] | select(.name==$n) | .apps[0].physicalPath' "$FAKE_IIS" | sed "s#$SRV/##"; }

mkrel 20261116.1 "$W/rel1"; SHA1=$(git rev-parse HEAD)
check "release 1 validates" "0" "$(pwsh -NoProfile -File "$S/Validate-Release.ps1" -ReleaseDirectory "$W/rel1" -ExpectedCommitSha "$SHA1" -ModulesConfig "$W/cfg/modules.json" >/dev/null 2>&1; echo $?)"
check "first deployment of 4 components" "0" "$(deploy -ReleaseDirectory "$W/rel1" -Components api-parish,api-diocese,gateway,frontend-parish -ExpectedCommitSha "$SHA1")"
check "  Parish API served from its release folder" "ParishApi/Releases/20261116.1" "$(served 'OptionC Parish API')"
check "  server appsettings.Live.json kept" "yes" "$(grep -q SERVER-SECRET "$SRV/ParishApi/Releases/20261116.1/appsettings.Live.json" && echo yes)"
check "  server web.config of the frontend kept" "yes" "$(grep -q 'server copy' "$SRV/ParishWeb/Releases/20261116.1/web.config" && echo yes)"
check "  serilogs linked to the shared folder" "yes" "$([[ -L "$SRV/ParishApi/Releases/20261116.1/serilogs" ]] && echo yes)"
check "  only the deployed API pools recycled" "DiocesePool,ParishPool,GatewayPool" "$(paste -sd, "$FAKE_IIS_LOG" | sed 's/recycle //g')"
check "  unrelated site untouched" "baseline" "$(served 'Unrelated Site')"
check "  no secret in logs or state" "0" "$(grep -rl 'SERVER-SECRET' "$W/logs" "$SRV/_state" 2>/dev/null | wc -l | tr -d ' ')"
check "auto with the same release -> nothing to deploy" "0" "$(deploy -ReleaseDirectory "$W/rel1" -Components auto -ExpectedCommitSha "$SHA1")"
grep -q 'NothingToDeploy' "$W/last.log"; check "  status NothingToDeploy" "0" "$?"

change Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API/Class1.cs; mkrel 20261116.2 "$W/rel2"; SHA2=$(git rev-parse HEAD)
check "dry run changes nothing" "0" "$(deploy -ReleaseDirectory "$W/rel2" -Components auto -ExpectedCommitSha "$SHA2" -DryRun)"
check "  Diocese API still on release 1" "DioceseApi/Releases/20261116.1" "$(served 'OptionC Diocese API')"
check "auto deploys only the changed Diocese API" "0" "$(deploy -ReleaseDirectory "$W/rel2" -Components auto -ExpectedCommitSha "$SHA2")"
check "  Diocese API on release 2, Parish API unchanged" "DioceseApi/Releases/20261116.2 ParishApi/Releases/20261116.1" "$(served 'OptionC Diocese API') $(served 'OptionC Parish API')"

change Source/Backend/src/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application/Class1.cs; mkrel 20261116.3 "$W/rel3" api-parish; SHA3=$(git rev-parse HEAD)
check "shared-library release, Parish API unhealthy -> exit 1 (rolled back)" "1" "$(deploy -ReleaseDirectory "$W/rel3" -Components auto -ExpectedCommitSha "$SHA3")"
check "  whole group restored" "DioceseApi/Releases/20261116.2 ParishApi/Releases/20261116.1" "$(served 'OptionC Diocese API') $(served 'OptionC Parish API')"
grep -q 'rollback: RolledBack' "$W/last.log"; check "  rollback recorded" "0" "$?"

cp -r "$W/rel2" "$W/rel-tampered"; echo tampered >> "$W/rel-tampered/api-parish.zip"
check "tampered artifact refused (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel-tampered" -Components api-parish -ExpectedCommitSha "$SHA2")"
check "wrong commit refused (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel2" -Components api-parish -ExpectedCommitSha 0000000000000000000000000000000000000000)"
cp "$FAKE_IIS" "$W/iis.bak"
python3 -c "import json,sys;p=sys.argv[1];d=json.load(open(p));d['sites'][1]['bindings'].append({'protocol':'http','bindingInformation':'*:18888:'});json.dump(d,open(p,'w'))" "$FAKE_IIS"
check "binding drift refused (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel2" -Components api-parish -ExpectedCommitSha "$SHA2")"
cp "$W/iis.bak" "$FAKE_IIS"
python3 -c "import json,sys;p=sys.argv[1];d=json.load(open(p));d['sites'][4]['apps'][0]['pool']='ParishPool';json.dump(d,open(p,'w'))" "$FAKE_IIS"
check "pool shared with an unrelated site refused (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel2" -Components api-parish -ExpectedCommitSha "$SHA2")"
cp "$W/iis.bak" "$FAKE_IIS"
echo held > "$SRV/_state/deploy.lock"
check "concurrent deployment refused by the lock (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel2" -Components api-parish -ExpectedCommitSha "$SHA2")"
rm "$SRV/_state/deploy.lock"
check "unknown component refused (exit 3)" "3" "$(deploy -ReleaseDirectory "$W/rel2" -Components api-donor -ExpectedCommitSha "$SHA2")"

mkrel 20261116.4 "$W/rel4" frontend-parish; SHA4=$(git rev-parse HEAD)
check "frontend with a missing asset -> rolled back (exit 1)" "1" "$(deploy -ReleaseDirectory "$W/rel4" -Components frontend-parish -ExpectedCommitSha "$SHA4")"
check "  frontend restored" "ParishWeb/Releases/20261116.1" "$(served 'OptionC Parish Web')"

check "manual rollback to previous" "0" "$(pwsh -NoProfile -File "$S/Rollback-IISModule.ps1" -ComponentName api-diocese -ToPrevious "${CFG[@]}" >/dev/null 2>&1; echo $?)"
check "  Diocese API on release 1" "DioceseApi/Releases/20261116.1" "$(served 'OptionC Diocese API')"
check "manual rollback to a kept version" "0" "$(pwsh -NoProfile -File "$S/Rollback-IISModule.ps1" -ComponentName api-diocese -ToVersion 20261116.2 "${CFG[@]}" >/dev/null 2>&1; echo $?)"
check "  Diocese API on release 2" "DioceseApi/Releases/20261116.2" "$(served 'OptionC Diocese API')"

check "gateway health passes" "0" "$(pwsh -NoProfile -File "$S/Test-GatewayHealth.ps1" "${CFG[@]}" >/dev/null 2>&1; echo $?)"
touch "$SRV/ParishApi/Releases/20261116.1/BROKEN"
check "gateway health fails when a routed API is down" "1" "$(pwsh -NoProfile -File "$S/Test-GatewayHealth.ps1" -Retries 1 "${CFG[@]}" >/dev/null 2>&1; echo $?)"
rm "$SRV/ParishApi/Releases/20261116.1/BROKEN"
check "IIS configuration check passes" "0" "$(pwsh -NoProfile -File "$S/Test-IISConfiguration.ps1" "${CFG[@]}" >/dev/null 2>&1; echo $?)"

pwsh -NoProfile -File "$S/Export-IISInventory.ps1" -OutputDirectory "$W/inv" -ModulesConfig "$W/cfg/modules.json" >/dev/null 2>&1
check "inventory recognises the 4 components" "api-diocese,api-parish,frontend-parish,gateway" "$(jq -r '[.components[].component | select(startswith("(")|not)] | sort | join(",")' "$W/inv/modules.discovered.json")"
check "inventory contains no secret" "0" "$(grep -l 'SERVER-SECRET\|SHOULD-NEVER-APPEAR' "$W/inv"/* | wc -l | tr -d ' ')"

echo "== Frontend packaging checks"
FE="$REPO/Source/Frontend/parish/dist"; mkdir -p "$FE/assets"
echo '<div id="root"></div><script type="module" src="/assets/index-a.js"></script>' > "$FE/index.html"; echo 'fetch("https://gateway.test")' > "$FE/assets/index-a.js"
pack() { pwsh -NoProfile -File "$S/Build-Release.ps1" -Mode Frontend -FrontendApp parish -Version 20261116.9 -CommitSha "$(git rev-parse HEAD)" -OutputDirectory "$W/fe" >/dev/null 2>&1; echo $?; }
check "valid dist is packaged" "0" "$(pack)"
echo 'fetch("https://api.example.org")' > "$FE/assets/index-a.js"
check "placeholder API URL in the bundle is refused" "1" "$(pack)"
rm "$FE/assets/index-a.js"; echo x > "$FE/assets/other.js"
check "index.html pointing at a missing asset is refused" "1" "$(pack)"
rm -rf "$FE"

echo
echo "Passed: $PASS  Failed: $FAIL"
[[ $FAIL -eq 0 ]]
