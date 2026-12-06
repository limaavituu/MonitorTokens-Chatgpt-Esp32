# Instalação

## 1. Montar o circuito

Conecte o OLED ao ESP32 conforme [COMPONENTES.md](COMPONENTES.md). Use um cabo USB de dados para gravar a placa. O ESP32-WROOM-32 precisa de Wi-Fi de 2,4 GHz.

## 2. Preparar o computador

Instale Node.js 22 ou superior e o Codex CLI. Confira no terminal:

```powershell
node --version
codex --version
codex login
codex login status
```

Escolha o login com ChatGPT e use uma conta com acesso compatível ao Codex. Esta integração consulta o App Server; não pede a senha da conta nem uma chave de API no código. As métricas disponíveis dependem da versão do Codex e do serviço.

No Windows, abra `MonitorTokens.exe` com dois cliques. Ele inicia e acompanha o servidor. Mantenha o EXE, `Iniciar-Monitor.ps1` e a pasta `bridge` juntos, conforme o [guia do aplicativo](APLICATIVO_WINDOWS.md). É necessário .NET Framework 4.8 no Windows, além do Codex e do runtime Node.

Para iniciar ao entrar na sua conta Windows, marque **Iniciar automaticamente ao entrar no Windows** na janela do aplicativo. Fechar a janela mantém o servidor na área de notificação; para encerrar, use **Sair e parar servidor** no menu do ícone.

Se preferir o modo manual, abra o PowerShell na raiz deste projeto e execute:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Iniciar-Monitor.ps1
```

O Bypass se aplica apenas a esse processo. O iniciador procura o Codex no PATH e na instalação local do aplicativo; também procura o runtime Node incluído no Codex quando necessário. Para execução direta com ambos no PATH:

```powershell
node .\bridge\server.mjs
```

Em outros sistemas, a execução direta também pode funcionar se o Codex CLI oferecer o mesmo protocolo. Os iniciadores PowerShell foram preparados para Windows; outros sistemas não foram verificados.

Abra `http://localhost:8765` ou clique em **Abrir painel** e confira os dados. A área de mensagens do aplicativo (ou o terminal no modo manual) mostrará possíveis endereços de rede para o ESP32. Escolha o endereço da interface ligada ao mesmo roteador, evitando VPNs ou adaptadores virtuais.

Se o Windows pedir autorização de rede, permita acesso na rede privada utilizada pelo ESP32. Para diagnóstico do firewall, veja [solução de problemas](SOLUCAO_DE_PROBLEMAS.md).

## 3. Criar as configurações locais

Os arquivos com configurações pessoais não fazem parte desta cópia. Crie-os a partir dos exemplos:

```powershell
Copy-Item .\MonitorTokensESP32\secrets.example.h .\MonitorTokensESP32\secrets.h
Copy-Item .\MonitorTokensESP32\monitor_config.example.h .\MonitorTokensESP32\monitor_config.h
```

Se esses arquivos já existirem, edite os existentes em vez de copiar novamente sobre eles.

Em `secrets.h`, informe o nome e a senha da rede. Em `monitor_config.h`, troque `IP_DO_COMPUTADOR` pelo IP mostrado pelo servidor:

```cpp
constexpr char MONITOR_URL[] = "http://IP_DO_COMPUTADOR:8765/metrics";
```

Use o IP do computador, não o do ESP32. `localhost` no firmware apontaria para a própria placa. Caso o IP do computador mude, ajuste o arquivo e grave novamente; uma reserva DHCP no roteador pode manter o endereço fixo.

## 4. Preparar a Arduino IDE

1. Instale o pacote **esp32 by Espressif Systems** no Gerenciador de Placas.
2. Instale **ArduinoJson 7**, **Adafruit SSD1306** e **Adafruit GFX Library** com as dependências solicitadas. As versões utilizadas estão em [COMPONENTES.md](COMPONENTES.md).
3. Abra `MonitorTokensESP32/MonitorTokensESP32.ino`.
4. Para a placa genérica ESP32-WROOM-32, selecione **ESP32 Dev Module**. Selecione também a porta USB correta.
5. Clique em Verificar/Compilar e, em seguida, Enviar.
6. Abra o Monitor Serial em **115200 baud**. Ele informa o IP da placa e falhas de consulta.

Mantenha o programa do computador ativo. O OLED deverá receber a próxima leitura em poucos segundos após a consulta do computador ao Codex.

## 5. Compilar pelo script opcional

Com o pacote ESP32 e o Arduino CLI instalados, também é possível compilar sem usar a interface da IDE:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Compilar-Firmware.ps1
```

Crie os dois arquivos locais antes. O script baixa as bibliotecas em `.arduino/libraries`, usa `esp32:esp32:esp32` e gera arquivos em `.build`. Ele não instala o pacote ESP32 e não grava a placa. Essas pastas são ignoradas pelo Git.

## Configurar o programa no computador

| Variável de ambiente | Padrão | Função |
| --- | --- | --- |
| CODEX_BIN | codex no PATH | Executável do Codex usado pela execução direta |
| MONITOR_PORT | 8765 | Porta HTTP |
| MONITOR_HOST | 0.0.0.0 | Endereço em que o servidor escuta |

O iniciador PowerShell define `CODEX_BIN` automaticamente. Para um caminho personalizado, defina a variável e execute diretamente o programa Node. Se usar `127.0.0.1` como host, somente o computador conseguirá acessar o painel; o ESP32 precisa de um endereço acessível pela rede local.

No modo manual, Ctrl+C ou fechar o terminal encerra o servidor; é necessário iniciá-lo novamente após reiniciar o PC. Execute o comando na pasta do projeto ou use o caminho completo de `Iniciar-Monitor.ps1` entre aspas. Não acrescente uma barra depois do nome `.ps1`.

No aplicativo, a inicialização com o Windows é opcional e configurada pela caixa de seleção da janela. Ele inicia ao entrar no usuário, não antes do login, e não é instalado como serviço.

## Migrar para o executável

Quem já está com o monitor funcionando só precisa encerrar a instância manual anterior e abrir `MonitorTokens.exe`. O aplicativo também reconhece um servidor já ativo, mas só permite parar os processos que ele próprio iniciou.

Não é necessário regravar o firmware para essa mudança. A URL da placa permanece a mesma enquanto o IP e a porta do computador forem os mesmos. O executável não altera Wi-Fi ou configurações do ESP32.
