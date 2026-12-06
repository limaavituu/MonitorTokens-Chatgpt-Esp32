# Monitor de uso do Codex com ESP32

Um monitor de mesa que mostra no OLED quanto do limite do Codex ainda está disponível e quanto tempo falta para a renovação. O computador consulta a conta conectada ao Codex e entrega um resumo ao ESP32 pela rede Wi-Fi local.

![Protótipo real com ESP32, OLED e conexões](docs/images/prototipo-completo.jpg)

*Montagem real do projeto: ESP32 conectado por USB, OLED e fios de alimentação/comunicação.*

## Display em funcionamento

![Detalhe do OLED mostrando o prazo de renovação e a barra de uso restante](docs/images/display-em-funcionamento.jpg)

*O protótipo exibe o prazo de renovação, a logo e a barra decrescente de uso restante.*

Também está disponível uma [prévia renderizada da interface em 128 × 64 pixels](docs/oled-preview.png), com valores ilustrativos.

## O que ele mostra

- Prazo de renovação em dias e horas, alinhado à direita do cabeçalho.
- Logo ao centro e identificação `Codex / ChatGPT` no rodapé.
- Barra decrescente de **uso restante**: cheia com 100% disponível e vazia quando acabar.
- Estados de Wi-Fi, ausência de dados e leitura antiga.
- Painel no navegador com limites de uso e contadores de tokens, quando fornecidos pelo serviço.

**Percentual do limite e quantidade de tokens são métricas diferentes.** O OLED mostra o saldo percentual da janela principal, ou da secundária quando a principal não estiver disponível. Ele não soma janelas nem calcula um número de tokens restantes a partir desse percentual.

## Como funciona

```mermaid
flowchart LR
    A[Codex conectado com ChatGPT] -->|App Server por stdio| B[Programa Node.js no computador]
    B -->|HTTP na rede local| C[ESP32]
    C -->|I2C| D[OLED SSD1306]
    B --> E[Painel no navegador]
```

O computador consulta o Codex a cada 60 segundos. O ESP32 busca o resumo a cada 5 segundos e redesenha a tela a cada segundo. O App Server fica restrito ao processo local; apenas o painel e o resumo de métricas são servidos na rede.

## Materiais

| Quantidade | Item |
| --- | --- |
| 1 | Placa de desenvolvimento ESP32-WROOM-32 |
| 1 | OLED SSD1306 I2C, 128 × 64 pixels, endereço `0x3C` |
| 4 | Fios jumper para VCC, GND, SDA e SCL |
| 1 | Cabo USB de dados compatível com a placa |
| 1 | Computador com Codex CLI, Node.js e acesso à internet |
| 1 | Rede Wi-Fi de 2,4 GHz compartilhada pelo computador e pelo ESP32 |

Uma protoboard e um suporte ou gabinete são opcionais. Veja [componentes e ligações](docs/COMPONENTES.md).

## Começar

1. Instale Node.js 22 ou superior, Codex CLI e Arduino IDE com o pacote ESP32.
2. Execute `codex login` e conecte uma conta ChatGPT com acesso compatível ao Codex.
3. No Windows, abra **MonitorTokens.exe** com dois cliques. Ele inicia o servidor sem precisar digitar comandos. Mantenha o executável junto de `Iniciar-Monitor.ps1` e da pasta `bridge`.

4. Abra `http://localhost:8765` para conferir o painel. Anote o endereço de rede mostrado pelo programa.
5. Prepare os arquivos locais do firmware:

   ```powershell
   Copy-Item .\MonitorTokensESP32\secrets.example.h .\MonitorTokensESP32\secrets.h
   Copy-Item .\MonitorTokensESP32\monitor_config.example.h .\MonitorTokensESP32\monitor_config.h
   ```

6. Preencha a rede/senha em `secrets.h` e o endereço do computador em `monitor_config.h`.
7. Instale as bibliotecas ArduinoJson 7, Adafruit SSD1306 e Adafruit GFX Library, com suas dependências. Abra `MonitorTokensESP32/MonitorTokensESP32.ino`, selecione a placa/porta e envie.

O computador precisa permanecer ligado com o programa em execução. Para o roteiro completo e as ligações, consulte [instalação](docs/INSTALACAO.md).

## Aplicativo Windows: iniciar sem comandos

O [MonitorTokens.exe](MonitorTokens.exe) reúne os controles **Iniciar**, **Parar**, **Abrir painel** e **Minimizar**. Ao abrir o aplicativo, o servidor é iniciado automaticamente. Fechar a janela pelo X mantém o aplicativo funcionando na área de notificação, perto do relógio. Para sair completamente, clique com o botão direito no ícone e escolha **Sair e parar servidor**.

Para iniciar sem intervenção após ligar o PC, marque **Iniciar automaticamente ao entrar no Windows**. A opção é inicialmente desativada e vale para o usuário atual, após o login. Se mover a pasta, reconfigure essa opção a partir do novo local.

O aplicativo usa o Codex conectado com ChatGPT e Node.js 22 ou superior, ou o runtime Node incluído no Codex. Esses programas não são embutidos no EXE. Veja o [guia do aplicativo Windows](docs/APLICATIVO_WINDOWS.md), incluindo requisitos e recompilação.

**Quem já usa o firmware atual não precisa regravar o ESP32 para utilizar o executável.** A mudança é somente no computador. Caso o IP ou a porta do servidor mudem, a configuração da placa precisa ser ajustada.

Como alternativa ao aplicativo, ainda é possível iniciar pelo PowerShell, aberto na raiz do projeto:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Iniciar-Monitor.ps1
```

Nesse modo manual, mantenha o terminal aberto e execute novamente após reiniciar o computador. Se estiver em outra pasta, informe o caminho completo do arquivo entre aspas, sem acrescentar uma barra ao final.

## Documentação

| Guia | Conteúdo |
| --- | --- |
| [Índice da documentação](docs/README.md) | Por onde começar |
| [Funcionamento](docs/FUNCIONAMENTO.md) | Arquitetura, cálculo da barra, tempo e métricas |
| [Componentes](docs/COMPONENTES.md) | Lista de materiais, ligações e versões utilizadas |
| [Instalação](docs/INSTALACAO.md) | Configuração do computador e gravação do ESP32 |
| [Aplicativo Windows](docs/APLICATIVO_WINDOWS.md) | Executável, área de notificação e inicialização automática |
| [Solução de problemas](docs/SOLUCAO_DE_PROBLEMAS.md) | Wi-Fi, firewall, bibliotecas e dados indisponíveis |
| [Licença e créditos](docs/LICENCA_E_CREDITOS.md) | Uso livre do código, dependências e marcas |

## Estrutura

```text
.
├── MonitorTokensESP32/       # Firmware, bitmap e configurações de exemplo
├── bridge/                  # Consulta ao Codex, servidor HTTP e painel
├── docs/                    # Guias e prévias da tela
├── tools/                   # Renderização opcional da prévia
├── desktop/                 # Código-fonte da interface Windows e manifesto
├── MonitorTokens.exe        # Aplicativo Windows para controlar o servidor
├── Compilar-Aplicativo.ps1  # Gera novamente o executável
├── Iniciar-Monitor.ps1       # Iniciador para Windows
├── Compilar-Firmware.ps1     # Compilação com bibliotecas isoladas
├── package.json             # Comandos opcionais npm, sem dependências externas
├── CONTRIBUTING.md
├── CHANGELOG.md
├── NOTICE
└── LICENSE
```

## Conferência e desenvolvimento

```powershell
node --test .\bridge\metrics.test.mjs
node .\bridge\server.mjs --once
```

O primeiro comando executa testes locais sem acessar a conta. O segundo consulta dados reais e encerra. Também há os comandos `npm test` e `npm start`; não é necessário instalar pacotes npm.

O firmware de origem foi compilado para `esp32:esp32:esp32` e testado pelo autor no hardware. O programa do computador foi conferido no Windows com Codex CLI 0.171.0. Outras placas, sistemas e futuras versões do App Server podem exigir ajustes. As métricas podem ficar indisponíveis conforme a versão, a conta e o serviço; valores ausentes não são convertidos em zero.

## Licença

O código original é disponibilizado sob a [licença MIT](LICENSE), permitindo uso, modificação e redistribuição, inclusive comercial, com preservação dos avisos da licença. Bibliotecas e elementos de terceiros mantêm seus próprios termos; veja [NOTICE](NOTICE).

Projeto independente de integração. Não é um produto oficial nem tem afiliação ou endosso da OpenAI. Os nomes e a logo da OpenAI pertencem aos respectivos titulares e não são concedidos sob a licença MIT deste projeto.
