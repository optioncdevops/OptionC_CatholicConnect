// Donor -> MattMoney: one image of the new flow (DOT -> SVG -> PNG 2x).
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
const N = (id, l) => `${id} [label="${l}", shape=note, style=filled, fillcolor="#FFFFFF", color="#808080", fontsize=12];`;
const DB = (id, l) => `${id} [label="${l}", shape=cylinder, style=filled, fillcolor="#EDEDED", color="#595959"];`;
const lane = (id, label, fill, body) => `subgraph cluster_${id} { label=<<B>${label}</B>>; fontsize=16; margin=18; style="filled,rounded"; fillcolor="${fill}"; color="#A6A6A6"; ${body} }`;

const dot = `digraph G {
graph [rankdir=TB, fontname="Arial", fontsize=24, labelloc=t, label=<<B>Donor features inside MattMoney: the new flow</B><BR/><FONT POINT-SIZE="8"> </FONT><BR/><FONT POINT-SIZE="12" COLOR="#555555">The church is a Platform org in MattMoney; donors are normal MattMoney users (role 5); every rule is checked on the server</FONT>>, bgcolor="white", pad=0.4, nodesep=0.5, ranksep=0.5, newrank=true];
node [fontname="Arial", fontsize=13, shape=box, style="rounded,filled", fillcolor="#DEEAF6", color="#2E5597", penwidth=1.3, margin="0.18,0.08"];
edge [fontname="Arial", fontsize=11, color="#404040", fontcolor="#1F3864", arrowsize=0.8];

${lane('join', '1. Join', '#EEF4FB', `
${S('start', 'Person wants to give\\nto a church')}
${P('signup', 'Donor sign-up: enters e-mail\\n(same reply for everyone)')}
${D('has', 'Already has a\\nMattMoney account?')}
${P('newacc', 'E-mail link (24 h, once):\\nset password -> account created')}
${P('joinacc', 'E-mail link: sign in normally\\n-> Join This Church')}
${P('pick', 'Sign in; pick the church\\nif in several')}
`)}

${lane('give', '2. Give', '#FFF9E6', `
${P('events', 'Events, categories,\\nwishlist, surveys')}
${D('how', 'How does\\nthe donor give?')}
${P('once', 'One-time gift online\\n(as me / my circle / org,\\nprayer intention)')}
${P('rec', 'Recurring gift: weekly, monthly,\\nannual or a future date;\\nauthorised-until; saved account')}
${P('inhand', 'Admin records cash / cheque\\n(cheque approved or rejected)')}
${P('pledge', 'Pledge or gift in kind\\n(counted as gifts arrive)')}
`)}

${lane('charge', '3. Charge exactly once', '#F4FAF0', `
${P('claim', 'Gift is claimed with its own key\\nBEFORE any charge\\n(a retry returns the first result)')}
${P('mm', 'MattMoney payment service\\n-> Payroc (fees, $5,000 cap)')}
${D('result', 'Charge\\nresult?')}
${E('done', 'Completed')}
${X('failed', 'Failed (declined)')}
${P('proc', 'Unknown -> stays Processing\\n(never charged again)')}
${P('exe', 'Daily program (MattMoneyEXE):\\ncharges due recurring gifts\\n+ checks stuck gifts')}
${D('exact', 'Payment record carries\\nthis gift&#8217;s exact\\nreference?')}
${X('review', 'Needs Review\\n(checked by hand,\\nno receipt, not in totals)')}
`)}

${lane('after', '4. After the gift', '#FCEFF5', `
${P('receipt', 'Receipt (numbered per church,\\nPDF, e-mailed once)')}
${P('webhook', 'Payroc notices later:\\nReturned / Voided / Refunded')}
${P('reports', 'Donor: My Giving, dashboard,\\nyear-end tax statement')}
${P('admin', 'Church admin: reports with\\nExcel export, fundraising\\ndashboard, failed gifts')}
`)}

${lane('community', 'Around it', '#F2F2F2', `
${N('c1', 'Circles (family / friends):\\ngive together, invite')}
${N('c2', 'Tracked share links:\\ninvitation and giving trees')}
${N('c3', 'Feedback and surveys')}
${N('c4', 'Old Donor data moved in once\\n(migration; saved cards not moved:\\nrecurring gifts arrive paused)')}
c1 -> c2 -> c3 -> c4 [style=invis];
`)}

${DB('db', 'MattMoney database\\n(schema Donor + MattMoney tables)')}

start -> signup -> has;
has -> newacc [label="no"];
has -> joinacc [label="yes"];
newacc -> pick; joinacc -> pick;
pick -> events -> how;
how -> once [label="online"];
how -> rec [label="repeat"];
how -> inhand [label="in hand"];
how -> pledge [label="promise"];
once -> claim;
rec -> exe [label="on each due date"];
exe -> claim;
claim -> mm -> result;
result -> done [label="approved"];
result -> failed [label="declined"];
result -> proc [label="unknown"];
proc -> exe [style=dashed, label="next run", constraint=false];
exe -> exact [style=dashed, label="stuck gifts"];
exact -> done [label="yes"];
exact -> review [label="no"];
inhand -> done [label="cash / approved\\ncheque"];
pledge -> done [style=dashed, label="gifts count\\nagainst it"];
done -> receipt;
done -> webhook [style=dashed];
receipt -> reports -> admin;
webhook -> reports [style=dashed, label="status updated"];
admin -> db [style=dashed];
{rank=same; once; rec; inhand; pledge;}
}`;

const gv = await Graphviz.load();
const svg = gv.layout(dot, 'svg', 'dot');
fs.mkdirSync(OUT, { recursive: true });
fs.writeFileSync(path.join(OUT, 'donor-mattmoney-flow.svg'), svg);
const png = new Resvg(svg, { fitTo: { mode: 'zoom', value: 2 }, background: 'white', font: { loadSystemFonts: true, defaultFontFamily: 'Arial' } }).render().asPng();
fs.writeFileSync(path.join(OUT, 'donor-mattmoney-flow.png'), png);
console.log('done', svg.match(/width="(\d+)pt" height="(\d+)pt"/).slice(1).join('x'));
