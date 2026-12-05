# Licença e créditos

## Uso livre do código original

O arquivo [LICENSE](../LICENSE) contém a licença MIT para o código original e a documentação deste projeto. Ela permite usar, copiar, modificar e redistribuir o software, inclusive comercialmente, mantendo o aviso de copyright e o texto da licença nas cópias ou partes substanciais. O software é fornecido sem garantia, conforme o texto da licença.

A referência do texto é a [licença MIT na Open Source Initiative](https://opensource.org/license/mit). O titular foi identificado como “Colaboradores do Monitor de uso com ESP32”, sem preencher nomes pessoais ou um usuário de GitHub.

## Elementos de terceiros

A MIT deste projeto não concede direitos sobre bibliotecas externas nem sobre nomes ou logos de terceiros. Elas continuam sujeitas às respectivas licenças e termos.

OpenAI, ChatGPT, Codex e a logo representada no bitmap/telas são elementos de terceiros. A logo foi convertida da referência visual usada no desenvolvimento e não é uma criação de identidade visual deste projeto. Consulte as [diretrizes de marca da OpenAI](https://openai.com/brand/). O projeto é independente e não afirma afiliação ou endosso.

Essa distinção também está registrada em [NOTICE](../NOTICE). Para criar uma identidade visual inteiramente própria, substitua o bitmap `MonitorTokensESP32/chatgpt_logo.h` e atualize as prévias.

## Ferramentas e dependências

As bibliotecas e ferramentas abaixo são instaladas separadamente; seus códigos e binários não acompanham esta cópia. Consulte os arquivos de licença das versões instaladas quando redistribuí-las.

| Projeto | Uso | Referência |
| --- | --- | --- |
| Espressif Arduino ESP32 | Wi-Fi, HTTP e suporte à placa | [arduino-esp32](https://github.com/espressif/arduino-esp32) |
| Adafruit SSD1306 | Driver do display | [Adafruit_SSD1306](https://github.com/adafruit/Adafruit_SSD1306) |
| Adafruit GFX Library | Desenho e fonte do OLED | [Adafruit-GFX-Library](https://github.com/adafruit/Adafruit-GFX-Library) |
| Adafruit BusIO | Dependência das bibliotecas Adafruit | [Adafruit_BusIO](https://github.com/adafruit/Adafruit_BusIO) |
| ArduinoJson | Leitura do resumo JSON | [ArduinoJson](https://arduinojson.org/) |
| Node.js | Servidor e comunicação com o Codex | [Node.js](https://nodejs.org/) |
| Codex App Server | Consulta de uso da conta conectada | [Documentação](https://learn.chatgpt.com/docs/app-server) |
| Pillow | Renderização opcional das prévias | [Pillow](https://pillow.readthedocs.io/) |

O renderizador usa a fonte da biblioteca Adafruit instalada localmente; a tabela de fonte não é copiada para o código deste repositório.
