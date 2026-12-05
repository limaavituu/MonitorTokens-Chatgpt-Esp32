# Como contribuir

Correções, documentação e adaptações para outras placas são bem-vindas.

Para relatar um problema, informe a placa, o display, as versões do ESP32/ArduinoJson/Codex/Node e o comportamento observado. Remova SSID, senhas, endereços pessoais e dados da conta antes de compartilhar logs ou fotos.

Para propor uma mudança:

1. Trabalhe em uma cópia ou branch própria.
2. Mantenha `secrets.h` e `monitor_config.h` locais e fora do envio.
3. Execute `node --test bridge/metrics.test.mjs` para alterações no programa Node.
4. Compile para a placa correspondente quando alterar o firmware.
5. Atualize o guia ou a prévia se mudar a interface/configuração.
6. Descreva o que mudou e quais verificações foram feitas.

Preserve a distinção entre tokens e percentuais, entre dados ausentes e zero, e entre uso consumido no serviço e saldo restante no OLED. Contribuições de código original devem ser compatíveis com a licença MIT do projeto, respeitando os termos de dependências e elementos de terceiros.
