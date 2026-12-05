# Componentes e ligações

## Materiais usados

| Item | Quantidade | Função |
| --- | --- | --- |
| ESP32-WROOM-32 em placa de desenvolvimento | 1 | Conecta ao Wi-Fi, consulta o computador e desenha a tela |
| OLED SSD1306 I2C de 128 × 64, endereço 0x3C | 1 | Mostra prazo de renovação e uso restante |
| Fios jumper | 4 | Alimentação e comunicação I2C |
| Cabo USB de dados compatível com a placa | 1 | Gravação, alimentação e Monitor Serial |
| Computador | 1 | Executa Codex CLI e servidor Node.js |
| Roteador/rede Wi-Fi de 2,4 GHz | 1 | Comunicação entre computador e ESP32 |

Protoboard e gabinete são opcionais. A conexão do computador pode ser Wi-Fi ou Ethernet, desde que ele consiga se comunicar com o ESP32 na mesma rede local. Não há necessidade de sensores, cartão SD ou bateria para a montagem básica.

## Ligações

Faça as ligações com a placa desligada:

| Pino do OLED | Pino do ESP32 |
| --- | --- |
| VCC | 3V3 |
| GND | GND |
| SDA | GPIO 21 |
| SCL | GPIO 22 |

Os números são GPIOs, não posições físicas do conector. Confira a identificação da sua placa. Este firmware foi preparado para SSD1306; displays SH1106 ou de outra resolução exigem adaptação. Caso o módulo use outro endereço I2C, ajuste `OLED_ADDRESS` no sketch.

O exemplo visual usa um cabeçalho amarelo e a área restante clara. A cor real depende do painel: o SSD1306 é monocromático e o firmware não escolhe cores RGB. Em módulos com duas faixas de cor, o cabeçalho fica em y=0..15.

## Software e versões usadas na compilação de referência

| Software/biblioteca | Versão |
| --- | --- |
| Pacote esp32 da Espressif | 3.3.12 |
| Placa/FQBN | esp32:esp32:esp32 |
| ArduinoJson | 7.4.2 |
| Adafruit SSD1306 | 2.5.18 |
| Adafruit GFX Library | 2.0.0 |
| Adafruit BusIO, dependência das bibliotecas Adafruit | 1.17.4 |
| Codex CLI | 0.171.0 |
| Node.js no ambiente de referência | 24.22.3 |
| Arduino CLI | 1.6.0 |

O programa Node.js exige Node 22 ou superior e usa apenas módulos nativos. Pillow/Python são opcionais, apenas para gerar novamente a prévia. A conta precisa conseguir fornecer os limites pelo Codex App Server com autenticação ChatGPT; não se configura chave da API no ESP32.
