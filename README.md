# vrHoops — Quadra de Basquete em VR Cardboard

Projeto desenvolvido no **Unity 6** (com **Universal Render Pipeline — URP** e **Google Cardboard XR**) para experiência de basquete em realidade virtual mobile (Android), com mecânica de arremesso, física de quique da bola, teleporte entre pontos na quadra e placar de pontuação.

## Autores

* **Kayky Vieira**
* **Matheus Ferreira**

## Funcionalidades e Ajustes Implementados

* **Mecânica de Arremesso e Física:** Controle de trajetória com ajuste de arco (`Arc Lift`) e calibração de material físico da bola (`BolaBasquete_Material` com `Bounciness` e `Bounce Combine`) para quiques consistentes no piso, tabela e aro.
* **Sistema de Pontuação (`ScoreTrigger`):** Gatilho centralizado na cesta com raio calibrado para contabilizar cestas válidas e atualizar o placar via `Canvas` / `TextMeshPro`.
* **Navegação por Teleporte (`TeleportPoints` / `TeleportArrow`):** Pontos de posicionamento na quadra com indicadores visuais discretos para não obstruir a visão no visor VR.
* **Áudio e Imersão:** Efeitos sonoros integrados à dinâmica da bola e da quadra.
* **Qualidade Visual para Mobile / VR:** Ajustes de renderização no URP (`Mobile_RPAsset`), escala de resolução e filtragem de textura para equilibrar nitidez e fluidez no visor Cardboard.

## Estrutura do Repositório

* `Assets/` — Cena `QuadraBasquete`, scripts, materiais, prefabs, áudio e recursos do projeto.
* `Packages/` — Dependências e pacotes configurados no Unity.
* `ProjectSettings/` — Configurações do projeto, XR, qualidade e build Android.
* `apk/vrHoops.apk` — Pacote Android compilado para teste/instalação.
* `.gitignore` — Regras para ignorar pastas temporárias/geradas (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, etc.) e pacotes `.unitypackage` pesados.

## Como Executar e Testar

### No Unity Editor
1. Clone ou baixe o repositório `vrHoops`.
2. Abra a pasta do projeto no **Unity 6** (o Unity recriará automaticamente a pasta `Library/` na primeira abertura).
3. Abra a cena **`QuadraBasquete`** em `Assets/Scenes/` e entre no modo **Play**.

### No Celular Android (VR Cardboard)
1. Transfira o arquivo **`apk/vrHoops.apk`** para o smartphone Android.
2. Permita a instalação de apps de fontes externas (se solicitado pelo sistema) e instale o aplicativo.
3. Encaixe o celular no suporte **Google Cardboard** e teste o teleporte, os arremessos e a pontuação.
