# Monitor de Ventoinhas

Aplicativo Windows que lê as temperaturas do processador, da placa-mãe e da placa de vídeo,
mostra a rotação de cada ventoinha e controla a velocidade delas por curva de temperatura.

## Como abrir

Execute `app\MonitorVentoinhas.exe`. Ele abre sem pedir permissão e já mostra as temperaturas e
rotações. Para controlar as ventoinhas, clique no aviso vermelho no cabeçalho e aceite a
permissão do Windows: o programa reabre com acesso total. Sem isso ele fica em somente leitura.
Ao fechar o programa, todas as ventoinhas voltam ao controle do BIOS.

## O que ele mostra

- Indicadores de temperatura: processador (pacote e núcleo mais quente), GPU (chip e hotspot)
  e os quatro sensores da placa-mãe.
- Uma linha por ventoinha detectada, com rotação em RPM, percentual aplicado, controle manual,
  modo e o sensor de temperatura que a comanda.
- Cartões arredondados com mini-gráfico de temperatura e módulos de memória.
- Aba **Sensores**: árvore completa com valor, mínimo e máximo; clique em um sensor para ver
  o histórico dele e criar alertas com limite e histerese.
- Aba **Informações**: SMBIOS, processador, memória e hardware detectado.
- Menu **Configuração** no topo: abre a janela com perfil, limites térmicos, proteção térmica,
  iniciar com Windows, modo escuro, somente leitura, registro em CSV, salvar configuração e
  restaurar todas as ventoinhas para o BIOS; também exporta/importa perfis e verifica atualizações.

O arquivo `%APPDATA%\MonitorVentoinhas\historico.csv` é criado apenas quando "Registrar CSV"
está marcado; ele guarda leituras e eventos de alerta a cada 5 segundos.

No **modo somente leitura**, nenhum controle de ventoinha é alterado: serve para inspecionar
temperaturas e rotações sem risco de mudar a curva por acidente.

Perfis podem ser compartilhados como JSON com "Exportar perfil..." e aplicados em outra máquina
com "Importar perfil...". A verificação de atualização lê `update.json` ao lado do programa ou
em `%APPDATA%\MonitorVentoinhas`; edite a URL nesse arquivo para apontar para o seu servidor.

## Modos de cada ventoinha

| Modo | O que faz |
|---|---|
| Automático | Segue a curva: a velocidade é calculada pela temperatura do sensor escolhido |
| Manual | Fica no percentual do controle deslizante, ignorando a temperatura |
| BIOS (padrão) | Devolve a ventoinha ao controle da placa-mãe e para de escrever nela |

## Curva de temperatura

No painel de baixo, escolha a ventoinha em "Ventoinha:" e ajuste a curva:

- arraste um ponto para mudar temperatura (eixo X) e velocidade (eixo Y);
- duplo clique no gráfico adiciona um ponto;
- botão direito sobre um ponto remove;
- "Curva padrão" volta aos cinco pontos originais;
- "Aplicar a todas" copia a curva para as demais ventoinhas.

A linha tracejada laranja é a temperatura atual do sensor e o alvo calculado.

## Proteção e segurança

- **Proteção térmica** (marcada por padrão): se o processador passar de 92 °C ou a GPU de
  88 °C, todas as ventoinhas vão a 100% até a temperatura cair.
- Histerese de 2 pontos percentuais evita que a ventoinha fique oscilando.
- Ao fechar o programa, todo controle de software é liberado e o BIOS reassume.
- As configurações ficam em `%APPDATA%\MonitorVentoinhas\settings.json`.

## Limites desta máquina

- As ventoinhas da placa identificadas como Fan #2 e Fan #3 informam rotação; Fan #1 e Fan #4
  respondem ao controle, mas não informam RPM (o sensor de rotação não está ligado ou o
  cabeçote não é lido pelo chip ITE IT8613E).
- A ventoinha da GPU aceita de 36% a 100%; abaixo disso o mínimo aplicado é 36%.
- Não é possível controlar ventoinhas ligadas direto na fonte, nem em controladoras externas.

## Recompilar

O código está em `src` e usa o compilador do .NET Framework já incluído no Windows.

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

O script copia as bibliotecas do LibreHardwareMonitor instalado para `app` e gera
`app\MonitorVentoinhas.exe`.

## Instalador (para compartilhar)

O arquivo pronto para enviar a outras pessoas é
`installer\dist\MonitorVentoinhas-Setup-1.1.13.exe` (cerca de 7 MB). Ele:

- copia o programa para `Arquivos de Programas\Monitor de Ventoinhas`;
- cria atalho no Menu Iniciar e, se marcado, na Área de Trabalho;
- instala o driver PawnIO (namazso.eu) somente quando ele não está ativo — é o que permite
  ler sensores e controlar ventoinhas; o driver não é removido ao desinstalar o programa;
- registra a desinstalação em Configurações › Aplicativos.

Instalação sem interface, para testes ou para várias máquinas:

```
MonitorVentoinhas-Setup-1.1.13.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

O instalador **não é assinado digitalmente**, então o Windows vai mostrar o aviso do
SmartScreen ("O Windows protegeu o computador") na primeira execução em outra máquina:
é preciso clicar em "Mais informações" › "Executar assim mesmo". Para eliminar esse aviso
seria necessário um certificado de assinatura de código.

Para gerar o instalador de novo depois de mudar o código:

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

O script do instalador é `installer\MonitorVentoinhas.iss` (Inno Setup 6). O ícone é gerado
por `installer\make-icon.ps1`.

## Diagnóstico

`app\MonitorVentoinhas.exe --selftest C:\caminho\relatorio.txt` lista todos os sensores e testa
cada ventoinha (50% por um segundo, depois devolve ao BIOS). O arquivo
`%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` mostra como cada ventoinha foi pareada.
