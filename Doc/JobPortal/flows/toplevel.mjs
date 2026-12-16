// One top-level flow of the whole Job Portal (DOT -> SVG -> PNG 2x), same style as gen.mjs.
import { Graphviz } from '@hpcc-js/wasm-graphviz';
import { Resvg } from '@resvg/resvg-js';
import fs from 'node:fs';
import path from 'node:path';

const OUT = process.argv[2];
const P = (id, l) => `${id} [label="${l}"];`;
const S = (id, l) => `${id} [label="${l}", shape=oval, fillcolor="#C6E0B4", color="#548235"];`;
const D = (id, l) => `${id} [label="${l}", shape=diamond, style="filled", fillcolor="#FFF2CC", color="#BF8F00", margin="0.04,0.04"];`;
const X = (id, l) => `${id} [label="${l}", fillcolor="#F8CBAD", color="#C00000"];`;
const E = (id, l) => `${id} [label="${l}", style="rounded,filled,bold", fillcolor="#E2EFDA", color="#375623", penwidth=2];`;
const lane = (id, label, fill, body) => `subgraph cluster_${id} { label=<<B>${label}</B>>; fontsize=16; margin=18; style="filled,rounded"; fillcolor="${fill}"; color="#A6A6A6"; ${body} }`;
const Y = 'label="yes"', N = 'label="no"';

const dot = `digraph G {
graph [rankdir=TB, fontname="Arial", fontsize=24, labelloc=t, label=<<B>Job Portal: the whole flow at a glance</B><BR/><FONT POINT-SIZE="8"> </FONT><BR/><FONT POINT-SIZE="12" COLOR="#555555">Catholic Connect Job Portal - branch dev_jobportal - every check is decided on the server</FONT>>, bgcolor="white", pad=0.4, nodesep=0.5, ranksep=0.55, newrank=true];
node [fontname="Arial", fontsize=13, shape=box, style="rounded,filled", fillcolor="#DEEAF6", color="#2E5597", penwidth=1.3, margin="0.18,0.08"];
edge [fontname="Arial", fontsize=11, color="#404040", fontcolor="#1F3864", arrowsize=0.8];

${S('start', 'User opens the Job Portal\\n(from CFR or the sign-in page)')}
${D('signin', 'Signed in?\\n(CFR launch or password;\\nlockout after 5 failures)')}
${X('noaccess', 'No Access / Sign In page')}
${D('role', 'Role in the\\nJob Portal?')}

${lane('poster', 'Poster (Diocese / Parish / Organization)', '#EEF4FB', `
${P('post', 'Create a job: 9-step form\\n(details, pay, application form, files)')}
${P('aud', 'Choose who sees it:\\nEveryone / diocese / deanery / parish\\n(+ optional groups)')}
${D('pubok', 'Publish checks\\npass?')}
${X('fix', 'Stay in Draft:\\nmessage shows what to fix')}
${P('open', 'Job Open\\n(now or at the scheduled time)')}
${P('review', 'Review applicants:\\nShortlist, interview, messages,\\nprivate notes')}
${P('talent', 'Talent Search: invite adults\\nwho are Open To Work\\n(daily caps) -> seeker&#8217;s invitations')}
${E('decide', 'Selected or Not Selected\\n(seeker is notified)')}
${P('close', 'Close job (or it closes\\nat its closing date)')}
${P('dash', 'Dashboard and reports\\n(Excel export, 10,000-row cap)')}
`)}

${lane('server', 'Server (Job Portal API + database)', '#F4FAF0', `
${D('visible', 'Visibility check per seeker:\\njob Open AND in the chosen\\naudience (or groups)?')}
${X('hidden', 'Job hidden:\\nnot listed, direct link\\nanswers 404 Job not found.')}
${P('worker', 'Background worker (every 15 min,\\noff until switched on):\\nalert matches -> seeker&#8217;s\\njob alerts, mail digest')}
`)}

${lane('seeker', 'Job Seeker (clergy, religious, staff, parishioners)', '#FFF9E6', `
${P('profile', 'Profile, preferences, resumes\\n(under-18: no Open To Work)')}
${P('find', 'Find Jobs / Jobs For You /\\njob alerts (worker) /\\ninvitations (Talent Search)')}
${D('apply', 'Apply?\\n(once per job)')}
${P('applied', 'Application sent:\\nstatus Applied, form and\\nprofile snapshot locked')}
${P('track', 'Track status, answer\\ninterviews, messages;\\nmay withdraw')}
${S('end', 'Outcome received')}
`)}

start -> signin;
{rank=same; aud; profile;}
{rank=same; open; find;}
{rank=same; review; applied;}
{rank=same; decide; track;}
hidden -> worker [style=invis];
signin -> noaccess [${N}];
signin -> role [${Y}];
role -> post [label="Poster"];
role -> profile [label="Seeker"];

post -> aud -> pubok;
pubok -> fix [${N}];
fix -> post [style=dashed, label="edit"];
pubok -> open [${Y}];
open -> visible [label="job offered\\nto seekers"];


profile -> find;
find -> visible [label="every list,\\nsearch and link"];
visible -> hidden [${N}];
visible -> apply [label="yes: job shown"];

apply -> applied [${Y}];
applied -> review [xlabel="new applicant"];
review -> talent [style=dashed];

review -> decide;
review -> track [style=dashed, xlabel="status, interview,\\nmessages", constraint=false];
decide -> track [constraint=false];
track -> end;
decide -> close -> dash;
}`;

const gv = await Graphviz.load();
const svg = gv.layout(dot, 'svg', 'dot');
fs.writeFileSync(path.join(OUT, '00-top-level-flow.svg'), svg);
const png = new Resvg(svg, { fitTo: { mode: 'zoom', value: 2 }, background: 'white', font: { loadSystemFonts: true, defaultFontFamily: 'Arial' } }).render().asPng();
fs.writeFileSync(path.join(OUT, '00-top-level-flow.png'), png);
console.log('done', svg.match(/width="(\d+)pt" height="(\d+)pt"/).slice(1).join('x'));



