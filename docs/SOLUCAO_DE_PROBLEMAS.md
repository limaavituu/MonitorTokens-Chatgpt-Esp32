# Solução de problemas

## O ESP32 não conecta ao Wi-Fi

Confirme `secrets.h`, respeitando letras maiúsculas, espaços e a senha. O ESP32-WROOM-32 usa rede de 2,4 GHz. Abra o Monitor Serial em 115200 baud e aguarde as tentativas. Se o exemplo ainda estiver com `SEU_WIFI`, a tela indica `config WiFi`.

## O OLED está apagado

Confira VCC em 3V3, GND, SDA no GPIO 21 e SCL no GPIO 22. O sketch usa SSD1306 128 × 64 no endereço 0x3C. Outro controlador, endereço ou resolução exige ajuste. O firmware continua tentando conectar ao Wi-Fi se a inicialização do OLED falhar; consulte o Monitor Serial.

## A IDE informa “secrets.h” ou “monitor_config.h” não encontrado

Esses arquivos são locais e não acompanham a versão pública. Copie `secrets.example.h` para `secrets.h` e `monitor_config.example.h` para `monitor_config.h`, dentro da pasta do sketch. Preencha os dados conforme [INSTALACAO.md](INSTALACAO.md).

## Aparece “sem dados”

1. Abra o painel `http://localhost:8765` no computador e confirme que a consulta ao Codex funciona.
2. Confira o endereço de rede mostrado no terminal e compare com `MONITOR_URL`.
3. De outro aparelho na mesma rede, acesse `http://IP_DO_COMPUTADOR:8765/metrics`, substituindo o marcador pelo IP real.
4. Se o painel abre no PC mas não em outro aparelho, confira o firewall e o isolamento de dispositivos do roteador. Redes de convidados podem impedir essa comunicação.

O endereço precisa ser o do computador, e não `localhost` ou o IP do ESP32. VPNs e adaptadores virtuais podem exibir endereços que não servem para essa conexão.

## Firewall do Windows

Permita o programa Node.js na rede privada usada na montagem ou uma regra TCP para a porta configurada, por padrão 8765. Não é necessário abrir a porta para a internet. Se o servidor foi iniciado com `MONITOR_HOST=127.0.0.1`, ele só aceita conexões do próprio PC; use um endereço acessível na rede local.

## A consulta do Codex falha

Execute `codex login status`. Se necessário, use `codex login` e conecte com ChatGPT. Uma autenticação apenas por chave de API pode não fornecer os limites da assinatura. O executável precisa oferecer os métodos usados pelo programa; mudanças no protocolo ou indisponibilidade do serviço também podem afetar as consultas.

Para uma consulta isolada:

```powershell
node .\bridge\server.mjs --once
```

Execute pelo terminal normal do seu usuário. Ambientes com restrições de arquivo podem impedir que o Codex abra o próprio banco local mesmo quando o login existe.

## Tokens aparecem indisponíveis

Isso não significa que o uso seja zero. O método de tokens, o bucket diário ou a métrica podem não estar disponíveis para a versão/conta. O OLED prioriza o percentual da janela; os tokens são exibidos no painel quando fornecidos.

## A barra parece invertida em relação ao painel

O painel informa quanto foi **usado**; o OLED mostra quanto **resta**. Exemplo: 94% usados no painel correspondem a 6% restantes na placa. A barra vazia com 0% significa que o limite foi esgotado. Sem dados, a porcentagem aparece como `--%`.

## O tempo fica em “--d --h” ou aparece “antigo”

O prazo é ocultado quando faltam dados de horário/renovação ou a leitura está indisponível/antiga. Confira a conexão do programa com o Codex e a hora do computador. A última barra pode continuar visível como leitura anterior, identificada pelo estado da legenda.

## A biblioteca ArduinoJson já existe e não instala

Confira se a pasta existente contém os arquivos e se uma instalação em pasta sincronizada está acessível localmente. Em pastas do OneDrive, arquivos apenas na nuvem podem causar esse problema. Não é necessário atualizar todas as bibliotecas para compilar este projeto. Uma alternativa é o script `Compilar-Firmware.ps1`, que usa cópias isoladas em `.arduino/libraries`; ele apenas compila, sem gravar a placa.

## Porta 8765 em uso

Feche a outra instância do monitor ou configure `MONITOR_PORT` para outra porta e atualize a URL no firmware. O projeto não inicia um serviço automaticamente; uma instância manual pode já estar aberta em outro terminal.
