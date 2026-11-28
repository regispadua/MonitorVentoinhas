# Monitor de Ventoinhas

**Versão 1.2.0** — utilitário gratuito e open-source (MIT) para monitorar temperaturas e controlar ventoinhas no Windows.

O Monitor de Ventoinhas lê temperaturas da CPU, placa-mãe e GPU, mostra a rotação das ventoinhas e permite controlar cada canal por curva de temperatura. Usa [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) para leitura dos sensores e [PawnIO](https://namazso.eu/) para acesso de baixo nível ao hardware.

![Visão geral](docs/screenshot-overview.png)

## Recursos

- **Temperaturas:** CPU (pacote e núcleo mais quente), placa-mãe e GPU (núcleo e hotspot).
- **Ventoinhas:** RPM, percentual aplicado, modo e sensor de origem para cada ventoinha detectada.
- **Curva de temperatura:** arraste pontos, duplo clique para adicionar, clique direito para remover, restaure a curva padrão ou aplique a mesma curva a todas as ventoinhas.
- **Perfis:** Silencioso, Balanceado e Desempenho, com exportar/importar e perfil automático para jogos/apps em tela cheia.
- **Proteção térmica:** força 100% ao atingir o limite, com histerese para evitar oscilação.
- **Controle de GPU:** inclui o mínimo de duty cycle aceito pela GPU.
- **Interface:** tema claro/escuro, cartões responsivos, card único de Memória RAM com total e consumo ao vivo (usado/total GB).
- **Sensores:** árvore completa com mínimos e máximos, gráfico de histórico e gráfico do sensor selecionado.
- **Alertas e CSV:** alerta por sensor, notificação na bandeja/som e registro em CSV com data/hora.
- **Diagnóstico / Stress test:** testes de CPU, memória, armazenamento e monitoramento de GPU, com resultado OK/Atenção/Falha e sugestões de manutenção.
- **Relatório de saúde:** exporta relatório HTML com temperaturas, ventoinhas e alertas.
- **Perfis por aplicativo:** aplica perfil por processo em primeiro plano e restaura ao sair.
- **Histórico longo:** gravação opcional por dias/semanas e gráfico por período.
- **Overlay (OSD):** janela flutuante com CPU/GPU/RPM.
- **Fonte composta:** curva pode seguir máx(CPU, GPU) ou máx(CPU, GPU, Hotspot).
- **Manutenção preventiva:** lembrete por intervalo e registro da última manutenção.
- **Bandeja e inicialização:** minimizar para a bandeja e iniciar com o Windows.
- **Modo somente leitura:** monitora sem enviar comandos às ventoinhas.
- **Atualização:** consulta a release mais recente no GitHub, baixa e instala a nova versão pelo próprio app.
- **Ajuda > Sobre:** nome do software, versão, data de publicação e autor.

## Requisitos

- Windows 10 ou Windows 11, 64 bits (x64).
- Direitos de administrador para controlar ventoinhas; sem elevação, o app abre em modo somente leitura.
- Driver PawnIO. O instalador instala automaticamente se não estiver em execução; também pode ser baixado em [namazso.eu](https://namazso.eu/).
- Hardware com sensores/cabeçotes expostos ao LibreHardwareMonitorLib. O controle da ventoinha da GPU depende do driver e do que a biblioteca consegue acessar.

## Instalação

1. Baixe `MonitorVentoinhas-Setup-1.2.0.exe` (ou uma versão mais recente) na página de [Releases](../../releases).
2. Execute o instalador e aceite o prompt de Controle de Conta de Usuário do Windows.
3. Se o PawnIO não estiver em execução, o instalador inicia o `PawnIO_setup.exe`. O PawnIO **não** é removido ao desinstalar o Monitor de Ventoinhas.
4. Ao final, abra o app.

Instalação silenciosa:

```
MonitorVentoinhas-Setup-1.2.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

## Uso

- **Sem administrador:** o app abre em somente leitura com aviso vermelho no cabeçalho. Clique para reabrir com controle total.
- **Curva:** selecione a ventoinha, escolha o modo (Automático, Manual ou BIOS) e ajuste a curva. A linha tracejada mostra a temperatura atual e a velocidade alvo.
- **Perfis:** aplique Silencioso/Balanceado/Desempenho, exporte ou importe um perfil JSON.
- **Proteção térmica:** ao passar o limite, as ventoinhas vão a 100% e só voltam ao normal após a temperatura cair abaixo da histerese.
- **Ao fechar:** o controle por software é liberado e o BIOS volta a controlar as ventoinhas.

As configurações ficam em `%APPDATA%\MonitorVentoinhas\settings.json`.

## Solução de problemas

### SmartScreen bloqueia o instalador
O instalador não é assinado digitalmente por padrão. Clique em **Mais informações** e depois **Executar assim mesmo**. Para remover o aviso, assine com certificado de Code Signing usando `installer/sign.ps1`.

### PawnIO ausente ou com falha
Abra um Prompt de Comando elevado e execute `sc query PawnIO`. O serviço deve estar `RUNNING`. Se não estiver, reinstale pelo [namazso.eu](https://namazso.eu/) ou execute o instalador novamente e reinicie.

### Ventoinha sem RPM
Alguns cabeçotes fornecem controle PWM, mas não leitura de tacômetro. Isso é limitação do hardware. Use a verificação de resposta da ventoinha para confirmar se ela reage. Ventoinhas ligadas direto à fonte ou a controladoras externas não podem ser controladas.

### Sensores/ventoinhas não detectados
Execute o autoteste e verifique o relatório:

```
app\MonitorVentoinhas.exe --selftest C:\caminho\relatorio.txt
```

O arquivo `%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` mostra como as ventoinhas foram associadas aos sensores.

## Privacidade

Configurações, logs e relatórios ficam na máquina local em `%APPDATA%\MonitorVentoinhas`. O app não envia telemetria. A única requisição de saída é a verificação opcional de atualização, que lê o manifesto configurado e aponta para o instalador publicado.

## Licença

MIT. Veja [LICENSE](LICENSE). Bibliotecas de terceiros mantêm suas próprias licenças.

## Compilar a partir do código

Pré-requisitos: Windows 10/11 x64, LibreHardwareMonitorLib instalado localmente e Inno Setup 6.

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

O `build.ps1` compila `src\*.cs` com o compilador .NET Framework x64 em `app\MonitorVentoinhas.exe` e copia as DLLs necessárias. O ISCC gera `installer\dist\MonitorVentoinhas-Setup-<versão>.exe`.

## Autor

Regis Padua
