# BrilhoTray

**Um controle leve na bandeja do Windows para igualar o brilho de monitores DDC/CI.**

[Read in English](README.md)

O BrilhoTray coloca uma barra de brilho junto à área de notificação do Windows. Mova o controle uma vez para aplicar o mesmo percentual de brilho a todos os monitores compatíveis conectados.

## Recursos

- Uma barra na bandeja aplica o mesmo nível de brilho a todos os monitores DDC/CI detectados.
- Abre perto da área de notificação e respeita a faixa de brilho informada por cada monitor.
- Opções de iniciar com o Windows e criar atalho na área de trabalho durante a instalação.
- Instalador independente para Windows x64; não é preciso instalar o runtime do .NET à parte.
- Instalação por usuário, sem exigir privilégios de administrador.

## Requisitos e limitações

- Windows 10 ou 11 de 64 bits.
- Monitores externos precisam ter DDC/CI ativado no menu de configurações da própria tela.
- Alguns painéis de notebook, docks, adaptadores, KVMs e cabos não transmitem comandos DDC/CI. Telas que não respondem são ignoradas.
- O instalador ainda não tem assinatura digital. O Windows pode exibir o aviso padrão de publicador desconhecido até que uma versão seja assinada.

## Instalação

Baixe `BrilhoTray-Setup-<versão>.exe` na página de [Releases](../../releases) e execute. A instalação oferece a opção de criar um atalho para iniciar com o Windows. Depois, abra o BrilhoTray pelo menu Iniciar; o ícone de sol aparecerá na área de notificação. Se o Windows ocultar o ícone, abra o menu de ícones ocultos e arraste-o para a área visível.

Clique com o botão esquerdo no sol para abrir a barra. Clique com o botão direito para atualizar a detecção dos monitores ou sair.

## Compilar o projeto

Instale o .NET SDK 10 e o Inno Setup 6 ou 7 e execute no PowerShell:

```powershell
./scripts/build.ps1
```

O aplicativo independente será publicado em `work/publish/` e o instalador será criado em `dist/`.

## Releases no GitHub

Crie e publique uma Release no GitHub com uma tag de versão, por exemplo `v1.0.0`. O fluxo de GitHub Actions incluído compila o instalador do Windows e o anexa à Release.

## Licença

MIT. Consulte [LICENSE](LICENSE).
