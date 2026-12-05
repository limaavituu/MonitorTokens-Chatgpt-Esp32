#pragma once

// Copie para monitor_config.h e use o endereco mostrado pelo programa no PC.
// Nao use localhost nem o IP do ESP32; use o IP do computador na mesma rede.
// monitor_config.h e ignorado pelo Git para manter sua configuracao local.
constexpr char MONITOR_URL[] = "http://IP_DO_COMPUTADOR:8765/metrics";
constexpr unsigned long MONITOR_POLL_MS = 5000;
constexpr unsigned long MONITOR_STALE_MS = 180000;
