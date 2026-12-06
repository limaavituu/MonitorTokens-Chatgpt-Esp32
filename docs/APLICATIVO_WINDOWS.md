# Aplicativo Windows do servidor

Abra `MonitorTokens.exe` com dois cliques. Ele inicia o servidor automaticamente e verifica o estado da conexão com o Codex. O ESP32 continua usando a mesma URL e o mesmo firmware; não é necessário gravar a placa novamente para usar o aplicativo.

## Usar no dia a dia

- **Iniciar:** inicia o servidor após uma parada manual.
- **Parar:** encerra o servidor iniciado por esta instância do aplicativo.
- **Abrir painel:** abre o painel de métricas no navegador.
- **Minimizar:** mantém o aplicativo na área de notificação, perto do relógio.

Fechar a janela pelo X também mantém o monitor na área de notificação. Dê dois cliques no ícone para reabrir a janela. Para encerrar completamente, clique com o botão direito no ícone e escolha **Sair e parar servidor**. Os controles de parada encerram somente os processos iniciados pelo aplicativo.

O aplicativo acompanha o estado a cada 5 segundos. Se o processo do servidor terminar inesperadamente, tenta iniciá-lo novamente, com intervalo de até 30 segundos entre tentativas. Ao clicar em Parar, ele respeita a parada até você clicar em Iniciar.

## Iniciar com o Windows

Marque **Iniciar automaticamente ao entrar no Windows**. A opção é salva para o usuário atual, na chave de inicialização `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, com o nome `MonitorTokensESP32`.

Ao entrar novamente na conta do Windows, o monitor será iniciado minimizado e tentará iniciar o servidor. Desmarcar a opção remove a entrada correspondente a esta instalação. A opção começa desativada e não precisa de administrador. Ela inicia ao entrar no usuário, não antes do login.

Mantenha a pasta no mesmo local depois de ativar a opção. Se mover a pasta, desative a opção antes e ative novamente a partir do novo endereço.

## Arquivos e requisitos

Mantenha estes itens juntos na pasta:

```text
MonitorTokens.exe
Iniciar-Monitor.ps1
bridge/
  server.mjs
  codex-client.mjs
  metrics.mjs
  index.html
```

O executável é a interface para gerenciar o servidor local. O Node.js e o Codex CLI continuam necessários: ele usa o Node no PATH ou o runtime registrado pelo aplicativo Codex. Se o runtime do Codex não existir, instale Node.js 22 ou superior. O Codex precisa estar conectado com ChatGPT e oferecer os métodos de consulta usados pelo projeto.

O aplicativo foi compilado com .NET Framework e verificado neste Windows. Para usar em outro computador, utilize Windows com .NET Framework 4.8, além dos requisitos de Node/Codex. Ele não embute a conta, as credenciais, o Node ou o Codex no arquivo EXE.

O iniciador PowerShell continua sendo usado internamente, em segundo plano, sem uma janela de terminal. Não é preciso digitar comandos. O servidor usa a porta 8765 por padrão; as variáveis `MONITOR_PORT` e `MONITOR_HOST` mantêm o funcionamento já documentado.

## Já existe outro servidor aberto

O aplicativo reconhece um servidor de métricas já ativo na porta configurada e não inicia uma cópia por cima. Nesse caso, indica que ele estava ativo em outro processo e mantém Parar desabilitado. Encerre a instância anterior pelo meio em que ela foi iniciada; o aplicativo pode então iniciar e controlar sua própria instância.

Se o ESP32 mostrar `sem dados`, confira se a janela informa conexão com o Codex e se o painel abre. O aplicativo não resolve mudança de IP do computador nem bloqueio de rede/firewall; essas configurações continuam necessárias.

## Código-fonte e compilação

O código está em `desktop/MonitorTokens.cs`, com o manifesto em `desktop/app.manifest`. O script `Compilar-Aplicativo.ps1` gera novamente `MonitorTokens.exe` usando o compilador do .NET Framework instalado no Windows. Encerre o aplicativo antes de recompilar para não bloquear o arquivo EXE.

Para baixar pelo GitHub, obtenha o repositório completo e extraia a pasta antes de executar. Baixar somente o EXE não inclui os arquivos do servidor de que ele precisa. As configurações pessoais do ESP32 não acompanham o repositório: use os exemplos na instalação inicial.
