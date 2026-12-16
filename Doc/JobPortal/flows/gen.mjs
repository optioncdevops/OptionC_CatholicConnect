// Generates the Job Portal flow diagrams (DOT -> SVG with Graphviz wasm -> PNG 2x with resvg).
import { Graphviz } from '@hpcc-js/wasm-graphviz';
import { Resvg } from '@resvg/resvg-js';
import fs from 'node:fs';
import path from 'node:path';

const OUT = process.argv[2];
fs.mkdirSync(OUT, { recursive: true });

const HEAD = (title, dir = 'TB') => `digraph G {
  graph [rankdir=${dir}, fontname="Arial", fontsize=22, labelloc=t, label=<<B>${title}</B><BR/><FONT POINT-SIZE="8"> </FONT><BR/><FONT POINT-SIZE="12" COLOR="#555555">Catholic Connect Job Portal - branch dev_jobportal</FONT>>, bgcolor="white", pad=0.4, nodesep=0.45, ranksep=0.5, newrank=true, compound=true];
  node [fontname="Arial", fontsize=13, shape=box, style="rounded,filled", fillcolor="#DEEAF6", color="#2E5597", penwidth=1.3, margin="0.18,0.08"];
  edge [fontname="Arial", fontsize=11, color="#404040", fontcolor="#1F3864", arrowsize=0.8];
`;
// node helpers (DOT fragments)
const S = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}", shape=oval, fillcolor="#C6E0B4", color="#548235"];`; // start / end ok
const X = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}", shape=box, style="rounded,filled", fillcolor="#F8CBAD", color="#C00000"];`; // refusal / end
const D = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}", shape=diamond, style="filled", fillcolor="#FFF2CC", color="#BF8F00", margin="0.04,0.04"];`;
const P = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}"];`;
const DB = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}", shape=cylinder, style="filled", fillcolor="#EDEDED", color="#595959"];`;
const ST = (id, l) => `${id} [label="${l.replace(/"/g, "\\\"")}", shape=box, style="rounded,filled,bold", fillcolor="#E2EFDA", color="#375623", penwidth=2];`;
const lane = (id, label, fill, body) => `subgraph cluster_${id} { label=<<B>${label.replace(/->/g, "&#8594;").replace(/’/g, "&#8217;")}</B>>; fontsize=15; margin=18; style="filled,rounded"; fillcolor="${fill}"; color="#A6A6A6"; ${body} }`;
const Y = 'label="yes"', N = 'label="no"';

const diagrams = {};

// ---------------------------------------------------------------- 01 overview
diagrams['01-overview'] = HEAD('Job Portal - overview', 'LR') + `
  ${lane('people', 'People', '#F2F2F2', `
    seeker [label="Job Seeker\\n(clergy, religious, staff,\\nparishioners, organization users)", shape=box, fillcolor="#FFFFFF"];
    poster [label="Poster\\n(Diocese / Parish /\\nOrganization)", shape=box, fillcolor="#FFFFFF"];`)}
  ${lane('cfr', 'CFR', '#FCE4D6', `
    hub [label="CFR app hub"];
    cfrapi [label="CFR API\\n(launch code -> e-mail)"];`)}
  ${lane('front', 'Browser', '#EAF1FB', `
    app [label="job-portal app\\nReact, port 5190\\n(pages -> hooks -> services)"];`)}
  ${lane('server', 'Server', '#EAF7EA', `
    gw [label="YARP gateway :5080\\nprefix /job-portal\\n(10 MB, Apply 50 MB)"];
    api [label="Job Portal API :5090\\nControllers + access filters\\n-> Services -> Repositories\\n(121 actions, 17 controllers)"];
    worker [label="JobPortalWorker\\n(hosted, every 15 min)\\nOFF in every environment", fillcolor="#FFF2CC", color="#BF8F00"];`)}
  ${lane('data', 'Data', '#F2F2F2', `
    db [label="SQL Server optionccom_parish\\nschema JobPortal (tables, procedures)\\n+ reads dbo / Parish / Diocese", shape=cylinder, fillcolor="#EDEDED", color="#595959"];
    ed [label="optionccom_ed\\n(organizations, read only)", shape=cylinder, fillcolor="#EDEDED", color="#595959"];
    files [label="File store\\nDoc_BasePath / Job Portal folder", shape=folder, fillcolor="#EDEDED", color="#595959"];
    smtp [label="SMTP mail\\n(off until switched on)", shape=box, fillcolor="#EDEDED", color="#595959"];`)}
  seeker -> hub [label="opens"]; poster -> hub;
  hub -> app [label="/sso/authorization?code="];
  seeker -> app [label="or password\\nsign-in", style=dashed]; poster -> app [style=dashed];
  app -> gw [label="HTTPS JSON + JWT"];
  gw -> api [label="/api/v1/{Controller}/{Action}"];
  api -> cfrapi [headlabel="exchange code", labeldistance=9, labelangle=-25];
  api -> db [label="stored procedures\\n(rules checked in SQL)"];
  api -> ed [label="read org users"];
  api -> files [label="résumés, covers,\\nlogos, application files"];
  worker -> db [label="alerts, digest,\\nclean-up"];
  worker -> smtp [label="digest mail", style=dashed];
}`;

// ---------------------------------------------------------------- 02 sign-in
diagrams['02-sign-in'] = HEAD('Signing in: CFR launch, password, lockout, reset') + `
  ${S('start', 'Person opens Job Portal')}
  ${D('fromcfr', 'Comes from the\\nCFR app hub?')}
  ${lane('cfr', 'A. CFR launch (main way)', '#EAF1FB', `
    ${P('launch', 'App: LaunchPage posts the one-time code\\nAuthentication/AuthenticateLaunch')}
    ${D('rate', 'API: within the\\ncredentials rate\\nlimit (20/min)?')}
    ${P('exch', 'API: exchange the code\\nwith CFR for the e-mail')}
    ${D('ascii', 'E-mail ASCII,\\n<= 255 chars?')}
    ${P('sync', 'SQL usp_Account_Manage 1:\\nsync every account of the e-mail;\\nportal role from PosterRole')}
    ${D('any', 'Any active\\naccount?')}
    ${D('several', 'Several\\naccounts?')}
    ${P('choose', 'App: Choose Your Account\\n(Authentication/ChooseAccount)')}
    ${X('a429', '429 Too many requests.\\nTry again in a minute.')}
    ${X('a403', '403 No Access page: open only\\nto people who have an account\\nin Catholic Connect')}
    launch -> rate; rate -> a429 [${N}]; rate -> exch [${Y}]; exch -> ascii; ascii -> a403 [${N}]; ascii -> sync [${Y}];
    sync -> any; any -> a403 [${N}]; any -> several [${Y}]; several -> choose [${Y}];`)}
  ${lane('pwd', 'B. Password sign-in and lockout', '#FFF9E6', `
    ${P('pwdp', 'App: Sign In page, e-mail +\\nparish-site password\\nAuthentication/SignIn')}
    ${D('prate', 'API: within the\\ncredentials\\nrate limit?')}
    ${D('locked', 'SQL: e-mail\\nlocked?')}
    ${D('match', 'Password matches\\na live parish user?')}
    ${P('count', 'Count the failure on the\\ne-mail hash: 5 in 15 min\\nlock it for 15 min')}
    ${P('own', 'SQL usp_Account_PasswordSignIn:\\nsign in that user’s own\\naccount only (method 2)')}
    ${X('p429', '429 Too many requests.')}
    ${X('plock', '401 Too many attempts.\\nTry again in 15 minutes.')}
    ${X('p401', '401 The e-mail or\\npassword is incorrect.')}
    pwdp -> prate; prate -> p429 [${N}]; prate -> locked [${Y}]; locked -> plock [${Y}]; locked -> match [${N}]; match -> count [${N}]; count -> p401; match -> own [${Y}];`)}
  ${lane('reset', 'C. Forgot and reset password', '#F4FAF0', `
    ${P('forgot', 'App: Forgot Password?\\nAuthentication/ForgotPassword')}
    ${P('neutral', 'API: always 200 with one neutral\\ntext, at least 1.5 s (nothing\\nreveals whether the e-mail exists)')}
    ${D('pu', 'Parish user with\\nfewer than 3 requests\\nthis hour?')}
    ${P('mail', 'SQL: one-time token (only its\\nhash stored), valid 24 h;\\nmail link .../reset-password#token=')}
    ${X('nomail', 'Nothing sent')}
    ${P('reset', 'App: Reset page reads the token,\\nnew password (8-40, mixed)\\nAuthentication/ResetPassword')}
    ${D('tok', 'Token valid,\\nunused, not\\nexpired?')}
    ${P('setpw', 'SQL: set the parish-site\\npassword, mark tokens used,\\nremove the lockout')}
    ${X('r422', '422 The reset link is\\ninvalid or has expired.')}
    forgot -> neutral -> pu; pu -> nomail [${N}]; pu -> mail [${Y}]; mail -> reset [label="e-mail link"]; reset -> tok; tok -> r422 [${N}]; tok -> setpw [${Y}];`)}
  ${P('token', 'API: issue the JWT (account id, names,\\ne-mail, portal role, sign-in method;\\naudience CatholicConnect.JobPortal)')}
  ${S('dash', 'Dashboard (signed in)')}
  ${D('current', 'Every later request: account\\nstill current at its source?\\n(fn_AccountCurrent; session time)')}
  ${X('eend', '401 Your Job Portal session\\nhas ended: signed out')}
  start -> fromcfr; fromcfr -> launch [${Y}]; fromcfr -> pwdp [${N}, lhead=cluster_pwd];
  pwdp -> forgot [label="Forgot Password? link", style=dashed, lhead=cluster_reset];
  several -> token [label="no"]; choose -> token; own -> token; setpw -> pwdp [label="sign in again", style=dashed, constraint=false];
  token -> dash -> current; current -> eend [${N}]; current -> dash [label="yes: continue", style=dashed, constraint=false];
}`;


// ---------------------------------------------------------------- 03 posting a job
diagrams['03-posting-a-job'] = HEAD('Posting a job and the job state life cycle') + `
  ${lane('flow', 'Posting flow (Poster -> server)', '#F7FBFF', `
    ${S('start', 'Poster: My Jobs > Add Job')}
    ${P('s15', 'Steps 1-5: Basics, Description,\\nRequirements, Place And Pay,\\nDates And Contact')}
    ${P('save', 'Save Draft: Job/SaveJob')}
    ${D('val', 'Validator OK?\\n(lengths, openings,\\nclosing date >= today)')}
    ${D('unit', 'Poster unit, Hiring For\\nand lookups allowed?\\n(usp_Job_Manage 1)')}
    ${ST('draft', 'Draft created (201)\\n+ default audience: own\\ndiocese / parish / none')}
    ${P('s6', 'Step 6 How To Apply:\\nform builder (Job/SaveJobForm)\\nor https website link')}
    ${P('s7', 'Step 7 Who Can See It:\\nplaces, open to movers, groups\\n(Job/SaveJobAudience + version)')}
    ${D('ver', 'Version still\\ncurrent?')}
    ${D('allowed', 'Every place / added\\ngroup allowed for\\nthis poster?')}
    ${P('saved', 'Audience saved\\n(history row if\\nScheduled or Open)')}
    ${P('s8', 'Step 8 Files: cover image <= 2 MB,\\ndescription PDF <= 5 MB\\n(checked by content)')}
    ${P('pub', 'Step 9 Preview -> Publish\\n(now or a date): Job/PublishJob')}
    ${D('aud', 'Has an\\naudience?')}
    ${D('still', 'Places and groups\\nstill allowed?')}
    ${D('close', 'Closing date\\nstill valid?')}
    ${D('now', 'Publish now?')}
    ${ST('open', 'Open\\n"Published successfully."')}
    ${ST('sched', 'Scheduled\\n"Scheduled successfully."')}
    ${X('e400', '400 field messages')}
    ${X('e422a', '403 / 422 refused')}
    ${X('e409', '409 Changed by someone\\nelse: reload')}
    ${X('e422b', '422 Some places / groups\\ncannot be chosen')}
    ${X('e422s', '422 Some places / groups\\ncannot be chosen for this job')}
    ${X('e422c', '422 Choose who can see\\nthis job (offers Go To\\nWho Can See It)')}
    ${X('e422d', '422 The closing date\\nhas passed')}
    start -> s15 -> save -> val; val -> e400 [${N}]; val -> unit [${Y}]; unit -> e422a [${N}]; unit -> draft [${Y}];
    draft -> s6 -> s7 -> ver; ver -> e409 [${N}]; ver -> allowed [${Y}]; allowed -> e422s [${N}]; allowed -> saved [${Y}];
    saved -> s8 -> pub -> aud; aud -> e422c [${N}]; aud -> still [${Y}]; still -> e422b [${N}]; still -> close [${Y}]; close -> e422d [${N}]; close -> now [${Y}];
    now -> open [${Y}]; now -> sched [${N}];`)}
  ${lane('life', 'Job state life cycle (shown state)', '#F4FAF0', `
    lnew [label="", shape=point, width=0.2, fillcolor="#375623"];
    ${ST('ldraft', 'Draft')}
    ${ST('lsched', 'Scheduled')}
    ${ST('lopen', 'Open')}
    ${ST('lclosed', 'Closed')}
    ldel [label="Deleted (soft)", shape=box, style="rounded,filled", fillcolor="#F8CBAD", color="#C00000"];
    lcopy [label="New Draft\\n(title + \\" (Copy)\\")", shape=box, style="rounded,filled,dashed", fillcolor="#E2EFDA", color="#375623"];
    lnew -> ldraft [label="Save Draft"];
    ldraft -> lopen [label="Publish now"];
    ldraft -> lsched [label="Publish on a date"];
    lsched -> lopen [label="publish time reached\\n(computed, no job runs)"];
    lopen -> lclosed [label="Close, or\\nclosing date passes"];
    lsched -> lclosed [label="Close"];
    lclosed -> lopen [label="Reopen with a\\nnew closing date"];
    ldraft -> ldel [label="Delete (Draft only)"];
    lopen -> lcopy [label="Duplicate (any state):\\nfiles, form unlocked,\\naudience, groups", style=dashed];`)}
}`;

// ---------------------------------------------------------------- 04 visibility
diagrams['04-visibility-check'] = HEAD('The visibility check: who sees a job (decided on the server, fn_VisibleJob)') + `
  ${S('start', 'Seeker opens Find Jobs, a job link,\\nemployer page, saved jobs, alert ...')}
  ${D('role', 'Account is a\\nJob Seeker?\\n([SeekerAccess])')}
  ${D('cur', 'Account still\\ncurrent at its source?\\n(fn_AccountCurrent)')}
  ${P('each', 'For each job: read the seeker’s home diocese, deanery,\\nparish and Places I Would Work from the database')}
  ${D('openj', 'Job Open?\\npublished, publish time reached,\\nclosing date not passed, not deleted')}
  ${D('every', 'Audience is\\nEveryone?')}
  ${D('dio', 'Audience holds the\\nseeker’s diocese?')}
  ${D('dea', 'Audience holds the\\nseeker’s deanery?')}
  ${D('par', 'Audience holds the\\nseeker’s parish?')}
  ${D('mov', 'Open To Movers ticked AND\\na Place I Would Work overlaps\\nan audience place?')}
  ${D('grp', 'Job limited\\nto groups?')}
  ${D('mem', 'Seeker belongs NOW\\nto one chosen group?\\n(fn_AccountGroup)')}
  ${ST('show', 'VISIBLE: listed; search and filters\\nrun on the visible set; job page,\\nfiles, apply allowed')}
  ${X('hide', 'HIDDEN: not listed;\\ndirect id or shared link answers\\n404 "Job not found."')}
  ${X('e403', '403 This page is\\nfor job seekers.')}
  ${X('none', 'Sees no job')}
  start -> role; role -> e403 [${N}]; role -> cur [${Y}]; cur -> none [${N}]; cur -> each [${Y}];
  each -> openj; openj -> hide [${N}]; openj -> every [${Y}];
  every -> grp [${Y}]; every -> dio [${N}];
  dio -> grp [${Y}]; dio -> dea [${N}];
  dea -> grp [${Y}]; dea -> par [${N}];
  par -> grp [${Y}]; par -> mov [${N}];
  mov -> grp [${Y}]; mov -> hide [${N}];
  grp -> show [${N}]; grp -> mem [${Y}]; mem -> show [${Y}]; mem -> hide [${N}];
}`;

// ---------------------------------------------------------------- 05 apply + lifecycle
diagrams['05-apply-and-application-status'] = HEAD('Applying for a job and the application status life cycle') + `
  ${lane('apply', 'Apply (Seeker -> server)', '#F7FBFF', `
    ${S('start', 'Seeker presses Apply\\non the job page')}
    ${D('form', 'GetApplyForm: job visible\\nand applied in Job Portal?')}
    ${D('dup', 'Already\\napplied?')}
    ${P('fill', 'Fill: résumé (library or upload),\\ncover letter, answers\\n-> Application/Apply (multipart)')}
    ${P('pre', 'Service pre-check again\\n(before any file is read)')}
    ${D('size', 'Every file\\n<= 5 MB?')}
    ${D('type', 'Real PDF / DOC /\\nDOCX by content?')}
    ${P('store', 'Store files under new names\\n(library résumé copied)')}
    ${P('lock', 'usp_Application_Manage 1: lock job,\\nset FormLockedAt, re-check visible,\\nOpen, not applied')}
    ${D('ans', 'Answers valid, résumé and\\ncover letter modes met?')}
    ${ST('done', 'Application created: snapshot of profile\\n(with e-mail), first history row,\\nnotice to unit posters\\n201 "Your application has been sent."')}
    ${X('e404', '404 Job not found.')}
    ${X('e409', '409 You have already\\napplied to this job.')}
    ${X('e413', '413 file too large')}
    ${X('e415', '415 file type refused')}
    ${X('e422', '422 refused;\\nevery new file removed')}
    start -> form; form -> e404 [${N}]; form -> dup [${Y}]; dup -> e409 [${Y}]; dup -> fill [${N}];
    fill -> pre -> size; size -> e413 [${N}]; size -> type [${Y}]; type -> e415 [${N}]; type -> store [${Y}];
    store -> lock -> ans; ans -> e422 [${N}]; ans -> done [${Y}];`)}
  ${lane('life', 'Application status (Poster reviews, Seeker may withdraw)', '#F4FAF0', `
    a0 [label="", shape=point, width=0.2];
    ${ST('applied', 'Applied (1)')}
    ${ST('short', 'Shortlisted (2)')}
    ${ST('sel', 'Selected (3)')}
    ${ST('notsel', 'Not Selected (4)')}
    wd [label="Withdrawn (5)\\nfinal", shape=box, style="rounded,filled,bold", fillcolor="#F8CBAD", color="#C00000", penwidth=2];
    a0 -> applied [label="Apply"];
    applied -> short [label="Poster: Shortlist"];
    applied -> notsel [label="Poster: Not Selected"];
    short -> sel [label="Poster: Select"];
    short -> notsel [label="Poster: Not Selected"];
    sel -> short [label="Poster: correction", style=dashed];
    notsel -> short [label="Poster: correction", style=dashed];
    applied -> wd [label="Seeker: Withdraw"];
    short -> wd [label="Seeker: Withdraw"];
    note1 [label="Every change: expected status sent\\n(409 if changed meanwhile), history row,\\noptional private note, notice to the seeker.\\nFirst open by a poster = Viewed By Employer.\\nSelected / Not Selected / Withdraw\\ncancel open interviews.", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080", fontsize=11];`)}
  ${lane('iv', 'Interview (only while Shortlisted)', '#FFF9E6', `
    i0 [label="", shape=point, width=0.2];
    ${ST('prop', 'Proposed')}
    ${ST('acc', 'Accepted')}
    ${ST('ano', 'Another Time Asked')}
    ${ST('canc', 'Cancelled')}
    i0 -> prop [label="Poster proposes\\n(60 min - 180 days ahead,\\none at a time)"];
    prop -> acc [label="Seeker\\naccepts"];
    prop -> ano [label="Seeker asks\\nanother time\\n(with a note)"];
    prop -> canc [label="Poster cancels"];
    acc -> canc [label="Poster cancels"];
    ano -> i0 [label="Poster proposes again", style=dashed];`)}
  note1 -> a0 [style=invis];
}`;

// ---------------------------------------------------------------- 06 profiles and files
diagrams['06-profiles-and-files'] = HEAD('Profiles, résumés and file uploads') + `
  ${lane('prof', 'My Profile and Job Preferences (Seeker)', '#F7FBFF', `
    ${S('ps', 'Edit one profile section\\n-> Profile/Save{Section}')}
    ${D('pseek', 'Current\\nJob Seeker?')}
    ${D('pval', 'Values and lookups valid?\\n(badges: only ones the\\naccount has now)')}
    ${ST('pok', 'Section replaced under the\\nprofile row lock; completeness\\nrecomputed on read')}
    ${S('pref', 'Job Preferences:\\nPreference/SavePreferences')}
    ${D('minor', 'Open To Work on\\nand the person\\nis under 18?')}
    ${ST('prefok', 'Preferences saved\\n(max 5 places)')}
    ${X('p403', '403 This page is\\nfor job seekers.')}
    ${X('p422', '422 refused')}
    ${X('m422', '422 Open To Work\\nis for adults only')}
    ps -> pseek; pseek -> p403 [${N}]; pseek -> pval [${Y}]; pval -> p422 [${N}]; pval -> pok [${Y}];
    pref -> minor; minor -> m422 [${Y}]; minor -> prefok [${N}];`)}
  ${lane('res', 'My Résumés (Seeker)', '#F4FAF0', `
    ${S('rs', 'Upload Résumé\\n-> Resume/UploadResume')}
    ${D('rsize', '<= 5 MB?')}
    ${D('rtype', 'PDF / DOC / DOCX\\nby first bytes?')}
    ${P('rstore', 'Store under\\nSeekers/Resumes\\nwith a GUID name')}
    ${D('rcount', 'Fewer than 5\\nrésumés? (under\\naccount lock)')}
    ${ST('rok', '201 saved; the first\\nbecomes the default')}
    ${X('r413', '413 too large')}
    ${X('r415', '415 wrong type')}
    ${X('r409', '409 limit of 5;\\nstored file removed')}
    ${S('rd', 'Download / rename /\\ndelete a résumé')}
    ${D('rown', 'Résumé of\\nthis account?')}
    ${ST('rdok', 'File named "{name}.{ext}";\\ndelete removes the file\\nafter the commit')}
    ${X('r404', '404 Résumé not found.')}
    rs -> rsize; rsize -> r413 [${N}]; rsize -> rtype [${Y}]; rtype -> r415 [${N}]; rtype -> rstore [${Y}]; rstore -> rcount; rcount -> r409 [${N}]; rcount -> rok [${Y}];
    rd -> rown; rown -> r404 [${N}]; rown -> rdok [${Y}];`)}
  ${lane('post', 'Poster uploads (job cover, description PDF, employer logo)', '#FFF9E6', `
    ${S('us', 'Upload cover / PDF / logo')}
    ${D('ucheck', 'Image JPEG/PNG/WebP <= 2 MB\\nor PDF <= 5 MB, by content?')}
    ${D('uclosed', 'Job Closed?')}
    ${P('ustore', 'Store new file (GUID name)\\n-> record in database')}
    ${D('urec', 'Database\\naccepted?')}
    ${ST('uok', 'Old file deleted;\\n"Updated successfully."')}
    ${X('u400', '400 file refused')}
    ${X('u409', '409 Closed job')}
    ${X('uundo', 'New file deleted;\\nerror answered')}
    us -> ucheck; ucheck -> u400 [${N}]; ucheck -> uclosed [${Y}]; uclosed -> u409 [${Y}]; uclosed -> ustore [${N}]; ustore -> urec; urec -> uok [${Y}]; urec -> uundo [${N}];`)}
}`;

// ---------------------------------------------------------------- 07 alerts and worker
diagrams['07-alerts-and-worker'] = HEAD('Job alerts and the background worker') + `
  ${lane('seek', 'Seeker', '#F7FBFF', `
    ${S('as', 'Add Job Alert (or Save As Alert\\non Find Jobs): name, Daily/Weekly,\\nkeywords, filters')}
    ${D('af', 'Filters valid?')}
    ${D('a10', 'Fewer than\\n10 alerts?')}
    ${D('aname', 'Name unique?')}
    ${ST('aok', 'Alert saved (201):\\nwatermark = now,\\nnext run = +1 or +7 days')}
    ${X('a3', '422 Some filters\\nare not valid.')}
    ${X('a8', '422 You can have at\\nmost 10 job alerts.')}
    ${X('a7', '409 name taken')}
    ${P('read', 'Notice opens Alert Jobs\\n(only jobs still visible)')}
    as -> af; af -> a3 [${N}]; af -> a10 [${Y}]; a10 -> a8 [${N}]; a10 -> aname [${Y}]; aname -> a7 [${N}]; aname -> aok [${Y}];`)}
  ${lane('wk', 'JobPortalWorker (inside the API)', '#EAF7EA', `
    ${S('tick', 'Timer: every 15 minutes')}
    ${D('en', 'BackgroundJob:\\nEnabled?\\n(false everywhere)')}
    ${D('lease', 'Lease won by\\nthis instance?\\n(one at a time)')}
    ${P('claim', 'Claim a batch of due alerts\\n(usp_AlertRun_Manage 3)')}
    ${P('find', 'Per alert: jobs published since the watermark,\\nVISIBLE to that seeker now (same rule as\\nfn_VisibleJob), matching filters, not applied,\\nnever sent before; max 100')}
    ${D('anyj', 'Any new\\njobs?')}
    ${P('notice', 'One in-app notice per alert\\n(merged while unread);\\nmove watermark and next run')}
    ${D('fail', 'Write\\nfailed?')}
    ${P('retry', 'Fail count + 1; after 5\\nfailures paused by the system')}
    ${D('mail', 'NoticeMail and SMTP on\\nand app address valid?')}
    ${D('adult', 'Recipient current\\nand adult (stored flag\\nand live birth date)?')}
    ${P('digest', 'One digest of unread notices\\n(last 24 h); a minor applicant\\nis written as "An applicant"')}
    ${P('clean', 'Clean-up: read notices older\\nthan 180 days, old sent rows\\n(applications never deleted)')}
    ${S('rel', 'Release lease')}
    ${X('stop', 'Nothing runs')}
    ${X('skip', 'Skip this round')}
    ${X('nomail', 'No mail\\n(notices stay in-app)')}
    tick -> en; en -> stop [${N}]; en -> lease [${Y}]; lease -> skip [${N}]; lease -> claim [${Y}]; claim -> find -> anyj;
    anyj -> notice [${Y}]; anyj -> mail [label="no: next run set"]; notice -> fail; fail -> retry [${Y}]; fail -> mail [${N}]; retry -> mail;
    mail -> clean [${N}]; mail -> adult [${Y}]; adult -> nomail [${N}]; adult -> digest [${Y}]; digest -> clean; nomail -> clean; clean -> rel;`)}
  aok -> tick [label="due alerts", style=dashed];
  notice -> read [label="seeker reads", style=dashed];
}`;

// ---------------------------------------------------------------- 08 talent and invitations
diagrams['08-talent-search-and-invitations'] = HEAD('Talent Search and invitations') + `
  ${lane('poster', 'Poster', '#F7FBFF', `
    ${S('ts', 'Talent Search: keywords, place,\\nskills, types (60 calls/min)')}
    ${P('list', 'List only people who are LISTED now\\n(Job Seeker, Open To Work, adult by flag\\nand live birth date) and IN REACH of the\\nunit (lives / would work in a place the\\nunit may target; has not blocked it)')}
    ${D('deep', 'Page within the\\nfirst 1,000 rows?')}
    ${P('open', 'Open a profile:\\nTalent/GetTalentProfile')}
    ${D('caps', 'Under 200 people per\\nposter and 500 per\\nemployer today?')}
    ${D('reach', 'Person listed\\nand in reach?')}
    ${P('prof', 'Opening recorded (180 days);\\nprofile WITHOUT e-mail,\\nrésumés or birth date')}
    ${P('inv', 'Invite To Apply: pick an Open job\\nof the unit, optional note (500)')}
    ${D('job', 'Job of the unit\\nand Open?')}
    ${D('grp', 'Job limited\\nto groups?')}
    ${D('see', 'Person can already\\nsee the job?')}
    ${D('dupe', 'Not applied and\\nnot invited before?')}
    ${D('lim', 'Within limits? 30/poster,\\n100/unit a day; 3 per person\\nper unit / 30 days; 10\\nreceived per person / 7 days')}
    ${ST('sent', '201 "Invitation sent."\\n+ notice to the person')}
    ${X('e422', '422 search too deep')}
    ${X('e429', '429 too many')}
    ${X('e404', '404 Profile not found.')}
    ${X('e404j', '404 Job not found.')}
    ${X('e409', '409 refused (group-limited,\\ncannot see the job, applied\\nor already invited)')}
    ts -> list -> deep; deep -> e422 [${N}]; deep -> open [${Y}]; open -> caps; caps -> e429 [${N}]; caps -> reach [${Y}]; reach -> e404 [${N}]; reach -> prof [${Y}];
    prof -> inv -> job; job -> e404j [${N}]; job -> grp [${Y}]; grp -> e409 [${Y}]; grp -> see [${N}]; see -> e409 [${N}]; see -> dupe [${Y}]; dupe -> e409 [${N}]; dupe -> lim [${Y}]; lim -> e429 [${N}]; lim -> sent [${Y}];`)}
  ${lane('state', 'Invitation status (Seeker answers on My Invitations)', '#F4FAF0', `
    i0 [label="", shape=point, width=0.2];
    ${ST('pend', 'Pending')}
    ${ST('app', 'Applied\\n(normal Apply flow)')}
    ${ST('ni', 'Not Interested\\n(optional block of\\nthe employer)')}
    ${ST('wd', 'Withdrawn\\n(unread notice removed)')}
    ${ST('cl', 'Closed')}
    i0 -> pend [label="Invite"];
    pend -> app [label="Seeker: Apply"];
    pend -> ni [label="Seeker: Not Interested"];
    pend -> wd [label="Poster: Withdraw"];
    pend -> cl [label="job closes or person\\nno longer listed"];`)}
  sent -> i0 [style=invis];
}`;

// ---------------------------------------------------------------- 09 groups dashboards reports
diagrams['09-groups-dashboards-reports'] = HEAD('Groups, dashboards and reports') + `
  ${lane('grp', 'Groups (step 7 Who)', '#F7FBFF', `
    ${S('g1', 'Poster ticks Clergy / Religious /\\nStaff, or picks ministry bodies and\\ncongregations (max 20)')}
    ${D('g2', 'Group allowed for\\nthis unit? (kind active,\\nin a diocese it may target)')}
    ${ST('g3', 'Saved with the audience\\n(history if Scheduled / Open)')}
    ${P('g4', 'Seeker sees the job only if\\nthe place rule passes AND\\nmember now (live membership)')}
    ${P('g5', 'Job page tells the seeker the job\\nis limited to groups; no group\\nsizes shown; no invitations')}
    ${X('g422', '422 Some groups cannot\\nbe chosen for this job.')}
    g1 -> g2; g2 -> g422 [${N}]; g2 -> g3 [${Y}]; g3 -> g4 -> g5;`)}
  ${lane('dash', 'Dashboard (landing page /)', '#F4FAF0', `
    ${S('d1', 'Open Dashboard')}
    ${D('d2', 'Portal role?')}
    ${P('d3', 'Poster: usp_Dashboard_Manage 1\\n(unit only): jobs by state, applicants\\non Open/Scheduled jobs, closing in 7 days,\\ninterviews next 7 days (Under 18 tag),\\ninvitations')}
    ${P('d4', 'Seeker: usp_Dashboard_Manage 2\\n(own rows) + Jobs For You top 5:\\napplications, interviews to answer,\\ninvitations, alert jobs, completeness')}
    d1 -> d2; d2 -> d3 [label="Poster"]; d2 -> d4 [label="Job Seeker"];`)}
  ${lane('rep', 'Reports and Excel export (Poster)', '#FFF9E6', `
    ${S('r1', 'Reports: Job / Applicant /\\nInterview tab, filters')}
    ${P('r2', 'Server page (60 pages/min)')}
    ${P('r3', 'Export To Excel\\n(same filter)')}
    ${D('r4', '10 exports/min per account\\nand < 4 at once?')}
    ${D('r5', 'Dates in range; job\\nfilter of this unit?')}
    ${D('r6', 'Rows <= 10,000?\\n(counted first)')}
    ${ST('r7', 'XLSX: text as strings (no formulas),\\ntimes in UTC; minor = "An applicant",\\nno e-mail for minors or withdrawn;\\nno notes, messages, answers, links.\\nLog: account id, kind, row count')}
    ${X('r429', '429 Too many requests.')}
    ${X('r404', '400 / 404 Job not found.')}
    ${X('r422', '422 Too many rows to\\nexport. Narrow the filters.')}
    r1 -> r2 -> r3 -> r4; r4 -> r429 [${N}]; r4 -> r5 [${Y}]; r5 -> r404 [${N}]; r5 -> r6 [${Y}]; r6 -> r422 [${N}]; r6 -> r7 [${Y}];`)}
}`;

// ---------------------------------------------------------------- 10 minors and private data
diagrams['10-minors-and-private-data'] = HEAD('Minors and private data: the checkpoints') + `
  ${lane('minor', 'Minors (under 18 by the parish date of birth; stored flag + live check)', '#F7FBFF', `
    ${S('m0', 'Person signs in')}
    ${P('m1', 'Adult flag stored from the\\nparish date of birth')}
    ${D('m2', 'Turns on\\nOpen To Work?')}
    ${D('m3', 'Under 18?')}
    ${X('m4', '422 refused; switch\\ndisabled in the app')}
    ${P('m5', 'Talent Search: never listed,\\nopened or invited (fn_TalentAccount)')}
    ${P('m6', 'May apply; poster sees\\nan "Under 18" tag')}
    ${D('m7', 'Mail digest:\\nrecipient adult?')}
    ${X('m8', 'No mail (in-app only)')}
    ${P('m9', 'Poster mail and Excel exports\\nwrite a minor as "An applicant",\\nno e-mail; name-sorted exports\\nput minors last')}
    m0 -> m1 -> m2; m2 -> m3 [${Y}]; m3 -> m4 [${Y}]; m3 -> m5 [label="no: may be listed"]; m2 -> m6 [${N}]; m4 -> m5 [style=dashed]; m5 -> m6 -> m7; m7 -> m8 [${N}]; m7 -> m9 [${Y}];`)}
  ${lane('priv', 'Who may see a seeker’s profile', '#F4FAF0', `
    ${S('p0', 'A poster wants to see a person')}
    ${D('p1', 'Person applied to a\\njob of the poster’s unit?')}
    ${ST('p2', 'Snapshot taken at apply time\\n(with the e-mail), résumé copy,\\nanswers; withdrawn = name,\\ndates, history and notes only')}
    ${D('p3', 'Open To Work adult,\\nin the unit’s reach,\\nnot blocking it?')}
    ${ST('p4', 'Live profile WITHOUT e-mail,\\nrésumés or birth date; each\\nopening recorded; daily caps')}
    ${X('p5', '404 Profile not found.\\n(same text for every case)')}
    p0 -> p1; p1 -> p2 [${Y}]; p1 -> p3 [${N}]; p3 -> p4 [${Y}]; p3 -> p5 [${N}];`)}
  ${lane('other', 'Always', '#FFF9E6', `
    o1 [label="Files: new server names, served only\\nthrough the API after the access check,\\nas attachments (nosniff)", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080"];
    o2 [label="Groups: an invitation never reveals\\nmembership; no group sizes shown", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080"];
    o3 [label="Notes on applicants private to the\\nemployer; messages never edited or deleted", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080"];
    o4 [label="Logs: ids and counts only - never\\nnames, e-mails, search text or notes", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080"];
    o1 -> o2 -> o3 -> o4 [style=invis];`)}
}`;

const gv = await Graphviz.load();
const only = process.argv[3];
for (const [name, dot] of Object.entries(diagrams)) {
  if (only && !name.startsWith(only)) continue;
  const svg = gv.layout(dot, 'svg', 'dot');
  fs.writeFileSync(path.join(OUT, `${name}.svg`), svg);
  const png = new Resvg(svg, { fitTo: { mode: 'zoom', value: 2 }, background: 'white', font: { loadSystemFonts: true, defaultFontFamily: 'Arial' } }).render().asPng();
  fs.writeFileSync(path.join(OUT, `${name}.png`), png);
  console.log(name, svg.match(/width="(\d+)pt" height="(\d+)pt"/).slice(1).join('x'), 'pt', png.length, 'bytes');
}
