# BrilhoTray

**Um controle leve na bandeja do Windows para escolher e ajustar o brilho de monitores DDC/CI.**

[Read in English](README.md)

O BrilhoTray coloca uma barra de brilho junto à área de notificação do Windows. Escolha uma tela para ajustar somente ela ou selecione todas para aplicar o mesmo percentual às telas compatíveis.

## Recursos

- Escolha uma tela individualmente ou ajuste todas as telas DDC/CI compatíveis por igual.
- A barra mostra o nível atual da tela selecionada ou a média das telas quando todas estão selecionadas.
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

Clique com o botão esquerdo no sol para abrir o controle. Use a lista para escolher uma tela ou selecione **Todas as telas (igual)**. Clique com o botão direito para atualizar a detecção dos monitores ou sair.

## Solução de problemas

### Um monitor não aparece na lista ou só uma tela recebe o brilho

O BrilhoTray lista apenas monitores que respondem ao controle de brilho DDC/CI. O Windows pode reconhecer uma tela mesmo quando o DDC/CI está desativado no próprio monitor.

1. Abra o menu de configurações na tela (OSD) usando os botões ou o joystick físico do monitor.
2. Procure **DDC/CI**, geralmente em **System/Sistema**, e coloque em **On/Ativado**. Os nomes dos menus variam conforme o modelo. No Acer V226HQL, o caminho é **Menu → System → DDC/CI → On**.
3. Clique com o botão direito no ícone do sol do BrilhoTray, na bandeja do Windows, e escolha **Atualizar detecção**.
4. Abra o controle novamente e confira se a tela aparece na lista. **Todas as telas (igual)** aplica o brilho a todas as telas compatíveis que aparecem ali.

Se a tela continuar ausente, verifique se o monitor e a conexão (cabo, adaptador, dock ou KVM) permitem DDC/CI. Alguns monitores ou conexões não transmitem esse comando.

## Compilar o projeto

Instale o .NET SDK 10 e o Inno Setup 6 ou 7 e execute no PowerShell:

```powershell
./scripts/build.ps1
```

O aplicativo independente será publicado em `work/publish/` e o instalador será criado em `dist/`.

## Releases no GitHub

Crie e publique uma Release no GitHub com uma tag de versão, por exemplo `v1.1.0`. O fluxo de GitHub Actions incluído compila o instalador do Windows e o anexa à Release.

## Licença

MIT. Consulte [LICENSE](LICENSE).

