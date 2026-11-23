// A stand-in for the legacy OptionC Diocese API, used only by e2e-phase11-legacy.ps1. It checks the token the way the legacy API does (HMAC SHA-256
// over the ASCII bytes of the key, nothing else), records every request it receives (method, path and query, which headers came, the body and the
// token's claims) as one JSON line, and answers like the legacy API: a ResultArgs JSON envelope, or a PDF for FileLibrary/PreviewFile. Each answer
// also sets a cookie, so the e2e can prove the Diocese API does not pass it on. A query holding e2eFail=500 answers 500 with exception text,
// as the legacy BaseController does, so the e2e can prove that text never reaches the caller.
// Since owner decision O16 (e2e-phase11-sync.ps1) it also plays the CatholicConnectSync endpoints: POST /api/v1/CatholicConnectSync/{CreateDiocese,
// DeleteDiocese,CreateParish,DeleteParish} answer 403 unless the token carries CatholicConnectSync = "true", then fresh legacy ids (diocese 7000+,
// login 9000+, parish -30000 and down). Since owner decision O17 also UpdateDiocese, UpdateParish and DisableUser (200, no data) and SyncUser (the login
// sent in legacySiteLoginId when above 0, else a fresh one: { legacySiteLoginId, legacyUserId, outcome }). A "password" property of any JSON body is never written to the log: it becomes "***" and only its length
// is recorded (passwordLength).
// Since owner decision O18 the CatholicConnectSync endpoints validate with their own key (FAKE_LEGACY_SYNC_KEY) and every other endpoint with the shared key
// (FAKE_LEGACY_KEY), as the legacy API does: a shared-key token is refused (401) on the sync endpoints and a sync-key token everywhere else.
// Usage: node fake-legacy-api.js <port> <log file>; the keys come from the environment variables FAKE_LEGACY_KEY and FAKE_LEGACY_SYNC_KEY (never a command argument).
'use strict';
const http = require('http');
const crypto = require('crypto');
const fs = require('fs');

const port = Number(process.argv[2]);
let nextDiocese = 7000 + Math.floor(Math.random() * 1000);
let nextLogin = 9000 + Math.floor(Math.random() * 1000);
let nextParish = -30000 - Math.floor(Math.random() * 1000);
const logFile = process.argv[3];
const key = process.env.FAKE_LEGACY_KEY || '';
const syncKey = process.env.FAKE_LEGACY_SYNC_KEY || '';
if (!port || !logFile || !key || !syncKey) {
  console.error('usage: FAKE_LEGACY_KEY=... FAKE_LEGACY_SYNC_KEY=... node fake-legacy-api.js <port> <log file>');
  process.exit(2);
}

function base64Url(buffer) {
  return buffer.toString('base64').replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
}

function checkToken(authorization, signingKey) {
  const match = /^Bearer (.+)$/.exec(authorization || '');
  if (!match) return { valid: false, claims: null };
  const parts = match[1].split('.');
  if (parts.length !== 3) return { valid: false, claims: null };
  const expected = base64Url(crypto.createHmac('sha256', Buffer.from(signingKey, 'ascii')).update(parts[0] + '.' + parts[1]).digest());
  let claims = null;
  try { claims = JSON.parse(Buffer.from(parts[1], 'base64url').toString('utf8')); } catch { claims = null; }
  const header = (() => { try { return JSON.parse(Buffer.from(parts[0], 'base64url').toString('utf8')); } catch { return {}; } })();
  const notExpired = claims && typeof claims.exp === 'number' && claims.exp * 1000 > Date.now();
  return { valid: expected === parts[2] && header.alg === 'HS256' && Boolean(notExpired), claims };
}

http.createServer((request, response) => {
  const chunks = [];
  request.on('data', (chunk) => chunks.push(chunk));
  request.on('end', () => {
    const body = Buffer.concat(chunks);
    const isSync = /^\/api\/v1\/catholicconnectsync\//i.test(request.url);
    const token = checkToken(request.headers.authorization, isSync ? syncKey : key);
    const contentType = request.headers['content-type'] || '';
    let bodyText = contentType.startsWith('application/json') ? body.toString('utf8') : '';
    let passwordLength = null;
    try {
      const parsed = bodyText ? JSON.parse(bodyText) : null;
      if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
        for (const name of Object.keys(parsed)) { if (name.toLowerCase() === 'password') { passwordLength = String(parsed[name] ?? '').length; parsed[name] = '***'; } }
        bodyText = JSON.stringify(parsed);
      }
    } catch { /* not JSON: kept as sent */ }
    fs.appendFileSync(logFile, JSON.stringify({
      method: request.method,
      url: request.url,
      tokenValid: token.valid,
      claims: token.claims,
      hasCookie: 'cookie' in request.headers,
      hasOrigin: 'origin' in request.headers,
      hasReferer: 'referer' in request.headers,
      headerNames: Object.keys(request.headers).sort(),
      contentType,
      bodyLength: body.length,
      bodySha256: crypto.createHash('sha256').update(body).digest('hex'),
      bodyText,
      passwordLength
    }) + '\n');

    response.setHeader('Set-Cookie', 'legacy-session=abc; Path=/');
    if (!token.valid) {
      response.writeHead(401, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ statusCode: 401, statusMessage: 'Unauthorized: Invalid User ID' }));
      return;
    }
    const syncMatch = /^\/api\/v1\/catholicconnectsync\/(\w+)/i.exec(request.url);
    if (syncMatch) {
      if (!token.claims || token.claims.CatholicConnectSync !== 'true') {
        response.writeHead(403, { 'Content-Type': 'application/json' });
        response.end(JSON.stringify({ statusCode: 403, statusMessage: 'Forbidden' }));
        return;
      }
      const action = syncMatch[1].toLowerCase();
      let data = null;
      if (action === 'creatediocese') { data = { legacyDioceseId: nextDiocese++, legacyUserId: nextLogin++, legacyUserRowId: 1, isCreated: true }; }
      if (action === 'createparish') { data = { legacyParishId: nextParish--, isCreated: true }; }
      if (action === 'syncuser') {
        let sent = {};
        try { sent = JSON.parse(body.toString('utf8') || '{}'); } catch { sent = {}; }
        const known = Number(sent.legacySiteLoginId) > 0;
        const login = known ? Number(sent.legacySiteLoginId) : nextLogin++;
        data = { legacySiteLoginId: login, legacyUserId: login + 100000, outcome: known ? 3 : 1 };
      }
      response.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
      response.end(JSON.stringify({ statusCode: 200, statusMessage: 'Saved Successfully.', resultData: data }));
      return;
    }
    if (request.url.includes('e2eFail=500')) {
      response.writeHead(500, { 'Content-Type': 'application/json', 'X-Powered-By': 'ASP.NET' });
      response.end(JSON.stringify({ statusCode: 500, statusMessage: 'Error', details: 'SqlException: Invalid column name e2e' }));
      return;
    }
    if (request.url.toLowerCase().startsWith('/api/v1/filelibrary/previewfile')) {
      response.writeHead(200, { 'Content-Type': 'application/pdf', 'Content-Disposition': 'inline; filename="e2e.pdf"' });
      response.end(Buffer.from('%PDF-1.4 e2e fake legacy file', 'ascii'));
      return;
    }
    response.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    response.end(JSON.stringify({ statusCode: 200, statusMessage: 'Success', resultData: { legacyDioceseId: token.claims.DioceseID, path: request.url } }));
  });
}).listen(port, '127.0.0.1', () => console.log('fake legacy api on ' + port));
