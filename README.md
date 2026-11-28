# Monitor de Ventoinhas

**VersÃ£o 1.5.4** â€” utilitÃ¡rio gratuito e open-source (MIT) para monitorar temperaturas e controlar ventoinhas no Windows.

O Monitor de Ventoinhas lÃª temperaturas da CPU, placa-mÃ£e e GPU, mostra a rotaÃ§Ã£o das ventoinhas e permite controlar cada canal por curva de temperatura. Usa [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) para leitura dos sensores e [PawnIO](https://namazso.eu/) para acesso de baixo nÃ­vel ao hardware.

![VisÃ£o geral](docs/screenshot-overview.png)

## Recursos

- **Temperaturas:** CPU (pacote e nÃºcleo mais quente), placa-mÃ£e e GPU (nÃºcleo e hotspot).
- **Ventoinhas:** RPM, percentual aplicado, modo e sensor de origem para cada ventoinha detectada.
- **Curva de temperatura:** arraste pontos, duplo clique para adicionar, clique direito para remover, restaure a curva padrÃ£o ou aplique a mesma curva a todas as ventoinhas.
- **Perfis:** Silencioso, Balanceado e Desempenho, com exportar/importar e perfil automÃ¡tico para jogos/apps em tela cheia.
- **ProteÃ§Ã£o tÃ©rmica:** forÃ§a 100% ao atingir o limite, com histerese para evitar oscilaÃ§Ã£o.
- **Controle de GPU:** inclui o mÃ­nimo de duty cycle aceito pela GPU.
- **Interface:** tema claro/escuro, cartÃµes responsivos, card Ãºnico de MemÃ³ria RAM com total e consumo ao vivo (usado/total GB).
- **Sensores:** Ã¡rvore completa com mÃ­nimos e mÃ¡ximos, grÃ¡fico de histÃ³rico e grÃ¡fico do sensor selecionado.
- **Alertas e CSV:** alerta por sensor, notificaÃ§Ã£o na bandeja/som e registro em CSV com data/hora.
- **DiagnÃ³stico / Stress test:** testes de CPU, memÃ³ria, armazenamento e monitoramento de GPU, com resultado OK/AtenÃ§Ã£o/Falha e sugestÃµes de manutenÃ§Ã£o.
- **RelatÃ³rio de saÃºde:** exporta relatÃ³rio HTML com temperaturas, ventoinhas e alertas.
- **Perfis por aplicativo:** aplica perfil por processo em primeiro plano e restaura ao sair.
- **HistÃ³rico longo:** gravaÃ§Ã£o opcional por dias/semanas e grÃ¡fico por perÃ­odo.
- **Overlay (OSD):** janela flutuante com CPU/GPU/RPM.
- **Fonte composta:** curva pode seguir mÃ¡x(CPU, GPU) ou mÃ¡x(CPU, GPU, Hotspot).
- **ManutenÃ§Ã£o preventiva:** lembrete por intervalo e registro da Ãºltima manutenÃ§Ã£o.
- **Bandeja e inicializaÃ§Ã£o:** minimizar para a bandeja e iniciar com o Windows.
- **Modo somente leitura:** monitora sem enviar comandos Ã s ventoinhas.
- **AtualizaÃ§Ã£o:** consulta a release mais recente no GitHub, baixa e instala a nova versÃ£o pelo prÃ³prio app.
- **Ajuda > Sobre:** nome do software, versÃ£o, data de publicaÃ§Ã£o e autor.

## Requisitos

- Windows 10 ou Windows 11, 64 bits (x64).
- Direitos de administrador para controlar ventoinhas; sem elevaÃ§Ã£o, o app abre em modo somente leitura.
- Driver PawnIO. O instalador instala automaticamente se nÃ£o estiver em execuÃ§Ã£o; tambÃ©m pode ser baixado em [namazso.eu](https://namazso.eu/).
- Hardware com sensores/cabeÃ§otes expostos ao LibreHardwareMonitorLib. O controle da ventoinha da GPU depende do driver e do que a biblioteca consegue acessar.

## InstalaÃ§Ã£o

1. Baixe `MonitorVentoinhas-Setup-1.5.4.exe` (ou uma versÃ£o mais recente) na pÃ¡gina de [Releases](../../releases).
2. Execute o instalador e aceite o prompt de Controle de Conta de UsuÃ¡rio do Windows.
3. Se o PawnIO nÃ£o estiver em execuÃ§Ã£o, o instalador inicia o `PawnIO_setup.exe`. O PawnIO **nÃ£o** Ã© removido ao desinstalar o Monitor de Ventoinhas.
4. Ao final, abra o app.

InstalaÃ§Ã£o silenciosa:

```
MonitorVentoinhas-Setup-1.5.4.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

## Uso

- **Sem administrador:** o app abre em somente leitura com aviso vermelho no cabeÃ§alho. Clique para reabrir com controle total.
- **Curva:** selecione a ventoinha, escolha o modo (AutomÃ¡tico, Manual ou BIOS) e ajuste a curva. A linha tracejada mostra a temperatura atual e a velocidade alvo.
- **Perfis:** aplique Silencioso/Balanceado/Desempenho, exporte ou importe um perfil JSON.
- **ProteÃ§Ã£o tÃ©rmica:** ao passar o limite, as ventoinhas vÃ£o a 100% e sÃ³ voltam ao normal apÃ³s a temperatura cair abaixo da histerese.
- **Ao fechar:** o controle por software Ã© liberado e o BIOS volta a controlar as ventoinhas.

As configuraÃ§Ãµes ficam em `%APPDATA%\MonitorVentoinhas\settings.json`.

## SoluÃ§Ã£o de problemas

### SmartScreen bloqueia o instalador
O instalador nÃ£o Ã© assinado digitalmente por padrÃ£o. Clique em **Mais informaÃ§Ãµes** e depois **Executar assim mesmo**. Para remover o aviso, assine com certificado de Code Signing usando `installer/sign.ps1`.

### PawnIO ausente ou com falha
Abra um Prompt de Comando elevado e execute `sc query PawnIO`. O serviÃ§o deve estar `RUNNING`. Se nÃ£o estiver, reinstale pelo [namazso.eu](https://namazso.eu/) ou execute o instalador novamente e reinicie.

### Ventoinha sem RPM
Alguns cabeÃ§otes fornecem controle PWM, mas nÃ£o leitura de tacÃ´metro. Isso Ã© limitaÃ§Ã£o do hardware. Use a verificaÃ§Ã£o de resposta da ventoinha para confirmar se ela reage. Ventoinhas ligadas direto Ã  fonte ou a controladoras externas nÃ£o podem ser controladas.

### Sensores/ventoinhas nÃ£o detectados
Execute o autoteste e verifique o relatÃ³rio:

```
app\MonitorVentoinhas.exe --selftest C:\caminho\relatorio.txt
```

O arquivo `%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` mostra como as ventoinhas foram associadas aos sensores.

## Privacidade

ConfiguraÃ§Ãµes, logs e relatÃ³rios ficam na mÃ¡quina local em `%APPDATA%\MonitorVentoinhas`. O app nÃ£o envia telemetria. A Ãºnica requisiÃ§Ã£o de saÃ­da Ã© a verificaÃ§Ã£o opcional de atualizaÃ§Ã£o, que lÃª o manifesto configurado e aponta para o instalador publicado.

## LicenÃ§a

MIT. Veja [LICENSE](LICENSE). Bibliotecas de terceiros mantÃªm suas prÃ³prias licenÃ§as.

## Compilar a partir do cÃ³digo

PrÃ©-requisitos: Windows 10/11 x64, LibreHardwareMonitorLib instalado localmente e Inno Setup 6.

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

O `build.ps1` compila `src\*.cs` com o compilador .NET Framework x64 em `app\MonitorVentoinhas.exe` e copia as DLLs necessÃ¡rias. O ISCC gera `installer\dist\MonitorVentoinhas-Setup-<versÃ£o>.exe`.

## Autor

Regis Padua
