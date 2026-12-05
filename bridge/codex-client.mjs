import { spawn } from 'node:child_process';
import { createInterface } from 'node:readline';

// Somente consultas. O app-server fica em stdio, sem porta na rede.
export class CodexClient {
  constructor(command = process.env.CODEX_BIN || 'codex') {
    this.command = command;
    this.pending = new Map();
    this.nextId = 1;
  }

  async connect() {
    if (this.child) return;
    const child = spawn(this.command, ['app-server', '--listen', 'stdio://'], {
      stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true,
    });
    this.child = child;
    // Não registrar stderr: ele pode conter informações da conta/configuração.
    child.stderr.resume();
    const disconnected = () => { if (this.child === child) this.disconnect(); };
    child.stdin.on('error', disconnected);
    child.on('error', disconnected);
    child.on('exit', disconnected);
    this.lines = createInterface({ input: child.stdout });
    this.lines.on('line', (line) => {
      let message;
      try { message = JSON.parse(line); } catch { return; }
      const pending = this.pending.get(message.id);
      if (!pending) return;
      this.pending.delete(message.id);
      clearTimeout(pending.timer);
      if (message.error) {
        const error = new Error('Consulta ao Codex recusada');
        error.code = message.error.code;
        pending.reject(error);
      } else pending.resolve(message.result);
    });
    try {
      await this.request('initialize', {
        clientInfo: { name: 'esp32_usage_monitor', title: 'ESP32 Usage Monitor', version: '1.0.0' },
        capabilities: { experimentalApi: true },
      });
      child.stdin.write(JSON.stringify({ method: 'initialized', params: {} }) + '\n');
    } catch (error) {
      this.disconnect();
      throw error;
    }
  }

  request(method, params = {}) {
    if (!this.child) return Promise.reject(new Error('Codex indisponivel'));
    const id = this.nextId++;
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => {
        this.pending.delete(id);
        reject(new Error('Tempo de consulta ao Codex esgotado'));
        this.disconnect();
      }, 20000);
      this.pending.set(id, { resolve, reject, timer });
      this.child.stdin.write(JSON.stringify({ id, method, params }) + '\n');
    });
  }

  disconnect() {
    const child = this.child;
    this.child = null;
    this.lines?.close();
    for (const { reject, timer } of this.pending.values()) {
      clearTimeout(timer);
      reject(new Error('Conexao local com Codex encerrada'));
    }
    this.pending.clear();
    child?.kill();
  }
}
