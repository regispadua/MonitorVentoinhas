# Changelog

All notable changes to Monitor de Ventoinhas are documented here.

## [1.5.4]

### Corrigido
- Correção crítica: crash ao abrir/fechar imediatamente em alguns casos ao consultar status de HDR (struct DisplayConfig com tamanho incorreto). Verificação de HDR agora usa layout seguro.

## [1.5.3]

### Adicionado
- Menu **Configuração > Configuração do OSD...** para habilitar/desabilitar o OSD e escolher quais informações exibir (CPU, GPU, RPM, FPS, HDR).

## [1.5.2]

### Corrigido
- OSD: corrigida inicialização que podia exibir apenas um quadro preto (texto inicial, atualização imediata e autoajuste do tamanho).
- FPS no OSD: leitura mais robusta do RTSS shared memory (best-effort).

## [1.5.1]

### Corrigido
- OSD não exibia informações quando as opções de exibição estavam desativadas por padrão em configurações antigas.

### Adicionado
- OSD agora mostra consumo de CPU/GPU (%), temperaturas, RPM, FPS (best-effort via RTSS) e status de HDR.

## [1.5.0]

### Adicionado
- **Manual do usuário em HTML** (`docs/manual.html`), linguagem simples e didática, acessível pelo menu **Ajuda > Manual do usuário...**.
- O processo de release atualiza automaticamente a versão e data do manual.

## [1.4.0]

### Adicionado
- **Histórico em SQLite** via `winsqlite3.dll` (Windows), com fallback CSV legado.
- **Calibração avançada**: varredura PWM subida/descida, curva PWM↔RPM, detecção de histerese e recomendação de mínimo.
- **Serviços testáveis extraídos**: `ProfileService`, `FanControlService`, `UpdateService` (`CoreServices.cs`) e uso no fluxo principal.
- **Pipeline CI** no GitHub Actions (build + testes `--test`).
- **Testes automatizados expandidos**: 16 verificações passando.
- **Opção de stress GPU externo** no diagnóstico (comando configurável) para carga real com ferramenta dedicada.

### Alterado
- Perfil por app agora exige caminho quando `PathContains` está definido (evita falso positivo).
- `UpdateChecker.IsNewer` delega para `UpdateService`.

## [1.3.0]

### Adicionado
- **Log estruturado local** (JSONL em `%APPDATA%\MonitorVentoinhas\logs`) para eventos e erros.
- **Calibração de ventoinha**: testa degraus de PWM, mede RPM, identifica menor PWM com resposta e sugere mínimo.
- **Exportar/Importar configuração completa** (JSON) incluindo alertas, perfis por app, OSD, histórico e manutenção.
- **Ações avançadas em alertas**: notificar, trocar perfil, forçar 100% nas ventoinhas ou executar comando.
- **Perfis por app com prioridade e caminho**: regra pode casar por nome do processo e/ou trecho do caminho, com prioridade.
- **OSD configurável**: posição salva ao arrastar, opacidade/fonte/métricas em configuração.
- **Modo seguro no diagnóstico**: aviso se na bateria ou com temperatura já alta antes do stress test.
- **Snapshot antes/depois da manutenção** para comparar estado térmico.
- **Modo `--test`** com testes automatizados básicos (curvas, versão, roundtrip de settings).

### Alterado
- Diagnóstico e recursos novos integrados ao menu Diagnóstico/Configuração.

## [1.2.0]

### Adicionado
- Menu **Diagnóstico** com stress test/validação para CPU, Memória RAM, Armazenamento e GPU (monitoramento), com duração/limites configuráveis, progresso e relatório de achados com sugestões.
- **Relatório de saúde** em HTML com temperaturas, ventoinhas, alertas e status.
- **Perfis por aplicativo/processo**: aplica perfil configurado quando o processo fica em primeiro plano e restaura ao sair.
- **Notificações de alerta**: balão na bandeja e som quando um alerta é acionado (opção no menu Configuração).
- **Histórico longo**: gravação opcional em CSV diário, retenção configurável e visualização por período em gráfico.
- **Overlay em jogo (OSD)**: janela flutuante sempre visível com CPU/GPU/RPM.
- **Fonte composta de temperatura**: `máx(CPU,GPU)` e `máx(CPU,GPU,Hotspot)` para curvas de ventoinha.
- **Lembrete de manutenção preventiva**: aviso por intervalo configurado e registro da última manutenção.

## [1.1.13]

### Alterado
- Verificação de atualização ao abrir o app: checagem inicia poucos segundos após a abertura e, se houver versão mais recente no GitHub, exibe popup recomendando a instalação.
- O popup de atualização agora informa a versão instalada e recomenda claramente instalar a versão mais recente.

## [1.1.12]

### Adicionado
- Atualização automática completa: o app consulta a release mais recente no GitHub, baixa o instalador com barra de progresso e executa a instalação.
- Verificação de atualização ao iniciar, sem interromper o uso quando já está na versão mais recente.
- Perfil automático para jogos/apps em tela cheia: aplica "Desempenho" ao entrar e restaura o perfil anterior ao sair.
- Opção "Perfil automático para jogos" no menu de perfis.

### Alterado
- O verificador de atualização agora consulta sempre a API de releases do GitHub, sem depender de `update.json`.

## [1.1.11]

### Alterado
- Aba "Ventoinhas" renomeada para "Principal".
- Aba "Sensores": habilitadas todas as famílias de hardware (CPU, placa-mãe, GPU, memória, armazenamento, rede, fontes e bateria) para listar 100% dos sensores disponíveis.
- Ícone da aplicação agora aparece na barra de título, na barra de tarefas e na bandeja (minimizado).

## [1.1.10]

### Alterado
- Responsividade dos cards: área de cards com rolagem e altura limitada ao espaço disponível, evitando que os últimos cards sumam quando a janela está menor/não maximizada.
- Aba Ventoinhas: removido o gráfico "Histórico (5 min)" da parte inferior.

## [1.1.9]

- Cards: mantidos apenas CPU, GPU, GPU Hotspot, Memória RAM e HDs (demais removidos).
- HDs: um card por disco fixo com total, espaço usado e espaço livre.
- Layout responsivo: altura da área de cards e largura dos cards se ajustam ao tamanho da janela para não sumirem quando não maximizada.

## [1.1.8]

- Fixed text clipping in the Informações tab: guide descriptions now auto-size to wrapped content.

## [1.1.7]

- Replaced per-slot memory cards with a single **Memória RAM** card showing total and live usage (used/total GB), with sparkline and color by load.

## [1.1.6]

- Fixed memory card showing only one slot/incorrect total: "Memória Total" now always shows the sum of all installed physical memory (SMBIOS with OS fallback).

## [1.1.5]

- Added **Ajuda > Sobre** menu showing software name, version, publication date, and author.

## [1.1.4]

- Topbar and navigation: clean topbar with tab indicator, direct profile switch (Silencioso, Balanceado, Desempenho) and real-time hardware/driver status pill.
- Section cards: replaced classical GroupBoxes with engineering-grade SectionCards featuring subtitles, 1px subtle borders and rounded corners.
- Fan table usability:
  - Explicit tachometer status ("Sem tacômetro (PWM)", "0 RPM (parada)", or exact RPM).
  - Manual speed slider automatically dims and disables when in Automático or BIOS mode.
  - Dedicated "Editar curva" action button per row to immediately select and focus that fan's curve.
  - Full-width informative message and admin elevation button when no fans are detected.
- Temperature curve:
  - Added discrete legend (Curva alvo, Ponto atual, Zona de atenção térmica >85°C).
  - Live cursor-anchored tooltip badge showing real-time Temperature | % PWM while dragging points.
  - Gentle 5% PWM snapping for precise tuning (hold Shift for 1%).
  - Consistent PT-BR grammar and spelling.
- 5-Minute History:
  - Clear Y-axis scale (30°C steps) avoiding label overlap.
  - Synchronized hover tooltip showing exact CPU, GPU, RPM and timestamp values.
  - Real-time peak telemetry summary (min/max over 5 minutes) in the card header.
- Telemetry cards:
  - Redesigned RAM cards with clean slot identification and consolidated Total RAM card.
  - Consistent sparkline height and colors across all sensor cards.
- Documentation & Help:
  - Enriched Information tab with sensor reading architecture, fan modes guide and thermal hysteresis best practices.

## [1.1.3]

- The app now opens without an administrator prompt. Without elevation it runs read-only and shows
  a red link in the header to reopen with full control; no error dialog blocks startup.

## [1.1.2]

- Fixed the fan mode and temperature sensor dropdowns closing by themselves: the periodic
  hardware refresh is paused while a dropdown is open.

## [1.1.1]

- Moved every setting off the main window into a single `Configuração` menu and a configuration
  dialog, leaving only the temperature cards, status pill and fan grid on the main screen.
- Replaced the native fan sliders with an app-drawn control: no more white squares next to the
  manual speed bars, and the same look in light and dark themes.
- Stopped rewriting unchanged labels on each refresh, so `Rotação` and `Atual` no longer blink.
- Extended dark mode to menus, dropdowns, numeric fields, tree views, sliders and status items.

## [1.1.0]

- Added light and dark themes with a modernized interface.
- Added dashboard cards with sparklines for temperatures and fan speeds.
- Added one card per RAM slot.
- Added a complete sensor tree with minimum and maximum values per sensor.
- Added an SMBIOS Information tab with system, board, CPU and memory details.
- Added a fully editable temperature curve (add, move and remove points, default curve,
  apply to all fans).
- Added Silence, Balanced and Performance profiles, with profile export and import.
- Added thermal protection with hysteresis to avoid fan oscillation near the threshold.
- Added system tray integration and the option to start with Windows.
- Added a fan response check for headers that do not report RPM.
- Added a history chart for recorded readings.
- Added per-sensor alerts.
- Added timestamped CSV logging of sensors and fan speeds.
- Added a dedicated chart for the selected sensor.
- Added an update checker driven by a JSON manifest (`installer/update.json.example`).
- Added read-only mode for monitoring without sending commands to fans.
- Modernized controls, layout and visuals throughout the application.

## [1.0.0]

- Initial release: CPU, motherboard and GPU temperature monitoring, fan RPM display, fan
  control by temperature curve, Manual and BIOS modes, thermal protection, built-in self-test,
  settings file and an Inno Setup installer with PawnIO support.
