# Monitor de Ventoinhas

Aplicativo Windows que lÃª as temperaturas do processador, da placa-mÃ£e e da placa de vÃ­deo,
mostra a rotaÃ§Ã£o de cada ventoinha e controla a velocidade delas por curva de temperatura.

## Como abrir

Execute `app\MonitorVentoinhas.exe`. Ele abre sem pedir permissÃ£o e jÃ¡ mostra as temperaturas e
rotaÃ§Ãµes. Para controlar as ventoinhas, clique no aviso vermelho no cabeÃ§alho e aceite a
permissÃ£o do Windows: o programa reabre com acesso total. Sem isso ele fica em somente leitura.
Ao fechar o programa, todas as ventoinhas voltam ao controle do BIOS.

## O que ele mostra

- Indicadores de temperatura: processador (pacote e nÃºcleo mais quente), GPU (chip e hotspot)
  e os quatro sensores da placa-mÃ£e.
- Uma linha por ventoinha detectada, com rotaÃ§Ã£o em RPM, percentual aplicado, controle manual,
  modo e o sensor de temperatura que a comanda.
- CartÃµes arredondados com mini-grÃ¡fico de temperatura e mÃ³dulos de memÃ³ria.
- Aba **Sensores**: Ã¡rvore completa com valor, mÃ­nimo e mÃ¡ximo; clique em um sensor para ver
  o histÃ³rico dele e criar alertas com limite e histerese.
- Aba **InformaÃ§Ãµes**: SMBIOS, processador, memÃ³ria e hardware detectado.
- Menu **ConfiguraÃ§Ã£o** no topo: abre a janela com perfil, limites tÃ©rmicos, proteÃ§Ã£o tÃ©rmica,
  iniciar com Windows, modo escuro, somente leitura, registro em CSV, salvar configuraÃ§Ã£o e
  restaurar todas as ventoinhas para o BIOS; tambÃ©m exporta/importa perfis e verifica atualizaÃ§Ãµes.

O arquivo `%APPDATA%\MonitorVentoinhas\historico.csv` Ã© criado apenas quando "Registrar CSV"
estÃ¡ marcado; ele guarda leituras e eventos de alerta a cada 5 segundos.

No **modo somente leitura**, nenhum controle de ventoinha Ã© alterado: serve para inspecionar
temperaturas e rotaÃ§Ãµes sem risco de mudar a curva por acidente.

Perfis podem ser compartilhados como JSON com "Exportar perfil..." e aplicados em outra mÃ¡quina
com "Importar perfil...". A verificaÃ§Ã£o de atualizaÃ§Ã£o lÃª `update.json` ao lado do programa ou
em `%APPDATA%\MonitorVentoinhas`; edite a URL nesse arquivo para apontar para o seu servidor.

## Modos de cada ventoinha

| Modo | O que faz |
|---|---|
| AutomÃ¡tico | Segue a curva: a velocidade Ã© calculada pela temperatura do sensor escolhido |
| Manual | Fica no percentual do controle deslizante, ignorando a temperatura |
| BIOS (padrÃ£o) | Devolve a ventoinha ao controle da placa-mÃ£e e para de escrever nela |

## Curva de temperatura

No painel de baixo, escolha a ventoinha em "Ventoinha:" e ajuste a curva:

- arraste um ponto para mudar temperatura (eixo X) e velocidade (eixo Y);
- duplo clique no grÃ¡fico adiciona um ponto;
- botÃ£o direito sobre um ponto remove;
- "Curva padrÃ£o" volta aos cinco pontos originais;
- "Aplicar a todas" copia a curva para as demais ventoinhas.

A linha tracejada laranja Ã© a temperatura atual do sensor e o alvo calculado.

## ProteÃ§Ã£o e seguranÃ§a

- **ProteÃ§Ã£o tÃ©rmica** (marcada por padrÃ£o): se o processador passar de 92 Â°C ou a GPU de
  88 Â°C, todas as ventoinhas vÃ£o a 100% atÃ© a temperatura cair.
- Histerese de 2 pontos percentuais evita que a ventoinha fique oscilando.
- Ao fechar o programa, todo controle de software Ã© liberado e o BIOS reassume.
- As configuraÃ§Ãµes ficam em `%APPDATA%\MonitorVentoinhas\settings.json`.

## Limites desta mÃ¡quina

- As ventoinhas da placa identificadas como Fan #2 e Fan #3 informam rotaÃ§Ã£o; Fan #1 e Fan #4
  respondem ao controle, mas nÃ£o informam RPM (o sensor de rotaÃ§Ã£o nÃ£o estÃ¡ ligado ou o
  cabeÃ§ote nÃ£o Ã© lido pelo chip ITE IT8613E).
- A ventoinha da GPU aceita de 36% a 100%; abaixo disso o mÃ­nimo aplicado Ã© 36%.
- NÃ£o Ã© possÃ­vel controlar ventoinhas ligadas direto na fonte, nem em controladoras externas.

## Recompilar

O cÃ³digo estÃ¡ em `src` e usa o compilador do .NET Framework jÃ¡ incluÃ­do no Windows.

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

O script copia as bibliotecas do LibreHardwareMonitor instalado para `app` e gera
`app\MonitorVentoinhas.exe`.

## Instalador (para compartilhar)

O arquivo pronto para enviar a outras pessoas Ã©
`installer\dist\MonitorVentoinhas-Setup-1.5.4.exe` (cerca de 7 MB). Ele:

- copia o programa para `Arquivos de Programas\Monitor de Ventoinhas`;
- cria atalho no Menu Iniciar e, se marcado, na Ãrea de Trabalho;
- instala o driver PawnIO (namazso.eu) somente quando ele nÃ£o estÃ¡ ativo â€” Ã© o que permite
  ler sensores e controlar ventoinhas; o driver nÃ£o Ã© removido ao desinstalar o programa;
- registra a desinstalaÃ§Ã£o em ConfiguraÃ§Ãµes â€º Aplicativos.

InstalaÃ§Ã£o sem interface, para testes ou para vÃ¡rias mÃ¡quinas:

```
MonitorVentoinhas-Setup-1.5.4.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

O instalador **nÃ£o Ã© assinado digitalmente**, entÃ£o o Windows vai mostrar o aviso do
SmartScreen ("O Windows protegeu o computador") na primeira execuÃ§Ã£o em outra mÃ¡quina:
Ã© preciso clicar em "Mais informaÃ§Ãµes" â€º "Executar assim mesmo". Para eliminar esse aviso
seria necessÃ¡rio um certificado de assinatura de cÃ³digo.

Para gerar o instalador de novo depois de mudar o cÃ³digo:

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

O script do instalador Ã© `installer\MonitorVentoinhas.iss` (Inno Setup 6). O Ã­cone Ã© gerado
por `installer\make-icon.ps1`.

## DiagnÃ³stico

`app\MonitorVentoinhas.exe --selftest C:\caminho\relatorio.txt` lista todos os sensores e testa
cada ventoinha (50% por um segundo, depois devolve ao BIOS). O arquivo
`%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` mostra como cada ventoinha foi pareada.
