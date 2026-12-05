import http from 'node:http';
import os from 'node:os';
import { readFile } from 'node:fs/promises';
import { CodexClient } from './codex-client.mjs';
import { normalizeLimits, normalizeUsage } from './metrics.mjs';

const POLL_MS = 60000;
const STALE_SECONDS = 180;
const port = Number(process.env.MONITOR_PORT || 8765);
const host = process.env.MONITOR_HOST || '0.0.0.0';
const client = new CodexClient();
const page = await readFile(new URL('./index.html', import.meta.url));
let updatedAt = null;
let limits = normalizeLimits(null);
let usage = normalizeUsage(null);
let status = 'starting';
let usageSupported = true;
let timer;
let stopping = false;

function snapshot() {
  const age = updatedAt === null ? null : Math.max(0, Math.floor((Date.now() - updatedAt) / 1000));
  return {
    schema_version: 1,
    source: 'codex_app_server',
    status: age !== null && age > STALE_SECONDS ? 'stale' : status,
    updated_at: updatedAt === null ? null : new Date(updatedAt).toISOString(),
    age_seconds: age,
    ...limits, ...usage,
  };
}

async function poll() {
  try {
    await client.connect();
    const result = await client.request('account/rateLimits/read');
    const normalized = normalizeLimits(result);
    if (normalized.primary_used_pct === null && normalized.secondary_used_pct === null) {
      status = 'unavailable';
    } else {
      limits = normalized;
      updatedAt = Date.now();
      status = 'ok';
    }
    // Token activity pode estar ausente em versões/contas sem suporte.
    usage = normalizeUsage(null);
    if (usageSupported) {
      try {
        usage = normalizeUsage(await client.request('account/usage/read'));
      } catch (error) {
        if (error.code === -32601) usageSupported = false;
      }
    }
    console.log(`[${new Date().toLocaleTimeString('pt-BR')}] Consulta: ${status}; tokens: ${usage.today_tokens === null ? 'indisponiveis' : 'disponiveis'}.`);
  } catch {
    status = 'unavailable';
    client.disconnect();
    console.log('Consulta indisponivel. Confira "codex login status"; nova tentativa em 60s.');
  } finally {
    if (!stopping) timer = setTimeout(poll, POLL_MS);
  }
}

if (process.argv.includes('--once')) {
  await poll();
  stopping = true;
  clearTimeout(timer);
  client.disconnect();
  console.log(JSON.stringify(snapshot(), null, 2));
  process.exitCode = status === 'ok' ? 0 : 1;
} else {
  const server = http.createServer((request, response) => {
    if (request.method !== 'GET') {
      response.writeHead(405, { Allow: 'GET' }); response.end(); return;
    }
    // Somente métricas sanitizadas; não publicar o app-server nem credenciais.
    if (request.url === '/metrics') {
      response.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' });
      response.end(JSON.stringify(snapshot()));
    } else if (request.url === '/') {
      response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store',
        'Content-Security-Policy': "default-src 'self'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'" });
      response.end(page);
    } else { response.writeHead(404); response.end(); }
  });
  server.on('error', (error) => {
    console.error(error.code === 'EADDRINUSE' ? `Porta ${port} em uso. Feche a outra instancia.` : 'Nao foi possivel abrir o servidor HTTP.');
    stopping = true; clearTimeout(timer); client.disconnect(); process.exitCode = 1;
  });
  server.listen(port, host, () => {
    console.log(`Monitor: http://localhost:${port}`);
    for (const addresses of Object.values(os.networkInterfaces())) {
      for (const address of addresses || []) {
        if (address.family === 'IPv4' && !address.internal) console.log(`Endereco para ESP32: http://${address.address}:${port}/metrics`);
      }
    }
    console.log('Ctrl+C encerra. Consulta ao Codex a cada 60 segundos.');
    void poll();
  });
  const stop = () => {
    stopping = true; clearTimeout(timer); client.disconnect(); server.close();
  };
  process.on('SIGINT', stop);
  process.on('SIGTERM', stop);
}
