# Como funciona

## Visão geral

O ESP32 atua como cliente da rede local. Ele não abre uma conexão com a conta OpenAI nem armazena a autenticação do Codex. Essa parte fica no computador, que já está conectado ao Codex com ChatGPT.

| Parte | Arquivos | Responsabilidade |
| --- | --- | --- |
| Aplicativo Windows | MonitorTokens.exe e desktop/MonitorTokens.cs | Controlar o servidor, manter o ícone e oferecer início ao entrar no Windows |
| Cliente do Codex | bridge/codex-client.mjs | Iniciar App Server, enviar consultas e receber respostas por stdio |
| Normalização | bridge/metrics.mjs | Validar os números e escolher os dados do limite Codex |
| Servidor local | bridge/server.mjs | Atualizar o cache e servir painel/JSON |
| Painel | bridge/index.html | Mostrar limites, datas de renovação e tokens disponíveis |
| Firmware | MonitorTokensESP32/MonitorTokensESP32.ino | Manter Wi-Fi, buscar métricas, contar o tempo e desenhar o OLED |
| Identidade visual | MonitorTokensESP32/chatgpt_logo.h | Bitmap monocromático de 33 × 27 pixels |

## Fluxo de uma leitura

No Windows, `MonitorTokens.exe` inicia o programa Node pelo iniciador em segundo plano e acompanha seu estado. Fechar a janela pelo X mantém o aplicativo na área de notificação. A opção de início automático vale após entrar no usuário do Windows. Veja [APLICATIVO_WINDOWS.md](APLICATIVO_WINDOWS.md).

1. O programa Node inicia `codex app-server --listen stdio://` como subprocesso local.
2. Faz a inicialização do protocolo e consulta `account/rateLimits/read`.
3. Consulta também `account/usage/read`, quando o método e a conta oferecem suporte.
4. Normaliza os dados, guarda a última leitura de limites válida e agenda uma nova consulta após 60 segundos.
5. O ESP32 faz `GET /metrics` a cada 5 segundos e aceita uma resposta de esquema 1, estado `ok` e idade de no máximo 180 segundos.
6. O OLED é redesenhado a cada segundo, usando o cache da placa entre consultas.

Não são iniciadas conversas ou tarefas de geração por esse programa: ele usa métodos de consulta. O processo precisa ter acesso aos arquivos locais e à autenticação utilizados pelo Codex CLI.

## Cálculo da barra

O serviço informa o percentual **usado**. O firmware converte para o percentual **restante**:

```text
restante = limitar(100 − usado, mínimo 0, máximo 100)
largura preenchida = arredondar_para_cima(118 × restante ÷ 100)
```

| Usado pelo serviço | Restante no OLED | Barra |
| --- | --- | --- |
| 0% | 100% | Cheia |
| 25% | 75% | Aproximadamente três quartos |
| 94% | 6% | Pequena parte preenchida |
| 100% | 0% | Vazia |

Percentuais fracionários positivos são arredondados para cima na apresentação. Assim, um saldo menor que 1% ainda mostra 1% e pelo menos um pixel preenchido. O zero fica reservado para o limite efetivamente esgotado. O painel do navegador continua exibindo o percentual usado; o OLED exibe o restante.

O firmware usa o limite principal quando ele existe; caso contrário, tenta o secundário. A data de renovação é selecionada da mesma janela. Janelas diferentes não são somadas. Um limite semanal pode chegar no campo principal; a posição do campo não deve ser interpretada como uma duração fixa.

## Prazo “reinicia em”

O instante de renovação vem em Unix timestamp. Para obter uma referência de relógio sem NTP no ESP32, o firmware lê a data UTC `updated_at` e soma `age_seconds`. A partir daí, avança o relógio com `millis()` entre as consultas.

```text
agora estimado = updated_at + age_seconds + tempo desde a recepção
tempo restante = máximo(instante de renovação − agora estimado, 0)
dias = parte inteira(tempo restante ÷ 86400)
horas = parte inteira((tempo restante módulo 86400) ÷ 3600)
```

O contador mostra dias e horas inteiros. Nos últimos 59 minutos, ele mostra `0d 0h`. O relógio do computador precisa estar correto; a precisão é suficiente para essa apresentação, mas não é um cronômetro sincronizado de alta precisão.

## Distribuição da tela

| Região | Posição |
| --- | --- |
| “reinicia em” e prazo à direita | y=4, na faixa superior y=0..15 |
| Logo central de 33 × 27 | x=47, y=16 |
| “uso restante” e percentual à direita | y=44 |
| Contorno da barra 120 × 4 | x=4, y=52 |
| Área interna da barra 118 × 2 | x=5, y=53 |
| “Codex / ChatGPT” centralizado | y=57 |

![Prévia ampliada do OLED](oled-preview.png)

Os valores da prévia são ilustrativos. A tela real usa os dados retornados para a conta conectada.

## Rotas HTTP

| Método e caminho | Resposta |
| --- | --- |
| GET / | Painel HTML |
| GET /metrics | Resumo JSON |
| Outros caminhos | 404 |
| Outros métodos | 405 |

Principais campos do resumo:

| Campo | Significado |
| --- | --- |
| schema_version | Versão do formato, atualmente 1 |
| source | codex_app_server |
| status | starting, ok, unavailable ou stale |
| updated_at | Data UTC da última consulta válida de limites |
| age_seconds | Idade dessa leitura, em segundos |
| primary_used_pct / secondary_used_pct | Percentual consumido da janela |
| primary_window_min / secondary_window_min | Duração da janela em minutos |
| primary_resets_at / secondary_resets_at | Próxima renovação em Unix timestamp, segundos |
| lifetime_tokens | Total acumulado retornado pelo serviço, se houver |
| today_tokens | Tokens do bucket diário correspondente à data de São Paulo, se houver |
| token_date | Data do bucket diário selecionado |

Campos desconhecidos ou indisponíveis ficam `null`. Isso é diferente de zero. A disponibilidade de limites e tokens pode variar entre versões e contas. O total acumulado não representa tokens restantes, tokens da semana ou consumo apenas deste projeto. O serviço fornece os rótulos dos buckets diários; o programa os compara à data em America/Sao_Paulo.

## Falhas e reconexão

- Wi-Fi: nova tentativa em até 20 segundos quando não conectado e tentativa de reconexão ao detectar queda.
- Computador: o programa tenta consultar novamente após falhas, preservando a última leitura válida de limites.
- Cache: após 180 segundos sem atualização válida de limites, o estado fica `stale`.
- OLED: `--%` e `--d --h` indicam ausência de dados válidos. `sem WiFi`, `sem dados`, `config WiFi` e `antigo` aparecem no lugar da legenda normal conforme o estado.
- Última leitura: em falhas, uma barra/porcentagem antiga pode continuar visível com a indicação correspondente; o prazo é ocultado até voltar a receber dados válidos.

Os tempos limite HTTP são curtos, mas uma tentativa sem resposta pode pausar a atualização do OLED por alguns segundos.

## Rede e dados

O App Server usa stdio privado. O servidor HTTP publica apenas um resumo de métricas e o painel; não publica a autenticação, o conteúdo das conversas, e-mail ou arquivos do projeto. As métricas de uso ainda são informações da conta e podem ser vistas por quem tiver acesso à porta na rede local.

O servidor escuta em `0.0.0.0:8765` por padrão e não tem login nem TLS próprios. Foi projetado para uma rede local de confiança, com firewall adequado, sem redirecionar a porta no roteador. O computador precisa continuar ligado, com o processo aberto e acesso à internet para atualizar os dados do Codex.

Referência do protocolo: [Codex App Server](https://learn.chatgpt.com/docs/app-server).
