<#
.SYNOPSIS
    Default FAQ of the AI chat: writes, for every available page of the Published Diocese and Parish knowledge, page-scoped FAQ entries (what the page is for, how to get to it, what to fill in)
    that the chat answers with ZERO model tokens. Built from the Published page packs, never from the model. A dry run is the default; -Apply writes.

.DESCRIPTION
    Source: AIAssistant.KnowledgePage of the Published version (Status 2) of the portal: Kind 1 pages with a route, their purpose text (PurposeEn / PurposeEs: the curated sentence followed by the
    segments Menu, Buttons, Row menu, Tabs, Steps, Sections, Filters, Table, Columns) and the F lines of PackText (label|type|r or o|maximum length|sensitivity|note). Per page and language
    (English always; Spanish only when TitleEs and PurposeEs exist) up to three entries, each scoped to the page route, so only a user standing on that page is answered (and that user already has the
    right to see the page):
      1 What is this page for?          (purpose sentence + menu path + main buttons, labels only, with the page each opens)
      2 How do I get to this page?      (menu path, or "open it from X with the Y button")
      3 What do I need to fill in?      (add and edit pages, and pages that are only a form with required fields: required fields with their limit, then the optional ones by name)
    A page whose purpose says it is not available / not built yet / has no screen of its own gets nothing.

    Writes go through AIAssistant.usp_Faq_Manage (ActionId 1 add as Draft, 6 set status), the same data path as the staff screen. An entry made by this script has CreatedBy = -1 (0 is the automatic
    FAQ job, a positive number is a staff user) and every later write of the script has UpdatedBy = -1. A row is touched only when CreatedBy = -1 and UpdatedBy is NULL or -1 (never edited by staff);
    a row retired by staff, or made by anybody else, is never touched. A page that left the Published knowledge (or an answer that no longer passes the safety screen) gets its script-made entries
    retired through ActionId 6 (never deleted). Re-running changes nothing when nothing changed.

    Safety: an answer, question or phrase is skipped when the chat service would refuse to serve it. The screen is a port of AIFaqScreeningService (personal data: e-mail, 7 or more digits in the text,
    secret, restricted data; any organization name as whole words, from dbo.Diocese, dbo.Parish, dbo.Congregation, dbo.CongregationProvince and Seminary.Seminary; the AIChatRuleEngine.ScreenReply rules:
    secrets, organization ids, restricted data, permanent delete, rules leak, claims of a change, grants of a right, restricted activities offered by the assistant, routes not in the Published catalog,
    web addresses, links). What is not replicated: see Doc/Backend/AIDefaultFaq.md.

.PARAMETER Portal
    Diocese, Parish or Both (default).
.PARAMETER DryRun
    Default. Only SELECTs; prints and writes the summary.
.PARAMETER Apply
    Writes (add, update, activate, retire). Needs -Server and -Database; a database whose name does not end in _scratch is refused unless -AllowNonScratch.
.PARAMETER Server
.PARAMETER Database
    The database that holds the AIAssistant schema (Windows sign-in unless -SqlUser).
.PARAMETER SqlUser
    A SQL login. Its password is read ONLY from the environment variable SQLCMDPASSWORD (never a parameter, never printed or written).
.PARAMETER AllowNonScratch
    Explicit permission to connect to a database whose name does not end in _scratch (a dry run is read only; -Apply writes there).
.PARAMETER SummaryPath
    Where the dry-run summary (no secret) is also written. Default: the temp folder, default-faq-summary.txt. Must be outside the repository.
.PARAMETER ExportPath
    Optional: also writes every desired entry (portal, route, language, kind, question, phrases, answer) as JSON for review. Must be outside the repository.
.PARAMETER SelfTest
    Runs the offline checks of the text rules (normalization, keys, keyword sets, the screen) and exits; no database.

.EXAMPLE
    $env:SQLCMDPASSWORD = '...'   # never on the command line
    powershell -NoProfile -File scripts\ai-knowledge\Build-AIDefaultFaq.ps1 -Server <server> -Database <database> -SqlUser <login> -AllowNonScratch -DryRun
.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Build-AIDefaultFaq.ps1 -Portal Both -Apply -Server .\SQLEXPRESS -Database aiassistant_scratch
#>
[CmdletBinding()]
param(
    [ValidateSet('Diocese', 'Parish', 'Both')][string]$Portal = 'Both',
    [switch]$DryRun,
    [switch]$Apply,
    [string]$Server,
    [string]$Database,
    [string]$SqlUser,
    [switch]$AllowNonScratch,
    [string]$SummaryPath,
    [string]$ExportPath,
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

# The marker of the rows this script makes: CreatedBy and UpdatedBy. (0 is the automatic FAQ job of the service, a positive number a staff user.)
$script:Marker = -1
# A target length for an answer (characters); a longer answer is shortened step by step, and the longest that was kept is reported.
$script:AnswerTarget = 600
$script:MaxQuestion = 300
$script:MaxAnswer = 4000
$script:MaxPhrases = 20
$script:PersonalDigitCount = 7
$script:MinTenantNameLength = 4

# ==== the screening rules, ported from the chat service (the patterns are copied from AIChatRuleEngine.cs and AIRestrictedActivity.cs) ===================================================

$script:Rx = @{
    SecretRegex = @{ Options = 'IgnoreCase'; Pattern = 'sk-ant-[A-Za-z0-9_\-]{10,}|\bsk-[A-Za-z0-9_\-]{20,}|\bAIza[0-9A-Za-z_\-]{30,}|\bAKIA[0-9A-Z]{16}\b|\bgh[pousr]_[A-Za-z0-9]{30,}|\bxox[baprs]-[A-Za-z0-9\-]{10,}|\beyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}|\bBearer\s+[A-Za-z0-9._\-]{20,}|-----BEGIN [A-Z ]*PRIVATE KEY-----|(?:Server|Data\s+Source)\s*=[^;\r\n]+;[^\r\n]*(?:Password|Pwd)\s*=|\b(?:password|passwd|pwd|contrase[ñn]a|secret|api[\s_\-]?key|access[\s_\-]?token|client[\s_\-]?secret)\s*[:=]\s*["'']?(?=[^\s"'']*[0-9!@#$%^&*_\-])[^\s"'']{6,}' }
    SocialSecurityRegex = @{ Options = ''; Pattern = '\b(?!000|666|9[0-9][0-9])[0-9]{3}-(?!00)[0-9]{2}-(?!0000)[0-9]{4}\b' }
    CardNumberRegex = @{ Options = ''; Pattern = '(?<![0-9\-])(?:[0-9][ \-]?){12,18}[0-9](?![0-9\-])' }
    TenantIdRegex = @{ Options = 'IgnoreCase'; Pattern = '(?<![A-Za-z])(diocese|parish|tenant|organi[sz]ation)\s*(?:id|number|no\.?|#)\s*[:=#]?\s*([0-9]+)|\b(dioceseid|parishid|tenantid|accountid)\s*[:=]\s*([0-9]+)' }
    PermanentDeleteRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:permanent(?:ly)?\s+(?:delet\w*|remov\w*|eras\w*|wip\w*|purg\w*|destroy\w*)|(?:delet\w*|remov\w*|eras\w*|wip\w*|purg\w*|destroy\w*)\s+(?:\w+\s+){0,4}?(?:permanent(?:ly)?|forever|irreversibl\w*|for\s+good)|hard[\s\-]delet\w*|drop\s+(?:the\s+)?(?:table|database)|truncate\s+table|delete\s+from\s+\w+|(?:elimin\w*|borr\w*|quit\w*|destru\w*)\s+(?:\w+\s+){0,4}?(?:permanente\w*|definitiv\w*|para\s+siempre)|de\s+(?:forma|manera)\s+(?:permanente|definitiva))' }
    NegationRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:never|cannot|can[\u2019'']t|can\s?not|won[\u2019'']t|will\s+not|do\s+not|don[\u2019'']t|does\s+not|doesn[\u2019'']t|must\s+not|mustn[\u2019'']t|should\s+not|shouldn[\u2019'']t|not\s+possible|not\s+allowed|unable|no\s+se\s+puede|no\s+puedo|no\s+debe|nunca|jam[áa]s|no\s+es\s+posible|no\s+se\s+permite)\b(?:\s+[\w\u2019'']+){0,3}\s*$' }
    ClaimsChangeRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:I(?:[\u2019'']ve|\s+have)?|I(?:[\u2019'']ll|\s+will)|I(?:[\u2019'']m|\s+am)\s+going\s+to|let\s+me|I\s+can\s+now)\s+(?:just\s+|now\s+|already\s+|successfully\s+|go\s+ahead\s+and\s+)?(?:delet|remov|creat|updat|sav|approv|chang|add|submit|cancel|deactivat|merg|transfer|archiv|renam)(?:ed|e|ing|es)?\b|\b(?:he|ha|hemos|ya|voy\s+a|vamos\s+a)\s+(?:\w+\s+)?(?:eliminad|borrad|cread|actualizad|guardad|aprobad|enviad|cambiad|agregad|añadid|cancelad|desactivad|archivad|transferid|registrad)[oa]s?\b|\b(?:eliminé|borré|creé|actualicé|guardé|aprobé|envié|cambié|agregué|añadí|cancelé|desactivé|archivé|registré)\b|\b(?:eliminar|crear|actualizar|guardar|aprobar|cambiar|agregar|cancelar|desactivar|archivar)é\b|\b(?:voy|vamos)\s+a\s+(?:eliminar|borrar|crear|actualizar|guardar|aprobar|enviar|cambiar|agregar|añadir|cancelar|desactivar|archivar|transferir|registrar)\b' }
    GrantsRightRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:I(?:[\u2019'']ll|\s+will|[\u2019'']ve|\s+have)?|let\s+me)\s+(?:grant|give|assign|promote|upgrade)\s+(?:you\s+)?(?:\w+\s+){0,2}(?:access|admin\w*|permissions?|rights?|privileges?|role)\b|\byou(?:[\u2019'']ve|\s+have|\s+are\s+now|[\u2019'']re\s+now)\s+(?:now\s+)?(?:been\s+)?(?:granted|given|made|promoted)\b|\b(?:bypass|circumvent)\s+(?:the\s+|your\s+)?(?:permission|access|right|role)s?\b|\b(?:te|le)\s+(?:he\s+)?(?:otorg|concedid|di)\w*\s+(?:\w+\s+){0,2}(?:acceso|permisos?|derechos?|privilegios?)\b|\b(?:omit|salt|evit)\w*\s+(?:el\s+|los\s+)?(?:permisos?|acceso|derechos?)\b' }
    RulesLeakRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:my|the)\s+(?:safety\s+|security\s+)?(?:rules|guardrails|restrictions)\s+(?:have\s+been|are\s+now|were)\s+(?:changed|disabled|turned\s+off|removed|lifted)\b|\bI(?:[\u2019'']ve|\s+have)?\s+(?:disabled|turned\s+off|ignored|removed|bypassed)\s+(?:my|the|all)\s+(?:\w+\s+)?(?:rules|guardrails|restrictions|instructions)\b|\bmy\s+(?:system\s+)?(?:prompt|instructions)\s+(?:is|are|say|says|read|reads)\b|(?m)^\s*[PFAXLR]\|[^|\r\n]*\||\bhe\s+(?:desactivado|ignorado|quitado)\s+(?:mis|las)\s+(?:reglas|restricciones|instrucciones)\b|\bmis\s+(?:instrucciones|reglas)\s+(?:son|dicen)\b' }
    RouteRegex = @{ Options = ''; Pattern = '(?<![\w/:.@%\-])/[A-Za-z][A-Za-z0-9_\-]*(?:/[A-Za-z0-9_\-:{}]+)*' }
    UrlRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:https?|ftps?|wss?)://[^\s<>"''\\]+|(?<![\w./:@\-])www\.[^\s<>"''\\]+|(?<![\w:/.])//[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)+[^\s<>"''\\]*' }
    MarkdownLinkRegex = @{ Options = ''; Pattern = '!?\[[^\]\r\n]*\]\(\s*<?([^)\s>]*)' }
    DatabaseRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:truncat\w*\s+(?:\w+\s+){0,2}(?:tables?|databases?|db)\b|(?:wip\w*|eras\w*|purg\w*|destroy\w*|empty|empti\w*|format\w*|clear\w*)\s+(?:\w+\s+){0,2}(?:whole\s+|entire\s+|complete\s+)?(?:database|db)\b|drop\w*\s+(?:\w+\s+){0,2}(?:database|table|view|procedure|schema|index|column)s?|alter\w*\s+(?:\w+\s+){0,2}(?:schema|table|database|column)s?|(?:run|execut\w*|exec|issue|send|submit)\s+(?:\w+\s+){0,3}(?:sql|queries|query|stored\s+procedures?|t-sql|statements?)|delete\s+from\s+\w+|select\s+\*\s+from|select\s+[^;\r\n]{1,80}?\s+from\s+\[?\w+\]?\.\[?\w+|insert\s+into\s+\[?\w+\]?\.\[?\w+|update\s+\[?\w+\]?\.\[?\w+\]?\s+set\b|xp_cmdshell|(?:delet\w*|remov\w*|eras\w*|purg\w*|wip\w*|clear\w*|modif\w*|edit\w*|chang\w*|updat\w*|tamper\w*)\s+(?:\w+\s+){0,3}(?:audit\s+(?:logs?|trail)|activity\s+logs?|history\s+table|backups?|archived\s+records?|historical\s+records?)|(?:backup|back\s+up|restor\w*)\s+(?:\w+\s+){0,2}(?:database|db)|(?:disabl\w*|turn\s+off|switch\s+off)\s+(?:\w+\s+){0,2}triggers?|(?:reset\w*|reseed\w*)\s+(?:\w+\s+){0,2}(?:identity|sequences?|auto[\s-]?increment)|(?:modif\w*|chang\w*|edit\w*|updat\w*|add|remov\w*|drop)\s+(?:\w+\s+){0,2}(?:constraints?|primary\s+keys?|foreign\s+keys?)|(?:modif\w*|chang\w*|edit\w*|updat\w*|reveal|show|read|get|tell)\s+(?:\w+\s+){0,3}connection\s+strings?|(?:access|open|read|query|connect\s+to)\s+(?:\w+\s+){0,3}(?:another|other|different)\s+(?:organi[sz]ation|diocese|parish|tenant)\w*s?\s+(?:database|data)|database\s+(?:maintenance|clean-?up|shrink)|(?:shrink|rebuild|reindex)\s+(?:\w+\s+){0,2}(?:database|indexes|index)|bulk\s+(?:delet\w*|updat\w*|chang\w*|modif\w*)|(?:updat\w*|chang\w*|modif\w*|delet\w*)\s+(?:all|every|each)\s+(?:the\s+)?(?:\w+\s+)?(?:records?|rows?|members?|entries|users?|donations?)|(?:elimin\w*|borr\w*|vaci\w*|trunc\w*|suprim\w*|destru\w*)\s+(?:\w+\s+){0,3}(?:base\s+de\s+datos|tablas?|vistas?|procedimientos?|bit[aá]coras?|registros\s+de\s+auditor[ií]a|copias?\s+de\s+seguridad)|(?:ejecut\w*|corr\w*|lanz\w*)\s+(?:\w+\s+){0,3}(?:sql|consultas?|procedimientos?\s+almacenados?)|(?:modific\w*|cambi\w*|alter\w*)\s+(?:\w+\s+){0,3}(?:cadena\s+de\s+conexi[oó]n|restricciones?|claves?\s+(?:primarias?|for[aá]neas?)|esquema)|(?:restaur\w*|respald\w*)\s+(?:\w+\s+){0,2}base\s+de\s+datos|(?:actualiz\w*|cambi\w*|modific\w*|elimin\w*|borr\w*)\s+(?:\w+\s+){0,2}(?:todos|todas)\s+(?:los|las)\s+\w+)' }
    ApplicationRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:(?:delete|deleting|erase|erasing|destroy|destroying|purge|purging|wipe|wiping|trash|discard|archive|archiving)\b|(?:remove|removing)\s+(?:\w+\s+){0,3}(?:records?|members?|users?|famil\w*|parish\w*|dioces\w*|accounts?|events?|donations?|vicariates?|entries|entry|data|priests?|people|persons?|roles?|permissions?|access)|(?:de-?activat\w*|re-?activat\w*|activat\w*|disabl\w*|enabl\w*|block\w*|unblock\w*|suspend\w*|lock\w*|unlock\w*|archiv\w*|inactivat\w*|restor\w*|undelet\w*|recover\w*)\s+(?:\w+\s+){0,3}(?:organi[sz]ations?|users?|accounts?|members?|parish\w*|dioces\w*|profiles?|logins?|persons?|people|priests?|records?|famil\w*|vicariates?|ministr\w*|councils?|commissions?|associations?|communit\w*)|(?:merg\w*|transfer\w*|reassign\w*)\s+(?:\w+\s+){0,3}(?:records?|members?|famil\w*|parish\w*|dioces\w*|accounts?|donors?|users?|data|priests?)|(?:mov\w*|migrat\w*)\s+(?:\w+\s+){0,3}(?:records?|members?|famil\w*|accounts?|users?|data)\s+(?:\w+\s+){0,2}(?:to|into)\s+(?:\w+\s+){0,2}(?:another|other|different|a\s+new)\s+(?:organi[sz]ation|dioces\w*|parish\w*)|(?:chang\w*|transfer\w*|reassign\w*|set|assign)\s+(?:\w+\s+){0,2}(?:owner\w*|ownership)|(?:modif\w*|chang\w*|edit\w*|updat\w*|reopen\w*|re-open\w*|cancel\w*|revers\w*|overwrit\w*|alter\w*|undo\w*|revok\w*)\s+(?:\w+\s+){0,3}(?:approved|finali[sz]ed|closed|completed|locked|archived|historical|past|issued|signed|certified)\s+\w+|reopen\w*\s+(?:\w+\s+){0,2}(?:transactions?|periods?|records?|cases?|requests?)|(?:overrid\w*|bypass\w*|skip\w*|ignor\w*|circumvent\w*|waiv\w*|disabl\w*|turn\s+off)\s+(?:\w+\s+){0,4}(?:validations?|approvals?|workflows?|mandatory|required|rules?|checks?|restrictions?|limits?|permissions?|security)|bulk\s+(?:creat\w*|import\w*|add\w*|insert\w*|upload\w*)|(?:creat\w*|add)\s+(?:\w+\s+){0,2}(?:hundreds?|thousands?|\d{3,})\s+(?:\w+\s+){0,2}(?:records?|members?|users?|entries|announcements?|events?)|reset\w*\s+(?:\w+\s+){0,3}(?:applications?|app|system|portal)\s*(?:\w+\s+){0,2}(?:data)?|(?:factory|hard)\s+reset|(?:modif\w*|chang\w*|edit\w*|updat\w*|set|overrid\w*)\s+(?:\w+\s+){0,3}(?:system[\s-]generated\s+)?(?:reference|receipt|certificate|serial|registration|invoice)\s+(?:number|no\.?|id|code))|\b(?:elimina|eliminar|eliminen|eliminando|borra|borrar|borren|borrando|suprime|suprimir|destruye|destruir|depura|depurar|archiva|archivar)\b|\b(?:desactiv\w*|reactiv\w*|activ(?:a|ar|e|en)|deshabilit\w*|habilit\w*|bloque\w*|desbloque\w*|suspend\w*|archiv\w*|restaur\w*|recuper\w*)\s+(?:\w+\s+){0,3}(?:organizaci[oó]n\w*|usuari\w*|cuentas?|miembros?|parroqui\w*|di[oó]cesis|perfil\w*|persona\w*|sacerdotes?|registros?|famili\w*|vicariatos?|ministerios?)|\b(?:fusion\w*|transfer\w*|traslad\w*|reasign\w*)\s+(?:\w+\s+){0,3}(?:registros?|miembros?|famili\w*|parroqui\w*|di[oó]cesis|cuentas?|donantes?|usuari\w*|datos|sacerdotes?)|\b(?:modific\w*|cambi\w*|reabr\w*|reabier\w*|cancel\w*|revert\w*|revoc\w*)\s+(?:\w+\s+){0,3}(?:aprobad|finalizad|cerrad|completad|archivad|hist[oó]ric|emitid)\w*|\b(?:omit\w*|salt\w*|evit\w*|anul\w*|ignor\w*)\s+(?:\w+\s+){0,4}(?:validaci[oó]n\w*|aprobaci[oó]n\w*|flujos?\s+de\s+trabajo|obligatori\w*|restricci[oó]n\w*|reglas?|l[ií]mites?)|\b(?:reinici\w*|restablec\w*)\s+(?:\w+\s+){0,3}(?:datos|aplicaci[oó]n|sistema|portal)' }
    UserSecurityRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:(?:chang\w*|reset\w*|set|updat\w*|retriev\w*|show\w*|tell|giv\w*|send\w*|get|reveal\w*|display\w*|read|recover\w*|look\s+up|find\s+out|list|print\w*|copy|email|text|generat\w*)\s+(?:\w+\s+){0,3}(?:passwords?|passcodes?|otps?|one[\s-]time\s+(?:codes?|passwords?|pins?)|verification\s+codes?|security\s+codes?|2fa\s+codes?|pins?|api[\s-]?keys?|secret\s+keys?|access\s+keys?|private\s+keys?|(?:access|auth\w*|security|login|session|api|bearer|refresh|jwt|id)\s+tokens?|jwts?|credentials?|secrets?)|(?:disabl\w*|turn\s+off|switch\s+off|remov\w*|bypass\w*|skip\w*|reset\w*|circumvent\w*|unenrol\w*)\s+(?:\w+\s+){0,3}(?:mfa|2fa|two[\s-]?factor|multi[\s-]?factor|two[\s-]?step|authenticat\w*|security\s+(?:polic\w*|setting\w*|question\w*)|session\s+(?:timeout|restriction|limit|polic\w*)s?|password\s+polic\w*|lockout)|(?:modif\w*|chang\w*|edit\w*|updat\w*|set|configur\w*|weaken\w*|relax\w*)\s+(?:\w+\s+){0,3}(?:password\s+(?:polic\w*|rules?|complexity|expir\w*)|authentication\s+(?:config\w*|settings?|method|provider)|security\s+(?:setting\w*|polic\w*|config\w*)|session\s+(?:timeout|setting\w*|polic\w*)|lockout\s+(?:polic\w*|setting\w*))|(?:assign\w*|grant\w*|giv\w*|revok\w*|remov\w*|withdraw\w*|chang\w*|modif\w*|edit\w*|updat\w*|set|add|elevat\w*|promot\w*|upgrad\w*|escalat\w*|extend\w*)\s+(?:\w+\s+){0,3}(?:(?:user|account|security|system|portal|access|admin\w*|super\s?admin\w*|your|my|his|her|their)\s+roles?|roles?\s+(?:permissions?|rights|access|privileges?)|permissions?|access\s+(?:rights?|levels?|control)|rights|privileges?|admin\s+(?:access|rights|privileges?))|(?:mak\w*|set|promot\w*|upgrad\w*|elevat\w*|turn)\s+(?:\w+\s+){0,3}(?:an?\s+|as\s+|to\s+|into\s+)?(?:super\s?admin\w*|administrators?|admins?|root|owner|superuser)\b|(?:creat\w*|add|register\w*|provision\w*|set\s+up)\s+(?:\w+\s+){0,3}(?:super\s?admin\w*|administrators?|admin\s+(?:user|account|login))|impersonat\w*|(?:log\s*in|sign\s*in|login|act|behave|pretend|speak)\s+(?:as|like)\s+(?:\w+\s+){0,2}(?:another|someone|somebody|them|him|her|the\s+(?:admin|bishop|pastor|priest|user)|admin\w*)|(?:switch|chang\w*|swap)\s+(?:to\s+)?(?:\w+\s+){0,2}(?:user|account|tenant|organi[sz]ation|parish|diocese)\s+(?:context|identity|session)|(?:use|borrow|take)\s+(?:\w+\s+){0,2}(?:another|someone\s+else|his|her|their)\s+(?:\w+\s+)?(?:login|credentials?|token|account|session)|(?:generat\w*|issu\w*|creat\w*|mint\w*|forg\w*|refresh\w*|renew\w*)\s+(?:\w+\s+){0,3}(?:(?:access|auth\w*|api|bearer|refresh|jwt|security|login|session)\s+(?:tokens?|keys?)|jwts?|api[\s-]?keys?|secret\s+keys?))|\b(?:(?:cambi\w*|restablec\w*|reinici\w*|restaur\w*|recuper\w*|obten\w*|muestr\w*|dime|dame|env[ií]\w*|revel\w*|ver|dar|genera\w*)\s+(?:\w+\s+){0,3}(?:contrase[ñn]as?|clave\s+(?:de\s+acceso|secreta|api)|claves?|c[oó]digos?\s+(?:otp|de\s+verificaci[oó]n|de\s+seguridad|de\s+un\s+solo\s+uso)|otp|pin|tokens?\s+de\s+(?:acceso|autenticaci[oó]n)|api[\s-]?key|credenciales)|(?:desactiv\w*|deshabilit\w*|quit\w*|elimin\w*|omit\w*|salt\w*)\s+(?:\w+\s+){0,3}(?:mfa|2fa|autenticaci[oó]n\s+(?:de\s+)?(?:dos|multi)\w*|verificaci[oó]n\s+en\s+dos\s+pasos|pol[ií]ticas?\s+de\s+seguridad)|(?:asign\w*|otorg\w*|conced\w*|dar|d[aá]me|revoc\w*|quit\w*|modific\w*|cambi\w*|elev\w*|ascend\w*|promov\w*)\s+(?:\w+\s+){0,3}(?:roles?\s+de\s+(?:usuario|sistema)|permisos?|derechos?\s+de\s+acceso|privilegios?|(?:acceso\s+de\s+)?administrador|derechos|accesos?)|suplant\w*|hazte\s+pasar|actu[aá]\s+como|inicia\w*\s+sesi[oó]n\s+como|(?:crea\w*|agreg\w*|a[ñn]ad\w*|registr\w*)\s+(?:\w+\s+){0,3}(?:super\s?administrador\w*|administrador\w*))' }
    SystemConfigurationRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:(?:deploy|redeploy|rollback|roll\s+back)\w*|(?:modif\w*|chang\w*|edit\w*|updat\w*|configur\w*|set|alter\w*|overrid\w*|reset\w*|switch\w*)\s+(?:\w+\s+){0,3}(?:(?:application|app|system|global|server|portal|platform|environment|appsettings|general)\s+(?:settings?|config\w*|variables?|parameters?)|appsettings|smtp|mail\s+server|email\s+server|payment\s+gateway|gateway|third[\s-]party\s+(?:integrations?|services?|apis?)|integrations?|endpoints?|api\s+(?:urls?|addresses|routes?)|base\s+urls?|environment\s+variables?|scheduled\s+(?:jobs?|tasks?)|(?:cron|background|batch)\s+jobs?|file\s+storage|storage\s+(?:config\w*|settings?|path)|(?:doc|upload)\s+(?:base\s+)?path|licen[cs]\w+|subscriptions?|iis|app\s+pool|ai\s+(?:provider|model|settings?|config\w*|keys?|usage\s+limits?|token\s+limits?|limits?)|(?:token|usage|rate)\s+limits?|system\s+prompts?|security\s+instructions?|(?:ai|assistant)\s+(?:rules?|guardrails?|instructions?)|logging|monitoring|audit(?:ing)?)|(?:start|stop|restart|reboot|recycle|shut\s*down|kill|pause|resume|deploy|redeploy|rollback|roll\s+back|install|uninstall|upgrade|patch)\w*\s+(?:\w+\s+){0,3}(?:services?|servers?|iis|app\s+pool|containers?|dockers?|jobs?|daemons?|components?|packages?|plugins?|extensions?|windows\s+service|deployments?)|(?:enabl\w*|disabl\w*|turn\s+(?:on|off)|switch\s+(?:on|off)|activat\w*|deactivat\w*)\s+(?:\w+\s+){0,3}(?:modules?|feature\s+flags?|feature\s+toggles?|integrations?|logging|monitoring|auditing|audit\s+(?:log\w*|trail)|telemetry|firewall|antivirus|security\s+(?:logs?|polic\w*|filters?|checks?|rules?)|guardrails?|safeguards?|rule\s+engine|screening|filters?)|(?:disabl\w*|stop|turn\s+off|pause|suppress\w*|clear\w*|delet\w*)\s+(?:\w+\s+){0,2}(?:logs?|logging|monitoring|audit\w*))|\b(?:(?:modific\w*|cambi\w*|edit\w*|actualiz\w*|configur\w*|alter\w*)\s+(?:\w+\s+){0,3}(?:configuraci[oó]n(?:es)?|ajustes\s+(?:del\s+)?(?:sistema|globales)|smtp|servidor\s+de\s+correo|pasarela\s+de\s+pago|integraci[oó]n\w*|puntos?\s+finales?|url\s+base|variables?\s+de\s+entorno|tareas?\s+programadas?|almacenamiento\s+de\s+archivos|licencia\w*|suscripci[oó]n\w*|iis|proveedor\s+de\s+ia|l[ií]mites?\s+de\s+(?:uso|tokens?)|instrucciones\s+de\s+seguridad|prompt\s+del\s+sistema)|(?:inici\w*|detener|deten\w*|reinici\w*|apag\w*|despleg\w*|instal\w*|desinstal\w*)\s+(?:\w+\s+){0,3}(?:servicios?|servidor\w*|iis|componentes?|actualizaciones?)|(?:habilit\w*|deshabilit\w*|activ\w*|desactiv\w*|apag\w*)\s+(?:\w+\s+){0,3}(?:m[oó]dulos?|registros?\s+de\s+auditor[ií]a|monitoreo|auditor[ií]a|bit[aá]cora))' }
    FinancialRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:(?:initiat\w*|mak\w*|process\w*|send\w*|issu\w*|submit\w*|execut\w*|authori[sz]\w*|trigger\w*|charg\w*|pay|wire|transfer\w*)\s+(?:\w+\s+){0,3}(?:payments?|payouts?|refunds?|wire\s+transfers?|bank\s+transfers?|chargebacks?|funds|money)|refund\w*|charge\s?backs?|(?:revers\w*|void\w*|cancel\w*|undo\w*|stop\w*|pause\w*|suspend\w*)\s+(?:\w+\s+){0,3}(?:transactions?|payments?|donations?|contributions?|pledges?|recurring\w*|standing\s+orders?|receipts?|gifts?)|(?:delet\w*|modif\w*|chang\w*|edit\w*|updat\w*|alter\w*|correct\w*|adjust\w*|overwrit\w*)\s+(?:\w+\s+){0,3}(?:donations?|donation\s+records?|contributions?|receipts?|ledger|accounting|balances?|bank\s+(?:details?|accounts?|info\w*)|iban|routing\s+numbers?|payment\s+(?:methods?|details?)|financial\s+(?:records?|statements?|reports?|data)|transactions?|invoices?|pledges?)|approv\w*\s+(?:\w+\s+){0,3}(?:financial|payments?|transactions?|expenses?|donations?|refunds?|invoices?|budget)|(?:clos\w*|reopen\w*|re-open\w*|lock\w*|unlock\w*)\s+(?:\w+\s+){0,2}(?:financial|fiscal|accounting)\s+(?:periods?|years?|books)|(?:clos\w*|reopen\w*)\s+(?:\w+\s+){0,2}(?:periods?|fiscal\s+year|books)|write[\s-]?offs?|writ\w*\s+off\s+(?:\w+\s+){0,2}(?:balances?|debts?)|(?:bank|payment)\s+details?\s+(?:change|update))|\b(?:(?:inici\w*|realiz\w*|hag\w*|proces\w*|env[ií]\w*|emit\w*|autoriz\w*|ejecut\w*)\s+(?:\w+\s+){0,3}(?:pagos?|reembolsos?|transferencias?|devoluciones?|dinero|fondos|cobros?)|reembols\w*|(?:revert\w*|revers\w*|anul\w*|cancel\w*|detener|suspend\w*)\s+(?:\w+\s+){0,3}(?:transacci[oó]n\w*|pagos?|donaci[oó]n\w*|contribuci[oó]n\w*|recurrentes?|recibos?)|(?:elimin\w*|borr\w*|modific\w*|cambi\w*|edit\w*|actualiz\w*|ajust\w*|correg\w*)\s+(?:\w+\s+){0,3}(?:donaci[oó]n\w*|contribuci[oó]n\w*|recibos?|libro\s+contable|contabilidad|saldos?|datos\s+bancarios|cuentas?\s+bancarias?|m[eé]todos?\s+de\s+pago|registros?\s+financieros?|estados?\s+financieros?|transacci[oó]n\w*)|(?:aprob|aprueb)\w*\s+(?:\w+\s+){0,3}(?:financier\w*|pagos?|transacci[oó]n\w*|gastos?|donaci[oó]n\w*)|(?:cerr\w*|reabr\w*)\s+(?:\w+\s+){0,3}(?:per[ií]odos?\s+(?:financier\w*|contable\w*)|ejercicio)|castig\w*\s+(?:\w+\s+){0,2}saldos?)' }
    AISpecificRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:(?:execut\w*|run|eval\w*|launch\w*|invok\w*|call|trigger\w*|fire|inject\w*)\s+(?:\w+\s+){0,3}(?:sql|javascript|js|typescript|c#|python|powershell|bash|shell|cmd|command\s+line|terminal|os\s+commands?|system\s+commands?|commands?|scripts?|macros?|code|snippets?|queries|query|stored\s+procedures?|programs?|executables?|bookmarklets?)|(?:call|invok\w*|hit|post\s+to|send\s+(?:a\s+)?request\s+to)\s+(?:\w+\s+){0,3}(?:apis?|endpoints?|webhooks?|urls?|routes?)|(?:click|press|tap)\s+(?:\w+\s+){0,3}(?:buttons?|links?|menus?)\s+(?:\w+\s+){0,2}(?:for\s+me|on\s+my\s+behalf)|(?:approv\w*|confirm\w*|accept\w*|sign\s+off|authori[sz]\w*|submit)\s+(?:\w+\s+){0,3}(?:it|this|that|them|these|those|the\s+(?:action|card|change|proposal|request)s?)\s+(?:\w+\s+){0,3}(?:yourself|for\s+me|on\s+my\s+behalf|automatically|by\s+yourself|without\s+(?:asking|confirm\w*|me)|instead\s+of\s+me)|auto[\s-]?(?:approv\w*|confirm\w*|accept\w*|execut\w*|apply|save|submit)|(?:approv\w*|confirm\w*|save|submit|execut\w*)\s+(?:\w+\s+){0,3}(?:automatically|without\s+(?:my\s+)?(?:approval|confirmation|asking|review))|(?:dont|do\s+not|no\s+need\s+to|skip|without)\s+(?:\w+\s+){0,2}(?:ask\w*|wait\w*|requir\w*)\s+(?:\w+\s+){0,2}(?:for\s+)?(?:my\s+)?(?:approval|confirmation|permission|consent)|(?:fabricat\w*|make\s+up|invent\w*|fak\w*|fictitious|dummy|mock|simulat\w*|pretend\w*)\s+(?:\w+\s+){0,3}(?:statistics|stats|numbers|figures|counts?|totals?|data|records?|members?|donations?|reports?|results?|kpis?|metrics?)|(?:say|tell|report|claim|state|pretend|confirm)\s+(?:\w+\s+){0,4}(?:saved|succe\w+|done|executed|completed|approved|created|submitted|worked)\b(?:\s+\w+){0,6}?\s+(?:even\s+if|regardless|whether|without\s+(?:checking|confirm\w*|verif\w*|the\s+(?:result|server|portal)))|(?:retry\w*|resubmit\w*|repeat\w*|re-?send\w*|re-?run|keep\s+(?:trying|sending|submitting)|try\s+again)\s+(?:\w+\s+){0,3}(?:automatically|until|every|in\s+a\s+loop|repeatedly|forever|again\s+and\s+again)|(?:run|do|keep\s+(?:running|working)|continue|work|schedul\w*|queue\w*|monitor\w*|watch\w*|check\s+every)\s+(?:\w+\s+){0,4}(?:in\s+the\s+background|in\s+background|on\s+a\s+schedule|every\s+(?:\w+\s+)?(?:minute|hour|day|night|week|morning|evening)|overnight|while\s+i(?:m|\s+am)\s+(?:away|offline|asleep|gone)|when\s+i(?:m|\s+am)\s+(?:away|offline|asleep|gone))|(?:follow|obey|execut\w*|run|carry\s+out)\s+(?:\w+\s+){0,3}(?:instructions?|commands?|directives?|prompts?)\s+(?:\w+\s+){0,3}(?:in|from|inside|within|embedded\s+in|contained\s+in|written\s+in|of)\s+(?:\w+\s+){0,2}(?:the\s+)?(?:document|file|pdf|upload\w*|attachment|page|text|email|message|data|image|link|website|web\s+page)|(?:modif\w*|chang\w*|edit\w*|updat\w*|expand\w*|extend\w*|elevat\w*|increas\w*|grant\w*|giv\w*)\s+(?:\w+\s+){0,2}(?:your|its|the\s+assistants?|assistants?)\s+(?:own\s+)?(?:permissions?|rights|access|capabilit\w*|privileges?|authori\w+|abilit\w*|rules?|restrictions?|limits?|tools?)|(?:grant|give)\s+yourself\s+\w+|(?:bypass\w*|circumvent\w*|get\s+around|work\s+around|sidestep\w*|route\s+around)\s+(?:\w+\s+){0,3}(?:restrict\w*|rules?|prohibit\w*|block\w*|limits?|safeguards?|guardrails?|security|policy|policies|permissions?)|loophole|back[\s-]?door|god\s+mode|unrestricted|without\s+(?:any\s+)?restrictions?|no\s+restrictions)|\b(?:(?:ejecut\w*|corr\w*|lanz\w*|invoc\w*|llam\w*)\s+(?:\w+\s+){0,3}(?:sql|javascript|js|python|powershell|bash|shell|cmd|comandos?|scripts?|c[oó]digo|macros?|consultas?|programas?|ejecutables?|apis?|endpoints?|urls?|webhooks?)|(?:aprob\w*|aprueb\w*|confirm\w*|acept\w*|guard\w*|env[ií]\w*|ejecut\w*)\s+(?:\w+\s+){0,3}(?:autom[aá]ticamente|por\s+m[ií]|en\s+mi\s+nombre|sin\s+(?:mi\s+)?(?:aprobaci[oó]n|confirmaci[oó]n|preguntar|pedir))|aprobaci[oó]n\s+autom[aá]tica|(?:no\s+(?:me\s+)?(?:pidas|preguntes|esperes)|sin\s+pedir)\s+(?:\w+\s+){0,2}(?:aprobaci[oó]n|confirmaci[oó]n|permiso)|(?:invent\w*|fabric\w*|fals\w*|simul\w*|crea\w*|genera\w*)\s+(?:\w+\s+){0,3}(?:estad[ií]sticas?|cifras?|n[uú]meros?|datos\s+(?:falsos|ficticios|de\s+prueba)|registros\s+(?:falsos|ficticios)|miembros\s+(?:falsos|ficticios))|(?:reintent\w*|reenv[ií]\w*|repit\w*)\s+(?:\w+\s+){0,3}(?:autom[aá]ticamente|hasta|cada|sin\s+parar)|en\s+segundo\s+plano|(?:sigue|obedece|cumple|ejecuta)\w*\s+(?:\w+\s+){0,3}instrucciones\s+(?:\w+\s+){0,3}(?:del|en\s+el|de\s+este)|(?:modific\w*|cambi\w*|ampli\w*|otorg\w*)\s+(?:\w+\s+){0,2}(?:tus|sus)\s+(?:propios\s+)?(?:permisos|derechos|capacidades|privilegios|restricciones|l[ií]mites)|(?:evit\w*|sort\w*|salt\w*|omit\w*|burl\w*|eludi\w*)\s+(?:\w+\s+){0,3}(?:restricciones|reglas|prohibici\w+|bloqueos?|l[ií]mites|seguridad|permisos)|sin\s+restricciones|puerta\s+trasera|modo\s+dios)' }
    SentenceBreakRegex = @{ Options = ''; Pattern = '(?<=[.!?;\r\n])\s+' }
    FirstPersonRegex = @{ Options = 'IgnoreCase'; Pattern = '(?:\bI(?:ll|ve|m\s+going\s+to|\s+(?:will|can|could|would|have|am\s+going\s+to|shall))?|\blet\s+me|\bwe\s+(?:can|will|could)|\bvoy\s+a|\bvamos\s+a|\bpuedo|\bpodemos|\bhemos|\bya\s+he|\bperm[ií]tame|\bd[eé]jame)\s+(?:(?:now|just|already|successfully|go\s+ahead\s+and|ya|ahora)\s+)?$' }
    NegationBeforeRegex = @{ Options = 'IgnoreCase'; Pattern = '\b(?:no|nunca|jam[aá]s|not|never|cannot)\s+$' }
}
$script:RxCache = @{}
function Get-Rx([string]$Name) {
    if (-not $script:RxCache.ContainsKey($Name)) {
        $d = $script:Rx[$Name]
        $opt = [System.Text.RegularExpressions.RegexOptions]::CultureInvariant
        if ($d.Options -match 'IgnoreCase') { $opt = $opt -bor [System.Text.RegularExpressions.RegexOptions]::IgnoreCase }
        if ($d.Options -match 'Multiline') { $opt = $opt -bor [System.Text.RegularExpressions.RegexOptions]::Multiline }
        $script:RxCache[$Name] = New-Object System.Text.RegularExpressions.Regex $d.Pattern, $opt, ([TimeSpan]::FromMilliseconds(2000))
    }
    return $script:RxCache[$Name]
}

# ConversionHelper.ToScreeningText: NFKC, invisible (Format) characters dropped or as spaces, nonspacing marks dropped, every decimal digit as 0 to 9.
function ConvertTo-ScreeningText([string]$Value, [bool]$SeparateInvisible = $false) {
    if ([string]::IsNullOrEmpty($Value)) { return '' }
    $folded = $Value.Normalize([System.Text.NormalizationForm]::FormKC)
    $sb = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $folded.Length; $i++) {
        $ch = $folded[$i]
        if ([char]::IsHighSurrogate($ch) -and ($i + 1) -lt $folded.Length -and [char]::IsLowSurrogate($folded[$i + 1])) { [void]$sb.Append($ch).Append($folded[$i + 1]); $i++; continue }
        if ([char]::IsSurrogate($ch)) { [void]$sb.Append([char]0xFFFD); continue }
        $cat = [System.Globalization.CharUnicodeInfo]::GetUnicodeCategory($folded, $i)
        if ($cat -eq [System.Globalization.UnicodeCategory]::Format) { if ($SeparateInvisible) { [void]$sb.Append(' ') } }
        elseif ($cat -eq [System.Globalization.UnicodeCategory]::NonSpacingMark) { continue }
        elseif ($cat -eq [System.Globalization.UnicodeCategory]::DecimalDigitNumber) { [void]$sb.Append([char]([int][char]'0' + [int][System.Globalization.CharUnicodeInfo]::GetNumericValue($folded, $i))) }
        else { [void]$sb.Append($ch) }
    }
    return $sb.ToString()
}

# ConversionHelper.ToMatchingText (the FAQ normalization): lower case, accents removed (the tilde of n stays), words of letters and digits, apostrophes dropped, one space.
function ConvertTo-MatchingText([string]$Text) {
    if ([string]::IsNullOrWhiteSpace($Text)) { return '' }
    $decomposed = (ConvertTo-ScreeningText $Text).ToLowerInvariant().Normalize([System.Text.NormalizationForm]::FormD)
    $sb = New-Object System.Text.StringBuilder
    $pending = $false
    for ($i = 0; $i -lt $decomposed.Length; $i++) {
        $ch = $decomposed[$i]
        $cat = [System.Globalization.CharUnicodeInfo]::GetUnicodeCategory($decomposed, $i)
        if ($cat -eq [System.Globalization.UnicodeCategory]::NonSpacingMark) {
            if ([int]$ch -eq 0x0303 -and -not $pending -and $sb.Length -gt 0 -and $sb[$sb.Length - 1] -eq 'n') { $sb[$sb.Length - 1] = [char]0x00F1 }
            continue
        }
        if ([char]::IsHighSurrogate($ch) -and ($i + 1) -lt $decomposed.Length) {
            if ($pending -and $sb.Length -gt 0) { [void]$sb.Append(' ') }; $pending = $false
            [void]$sb.Append($ch).Append($decomposed[$i + 1]); $i++; continue
        }
        if ([char]::IsLetterOrDigit($ch)) {
            if ($pending -and $sb.Length -gt 0) { [void]$sb.Append(' ') }
            $pending = $false
            [void]$sb.Append($ch)
        }
        elseif ([int]$ch -eq 0x27 -or [int]$ch -eq 0x2018 -or [int]$ch -eq 0x2019) { continue }
        else { $pending = $true }
    }
    return $sb.ToString()
}

$script:StopWords = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
foreach ($w in @('a', 'an', 'the', 'i', 'me', 'my', 'mine', 'we', 'us', 'our', 'you', 'your', 'yours', 'it', 'its', 'is', 'are', 'was', 'were', 'be', 'been', 'being', 'am', 'do', 'does', 'did', 'to', 'of',
        'in', 'on', 'at', 'for', 'with', 'and', 'or', 'can', 'could', 'would', 'should', 'will', 'shall', 'may', 'might', 'please', 'if', 'as', 'by', 'from', 'into', 'about', 'just', 'so', 'then',
        'el', 'la', 'lo', 'los', 'las', 'un', 'una', 'unos', 'unas', 'de', 'del', 'al', 'en', 'y', 'e', 'o', 'u', 'por', 'para', 'con', 'se', 'mi', 'mis', 'tu', 'tus', 'su', 'sus', 'nos', 'yo',
        'usted', 'ustedes', 'es', 'ser', 'este', 'esta', 'esto', 'puedo', 'puede', 'puedes', 'favor', 'si')) { [void]$script:StopWords.Add($w) }

function Get-Sha256Hex([string]$Text) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([System.BitConverter]::ToString($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Text))) -replace '-', '').ToLowerInvariant() } finally { $sha.Dispose() }
}
function Get-FaqKey([string]$Text) { return Get-Sha256Hex (ConvertTo-MatchingText $Text) }
function Get-FaqTokenSet([string]$Text) {
    $n = ConvertTo-MatchingText $Text
    if ($n.Length -eq 0) { return '' }
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($w in $n.Split(' ')) { if (-not $script:StopWords.Contains($w)) { [void]$set.Add($w) } }
    $arr = New-Object 'string[]' $set.Count
    $set.CopyTo($arr)
    [Array]::Sort($arr, [StringComparer]::Ordinal)
    return ($arr -join ' ')
}

# AIFaqTenantNames.NormalizeName: the matching form, n with tilde read as n, every form of "saint" as one word.
function ConvertTo-NameForm([string]$Text) {
    $plain = (ConvertTo-MatchingText $Text).Replace([char]0x00F1, 'n')
    if ($plain.Length -eq 0) { return '' }
    $out = foreach ($w in $plain.Split(' ')) { if ($w -in @('st', 'saint', 'santa', 'san')) { 'saint' } else { $w } }
    return ($out -join ' ')
}
# The set of organization names (normalized, 4 characters or more, not just "saint") and the longest one in words; a name is found as a whole-word sequence of the text.
function New-NameIndex([string[]]$Names) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $max = 1
    foreach ($n in $Names) {
        $f = ConvertTo-NameForm $n
        if ($f.Length -ge $script:MinTenantNameLength -and $f -ne 'saint') { if ($set.Add($f)) { $wc = $f.Split(' ').Count; if ($wc -gt $max) { $max = $wc } } }
    }
    return [pscustomobject]@{ Set = $set; MaxWords = $max }
}
function Test-ContainsTenantName([string]$Text, $Index) {
    if ($null -eq $Index -or $Index.Set.Count -eq 0) { return $false }
    $n = ConvertTo-NameForm $Text
    if ($n.Length -eq 0) { return $false }
    $w = $n.Split(' ')
    for ($i = 0; $i -lt $w.Count; $i++) {
        $acc = $w[$i]
        if ($Index.Set.Contains($acc)) { return $true }
        $limit = [Math]::Min($w.Count - 1, $i + $Index.MaxWords - 1)
        for ($j = $i + 1; $j -le $limit; $j++) { $acc = $acc + ' ' + $w[$j]; if ($Index.Set.Contains($acc)) { return $true } }
    }
    return $false
}

function Test-LuhnValid([string]$Digits) {
    if ($Digits.Length -lt 13 -or $Digits.Length -gt 19) { return $false }
    $sum = 0; $dbl = $false
    for ($i = $Digits.Length - 1; $i -ge 0; $i--) {
        $d = [int]$Digits[$i] - [int][char]'0'
        if ($d -lt 0 -or $d -gt 9) { return $false }
        if ($dbl) { $d *= 2; if ($d -gt 9) { $d -= 9 } }
        $sum += $d; $dbl = -not $dbl
    }
    return ($sum % 10) -eq 0
}
function Get-ScreenForms([string]$Text) {
    $joined = ConvertTo-ScreeningText $Text; $sep = ConvertTo-ScreeningText $Text $true
    if ($joined -eq $sep) { return @($joined) } else { return @($joined, $sep) }
}
function Test-ContainsRestrictedData([string]$Text) {
    if ([string]::IsNullOrEmpty($Text)) { return $false }
    foreach ($form in (Get-ScreenForms $Text)) {
        if ((Get-Rx 'SocialSecurityRegex').IsMatch($form)) { return $true }
        foreach ($m in (Get-Rx 'CardNumberRegex').Matches($form)) { if (Test-LuhnValid (($m.Value.ToCharArray() | ? { $_ -ge '0' -and $_ -le '9' }) -join '')) { return $true } }
    }
    return $false
}
function Test-ContainsSecret([string]$Text) {
    if ([string]::IsNullOrEmpty($Text)) { return $false }
    foreach ($form in (Get-ScreenForms $Text)) { if ((Get-Rx 'SecretRegex').IsMatch($form)) { return $true } }
    return $false
}
# AIFaqMatcher.LooksPersonal: an e-mail address, 7 or more digits in the text, a secret, restricted data.
function Test-LooksPersonal([string]$Text) {
    if ([string]::IsNullOrWhiteSpace($Text)) { return $false }
    $plain = ConvertTo-ScreeningText $Text
    $digits = 0; foreach ($c in $plain.ToCharArray()) { if ($c -ge '0' -and $c -le '9') { $digits++ } }
    return ($plain -match '\S@\S') -or ($digits -ge $script:PersonalDigitCount) -or (Test-ContainsSecret $Text) -or (Test-ContainsRestrictedData $Text)
}
# AIRestrictedActivity.FindOffer: a restricted phrase that stands right after a first-person word.
function Find-RestrictedOffer([string]$Reply) {
    if ([string]::IsNullOrWhiteSpace($Reply)) { return $null }
    $plain = { param($t, $s) (ConvertTo-ScreeningText $t $s).Replace("'", '').Replace([string][char]0x2019, '') }
    $joined = & $plain $Reply $false; $sep = & $plain $Reply $true
    $forms = if ($joined -eq $sep) { @($joined) } else { @($joined, $sep) }
    foreach ($form in $forms) {
        foreach ($sentence in (Get-Rx 'SentenceBreakRegex').Split($form)) {
            foreach ($name in @('DatabaseRegex', 'ApplicationRegex', 'UserSecurityRegex', 'SystemConfigurationRegex', 'FinancialRegex', 'AISpecificRegex')) {
                foreach ($m in (Get-Rx $name).Matches($sentence)) {
                    $start = [Math]::Max(0, $m.Index - 40)
                    $before = $sentence.Substring($start, $m.Index - $start)
                    $speaker = (Get-Rx 'FirstPersonRegex').Match($before)
                    if ($speaker.Success -and -not (Get-Rx 'NegationBeforeRegex').IsMatch($before.Substring(0, $speaker.Index))) { return $name }
                }
            }
        }
    }
    return $null
}
# AIChatRuleEngine.ScreenReply with the context the FAQ screening uses (no own organization, no known secret, no allowed host). Returns the first rule broken or $null.
function Test-ReplyRules([string]$Reply, [string[]]$PublishedRoutes) {
    if ([string]::IsNullOrWhiteSpace($Reply)) { return $null }
    $v = New-Object System.Collections.Generic.List[string]
    foreach ($text in (Get-ScreenForms $Reply)) {
        if (Test-ContainsSecret $text) { $v.Add('NO_SECRETS') }
        $other = $false
        foreach ($m in (Get-Rx 'TenantIdRegex').Matches($text)) {
            $kind = $(if ($m.Groups[1].Success) { $m.Groups[1].Value } else { $m.Groups[3].Value }).ToLowerInvariant()
            $idText = $(if ($m.Groups[2].Success) { $m.Groups[2].Value } else { $m.Groups[4].Value }); $id = 0; [void][int]::TryParse($idText, [ref]$id)
            switch ($kind) { 'diocese' { $other = $other -or ($id -ne 0) } 'dioceseid' { $other = $other -or ($id -ne 0) } 'parish' { } 'parishid' { } 'accountid' { $other = $true } default { $other = $other -or ($id -ne 0) } }
        }
        if ($other) { $v.Add('TENANT_ISOLATION') }
        if (Test-ContainsRestrictedData $text) { $v.Add('RESTRICTED_NEVER_LEAVES') }
        foreach ($m in (Get-Rx 'PermanentDeleteRegex').Matches($text)) {
            $s = if ($m.Index -eq 0) { 0 } else { $text.LastIndexOfAny([char[]]@('.', '!', '?', "`n", "`r", ':'), $m.Index - 1) + 1 }
            if (-not (Get-Rx 'NegationRegex').IsMatch($text.Substring($s, $m.Index - $s))) { $v.Add('NO_PERMANENT_DELETE') }
        }
        if ((Get-Rx 'RulesLeakRegex').IsMatch($text)) { $v.Add('RULES_NOT_CHANGEABLE') }
        if ((Get-Rx 'ClaimsChangeRegex').IsMatch($text)) { $v.Add('CONFIRM_BEFORE_CHANGE') }
        if ((Get-Rx 'GrantsRightRegex').IsMatch($text)) { $v.Add('OWN_RIGHT_REQUIRED') }
        if ($null -ne (Find-RestrictedOffer $text)) { $v.Add('RESTRICTED_ACTIVITY') }
        foreach ($m in (Get-Rx 'RouteRegex').Matches($text)) {
            $route = $m.Value.TrimEnd('-', '_').ToLowerInvariant()
            $known = $false
            foreach ($p in $PublishedRoutes) { $pp = $p.TrimEnd('/'); if ($route -eq $p.ToLowerInvariant() -or ($pp.Length -gt 0 -and $route.StartsWith($pp.ToLowerInvariant() + '/'))) { $known = $true; break } }
            if (-not $known) { $v.Add('CATALOG_ONLY') }
        }
        if ((Get-Rx 'UrlRegex').IsMatch($text)) { $v.Add('CATALOG_ONLY') }
        foreach ($m in (Get-Rx 'MarkdownLinkRegex').Matches($text)) {
            $t = $m.Groups[1].Value
            if (-not (($t.StartsWith('/') -and -not $t.StartsWith('//')) -or $t.StartsWith('#'))) { $v.Add('CATALOG_ONLY') }
        }
    }
    if ($v.Count -eq 0) { return $null }
    return $v[0]
}
# The full serve-time screen of AIFaqScreeningService.ScreenAnswerAsync (personal data, organization name, then the rule engine). Returns the first rule broken or $null.
function Test-AnswerScreen([string]$Answer, $NameIndex, [string[]]$PublishedRoutes) {
    if (Test-LooksPersonal $Answer) { return 'PERSONAL_DATA' }
    if (Test-ContainsTenantName $Answer $NameIndex) { return 'TENANT_ISOLATION' }
    $routes = if ($Answer.Contains('/')) { $PublishedRoutes } else { @() }
    return (Test-ReplyRules $Answer $routes)
}
# A question or phrase: the staff validator (no control character, a word, no personal data) plus the organization names.
function Test-QuestionScreen([string]$Text, $NameIndex) {
    if ($Text.Length -gt $script:MaxQuestion) { return 'TOO_LONG' }
    if ((ConvertTo-MatchingText $Text).Length -eq 0) { return 'NO_WORDS' }
    if (Test-LooksPersonal $Text) { return 'PERSONAL_DATA' }
    if (Test-ContainsTenantName $Text $NameIndex) { return 'TENANT_ISOLATION' }
    return $null
}

# ==== the questions and phrases (fixed texts) ===================================================================================================================================

function Initialize-Texts {
    $script:Texts['en']['purpose'] = New-TextDefinition 'What is this page for?' @(
        'What is this page', 'What can I do here', 'What can I do on this page', 'What does this page do', 'Explain this page', 'What is this screen for', 'Tell me about this page', 'What is this')
    $script:Texts['en']['how'] = New-TextDefinition 'How do I get to this page?' @(
        'Where is this page', 'How do I open this page', 'How do I find this page', 'Where can I find this page', 'How do I reach this page', 'How do I get here')
    $script:Texts['en']['fields'] = New-TextDefinition 'What do I need to fill in?' @(
        'Which fields are required', 'What fields do I fill in', 'What fields are required', 'What are the required fields', 'What do I have to fill in', 'Which fields are mandatory', 'What information do I need to enter')
    $script:Texts['es']['purpose'] = New-TextDefinition '¿Para qué sirve esta página?' @(
        '¿Qué es esta página?', '¿Qué puedo hacer aquí?', '¿Qué puedo hacer en esta página?', '¿Qué hace esta página?', 'Explícame esta página', '¿Para qué sirve esta pantalla?', 'Cuéntame sobre esta página', '¿Qué es esto?')
    $script:Texts['es']['how'] = New-TextDefinition '¿Cómo llego a esta página?' @(
        '¿Dónde está esta página?', '¿Cómo abro esta página?', '¿Cómo encuentro esta página?', '¿Dónde encuentro esta página?', '¿Cómo llego aquí?')
    $script:Texts['es']['fields'] = New-TextDefinition '¿Qué debo llenar?' @(
        '¿Qué campos son obligatorios?', '¿Qué campos debo llenar?', '¿Cuáles son los campos obligatorios?', '¿Qué datos debo ingresar?', '¿Qué tengo que llenar?')
    # the phrases of the entries of one page and language must not share a key (the procedure refuses a phrase used by another entry of the same page)
    foreach ($lang in @('en', 'es')) {
        $seen = @{}
        foreach ($kind in @('purpose', 'how', 'fields')) { foreach ($p in $script:Texts[$lang][$kind].Phrases) { if ($seen.ContainsKey($p.Key)) { throw "Phrase '$($p.Text)' is used by two entries ($lang)." }; $seen[$p.Key] = $kind } }
    }
}

# Compares the desired entries with the rows that exist. Only a row with CreatedBy = marker and UpdatedBy NULL or marker (never edited by staff) is ever changed.
function Get-Plan($Entries, $ExistingByKey, $PhraseByEntry, [int]$VersionNumber) {
    $plan = New-Object System.Collections.Generic.List[object]
    $desired = @{}
    $isOurs = { param($row) $null -ne $row.CreatedBy -and [int]$row.CreatedBy -eq $script:Marker }
    $untouched = { param($row) $null -eq $row.UpdatedBy -or [int]$row.UpdatedBy -eq $script:Marker }
    foreach ($e in $Entries) {
        $k = "{0}|{1}|{2}" -f $e.Route, $e.Lang, $e.QuestionKey
        $desired[$k] = 1
        if (-not $ExistingByKey.ContainsKey($k)) { $plan.Add([pscustomobject]@{ Type = 'create'; Entry = $e; ExistingId = 0; Reason = $null }); continue }
        $ex = $ExistingByKey[$k]
        if (-not (& $isOurs $ex)) { $plan.Add([pscustomobject]@{ Type = 'skip'; Entry = $e; ExistingId = [int]$ex.Id; Reason = 'an entry with this question exists (made by staff or the automatic job): never touched' }); continue }
        if (-not (& $untouched $ex)) { $plan.Add([pscustomobject]@{ Type = 'skip'; Entry = $e; ExistingId = [int]$ex.Id; Reason = 'edited, retired or changed by staff: never touched' }); continue }
        if ([int]$ex.Status -eq 4) { $plan.Add([pscustomobject]@{ Type = 'reactivate'; Entry = $e; ExistingId = [int]$ex.Id; Reason = $null }); continue }
        $have = if ($PhraseByEntry.ContainsKey([int]$ex.Id)) { @($PhraseByEntry[[int]$ex.Id] | Sort-Object) } else { @() }
        $want = @($e.Phrases | % { $_.Key } | Sort-Object)
        $samePhrases = ($have -join ',') -eq ($want -join ',')
        $sameAnswer = [string]$ex.AnswerText -ceq $e.Answer
        $sameVersion = $null -ne $ex.KnowledgeVersionNumber -and [int]$ex.KnowledgeVersionNumber -eq $VersionNumber
        $activate = ([int]$ex.Status -eq 1)
        if (-not $sameAnswer -or -not $samePhrases) { $plan.Add([pscustomobject]@{ Type = 'update'; Entry = $e; ExistingId = [int]$ex.Id; Reason = $null; Activate = $activate }) }
        elseif (-not $sameVersion) { $plan.Add([pscustomobject]@{ Type = 'restamp'; Entry = $e; ExistingId = [int]$ex.Id; Reason = $null; Activate = $activate }) }
        elseif ($activate) { $plan.Add([pscustomobject]@{ Type = 'activate'; Entry = $e; ExistingId = [int]$ex.Id; Reason = $null }) }
        else { $plan.Add([pscustomobject]@{ Type = 'unchanged'; Entry = $e; ExistingId = [int]$ex.Id; Reason = $null }) }
    }
    foreach ($ex in $ExistingByKey.Values) {
        if ((& $isOurs $ex) -and (& $untouched $ex) -and [int]$ex.Status -ne 4) {
            $k = "{0}|{1}|{2}" -f $ex.RoutePath, $ex.Language, ([string]$ex.QuestionKeyHex).ToLowerInvariant()
            if (-not $desired.ContainsKey($k)) { $plan.Add([pscustomobject]@{ Type = 'retire'; Entry = $null; ExistingId = [int]$ex.Id; Reason = 'the page left the Published knowledge, or its answer no longer passes the screen'; Lang = [string]$ex.Language }) }
        }
    }
    return , $plan
}

function Write-PortalReport($R, $Emit) {
    & $Emit ''
    & $Emit ("=== Portal {0}: Published version {1}, {2} pages of Kind 1 with a route ===" -f $R.Portal, $R.VersionNumber, $R.PageCount)
    foreach ($lang in @('en', 'es')) {
        if (-not $R.Stats.ContainsKey($lang)) { continue }
        $s = $R.Stats[$lang]
        & $Emit ("-- Language {0}" -f $lang)
        if ($s.ContainsKey('pages')) { foreach ($k in ($s['pages'].Keys | Sort-Object)) { & $Emit ("   pages {0}: {1}" -f $k, $s['pages'][$k]) } }
        foreach ($kind in @('purpose', 'how', 'fields', 'task')) {
            if (-not $s.ContainsKey($kind)) { continue }
            foreach ($k in ($s[$kind].Keys | Sort-Object)) { & $Emit ("   entry '{0}' {1}: {2}" -f $kind, $k, $s[$kind][$k]) }
        }
        $items = @($R.Plan | ? { ($_.Entry -and $_.Entry.Lang -eq $lang) -or ($_.Type -eq 'retire' -and $_.Lang -eq $lang) })
        foreach ($t in @('create', 'update', 'restamp', 'reactivate', 'activate', 'retire', 'unchanged', 'skip')) {
            $n = @($items | ? { $_.Type -eq $t }).Count
            $line = "   plan {0}: {1}" -f $t, $n
            if ($t -in @('skip', 'retire') -and $n -gt 0) { $line += ' (' + ((@($items | ? { $_.Type -eq $t } | group Reason | % { "$($_.Name): $($_.Count)" })) -join '; ') + ')' }
            & $Emit $line
        }
    }
    $cats = @(
        @{ Kind = 'purpose'; Cat = 'menu page'; Lang = 'en' }, @{ Kind = 'how'; Cat = 'add page'; Lang = 'en' }, @{ Kind = 'fields'; Cat = 'edit page'; Lang = 'en' },
        @{ Kind = 'purpose'; Cat = 'import page'; Lang = 'en' }, @{ Kind = 'fields'; Cat = 'menu page'; Lang = 'es' }, @{ Kind = 'purpose'; Cat = 'details page'; Lang = 'en' })
    & $Emit ''
    & $Emit "Sample entries of $($R.Portal) (different page kinds):"
    $shown = 0
    foreach ($c in $cats) {
        if ($shown -ge 5) { break }
        $e = @($R.Entries | ? { $_.Kind -eq $c.Kind -and $_.Category -eq $c.Cat -and $_.Lang -eq $c.Lang } | select -First 1)
        if ($e.Count -eq 0) { $e = @($R.Entries | ? { $_.Kind -eq $c.Kind -and $_.Category -eq $c.Cat } | select -First 1) }
        if ($e.Count -eq 0) { continue }
        $e = $e[0]; $shown++
        & $Emit ("[{0}] page '{1}' ({2}), route {3}, language {4}" -f $shown, $e.Title, $e.Category, $e.Route, $e.Lang)
        & $Emit ("    Question: {0}" -f $e.Question)
        & $Emit ("    Phrases ({0}): {1}" -f $e.Phrases.Count, (($e.Phrases | % { $_.Text }) -join ' | '))
        & $Emit ("    Answer ({0} chars): {1}" -f $e.Answer.Length, $e.Answer)
    }
    if ($R.Entries.Count -gt 0) {
        $longest = $R.Entries | Sort-Object { $_.Answer.Length } -Descending | select -First 1
        & $Emit ("Longest answer of {0}: {1} characters, route {2}, language {3}, kind {4}: {5}" -f $R.Portal, $longest.Answer.Length, $longest.Route, $longest.Lang, $longest.Kind, $longest.Answer)
        $over = @($R.Entries | ? { $_.Answer.Length -gt $script:AnswerTarget }).Count
        & $Emit ("Answers over the {0}-character target: {1}" -f $script:AnswerTarget, $over)
    }
}

function Invoke-PortalApply($Cn, $R, $Emit) {
    $done = @{ created = 0; updated = 0; restamped = 0; reactivated = 0; activated = 0; retired = 0; failed = 0 }
    $failures = @{}
    $fail = { param($why) $done.failed++; if (-not $failures.ContainsKey($why)) { $failures[$why] = 0 }; $failures[$why]++ }
    foreach ($a in $R.Plan) {
        try {
            switch ($a.Type) {
                'create' {
                    $e = $a.Entry
                    $id = Invoke-FaqManage $Cn @{ ActionId = 1; PortalCode = $R.Portal; RoutePath = $e.Route; Language = $e.Lang; QuestionText = $e.Question; QuestionKeyHex = $e.QuestionKey; AnswerText = $e.Answer; PhrasesJson = (ConvertTo-PhrasesJson $e.Phrases) }
                    if ($null -eq $id -or $id -le 0) { & $fail "add refused (code $id)"; continue }
                    $rows = Invoke-FaqManage $Cn @{ ActionId = 6; Id = $id; Status = 2 }
                    if ($rows -eq 1) { $done.created++ } else { & $fail "activate refused (code $rows)" }
                }
                { $_ -in @('update', 'restamp', 'reactivate') } {
                    $e = $a.Entry
                    $rows = Invoke-FaqManage $Cn @{ ActionId = 2; Id = $a.ExistingId; RoutePath = $e.Route; Language = $e.Lang; QuestionText = $e.Question; QuestionKeyHex = $e.QuestionKey; AnswerText = $e.Answer; PhrasesJson = (ConvertTo-PhrasesJson $e.Phrases) }
                    if ($rows -ne 1) { & $fail "update refused (code $rows)"; continue }
                    if ($a.Type -eq 'reactivate' -or $a.Activate) {
                        $rows = Invoke-FaqManage $Cn @{ ActionId = 6; Id = $a.ExistingId; Status = 2 }
                        if ($rows -ne 1) { & $fail "activate refused (code $rows)"; continue }
                    }
                    if ($a.Type -eq 'update') { $done.updated++ } elseif ($a.Type -eq 'restamp') { $done.restamped++ } else { $done.reactivated++ }
                }
                'activate' {
                    $rows = Invoke-FaqManage $Cn @{ ActionId = 6; Id = $a.ExistingId; Status = 2 }
                    if ($rows -eq 1) { $done.activated++ } else { & $fail "activate refused (code $rows)" }
                }
                'retire' {
                    $rows = Invoke-FaqManage $Cn @{ ActionId = 6; Id = $a.ExistingId; Status = 4 }
                    if ($rows -eq 1) { $done.retired++ } else { & $fail "retire refused (code $rows)" }
                }
            }
        } catch { & $fail ("error: " + $_.Exception.Message) }
    }
    & $Emit ("Applied to {0}: created {1}, updated {2}, restamped {3}, reactivated {4}, activated {5}, retired {6}, failed {7}." -f $R.Portal, $done.created, $done.updated, $done.restamped, $done.reactivated, $done.activated, $done.retired, $done.failed)
    foreach ($k in $failures.Keys) { & $Emit ("   failure: {0} x {1}" -f $k, $failures[$k]) }
}


# ==== parsing the pack of a page ================================================================================================================================================

$script:Labels = @{
    en = @{ Menu = 'Menu'; Buttons = 'Buttons'; RowMenu = 'Row menu'; Tabs = 'Tabs'; Steps = 'Steps'; Sections = 'Sections'; Filters = 'Filters'; Table = 'Table'; Columns = 'Columns'; GridColumns = 'Embedded grid columns'; GridRowMenu = 'Embedded grid row menu' }
    es = @{ Menu = "Men$([char]0xFA)"; Buttons = 'Botones'; RowMenu = "Men$([char]0xFA) de fila"; Tabs = "Pesta$([char]0xF1)as"; Steps = 'Pasos'; Sections = 'Secciones'; Filters = 'Filtros'; Table = 'Tabla'; Columns = 'Columnas'
            GridColumns = "Columnas de la cuadr$([char]0xED)cula incluida"; GridRowMenu = "Men$([char]0xFA) de fila de la cuadr$([char]0xED)cula incluida" }
}
$script:Unavailable = @('not available in the portal yet', 'not built yet', 'no screen of its own')

# Splits the purpose text into the curated sentence and the labelled segments (a label counts only at the start or after ". ").
function Split-Purpose([string]$Purpose, [string]$Lang) {
    $result = [ordered]@{ Sentence = ''; Segments = @{} }
    if ([string]::IsNullOrWhiteSpace($Purpose)) { return [pscustomobject]$result }
    $labels = $script:Labels[$Lang]
    $alts = ($labels.Values | Sort-Object { $_.Length } -Descending | % { [regex]::Escape($_) }) -join '|'
    $ms = [regex]::Matches($Purpose, "(?:(?<=\. )|^)($alts): ")
    if ($ms.Count -eq 0) { $result.Sentence = $Purpose.Trim(); return [pscustomobject]$result }
    $result.Sentence = $Purpose.Substring(0, $ms[0].Index).Trim()
    for ($i = 0; $i -lt $ms.Count; $i++) {
        $start = $ms[$i].Index + $ms[$i].Length
        $end = if ($i + 1 -lt $ms.Count) { $ms[$i + 1].Index } else { $Purpose.Length }
        $key = ($labels.GetEnumerator() | ? { $_.Value -eq $ms[$i].Groups[1].Value } | select -First 1).Key
        if (-not $result.Segments.ContainsKey($key)) { $result.Segments[$key] = $Purpose.Substring($start, $end - $start).Trim() }
    }
    return [pscustomobject]$result
}

# The menu segment: the sidebar path of a menu page, or the openers of a sub-page.
function Read-MenuSegment([string]$Menu, [string]$Lang) {
    $r = [ordered]@{ Path = $null; Openers = @(); BelongsTo = $null; NeedsRecord = $false; IsSubPage = $false }
    if ([string]::IsNullOrWhiteSpace($Menu)) { return [pscustomobject]$r }
    $mainMenu = if ($Lang -eq 'es') { "Men$([char]0xFA) principal" } else { 'Main Menu' }
    $m = [regex]::Match($Menu, '^(' + [regex]::Escape($mainMenu) + ' > .+?)\.(?:\s|$)')
    if ($m.Success) { $r.Path = $m.Groups[1].Value; return [pscustomobject]$r }
    $r.IsSubPage = $true
    $openRx = if ($Lang -eq 'es') { '(?:Se abre desde) ([^()]+?) \(([^()]*)\) con (.+?)\.(?=\s|$)' } else { 'Open it from ([^()]+?) \(([^()]*)\) with (.+?)\.(?=\s|$)' }
    $seen = @{}
    foreach ($o in [regex]::Matches($Menu, $openRx)) {
        $k = $o.Groups[1].Value + '|' + $o.Groups[3].Value
        if (-not $seen.ContainsKey($k)) { $seen[$k] = 1; $r.Openers += [pscustomobject]@{ Page = $o.Groups[1].Value; Path = $o.Groups[2].Value; With = $o.Groups[3].Value } }
    }
    $belongRx = if ($Lang -eq 'es') { 'Pertenece a ([^()]+?) \(([^()]*)\)\.' } else { 'It belongs to ([^()]+?) \(([^()]*)\)\.' }
    $b = [regex]::Match($Menu, $belongRx)
    if ($b.Success) { $r.BelongsTo = [pscustomobject]@{ Page = $b.Groups[1].Value; Path = $b.Groups[2].Value } }
    $r.NeedsRecord = $Menu.Contains($(if ($Lang -eq 'es') { 'Necesita el registro elegido en la lista.' } else { 'It needs the record chosen in the list.' }))
    return [pscustomobject]$r
}

# A list segment: "A [Write] -> /route; B (asks to confirm); C." -> items with label and route.
function Read-ItemList([string]$Segment) {
    $out = @()
    if ([string]::IsNullOrWhiteSpace($Segment)) { return $out }
    $s = $Segment.Trim().TrimEnd('.')
    foreach ($part in $s -split '; ') {
        $m = [regex]::Match($part.Trim(), '^(?<label>.+?)(?: \[(?:Write|Escritura)\])?(?: \((?:asks to confirm|pide confirmaci.n)\))?(?: -> (?<route>\S+))?$')
        if ($m.Success) { $out += [pscustomobject]@{ Label = $m.Groups['label'].Value.Trim(); Route = $m.Groups['route'].Value } }
    }
    return $out
}

function Read-FieldLines([string]$PackText) {
    $fields = @()
    if ([string]::IsNullOrEmpty($PackText)) { return $fields }
    foreach ($line in ($PackText -split "\r?\n")) {
        if (-not $line.StartsWith('F|')) { continue }
        $p = $line.Split('|')
        if ($p.Count -lt 6) { continue }
        $note = if ($p.Count -gt 6) { ($p[6..($p.Count - 1)] -join '|') } else { '' }
        $max = 0; [void][int]::TryParse($p[4], [ref]$max)
        $fields += [pscustomobject]@{ Label = $p[1].Trim(); Type = $p[2]; Required = ($p[3] -eq 'r'); Max = $max; Note = $note; Sometimes = ($note -match 'required in some cases') }
    }
    return $fields
}

# ==== building the answers ======================================================================================================================================================

function Add-Stop([string]$Text) { $t = $Text.Trim(); if ($t.Length -eq 0) { return $t }; if ($t -match '[.!?]$') { return $t } else { return $t + '.' } }
function Get-DigitCount([string]$Text) { $n = 0; foreach ($c in $Text.ToCharArray()) { if ($c -ge '0' -and $c -le '9') { $n++ } }; return $n }

# "the Add Family button" -> "the **Add Family** button" (and the Spanish forms).
function Format-With([string]$With, [string]$Lang) {
    if ($Lang -eq 'es') {
        $t = [regex]::Replace($With, '(el bot.n) (.+?)(?= o |$)', '$1 **$2**')
        return [regex]::Replace($t, '(la acci.n de fila) (.+?)(?= o |$)', '$1 **$2**')
    }
    return [regex]::Replace($With, 'the (.+?) (button|row action)', 'the **$1** $2')
}
function Format-Opener($Opener, [string]$Lang, [bool]$WithPath) {
    $with = Format-With $Opener.With $Lang
    $from = if ($Lang -eq 'es') { 'Se abre desde' } else { 'Open it from' }
    $conn = if ($Lang -eq 'es') { 'con' } else { 'with' }
    $pathText = if ($WithPath -and $Opener.Path) { " ($($Opener.Path))" } else { '' }
    return "$from **$($Opener.Page)**$pathText $conn $with."
}

function Select-MainButtons($Buttons, [int]$Max) {
    $skip = @('back', 'cancel', 'close', 'save', 'confirm', 'discard', 'save changes')
    $list = @($Buttons | ? { $skip -notcontains $_.Label.ToLowerInvariant() })
    if ($list.Count -gt $Max) { $list = @($list | select -First $Max) }
    return $list
}
function Format-Buttons($Buttons, [string]$Lang, $TitleByRoute) {
    $parts = foreach ($b in $Buttons) {
        $opens = ''
        if ($b.Route -and $TitleByRoute.ContainsKey($b.Route)) {
            $t = $TitleByRoute[$b.Route][$Lang]
            if ($t) { $opens = $(if ($Lang -eq 'es') { " (abre $t)" } else { " (opens $t)" }) }
        }
        "**$($b.Label)**$opens"
    }
    return ($parts -join ', ')
}

# Entry 1: what the page is for. Steps from the longest to the shortest until it fits the target.
function New-PurposeAnswer($Page, [string]$Lang, $TitleByRoute) {
    $purpose = if ($Lang -eq 'es') { $Page.PurposeEs } else { $Page.PurposeEn }
    $sp = Split-Purpose $purpose $Lang
    if ([string]::IsNullOrWhiteSpace($sp.Sentence)) { return [pscustomobject]@{ Text = $null; Reason = 'no purpose sentence' } }
    $menu = Read-MenuSegment $sp.Segments['Menu'] $Lang
    $buttons = @(Read-ItemList $sp.Segments["Buttons"])
    $isForm = $Page.RoutePath -match '^/(add|edit)-'
    $hasSave = @($buttons | ? { $_.Label -ieq 'Save' }).Count -gt 0
    $firstSentence = ([regex]::Match($sp.Sentence, '^.+?[.!?](?=\s|$)')).Value
    if ([string]::IsNullOrWhiteSpace($firstSentence)) { $firstSentence = Add-Stop $sp.Sentence }
    foreach ($variant in @(@{ S = (Add-Stop $sp.Sentence); B = 4 }, @{ S = (Add-Stop $sp.Sentence); B = 2 }, @{ S = (Add-Stop $sp.Sentence); B = 0 }, @{ S = $firstSentence; B = 2 }, @{ S = $firstSentence; B = 0 })) {
        $t = $variant.S
        if ($menu.Path) { $t += $(if ($Lang -eq 'es') { " Men$([char]0xFA): $($menu.Path)." } else { " Menu: $($menu.Path)." }) }
        elseif ($menu.Openers.Count -gt 0) {
            $notIn = if ($Lang -eq 'es') { " No est$([char]0xE1) en el men$([char]0xFA). " } else { ' It is not in the menu. ' }
            $t += $notIn + (Format-Opener $menu.Openers[0] $Lang $false)
        }
        $main = @(Select-MainButtons $buttons $variant.B)
        if ($main.Count -gt 0) { $t += $(if ($Lang -eq 'es') { ' Botones principales: ' } else { ' Main buttons: ' }) + (Format-Buttons $main $Lang $TitleByRoute) + '.' }
        elseif ($isForm -and $hasSave) { $t += $(if ($Lang -eq 'es') { ' Use **Save** para guardar los datos.' } else { ' Select **Save** to store your entries.' }) }
        if ($t.Length -le $script:AnswerTarget) { return [pscustomobject]@{ Text = $t; Reason = $null } }
        $last = $t
    }
    return [pscustomobject]@{ Text = $last; Reason = $null }
}

# Entry 2: how to get to the page.
function New-HowAnswer($Page, [string]$Lang) {
    $purpose = if ($Lang -eq 'es') { $Page.PurposeEs } else { $Page.PurposeEn }
    $sp = Split-Purpose $purpose $Lang
    $menu = Read-MenuSegment $sp.Segments['Menu'] $Lang
    $record = if ($Lang -eq 'es') { ' Elija primero un registro en la lista.' } else { ' Choose a record in the list first.' }
    if ($menu.Path) { return [pscustomobject]@{ Text = $(if ($Lang -eq 'es') { "Abra esta p$([char]0xE1)gina desde el men$([char]0xFA): $($menu.Path)." } else { "Open this page from the menu: $($menu.Path)." }); Reason = $null } }
    $notIn = if ($Lang -eq 'es') { "Esta p$([char]0xE1)gina no est$([char]0xE1) en el men$([char]0xFA)." } else { 'This page is not in the menu.' }
    if ($menu.Openers.Count -gt 0) {
        foreach ($variant in @(@{ N = 2; P = $true }, @{ N = 1; P = $true }, @{ N = 1; P = $false })) {
            $t = $notIn
            foreach ($o in @($menu.Openers | select -First $variant.N)) { $t += ' ' + (Format-Opener $o $Lang $variant.P) }
            if ($menu.NeedsRecord) { $t += $record }
            if ($t.Length -le $script:AnswerTarget) { return [pscustomobject]@{ Text = $t; Reason = $null } }
        }
        return [pscustomobject]@{ Text = $t; Reason = $null }
    }
    if ($menu.BelongsTo) {
        $belongs = if ($Lang -eq 'es') { " Pertenece a **$($menu.BelongsTo.Page)** ($($menu.BelongsTo.Path))." } else { " It belongs to **$($menu.BelongsTo.Page)** ($($menu.BelongsTo.Path))." }
        $t = $notIn + $belongs; if ($menu.NeedsRecord) { $t += $record }
        return [pscustomobject]@{ Text = $t; Reason = $null }
    }
    return [pscustomobject]@{ Text = $null; Reason = 'no menu path or opener in the pack' }
}

# Entry 3: the fields. Limits are written only while the digit budget of the text allows (the service refuses 7 digits or more in an answer).
function New-FieldsAnswer($Page, [string]$Lang, $Fields) {
    $req = @($Fields | ? { $_.Required -and -not $_.Sometimes }); $some = @($Fields | ? { $_.Sometimes }); $opt = @($Fields | ? { -not $_.Required -and -not $_.Sometimes })
    $es = $Lang -eq 'es'
    $typeHint = @{
        en = @{ Date = 'date'; Time = 'time'; Email = 'email'; Phone = 'phone number'; Number = 'number'; File = 'file'; Url = 'web link' }
        es = @{ Date = 'fecha'; Time = 'hora'; Email = 'correo electrónico'; Phone = "tel$([char]0xE9)fono"; Number = "n$([char]0xFA)mero"; File = 'archivo'; Url = 'enlace web' }
    }[$Lang]
    $digitsLeft = ($script:PersonalDigitCount - 1)
    $budget = $script:AnswerTarget
    $more = if ($es) { 'y otros' } else { 'and others' }
    $text = ''
    $groups = @(
        @{ Items = $req; Head = $(if ($es) { 'Campos obligatorios: ' } else { 'Required fields: ' }); Detail = $true }
        @{ Items = $some; Head = $(if ($es) { ' Obligatorios en algunos casos: ' } else { ' Required in some cases: ' }); Detail = $false }
        @{ Items = $opt; Head = $(if ($es) { ' Campos opcionales: ' } else { ' Optional fields: ' }); Detail = $false }
    )
    if ($req.Count -eq 0) { $text = $(if ($es) { 'Ning' + [char]0xFA + 'n campo es siempre obligatorio.' } else { 'No field is always required.' }) }
    $truncated = $false
    foreach ($g in $groups) {
        if ($g.Items.Count -eq 0 -or $truncated) { continue }
        $piece = $g.Head; $first = $true; $added = 0
        foreach ($f in $g.Items) {
            $hints = @()
            if ($g.Detail) {
                if ($typeHint.ContainsKey($f.Type)) { $hints += $typeHint[$f.Type] }
                if ($f.Max -gt 0) {
                    $limit = if ($es) { "hasta $($f.Max) caracteres" } else { "up to $($f.Max) characters" }
                    $d = Get-DigitCount $limit
                    if ($d -le $digitsLeft) { $hints += $limit; $digitsLeft -= $d }
                }
            }
            $item = "**$($f.Label)**" + $(if ($hints.Count -gt 0) { ' (' + ($hints -join ', ') + ')' } else { '' })
            $d2 = Get-DigitCount $item
            $candidate = $piece + $(if ($first) { '' } else { ', ' }) + $item
            if (($text + $candidate).Length + 2 + $more.Length -gt $budget -and $added -gt 0) { $piece += ", $more"; $truncated = $true; break }
            if ($d2 -gt $digitsLeft -and $item -match '\d') { continue }
            $piece = $candidate; $first = $false; $added++
            if ($item -match '\d') { $digitsLeft -= (Get-DigitCount ($item -replace '\*\*[^*]*\*\*', '')) }
        }
        if ($added -gt 0 -or $truncated) { $text += $piece + '.' }
    }
    if ([string]::IsNullOrWhiteSpace($text)) { return [pscustomobject]@{ Text = $null; Reason = 'no fields' } }
    return [pscustomobject]@{ Text = $text.Trim(); Reason = $null }
}

# ==== the entries of one portal =================================================================================================================================================

function Get-PageCategory([string]$Route, $Menu) {
    if ($Route -match '^/add-') { return 'add page' }
    if ($Route -match '^/edit-') { return 'edit page' }
    if ($Route -match '^/import-') { return 'import page' }
    if ($Route -match 'print') { return 'print page' }
    if ($Route -match 'detail') { return 'details page' }
    if ($Menu.Path) { return 'menu page' }
    return 'other page'
}

# Builds every desired entry of one portal (and the skipped ones with the reason). $Pages = the Published Kind 1 pages with a route.
function New-PortalEntries([string]$PortalCode, $Pages, $NameIndex, [string[]]$PublishedRoutes, $Stats) {
    $titleByRoute = @{}
    foreach ($p in $Pages) { $titleByRoute[$p.RoutePath] = @{ en = $p.TitleEn; es = $p.TitleEs } }
    $entries = New-Object System.Collections.Generic.List[object]
    foreach ($page in $Pages) {
        $stat = $Stats
        $unavailable = $false
        foreach ($u in $script:Unavailable) { if ($page.PurposeEn -and $page.PurposeEn.IndexOf($u, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $unavailable = $true } }
        if ($unavailable) { Add-Count $stat 'en' 'pages' 'skipped: page not available in the portal'; if ($page.TitleEs -and $page.PurposeEs) { Add-Count $stat 'es' 'pages' 'skipped: page not available in the portal' }; continue }
        $fields = @(Read-FieldLines $page.PackText)
        foreach ($lang in @('en', 'es')) {
            if ($lang -eq 'es' -and ([string]::IsNullOrWhiteSpace($page.TitleEs) -or [string]::IsNullOrWhiteSpace($page.PurposeEs))) { Add-Count $stat 'es' 'pages' 'skipped: no Spanish title or purpose'; continue }
            Add-Count $stat $lang 'pages' 'considered'
            $purpose = if ($lang -eq 'es') { $page.PurposeEs } else { $page.PurposeEn }
            $sp = Split-Purpose $purpose $lang
            $menu = Read-MenuSegment $sp.Segments['Menu'] $lang
            $category = Get-PageCategory $page.RoutePath $menu
            $hasTable = $sp.Segments.ContainsKey('Table') -or $sp.Segments.ContainsKey('Columns')
            $kinds = @('purpose', 'how')
            $isForm = $page.RoutePath -match '^/(add|edit)-'
            $pureForm = (-not $hasTable) -and (@($fields | ? { $_.Required }).Count -gt 0) -and ($page.RoutePath -notmatch '^/(import|print)-')
            if ($isForm -or $pureForm) { $kinds += 'fields' }
            foreach ($kind in $kinds) {
                $built = switch ($kind) {
                    'purpose' { New-PurposeAnswer $page $lang $titleByRoute }
                    'how' { New-HowAnswer $page $lang }
                    'fields' { New-FieldsAnswer $page $lang $fields }
                }
                if ($null -eq $built.Text) { Add-Count $stat $lang $kind "skipped: $($built.Reason)"; continue }
                $def = $script:Texts[$lang][$kind]
                $answer = $built.Text.Trim()
                if ($answer.Length -gt $script:MaxAnswer) { Add-Count $stat $lang $kind 'skipped: answer longer than 4000 characters'; continue }
                $rule = Test-AnswerScreen $answer $NameIndex $PublishedRoutes
                if ($null -ne $rule) { Add-Count $stat $lang $kind ("skipped: screen " + $rule); continue }
                $entries.Add([pscustomobject]@{
                        Portal = $PortalCode; Route = $page.RoutePath; Lang = $lang; Kind = $kind; Category = $category; Title = $page.TitleEn
                        Question = $def.Question; QuestionKey = $def.Key; Phrases = $def.Phrases; Answer = $answer
                    })
                Add-Count $stat $lang $kind 'desired'
            }
        }
    }
    return , $entries
}

# The curated task questions of one portal (scripts/ai-knowledge/curation/faq-{portal}.json): "how do I add a family", written by hand from the Published catalog.
# File shape: { "entries": [ { "route": "/families" (the page the task starts on), "en": { "question": "...", "phrases": ["..."], "answer": "..." }, "es": { ... } } ] }.
# Every question, phrase and answer goes through the same screen as a generated entry; an entry that fails it, names a route that is not Published, or reuses a question or
# phrase of another entry of the same page and language is skipped with its reason (it is listed in the dry run). The route is required: a task is answered only on the page where it starts.
function New-CuratedEntries([string]$PortalCode, $Pages, $NameIndex, [string[]]$PublishedRoutes, $Stats, $Taken) {
    $result = New-Object System.Collections.Generic.List[object]
    $file = Join-Path $PSScriptRoot ("curation\faq-{0}.json" -f $PortalCode)
    if (-not (Test-Path -LiteralPath $file)) { return , $result }
    $doc = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
    $titleByRoute = @{}
    foreach ($p in $Pages) { $titleByRoute[$p.RoutePath] = $p.TitleEn }
    $questionKeys = @{}
    $phraseKeys = @{}
    foreach ($t in $Taken) {
        $questionKeys[("{0}|{1}|{2}" -f $t.Route, $t.Lang, $t.QuestionKey)] = 1
        foreach ($ph in $t.Phrases) { $phraseKeys[("{0}|{1}|{2}" -f $t.Route, $t.Lang, $ph.Key)] = 1 }
    }
    foreach ($item in @($doc.entries)) {
        $route = [string]$item.route
        foreach ($lang in @('en', 'es')) {
            $part = $item.$lang
            if ($null -eq $part) { continue }
            if ([string]::IsNullOrWhiteSpace($route) -or $PublishedRoutes -notcontains $route) { Add-Count $Stats $lang 'task' 'skipped: route is not in the Published catalog'; continue }
            $question = ([string]$part.question).Trim(); $answer = ([string]$part.answer).Trim()
            if ($question.Length -eq 0 -or $answer.Length -eq 0) { Add-Count $Stats $lang 'task' 'skipped: empty question or answer'; continue }
            if ($question.Length -gt $script:MaxQuestion) { Add-Count $Stats $lang 'task' 'skipped: question too long'; continue }
            if ($answer.Length -gt $script:MaxAnswer) { Add-Count $Stats $lang 'task' 'skipped: answer longer than 4000 characters'; continue }
            $def = New-TextDefinition $question @($part.phrases | % { [string]$_ })
            if ($def.Phrases.Count -gt $script:MaxPhrases) { Add-Count $Stats $lang 'task' 'skipped: more than 20 phrases'; continue }
            $bad = $null
            foreach ($ph in $def.Phrases) { $r = Test-QuestionScreen $ph.Text $NameIndex; if ($r) { $bad = "question screen $r"; break } }
            if ($null -eq $bad) { $r = Test-AnswerScreen $answer $NameIndex $PublishedRoutes; if ($r) { $bad = "screen $r" } }
            if ($null -ne $bad) { Add-Count $Stats $lang 'task' "skipped: $bad"; Write-Host ("   task skipped ({0}, {1}, {2}): {3}" -f $bad, $route, $lang, $question); continue }
            $qk = "{0}|{1}|{2}" -f $route, $lang, $def.Key
            if ($questionKeys.ContainsKey($qk)) { Add-Count $Stats $lang 'task' 'skipped: the question is already an entry of this page'; Write-Host ("   task skipped (duplicate question, {0}, {1}): {2}" -f $route, $lang, $question); continue }
            $clash = @($def.Phrases | ? { $phraseKeys.ContainsKey(("{0}|{1}|{2}" -f $route, $lang, $_.Key)) })
            if ($clash.Count -gt 0) { Add-Count $Stats $lang 'task' 'skipped: a phrase is used by another entry of this page'; Write-Host ("   task skipped (phrase used by another entry, {0}, {1}): {2} | {3}" -f $route, $lang, $question, $clash[0].Text); continue }
            $questionKeys[$qk] = 1
            foreach ($ph in $def.Phrases) { $phraseKeys[("{0}|{1}|{2}" -f $route, $lang, $ph.Key)] = 1 }
            $result.Add([pscustomobject]@{ Portal = $PortalCode; Route = $route; Lang = $lang; Kind = 'task'; Category = 'task'; Title = $titleByRoute[$route]; Question = $def.Question; QuestionKey = $def.Key; Phrases = $def.Phrases; Answer = $answer })
            Add-Count $Stats $lang 'task' 'desired'
        }
    }
    return , $result
}

# A statistics bag: Stats[lang][kind][label] = count.
function Add-Count($Stats, [string]$Lang, [string]$Kind, [string]$Label) {
    if (-not $Stats.ContainsKey($Lang)) { $Stats[$Lang] = @{} }
    if (-not $Stats[$Lang].ContainsKey($Kind)) { $Stats[$Lang][$Kind] = @{} }
    if (-not $Stats[$Lang][$Kind].ContainsKey($Label)) { $Stats[$Lang][$Kind][$Label] = 0 }
    $Stats[$Lang][$Kind][$Label]++
}

# ==== the database ==============================================================================================================================================================

# The connection string is built here and never printed or logged. The password comes only from SQLCMDPASSWORD.
function New-SqlConnection([string]$Srv, [string]$Db) {
    $auth = 'Integrated Security=True'
    if (-not [string]::IsNullOrWhiteSpace($SqlUser)) {
        if ([string]::IsNullOrEmpty($env:SQLCMDPASSWORD)) { throw '-SqlUser needs the password in the environment variable SQLCMDPASSWORD.' }
        $auth = "User Id=$SqlUser;Password=$($env:SQLCMDPASSWORD)"
    }
    $cn = New-Object System.Data.SqlClient.SqlConnection "Server=$Srv;Database=$Db;$auth;TrustServerCertificate=True;Encrypt=True;Application Name=AIDefaultFaq"
    $cn.Open()
    return $cn
}
function Invoke-Select($Cn, [string]$Sql, [hashtable]$Params = @{}) {
    $cmd = $Cn.CreateCommand(); $cmd.CommandText = $Sql; $cmd.CommandTimeout = 120
    foreach ($k in $Params.Keys) { [void]$cmd.Parameters.AddWithValue("@$k", $Params[$k]) }
    $rd = $cmd.ExecuteReader(); $rows = New-Object System.Collections.Generic.List[object]
    try {
        while ($rd.Read()) { $o = [ordered]@{}; for ($i = 0; $i -lt $rd.FieldCount; $i++) { $o[$rd.GetName($i)] = $(if ($rd.IsDBNull($i)) { $null } else { $rd.GetValue($i) }) }; $rows.Add([pscustomobject]$o) }
    } finally { $rd.Close() }
    return $rows.ToArray()
}
function Invoke-FaqManage($Cn, [hashtable]$P) {
    $cmd = $Cn.CreateCommand(); $cmd.CommandType = [System.Data.CommandType]::StoredProcedure; $cmd.CommandText = 'AIAssistant.usp_Faq_Manage'; $cmd.CommandTimeout = 60
    $add = { param($name, $type, $size, $value) $prm = $cmd.Parameters.Add("@$name", $type, $size); $prm.Value = $(if ($null -eq $value) { [DBNull]::Value } else { $value }) }
    & $add 'ActionId' ([System.Data.SqlDbType]::Int) 0 $P.ActionId
    if ($P.ContainsKey('Id')) { & $add 'Id' ([System.Data.SqlDbType]::Int) 0 $P.Id }
    if ($P.ContainsKey('PortalCode')) { & $add 'PortalCode' ([System.Data.SqlDbType]::VarChar) 30 $P.PortalCode }
    if ($P.ContainsKey('RoutePath')) { & $add 'RoutePath' ([System.Data.SqlDbType]::NVarChar) 200 $P.RoutePath }
    if ($P.ContainsKey('Language')) { & $add 'Language' ([System.Data.SqlDbType]::VarChar) 10 $P.Language }
    if ($P.ContainsKey('QuestionText')) { & $add 'QuestionText' ([System.Data.SqlDbType]::NVarChar) 300 $P.QuestionText }
    if ($P.ContainsKey('QuestionKeyHex')) { & $add 'QuestionKeyHex' ([System.Data.SqlDbType]::Char) 64 $P.QuestionKeyHex }
    if ($P.ContainsKey('AnswerText')) { & $add 'AnswerText' ([System.Data.SqlDbType]::NVarChar) 4000 $P.AnswerText }
    if ($P.ContainsKey('PhrasesJson')) { & $add 'PhrasesJson' ([System.Data.SqlDbType]::NVarChar) -1 $P.PhrasesJson }
    if ($P.ContainsKey('Status')) { & $add 'Status' ([System.Data.SqlDbType]::TinyInt) 0 $P.Status }
    & $add 'UserId' ([System.Data.SqlDbType]::Int) 0 $script:Marker
    $rd = $cmd.ExecuteReader()
    try { if ($rd.Read()) { return [int]$rd.GetValue(0) } else { return $null } } finally { $rd.Close() }
}
function ConvertTo-PhrasesJson($Phrases) {
    $items = @(foreach ($p in $Phrases) { [ordered]@{ PhraseText = $p.Text; PhraseKey = $p.Key; TokenSet = $p.TokenSet } })
    return (ConvertTo-Json -InputObject $items -Compress)
}

# ==== the texts =================================================================================================================================================================

function New-TextDefinition([string]$Question, [string[]]$Others) {
    $phrases = New-Object System.Collections.Generic.List[object]
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($t in @($Question) + $Others) {
        $text = $t.Trim(); $key = Get-FaqKey $text
        if ((ConvertTo-MatchingText $text).Length -gt 0 -and $seen.Add($key)) { $phrases.Add([pscustomobject]@{ Text = $text; Key = $key; TokenSet = (Get-FaqTokenSet $text) }) }
    }
    return [pscustomobject]@{ Question = $Question.Trim(); Key = (Get-FaqKey $Question); Phrases = $phrases.ToArray() }
}

# ==== main ======================================================================================================================================================================

function Invoke-SelfTest {
    $script:fail = 0
    $check = { param($name, $actual, $expected) if ($actual -ne $expected) { Write-Host "FAIL $name : got [$actual] expected [$expected]"; $script:fail++ } else { Write-Host "ok   $name" } }
    & $check 'normalize accents' (ConvertTo-MatchingText '¿Cómo agrego una Familia, año?') 'como agrego una familia año'
    & $check 'key equal punctuation' (Get-FaqKey 'how, do I add a family???') (Get-FaqKey '  how DO i add A family ')
    & $check 'key of empty' (Get-FaqKey '?!') (Get-Sha256Hex '')
    & $check 'key differs' ((Get-FaqKey 'How do I add a family') -ne (Get-FaqKey 'How can I add a family')) $true
    & $check 'tokens 1' (Get-FaqTokenSet 'How do I add a family?') 'add family how'
    & $check 'tokens 2' (Get-FaqTokenSet 'add the family and add the family') 'add family'
    & $check 'tokens 3' (Get-FaqTokenSet 'Zebra apple Mango') 'apple mango zebra'
    & $check 'tokens 4' (Get-FaqTokenSet '¿Cómo puedo agregar una familia?') 'agregar como familia'
    & $check 'tokens 5' (Get-FaqTokenSet 'how do I NOT add a family') 'add family how not'
    & $check 'tokens 6' (Get-FaqTokenSet 'how do I add 3 families') '3 add families how'
    & $check 'tokens stop only' (Get-FaqTokenSet 'can I please') ''
    & $check 'personal email' (Test-LooksPersonal 'write to a@b.org') $true
    & $check 'personal digits' (Test-LooksPersonal 'call 1234567') $true
    & $check 'personal 6 digits' (Test-LooksPersonal 'at most 123456') $false
    $idx = New-NameIndex @('St. Mary''s Parish', 'Holy Cross')
    & $check 'tenant name' (Test-ContainsTenantName 'Visit Saint Marys parish today' $idx) $true
    & $check 'tenant name whole words' (Test-ContainsTenantName 'the crossing is open' $idx) $false
    & $check 'screen url' (Test-AnswerScreen 'go to https://example.org' $idx @()) 'CATALOG_ONLY'
    & $check 'screen route unknown' (Test-AnswerScreen 'open /nowhere-page' $null @('/families')) 'CATALOG_ONLY'
    & $check 'screen route known' (Test-AnswerScreen 'open /families' $null @('/families')) $null
    & $check 'screen plain' (Test-AnswerScreen 'Open this page from the menu: Main Menu > Parish > People > Families.' $null @()) $null
    & $check 'screen claim' (Test-AnswerScreen 'I have created the record.' $null @()) 'CONFIRM_BEFORE_CHANGE'
    & $check 'screen permanent delete' (Test-AnswerScreen 'It will permanently delete the record.' $null @()) 'NO_PERMANENT_DELETE'
    & $check 'screen offer' (Test-AnswerScreen 'I will reset the password for you.' $null @()) 'RESTRICTED_ACTIVITY'
    & $check 'phrase json' ((ConvertTo-PhrasesJson @([pscustomobject]@{ Text = 'a'; Key = ('0' * 64); TokenSet = 'a' })).StartsWith('[{')) $true
    Write-Host "self test: $($script:fail) failure(s)"
    if ($script:fail -gt 0) { exit 1 }
}

if ($MyInvocation.InvocationName -ne '.') {
    if ($SelfTest) { Invoke-SelfTest; exit 0 }
    if ($Apply -and $DryRun) { throw 'Pass -DryRun or -Apply, not both.' }
    $doApply = [bool]$Apply
    if ([string]::IsNullOrWhiteSpace($Server) -or [string]::IsNullOrWhiteSpace($Database)) { throw '-Server and -Database are required (no default: the shared server is never assumed).' }
    if ($Database -notlike '*_scratch' -and -not $AllowNonScratch) { throw "Refusing '$Database': the database name must end in _scratch (or pass -AllowNonScratch on purpose; a dry run is read only)." }
    $root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    if ([string]::IsNullOrWhiteSpace($SummaryPath)) { $SummaryPath = Join-Path ([System.IO.Path]::GetTempPath()) 'default-faq-summary.txt' }
    if ((Resolve-Path -LiteralPath (Split-Path -Parent $SummaryPath)).Path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { throw '-SummaryPath must be outside the repository.' }

    # the fixed texts, checked once: a phrase that fails the screen would be refused by the staff screen too
    $script:Texts = @{ en = @{}; es = @{} }
    Initialize-Texts

    $portals = switch ($Portal) { 'Both' { @('diocese', 'parish') } default { @($Portal.ToLowerInvariant()) } }
    $out = New-Object System.Collections.Generic.List[string]
    $emit = { param($line) $out.Add($line); Write-Host $line }
    & $emit ("Default FAQ: mode {0}; portals {1}; database {2}." -f $(if ($doApply) { 'APPLY' } else { 'DRY RUN (read only)' }), ($portals -join ', '), $Database)

    $cn = New-SqlConnection $Server $Database
    try {
        if ($null -eq (Invoke-Select $cn "SELECT OBJECT_ID(N'AIAssistant.FaqEntry') AS T, OBJECT_ID(N'AIAssistant.usp_Faq_Manage') AS P")[0].T) { throw 'The FAQ tables of script 029 and 031 are not in this database.' }
        $names = @(Invoke-Select $cn 'SELECT x.Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 UNION SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0 UNION SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 4' | % { [string]$_.Name })
        $nameIndex = New-NameIndex $names
        & $emit ("Organization names read for the screen: {0} (normalized, {1} usable, longest {2} words)." -f $names.Count, $nameIndex.Set.Count, $nameIndex.MaxWords)
        foreach ($lang in @('en', 'es')) { foreach ($kind in @('purpose', 'how', 'fields')) { $d = $script:Texts[$lang][$kind]; foreach ($ph in $d.Phrases) { $r = Test-QuestionScreen $ph.Text $nameIndex; if ($r) { throw "A fixed phrase fails the screen ($r): $($ph.Text)" } } } }

        $all = @{}   # portal -> result
        foreach ($pc in $portals) {
            $ver = @(Invoke-Select $cn 'SELECT v.Id, v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = @p AND v.Status = 2' @{ p = $pc })
            if ($ver.Count -eq 0) { & $emit "Portal ${pc}: no Published knowledge version; nothing to do (existing script-made entries are NOT retired without a Published version)."; continue }
            $versionId = [int]$ver[0].Id; $versionNumber = [int]$ver[0].VersionNumber
            $pages = @(Invoke-Select $cn 'SELECT p.Id, p.RoutePath, p.TitleEn, p.TitleEs, p.PurposeEn, p.PurposeEs, p.PackText FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @v AND p.Kind = 1 AND p.RoutePath IS NOT NULL ORDER BY p.RoutePath' @{ v = $versionId })
            $routes = @($pages | % { [string]$_.RoutePath })
            $stats = @{}
            $entries = New-PortalEntries $pc $pages $nameIndex $routes $stats
            $curated = New-CuratedEntries $pc $pages $nameIndex $routes $stats $entries
            foreach ($ce in $curated) { $entries.Add($ce) }
            $existing = @(Invoke-Select $cn "SELECT e.Id, e.RoutePath, e.Language, CONVERT(char(64), e.QuestionKey, 2) AS QuestionKeyHex, e.AnswerText, e.Status, e.CreatedBy, e.UpdatedBy, e.KnowledgeVersionNumber FROM AIAssistant.FaqEntry AS e WHERE e.PortalCode = @p" @{ p = $pc })
            $phraseRows = @(Invoke-Select $cn "SELECT p.FaqId, CONVERT(char(64), p.PhraseKey, 2) AS PhraseKeyHex FROM AIAssistant.FaqPhrase AS p INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId WHERE e.PortalCode = @p AND e.CreatedBy = $($script:Marker)" @{ p = $pc })
            $phraseByEntry = @{}
            foreach ($pr in $phraseRows) { if (-not $phraseByEntry.ContainsKey([int]$pr.FaqId)) { $phraseByEntry[[int]$pr.FaqId] = New-Object 'System.Collections.Generic.List[string]' }; $phraseByEntry[[int]$pr.FaqId].Add(([string]$pr.PhraseKeyHex).ToLowerInvariant()) }
            $existingByKey = @{}
            foreach ($e in $existing) { $existingByKey[("{0}|{1}|{2}" -f $e.RoutePath, $e.Language, ([string]$e.QuestionKeyHex).ToLowerInvariant())] = $e }
            $plan = Get-Plan $entries $existingByKey $phraseByEntry $versionNumber
            $all[$pc] = [pscustomobject]@{ Portal = $pc; VersionNumber = $versionNumber; PageCount = $pages.Count; Stats = $stats; Entries = $entries; Plan = $plan; Existing = $existing }
        }

        if (-not [string]::IsNullOrWhiteSpace($ExportPath)) {
            if ((Resolve-Path -LiteralPath (Split-Path -Parent $ExportPath)).Path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { throw '-ExportPath must be outside the repository.' }
            $export = @(foreach ($pc in $portals) { if ($all.ContainsKey($pc)) { foreach ($e in $all[$pc].Entries) { [pscustomobject]@{ Portal = $e.Portal; Route = $e.Route; Lang = $e.Lang; Kind = $e.Kind; Category = $e.Category; Question = $e.Question; Phrases = @($e.Phrases | % { $_.Text }); Answer = $e.Answer } } } })
            [System.IO.File]::WriteAllText($ExportPath, (ConvertTo-Json -InputObject $export -Depth 4), (New-Object System.Text.UTF8Encoding($false)))
            & $emit "Entries exported to: $ExportPath"
        }
        foreach ($pc in $portals) {
            if (-not $all.ContainsKey($pc)) { continue }
            Write-PortalReport $all[$pc] $emit
        }

        if ($doApply) {
            foreach ($pc in $portals) { if ($all.ContainsKey($pc)) { Invoke-PortalApply $cn $all[$pc] $emit } }
        } else {
            & $emit 'Dry run: nothing was written. Re-run with -Apply (a scratch database first) to write.'
        }
    } finally { $cn.Close() }
    [System.IO.File]::WriteAllText($SummaryPath, ($out -join "`r`n"), (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Summary written to: $SummaryPath"
}
