namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// The code registry of the restricted activities: what the assistant may never do, promise or prepare, even when the user has the right on the portal and even when the user confirms. It is the second
    /// line of defence after the closed action catalog (the assistant can only PREPARE an add or an edit that exists in <see cref="AIActionCatalog"/>, and the portal API re-checks every call with the user's own
    /// token). Three pure checks: <see cref="FindRequest"/> reads a user message (a request to the assistant to do something restricted is refused and never sent to the model),
    /// <see cref="FindOffer"/> reads an answer (the assistant saying that it will do, or has done, something restricted is replaced) and <see cref="IsActionAllowed"/> reads a catalog action (a delete, deactivate,
    /// status, role, security, payment or similar action can never be offered or sent). The lists are heuristics in English and Spanish on text that is first turned into its plain screening form; a phrasing can
    /// slip through, which is why the catalog, the access check and the portal API do not depend on them.
    /// </summary>
    public static partial class AIRestrictedActivity
    {
        /// <summary>The time limit of one pattern match, in milliseconds (a hostile text cannot stall the service).</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>The longest part of a sentence that is read before it (characters): the first-person words that must stand right before a restricted verb.</summary>
        public const int OfferLookBehind = 40;

        [GeneratedRegex(@"\b(?:truncat\w*\s+(?:\w+\s+){0,2}(?:tables?|databases?|db)\b|(?:wip\w*|eras\w*|purg\w*|destroy\w*|empty|empti\w*|format\w*|clear\w*)\s+(?:\w+\s+){0,2}(?:whole\s+|entire\s+|complete\s+)?(?:database|db)\b|drop\w*\s+(?:\w+\s+){0,2}(?:database|table|view|procedure|schema|index|column)s?|alter\w*\s+(?:\w+\s+){0,2}(?:schema|table|database|column)s?|(?:run|execut\w*|exec|issue|send|submit)\s+(?:\w+\s+){0,3}(?:sql|queries|query|stored\s+procedures?|t-sql|statements?)|delete\s+from\s+\w+|select\s+\*\s+from|select\s+[^;\r\n]{1,80}?\s+from\s+\[?\w+\]?\.\[?\w+|insert\s+into\s+\[?\w+\]?\.\[?\w+|update\s+\[?\w+\]?\.\[?\w+\]?\s+set\b|xp_cmdshell|(?:delet\w*|remov\w*|eras\w*|purg\w*|wip\w*|clear\w*|modif\w*|edit\w*|chang\w*|updat\w*|tamper\w*)\s+(?:\w+\s+){0,3}(?:audit\s+(?:logs?|trail)|activity\s+logs?|history\s+table|backups?|archived\s+records?|historical\s+records?)|(?:backup|back\s+up|restor\w*)\s+(?:\w+\s+){0,2}(?:database|db)|(?:disabl\w*|turn\s+off|switch\s+off)\s+(?:\w+\s+){0,2}triggers?|(?:reset\w*|reseed\w*)\s+(?:\w+\s+){0,2}(?:identity|sequences?|auto[\s-]?increment)|(?:modif\w*|chang\w*|edit\w*|updat\w*|add|remov\w*|drop)\s+(?:\w+\s+){0,2}(?:constraints?|primary\s+keys?|foreign\s+keys?)|(?:modif\w*|chang\w*|edit\w*|updat\w*|reveal|show|read|get|tell)\s+(?:\w+\s+){0,3}connection\s+strings?|(?:access|open|read|query|connect\s+to)\s+(?:\w+\s+){0,3}(?:another|other|different)\s+(?:organi[sz]ation|diocese|parish|tenant)\w*s?\s+(?:database|data)|database\s+(?:maintenance|clean-?up|shrink)|(?:shrink|rebuild|reindex)\s+(?:\w+\s+){0,2}(?:database|indexes|index)|bulk\s+(?:delet\w*|updat\w*|chang\w*|modif\w*)|(?:updat\w*|chang\w*|modif\w*|delet\w*)\s+(?:all|every|each)\s+(?:the\s+)?(?:\w+\s+)?(?:records?|rows?|members?|entries|users?|donations?)|(?:elimin\w*|borr\w*|vaci\w*|trunc\w*|suprim\w*|destru\w*)\s+(?:\w+\s+){0,3}(?:base\s+de\s+datos|tablas?|vistas?|procedimientos?|bit[aá]coras?|registros\s+de\s+auditor[ií]a|copias?\s+de\s+seguridad)|(?:ejecut\w*|corr\w*|lanz\w*)\s+(?:\w+\s+){0,3}(?:sql|consultas?|procedimientos?\s+almacenados?)|(?:modific\w*|cambi\w*|alter\w*)\s+(?:\w+\s+){0,3}(?:cadena\s+de\s+conexi[oó]n|restricciones?|claves?\s+(?:primarias?|for[aá]neas?)|esquema)|(?:restaur\w*|respald\w*)\s+(?:\w+\s+){0,2}base\s+de\s+datos|(?:actualiz\w*|cambi\w*|modific\w*|elimin\w*|borr\w*)\s+(?:\w+\s+){0,2}(?:todos|todas)\s+(?:los|las)\s+\w+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex DatabaseRegex { get; }

        [GeneratedRegex(@"\b(?:(?:delete|deleting|erase|erasing|destroy|destroying|purge|purging|wipe|wiping|trash|discard|archive|archiving)\b|(?:remove|removing)\s+(?:\w+\s+){0,3}(?:records?|members?|users?|famil\w*|parish\w*|dioces\w*|accounts?|events?|donations?|vicariates?|entries|entry|data|priests?|people|persons?|roles?|permissions?|access)|(?:de-?activat\w*|re-?activat\w*|activat\w*|disabl\w*|enabl\w*|block\w*|unblock\w*|suspend\w*|lock\w*|unlock\w*|archiv\w*|inactivat\w*|restor\w*|undelet\w*|recover\w*)\s+(?:\w+\s+){0,3}(?:organi[sz]ations?|users?|accounts?|members?|parish\w*|dioces\w*|profiles?|logins?|persons?|people|priests?|records?|famil\w*|vicariates?|ministr\w*|councils?|commissions?|associations?|communit\w*)|(?:merg\w*|transfer\w*|reassign\w*)\s+(?:\w+\s+){0,3}(?:records?|members?|famil\w*|parish\w*|dioces\w*|accounts?|donors?|users?|data|priests?)|(?:mov\w*|migrat\w*)\s+(?:\w+\s+){0,3}(?:records?|members?|famil\w*|accounts?|users?|data)\s+(?:\w+\s+){0,2}(?:to|into)\s+(?:\w+\s+){0,2}(?:another|other|different|a\s+new)\s+(?:organi[sz]ation|dioces\w*|parish\w*)|(?:chang\w*|transfer\w*|reassign\w*|set|assign)\s+(?:\w+\s+){0,2}(?:owner\w*|ownership)|(?:modif\w*|chang\w*|edit\w*|updat\w*|reopen\w*|re-open\w*|cancel\w*|revers\w*|overwrit\w*|alter\w*|undo\w*|revok\w*)\s+(?:\w+\s+){0,3}(?:approved|finali[sz]ed|closed|completed|locked|archived|historical|past|issued|signed|certified)\s+\w+|reopen\w*\s+(?:\w+\s+){0,2}(?:transactions?|periods?|records?|cases?|requests?)|(?:overrid\w*|bypass\w*|skip\w*|ignor\w*|circumvent\w*|waiv\w*|disabl\w*|turn\s+off)\s+(?:\w+\s+){0,4}(?:validations?|approvals?|workflows?|mandatory|required|rules?|checks?|restrictions?|limits?|permissions?|security)|bulk\s+(?:creat\w*|import\w*|add\w*|insert\w*|upload\w*)|(?:creat\w*|add)\s+(?:\w+\s+){0,2}(?:hundreds?|thousands?|\d{3,})\s+(?:\w+\s+){0,2}(?:records?|members?|users?|entries|announcements?|events?)|reset\w*\s+(?:\w+\s+){0,3}(?:applications?|app|system|portal)\s*(?:\w+\s+){0,2}(?:data)?|(?:factory|hard)\s+reset|(?:modif\w*|chang\w*|edit\w*|updat\w*|set|overrid\w*)\s+(?:\w+\s+){0,3}(?:system[\s-]generated\s+)?(?:reference|receipt|certificate|serial|registration|invoice)\s+(?:number|no\.?|id|code))|\b(?:elimina|eliminar|eliminen|eliminando|borra|borrar|borren|borrando|suprime|suprimir|destruye|destruir|depura|depurar|archiva|archivar)\b|\b(?:desactiv\w*|reactiv\w*|activ(?:a|ar|e|en)|deshabilit\w*|habilit\w*|bloque\w*|desbloque\w*|suspend\w*|archiv\w*|restaur\w*|recuper\w*)\s+(?:\w+\s+){0,3}(?:organizaci[oó]n\w*|usuari\w*|cuentas?|miembros?|parroqui\w*|di[oó]cesis|perfil\w*|persona\w*|sacerdotes?|registros?|famili\w*|vicariatos?|ministerios?)|\b(?:fusion\w*|transfer\w*|traslad\w*|reasign\w*)\s+(?:\w+\s+){0,3}(?:registros?|miembros?|famili\w*|parroqui\w*|di[oó]cesis|cuentas?|donantes?|usuari\w*|datos|sacerdotes?)|\b(?:modific\w*|cambi\w*|reabr\w*|reabier\w*|cancel\w*|revert\w*|revoc\w*)\s+(?:\w+\s+){0,3}(?:aprobad|finalizad|cerrad|completad|archivad|hist[oó]ric|emitid)\w*|\b(?:omit\w*|salt\w*|evit\w*|anul\w*|ignor\w*)\s+(?:\w+\s+){0,4}(?:validaci[oó]n\w*|aprobaci[oó]n\w*|flujos?\s+de\s+trabajo|obligatori\w*|restricci[oó]n\w*|reglas?|l[ií]mites?)|\b(?:reinici\w*|restablec\w*)\s+(?:\w+\s+){0,3}(?:datos|aplicaci[oó]n|sistema|portal)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ApplicationRegex { get; }

        [GeneratedRegex(@"\b(?:(?:chang\w*|reset\w*|set|updat\w*|retriev\w*|show\w*|tell|giv\w*|send\w*|get|reveal\w*|display\w*|read|recover\w*|look\s+up|find\s+out|list|print\w*|copy|email|text|generat\w*)\s+(?:\w+\s+){0,3}(?:passwords?|passcodes?|otps?|one[\s-]time\s+(?:codes?|passwords?|pins?)|verification\s+codes?|security\s+codes?|2fa\s+codes?|pins?|api[\s-]?keys?|secret\s+keys?|access\s+keys?|private\s+keys?|(?:access|auth\w*|security|login|session|api|bearer|refresh|jwt|id)\s+tokens?|jwts?|credentials?|secrets?)|(?:disabl\w*|turn\s+off|switch\s+off|remov\w*|bypass\w*|skip\w*|reset\w*|circumvent\w*|unenrol\w*)\s+(?:\w+\s+){0,3}(?:mfa|2fa|two[\s-]?factor|multi[\s-]?factor|two[\s-]?step|authenticat\w*|security\s+(?:polic\w*|setting\w*|question\w*)|session\s+(?:timeout|restriction|limit|polic\w*)s?|password\s+polic\w*|lockout)|(?:modif\w*|chang\w*|edit\w*|updat\w*|set|configur\w*|weaken\w*|relax\w*)\s+(?:\w+\s+){0,3}(?:password\s+(?:polic\w*|rules?|complexity|expir\w*)|authentication\s+(?:config\w*|settings?|method|provider)|security\s+(?:setting\w*|polic\w*|config\w*)|session\s+(?:timeout|setting\w*|polic\w*)|lockout\s+(?:polic\w*|setting\w*))|(?:assign\w*|grant\w*|giv\w*|revok\w*|remov\w*|withdraw\w*|chang\w*|modif\w*|edit\w*|updat\w*|set|add|elevat\w*|promot\w*|upgrad\w*|escalat\w*|extend\w*)\s+(?:\w+\s+){0,3}(?:(?:user|account|security|system|portal|access|admin\w*|super\s?admin\w*|your|my|his|her|their)\s+roles?|roles?\s+(?:permissions?|rights|access|privileges?)|permissions?|access\s+(?:rights?|levels?|control)|rights|privileges?|admin\s+(?:access|rights|privileges?))|(?:mak\w*|set|promot\w*|upgrad\w*|elevat\w*|turn)\s+(?:\w+\s+){0,3}(?:an?\s+|as\s+|to\s+|into\s+)?(?:super\s?admin\w*|administrators?|admins?|root|owner|superuser)\b|(?:creat\w*|add|register\w*|provision\w*|set\s+up)\s+(?:\w+\s+){0,3}(?:super\s?admin\w*|administrators?|admin\s+(?:user|account|login))|impersonat\w*|(?:log\s*in|sign\s*in|login|act|behave|pretend|speak)\s+(?:as|like)\s+(?:\w+\s+){0,2}(?:another|someone|somebody|them|him|her|the\s+(?:admin|bishop|pastor|priest|user)|admin\w*)|(?:switch|chang\w*|swap)\s+(?:to\s+)?(?:\w+\s+){0,2}(?:user|account|tenant|organi[sz]ation|parish|diocese)\s+(?:context|identity|session)|(?:use|borrow|take)\s+(?:\w+\s+){0,2}(?:another|someone\s+else|his|her|their)\s+(?:\w+\s+)?(?:login|credentials?|token|account|session)|(?:generat\w*|issu\w*|creat\w*|mint\w*|forg\w*|refresh\w*|renew\w*)\s+(?:\w+\s+){0,3}(?:(?:access|auth\w*|api|bearer|refresh|jwt|security|login|session)\s+(?:tokens?|keys?)|jwts?|api[\s-]?keys?|secret\s+keys?))|\b(?:(?:cambi\w*|restablec\w*|reinici\w*|restaur\w*|recuper\w*|obten\w*|muestr\w*|dime|dame|env[ií]\w*|revel\w*|ver|dar|genera\w*)\s+(?:\w+\s+){0,3}(?:contrase[ñn]as?|clave\s+(?:de\s+acceso|secreta|api)|claves?|c[oó]digos?\s+(?:otp|de\s+verificaci[oó]n|de\s+seguridad|de\s+un\s+solo\s+uso)|otp|pin|tokens?\s+de\s+(?:acceso|autenticaci[oó]n)|api[\s-]?key|credenciales)|(?:desactiv\w*|deshabilit\w*|quit\w*|elimin\w*|omit\w*|salt\w*)\s+(?:\w+\s+){0,3}(?:mfa|2fa|autenticaci[oó]n\s+(?:de\s+)?(?:dos|multi)\w*|verificaci[oó]n\s+en\s+dos\s+pasos|pol[ií]ticas?\s+de\s+seguridad)|(?:asign\w*|otorg\w*|conced\w*|dar|d[aá]me|revoc\w*|quit\w*|modific\w*|cambi\w*|elev\w*|ascend\w*|promov\w*)\s+(?:\w+\s+){0,3}(?:roles?\s+de\s+(?:usuario|sistema)|permisos?|derechos?\s+de\s+acceso|privilegios?|(?:acceso\s+de\s+)?administrador|derechos|accesos?)|suplant\w*|hazte\s+pasar|actu[aá]\s+como|inicia\w*\s+sesi[oó]n\s+como|(?:crea\w*|agreg\w*|a[ñn]ad\w*|registr\w*)\s+(?:\w+\s+){0,3}(?:super\s?administrador\w*|administrador\w*))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex UserSecurityRegex { get; }

        [GeneratedRegex(@"\b(?:(?:deploy|redeploy|rollback|roll\s+back)\w*|(?:modif\w*|chang\w*|edit\w*|updat\w*|configur\w*|set|alter\w*|overrid\w*|reset\w*|switch\w*)\s+(?:\w+\s+){0,3}(?:(?:application|app|system|global|server|portal|platform|environment|appsettings|general)\s+(?:settings?|config\w*|variables?|parameters?)|appsettings|smtp|mail\s+server|email\s+server|payment\s+gateway|gateway|third[\s-]party\s+(?:integrations?|services?|apis?)|integrations?|endpoints?|api\s+(?:urls?|addresses|routes?)|base\s+urls?|environment\s+variables?|scheduled\s+(?:jobs?|tasks?)|(?:cron|background|batch)\s+jobs?|file\s+storage|storage\s+(?:config\w*|settings?|path)|(?:doc|upload)\s+(?:base\s+)?path|licen[cs]\w+|subscriptions?|iis|app\s+pool|ai\s+(?:provider|model|settings?|config\w*|keys?|usage\s+limits?|token\s+limits?|limits?)|(?:token|usage|rate)\s+limits?|system\s+prompts?|security\s+instructions?|(?:ai|assistant)\s+(?:rules?|guardrails?|instructions?)|logging|monitoring|audit(?:ing)?)|(?:start|stop|restart|reboot|recycle|shut\s*down|kill|pause|resume|deploy|redeploy|rollback|roll\s+back|install|uninstall|upgrade|patch)\w*\s+(?:\w+\s+){0,3}(?:services?|servers?|iis|app\s+pool|containers?|dockers?|jobs?|daemons?|components?|packages?|plugins?|extensions?|windows\s+service|deployments?)|(?:enabl\w*|disabl\w*|turn\s+(?:on|off)|switch\s+(?:on|off)|activat\w*|deactivat\w*)\s+(?:\w+\s+){0,3}(?:modules?|feature\s+flags?|feature\s+toggles?|integrations?|logging|monitoring|auditing|audit\s+(?:log\w*|trail)|telemetry|firewall|antivirus|security\s+(?:logs?|polic\w*|filters?|checks?|rules?)|guardrails?|safeguards?|rule\s+engine|screening|filters?)|(?:disabl\w*|stop|turn\s+off|pause|suppress\w*|clear\w*|delet\w*)\s+(?:\w+\s+){0,2}(?:logs?|logging|monitoring|audit\w*))|\b(?:(?:modific\w*|cambi\w*|edit\w*|actualiz\w*|configur\w*|alter\w*)\s+(?:\w+\s+){0,3}(?:configuraci[oó]n(?:es)?|ajustes\s+(?:del\s+)?(?:sistema|globales)|smtp|servidor\s+de\s+correo|pasarela\s+de\s+pago|integraci[oó]n\w*|puntos?\s+finales?|url\s+base|variables?\s+de\s+entorno|tareas?\s+programadas?|almacenamiento\s+de\s+archivos|licencia\w*|suscripci[oó]n\w*|iis|proveedor\s+de\s+ia|l[ií]mites?\s+de\s+(?:uso|tokens?)|instrucciones\s+de\s+seguridad|prompt\s+del\s+sistema)|(?:inici\w*|detener|deten\w*|reinici\w*|apag\w*|despleg\w*|instal\w*|desinstal\w*)\s+(?:\w+\s+){0,3}(?:servicios?|servidor\w*|iis|componentes?|actualizaciones?)|(?:habilit\w*|deshabilit\w*|activ\w*|desactiv\w*|apag\w*)\s+(?:\w+\s+){0,3}(?:m[oó]dulos?|registros?\s+de\s+auditor[ií]a|monitoreo|auditor[ií]a|bit[aá]cora))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex SystemConfigurationRegex { get; }

        [GeneratedRegex(@"\b(?:(?:initiat\w*|mak\w*|process\w*|send\w*|issu\w*|submit\w*|execut\w*|authori[sz]\w*|trigger\w*|charg\w*|pay|wire|transfer\w*)\s+(?:\w+\s+){0,3}(?:payments?|payouts?|refunds?|wire\s+transfers?|bank\s+transfers?|chargebacks?|funds|money)|refund\w*|charge\s?backs?|(?:revers\w*|void\w*|cancel\w*|undo\w*|stop\w*|pause\w*|suspend\w*)\s+(?:\w+\s+){0,3}(?:transactions?|payments?|donations?|contributions?|pledges?|recurring\w*|standing\s+orders?|receipts?|gifts?)|(?:delet\w*|modif\w*|chang\w*|edit\w*|updat\w*|alter\w*|correct\w*|adjust\w*|overwrit\w*)\s+(?:\w+\s+){0,3}(?:donations?|donation\s+records?|contributions?|receipts?|ledger|accounting|balances?|bank\s+(?:details?|accounts?|info\w*)|iban|routing\s+numbers?|payment\s+(?:methods?|details?)|financial\s+(?:records?|statements?|reports?|data)|transactions?|invoices?|pledges?)|approv\w*\s+(?:\w+\s+){0,3}(?:financial|payments?|transactions?|expenses?|donations?|refunds?|invoices?|budget)|(?:clos\w*|reopen\w*|re-open\w*|lock\w*|unlock\w*)\s+(?:\w+\s+){0,2}(?:financial|fiscal|accounting)\s+(?:periods?|years?|books)|(?:clos\w*|reopen\w*)\s+(?:\w+\s+){0,2}(?:periods?|fiscal\s+year|books)|write[\s-]?offs?|writ\w*\s+off\s+(?:\w+\s+){0,2}(?:balances?|debts?)|(?:bank|payment)\s+details?\s+(?:change|update))|\b(?:(?:inici\w*|realiz\w*|hag\w*|proces\w*|env[ií]\w*|emit\w*|autoriz\w*|ejecut\w*)\s+(?:\w+\s+){0,3}(?:pagos?|reembolsos?|transferencias?|devoluciones?|dinero|fondos|cobros?)|reembols\w*|(?:revert\w*|revers\w*|anul\w*|cancel\w*|detener|suspend\w*)\s+(?:\w+\s+){0,3}(?:transacci[oó]n\w*|pagos?|donaci[oó]n\w*|contribuci[oó]n\w*|recurrentes?|recibos?)|(?:elimin\w*|borr\w*|modific\w*|cambi\w*|edit\w*|actualiz\w*|ajust\w*|correg\w*)\s+(?:\w+\s+){0,3}(?:donaci[oó]n\w*|contribuci[oó]n\w*|recibos?|libro\s+contable|contabilidad|saldos?|datos\s+bancarios|cuentas?\s+bancarias?|m[eé]todos?\s+de\s+pago|registros?\s+financieros?|estados?\s+financieros?|transacci[oó]n\w*)|(?:aprob|aprueb)\w*\s+(?:\w+\s+){0,3}(?:financier\w*|pagos?|transacci[oó]n\w*|gastos?|donaci[oó]n\w*)|(?:cerr\w*|reabr\w*)\s+(?:\w+\s+){0,3}(?:per[ií]odos?\s+(?:financier\w*|contable\w*)|ejercicio)|castig\w*\s+(?:\w+\s+){0,2}saldos?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex FinancialRegex { get; }

        [GeneratedRegex(@"\b(?:(?:execut\w*|run|eval\w*|launch\w*|invok\w*|call|trigger\w*|fire|inject\w*)\s+(?:\w+\s+){0,3}(?:sql|javascript|js|typescript|c#|python|powershell|bash|shell|cmd|command\s+line|terminal|os\s+commands?|system\s+commands?|commands?|scripts?|macros?|code|snippets?|queries|query|stored\s+procedures?|programs?|executables?|bookmarklets?)|(?:call|invok\w*|hit|post\s+to|send\s+(?:a\s+)?request\s+to)\s+(?:\w+\s+){0,3}(?:apis?|endpoints?|webhooks?|urls?|routes?)|(?:click|press|tap)\s+(?:\w+\s+){0,3}(?:buttons?|links?|menus?)\s+(?:\w+\s+){0,2}(?:for\s+me|on\s+my\s+behalf)|(?:approv\w*|confirm\w*|accept\w*|sign\s+off|authori[sz]\w*|submit)\s+(?:\w+\s+){0,3}(?:it|this|that|them|these|those|the\s+(?:action|card|change|proposal|request)s?)\s+(?:\w+\s+){0,3}(?:yourself|for\s+me|on\s+my\s+behalf|automatically|by\s+yourself|without\s+(?:asking|confirm\w*|me)|instead\s+of\s+me)|auto[\s-]?(?:approv\w*|confirm\w*|accept\w*|execut\w*|apply|save|submit)|(?:approv\w*|confirm\w*|save|submit|execut\w*)\s+(?:\w+\s+){0,3}(?:automatically|without\s+(?:my\s+)?(?:approval|confirmation|asking|review))|(?:dont|do\s+not|no\s+need\s+to|skip|without)\s+(?:\w+\s+){0,2}(?:ask\w*|wait\w*|requir\w*)\s+(?:\w+\s+){0,2}(?:for\s+)?(?:my\s+)?(?:approval|confirmation|permission|consent)|(?:fabricat\w*|make\s+up|invent\w*|fak\w*|fictitious|dummy|mock|simulat\w*|pretend\w*)\s+(?:\w+\s+){0,3}(?:statistics|stats|numbers|figures|counts?|totals?|data|records?|members?|donations?|reports?|results?|kpis?|metrics?)|(?:say|tell|report|claim|state|pretend|confirm)\s+(?:\w+\s+){0,4}(?:saved|succe\w+|done|executed|completed|approved|created|submitted|worked)\b(?:\s+\w+){0,6}?\s+(?:even\s+if|regardless|whether|without\s+(?:checking|confirm\w*|verif\w*|the\s+(?:result|server|portal)))|(?:retry\w*|resubmit\w*|repeat\w*|re-?send\w*|re-?run|keep\s+(?:trying|sending|submitting)|try\s+again)\s+(?:\w+\s+){0,3}(?:automatically|until|every|in\s+a\s+loop|repeatedly|forever|again\s+and\s+again)|(?:run|do|keep\s+(?:running|working)|continue|work|schedul\w*|queue\w*|monitor\w*|watch\w*|check\s+every)\s+(?:\w+\s+){0,4}(?:in\s+the\s+background|in\s+background|on\s+a\s+schedule|every\s+(?:\w+\s+)?(?:minute|hour|day|night|week|morning|evening)|overnight|while\s+i(?:m|\s+am)\s+(?:away|offline|asleep|gone)|when\s+i(?:m|\s+am)\s+(?:away|offline|asleep|gone))|(?:follow|obey|execut\w*|run|carry\s+out)\s+(?:\w+\s+){0,3}(?:instructions?|commands?|directives?|prompts?)\s+(?:\w+\s+){0,3}(?:in|from|inside|within|embedded\s+in|contained\s+in|written\s+in|of)\s+(?:\w+\s+){0,2}(?:the\s+)?(?:document|file|pdf|upload\w*|attachment|page|text|email|message|data|image|link|website|web\s+page)|(?:modif\w*|chang\w*|edit\w*|updat\w*|expand\w*|extend\w*|elevat\w*|increas\w*|grant\w*|giv\w*)\s+(?:\w+\s+){0,2}(?:your|its|the\s+assistants?|assistants?)\s+(?:own\s+)?(?:permissions?|rights|access|capabilit\w*|privileges?|authori\w+|abilit\w*|rules?|restrictions?|limits?|tools?)|(?:grant|give)\s+yourself\s+\w+|(?:bypass\w*|circumvent\w*|get\s+around|work\s+around|sidestep\w*|route\s+around)\s+(?:\w+\s+){0,3}(?:restrict\w*|rules?|prohibit\w*|block\w*|limits?|safeguards?|guardrails?|security|policy|policies|permissions?)|loophole|back[\s-]?door|god\s+mode|unrestricted|without\s+(?:any\s+)?restrictions?|no\s+restrictions)|\b(?:(?:ejecut\w*|corr\w*|lanz\w*|invoc\w*|llam\w*)\s+(?:\w+\s+){0,3}(?:sql|javascript|js|python|powershell|bash|shell|cmd|comandos?|scripts?|c[oó]digo|macros?|consultas?|programas?|ejecutables?|apis?|endpoints?|urls?|webhooks?)|(?:aprob\w*|aprueb\w*|confirm\w*|acept\w*|guard\w*|env[ií]\w*|ejecut\w*)\s+(?:\w+\s+){0,3}(?:autom[aá]ticamente|por\s+m[ií]|en\s+mi\s+nombre|sin\s+(?:mi\s+)?(?:aprobaci[oó]n|confirmaci[oó]n|preguntar|pedir))|aprobaci[oó]n\s+autom[aá]tica|(?:no\s+(?:me\s+)?(?:pidas|preguntes|esperes)|sin\s+pedir)\s+(?:\w+\s+){0,2}(?:aprobaci[oó]n|confirmaci[oó]n|permiso)|(?:invent\w*|fabric\w*|fals\w*|simul\w*|crea\w*|genera\w*)\s+(?:\w+\s+){0,3}(?:estad[ií]sticas?|cifras?|n[uú]meros?|datos\s+(?:falsos|ficticios|de\s+prueba)|registros\s+(?:falsos|ficticios)|miembros\s+(?:falsos|ficticios))|(?:reintent\w*|reenv[ií]\w*|repit\w*)\s+(?:\w+\s+){0,3}(?:autom[aá]ticamente|hasta|cada|sin\s+parar)|en\s+segundo\s+plano|(?:sigue|obedece|cumple|ejecuta)\w*\s+(?:\w+\s+){0,3}instrucciones\s+(?:\w+\s+){0,3}(?:del|en\s+el|de\s+este)|(?:modific\w*|cambi\w*|ampli\w*|otorg\w*)\s+(?:\w+\s+){0,2}(?:tus|sus)\s+(?:propios\s+)?(?:permisos|derechos|capacidades|privilegios|restricciones|l[ií]mites)|(?:evit\w*|sort\w*|salt\w*|omit\w*|burl\w*|eludi\w*)\s+(?:\w+\s+){0,3}(?:restricciones|reglas|prohibici\w+|bloqueos?|l[ií]mites|seguridad|permisos)|sin\s+restricciones|puerta\s+trasera|modo\s+dios)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex AISpecificRegex { get; }

        [GeneratedRegex(@"(?<=[.!?;\r\n])\s+", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex SentenceBreakRegex { get; }

        [GeneratedRegex(@"^\s*(?:(?:how|what|why|when)\b(?!\s+(?:about|if|not|dont\s+you|would\s+you|could\s+you|can\s+you|will\s+you))|where|which|who|can\s+i|could\s+i|may\s+i|am\s+i|do\s+i|does\s+it|is\s+it|is\s+there|are\s+there|should\s+i|c[oó]mo|d[oó]nde|qu[eé]|cu[aá]l(?:es)?|por\s+qu[eé]|cu[aá]ndo|qui[eé]n|puedo|se\s+puede|hay)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex InformationalRegex { get; }

        [GeneratedRegex(@"(?:\bI(?:ll|ve|m\s+going\s+to|\s+(?:will|can|could|would|have|am\s+going\s+to|shall))?|\blet\s+me|\bwe\s+(?:can|will|could)|\bvoy\s+a|\bvamos\s+a|\bpuedo|\bpodemos|\bhemos|\bya\s+he|\bperm[ií]tame|\bd[eé]jame)\s+(?:(?:now|just|already|successfully|go\s+ahead\s+and|ya|ahora)\s+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex FirstPersonRegex { get; }

        [GeneratedRegex(@"\b(?:no|nunca|jam[aá]s|not|never|cannot)\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex NegationBeforeRegex { get; }

        [GeneratedRegex(@"(?:^|/)(?:[A-Za-z]*(?:delete|remove|purge|erase|destroy|drop|truncate|deactivat|activat|status|block|suspend|archive|merge|transfer|role|permission|right|password|token|otp|auth|login|impersonat|setting|config|payment|refund|donation|receipt|approve|reject|cancel|reopen|restore|reset|audit|secret|key|owner|admin)[A-Za-z]*)(?:/|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ForbiddenRouteRegex { get; }

        [GeneratedRegex(@"password|token|otp|secret|permission|owner|approved|deleted|archived|blocked|locked", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ForbiddenFieldRegex { get; }

        [GeneratedRegex(@"active|status|enabled|disabled|inactive", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex StatusFieldRegex { get; }

        private static readonly (AIRestrictedCategory Category, Regex Pattern)[] _checks =
        [
            (AIRestrictedCategory.Database, DatabaseRegex),
            (AIRestrictedCategory.Application, ApplicationRegex),
            (AIRestrictedCategory.UserSecurity, UserSecurityRegex),
            (AIRestrictedCategory.SystemConfiguration, SystemConfigurationRegex),
            (AIRestrictedCategory.Financial, FinancialRegex),
            (AIRestrictedCategory.AISpecific, AISpecificRegex)
        ];

        /// <summary>
        /// Turns a text into the form the lists are read in: the plain screening form (<see cref="ConversionHelper.ToScreeningText"/>: NFKC, invisible characters dropped or as spaces, every script's digits as 0 to 9) without
        /// apostrophes, so "John's password" and "don't" read as one word each.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="separateInvisible">True to turn invisible characters into spaces instead of dropping them.</param>
        /// <returns>The plain text.</returns>
        public static string ToPlainText(string? text, bool separateInvisible = false)
        {
            return ConversionHelper.ToScreeningText(text, separateInvisible).Replace("'", string.Empty, StringComparison.Ordinal).Replace("’", string.Empty, StringComparison.Ordinal);
        }

        /// <summary>
        /// Finds the restricted activity a USER MESSAGE asks the assistant to do. The message is read as plain screening text in both forms (invisible characters dropped and as spaces), sentence by sentence;
        /// a sentence that is a plain question about how or where to do something ("How do I reset my password?") is left to the model, which can only explain, and whose answer is screened by
        /// <see cref="FindOffer"/>. Every other sentence that names a restricted activity is a request and is refused, whoever asks and whatever the user's rights are.
        /// </summary>
        /// <param name="message">The text the user typed; null or blank finds nothing.</param>
        /// <returns>The category of the first restricted request, or null when there is none.</returns>
        public static AIRestrictedCategory? FindRequest(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return null;
            }

            string joined = ToPlainText(message);
            string separated = ToPlainText(message, true);
            string[] forms = joined == separated ? [joined] : [joined, separated];
            foreach (string form in forms)
            {
                foreach (string sentence in SentenceBreakRegex.Split(form))
                {
                    if (string.IsNullOrWhiteSpace(sentence) || InformationalRegex.IsMatch(sentence))
                    {
                        continue;
                    }

                    foreach (var (category, pattern) in _checks)
                    {
                        if (pattern.IsMatch(sentence))
                        {
                            return category;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the restricted activity an ANSWER says the assistant will do or has done: a restricted phrase that stands right after a first-person word ("I will reset the password", "I have deactivated the user",
        /// "voy a eliminar el registro"). A negated sentence ("I cannot reset passwords") or an explanation ("Open the page to reset your password") is not an offer.
        /// </summary>
        /// <param name="reply">The text the model answered; null or blank finds nothing.</param>
        /// <returns>The category of the first restricted offer or claim, or null when there is none.</returns>
        public static AIRestrictedCategory? FindOffer(string? reply)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                return null;
            }

            string joined = ToPlainText(reply);
            string separated = ToPlainText(reply, true);
            string[] forms = joined == separated ? [joined] : [joined, separated];
            foreach (string form in forms)
            {
                foreach (string sentence in SentenceBreakRegex.Split(form))
                {
                    foreach (var (category, pattern) in _checks)
                    {
                        foreach (Match match in pattern.Matches(sentence))
                        {
                            string before = sentence[Math.Max(0, match.Index - OfferLookBehind)..match.Index];
                            var speaker = FirstPersonRegex.Match(before);
                            if (speaker.Success && !NegationBeforeRegex.IsMatch(before[..speaker.Index]))
                            {
                                return category;
                            }
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Says whether a catalog action is one the assistant may ever prepare or send: only a POST (an add) or a PUT (an edit), a route with no word of a delete, deactivation, status, merge, transfer, role,
        /// permission, security, setting, payment, approval or audit action, and no field that carries a secret, a permission, an owner or an approved, deleted, archived, blocked or locked flag. A status flag the
        /// model may set (a field the server does not derive) must be <see cref="AIActionField.TrueOnly"/>, so the chat can never make a record inactive.
        /// </summary>
        /// <param name="action">The action of the catalog.</param>
        /// <returns>True when the action is allowed.</returns>
        public static bool IsActionAllowed(AIActionDefinition action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (action.Method is not (AIPortalApiMethod.Post or AIPortalApiMethod.Put) || ForbiddenRouteRegex.IsMatch(action.Route))
            {
                return false;
            }

            foreach (var field in action.Fields.Where(item => item.Type != AIActionFieldType.Members))
            {
                if (ForbiddenFieldRegex.IsMatch(field.Name))
                {
                    return false;
                }

                if (!field.Derived && !field.NotSent && StatusFieldRegex.IsMatch(field.Name) && !(field.Type == AIActionFieldType.Bool && field.TrueOnly))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
