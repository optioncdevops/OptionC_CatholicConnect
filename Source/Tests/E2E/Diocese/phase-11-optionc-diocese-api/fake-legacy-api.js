// A stand-in for the legacy OptionC Diocese API, used only by e2e-phase11-legacy.ps1. It checks the token the way the legacy API does (HMAC SHA-256
// over the ASCII bytes of the key, nothing else), records every request it receives (method, path and query, which headers came, the body and the
// token's claims) as one JSON line, and answers like the legacy API: a ResultArgs JSON envelope, or a PDF for FileLibrary/PreviewFile. Each answer
// also sets a cookie, so the e2e can prove the Diocese API does not pass it on. A query holding e2eFail=500 answers 500 with exception text,
// as the legacy BaseController does, so the e2e can prove that text never reaches the caller.
// Usage: node fake-legacy-api.js <port> <log file>; the signing key comes from the environment variable FAKE_LEGACY_KEY (never a command argument).
'use strict';
const http = require('http');
const crypto = require('crypto');
const fs = require('fs');

const port = Number(process.argv[2]);
const logFile = process.argv[3];
const key = process.env.FAKE_LEGACY_KEY || '';
if (!port || !logFile || !key) {
  console.error('usage: FAKE_LEGACY_KEY=... node fake-legacy-api.js <port> <log file>');
  process.exit(2);
}

function base64Url(buffer) {
  return buffer.toString('base64').replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
}

function checkToken(authorization) {
  const match = /^Bearer (.+)$/.exec(authorization || '');
  if (!match) return { valid: false, claims: null };
  const parts = match[1].split('.');
  if (parts.length !== 3) return { valid: false, claims: null };
  const expected = base64Url(crypto.createHmac('sha256', Buffer.from(key, 'ascii')).update(parts[0] + '.' + parts[1]).digest());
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
    const token = checkToken(request.headers.authorization);
    const contentType = request.headers['content-type'] || '';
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
      bodyText: contentType.startsWith('application/json') ? body.toString('utf8') : ''
    }) + '\n');

    response.setHeader('Set-Cookie', 'legacy-session=abc; Path=/');
    if (!token.valid) {
      response.writeHead(401, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ statusCode: 401, statusMessage: 'Unauthorized: Invalid User ID' }));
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
