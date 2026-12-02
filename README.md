# CyberPrototype2D — Protótipo 2D Unity + DragonBones 5.5 + Controle Xbox

**Versão Atual:** `v14`

Protótipo 2D criado via **Unity CLI** (`6000.6.8f1`, template `com.unity.template.universal-2d`) integrando todas as animações DragonBones 5.5 (30 FPS) da **Personagem Cibernética Roxa** (Player), do **Androide Branco** (Inimigo) e do **Dragão de Fogo** (Boss), com suporte completo a **Mobile Touch + Controle Xbox + Teclado**, blending analógico de `walk` ↔ `run`, cenário modular Sci-Fi e HUD de 4 camadas com damage trail.

---

## Histórico de Versões

### v14 — 2026-12-02
- **Boss Dragão de Fogo (`FireDragonBossAI.cs` + `DragonBones/Dragao_Fogo`):**
  - Integrado na arena final (Zona 4) de `Level_01_Lab.unity` em `380 PPU` com suporte a `overridePlayTimes` em `DragonBonesArmaturePlayer.cs` (`voo` e `idle_pairando` em loop, `ataque_fogo` e `voo_rasante` em 1 ciclo).
  - 2 fases de combate: Sopro de Fogo Violeta (hitbox sincronizada aos frames 15–36 de `efeitos_fogo`), Rasante Incendiário com rastro de fogo no chão (ida e volta na Fase 2 `< 55% HP`), Orbes de Cauda defletíveis pela espada (`TriggerParryStagger()`), Chuva de Brasas com drop tático de cartucho e drop de `item_essencia_dragao` ao morrer.
- **Itens Colecionáveis (`CollectibleItem.cs` + `D:\Projetos\2D\ItensColecionaveis\`):**
  - 6 PNGs exportados via Inkscape CLI (`128×128`) e distribuídos na fase (`item_cartucho_municao`, `item_kit_medico`, `item_escudo_energia`, `item_nucleo_suprema`, `item_essencia_dragao`, `item_chip_dados`).
- **Interface de Controles Mobile (`MobileInputBridge.cs` + `D:\Projetos\2D\MobileControlsUI\`):**
  - 9 PNGs exportados em `192 DPI` (`ui_joy_base`, `ui_joy_knob`, `ui_btn_shoot`, `ui_btn_sword`, `ui_btn_jump`, `ui_btn_dash`, `ui_btn_cover`, `ui_btn_ultimate`, `ui_btn_pause`) integrados ao `SciFiHUD_Canvas` via `InputSystem`, funcionando em conjunto com teclado e Xbox.

### v13 — 2026-12-01
- Implementação completa das 6 novas mecânicas táticas na Fase 1 (`Level_01_Lab.unity` via `Level01Builder.cs`):
  1. **Cobertura nas Caixas (`CoverCrate.cs` + `PlayerCoverSystem.cs`):** agachar atrás das caixas (`S` / `Seta Baixo` / `Ctrl` / Analógico ou D-Pad Baixo no Xbox) reduz a hitbox e absorve projéteis vindos do lado oposto.
  2. **Plataformas Móveis Verticais (`MovingPlatform2D.cs`):** elevador na Zona 1, travessia sincronizada sobre o fosso de plasma na Zona 2 e elevador de recuo superior na Zona 3 com transporte suave do Player (`Rigidbody2D.Kinematic`).
  3. **Recarga Exclusiva por Cartucho + Balão da Arma (`WeaponAmmoAndTankController.cs` + `AmmoCartridgePickup.cs`):** removida a recarga manual por botão; o tanque visual acoplado ao osso `rifle` esvazia suavemente (ciano → âmbar → vermelho) e pulsa ao coletar cartuchos no cenário ou dropados por inimigos.
  4. **Combate de Espada (`PlayerSwordCombat.cs`):** combo de 3 golpes (`E` / `L` / Botão Direito do Mouse / `A` no Xbox) com knockback, VFX de corte e deflexão de projéteis inimigos.
  5. **IA Inimiga Aprimorada (`SmartEnemyAI2D.cs` + `EnemyProjectile.cs`):** detecção de borda e fosso de hazard, telegrafia de `0.4s` (`!`) antes da rajada de 3 tiros, flanqueamento quando o Player está em cobertura e drop garantido de cartucho ao morrer.

### v12 — 2026-12-01
- Correção definitiva das colisões dos Tilemaps em `Level01Builder.cs`:
  - `CompositeCollider2D` adicionado antes da atribuição de `compositeOperation = Merge`, com `generationType = Synchronous`, `ProcessTilemapChanges()` nos três Tilemaps (`TM_Ground_Solid`, `TM_Platforms_1Way`, `TM_Hazards`) e `GenerateGeometry()` antes de salvar `Level_01_Lab.unity`.
  - Validação confirmada no build: `Ground paths=2` e `Plat paths=5` (antes estavam vazios `[]`).

### v11 — 2026-11-30
- Correção dos colisores dos Tiles em `Level01Builder.cs` / `Assets/Tiles/*.asset`: tiles sólidos/plataformas/hazards configurados como `Tile.ColliderType.Grid` (1×1 garantido) e rampas (`slope_up_45`, `slope_down_45`) como `Tile.ColliderType.Sprite`, com `RefreshAllTiles()` e `GenerateGeometry()` gerando a geometria do `CompositeCollider2D` ao salvar `Level_01_Lab.unity`.
- Caixas (`crate_tech`) convertidas em objetos físicos dinâmicos empurráveis (`PushableCrate_*` com `Rigidbody2D` dinâmico, `freezeRotation = true` e `BoxCollider2D`) para uso em puzzles e cobertura.

### v10 — 2026-11-30
- Implementação completa da **Fase 1 ("Setor 01 — Laboratório de Contenção")** em `Assets/Scenes/Level_01_Lab.unity` (grade `68×10` construída via `Level01Builder.cs`):
  - **5 Tilemaps em `Grid` (`1,1,0`):** `TM_BG_Wall`, `TM_BG_Props`, `TM_Ground_Solid` (`CompositeCollider2D`), `TM_Platforms_1Way` (`PlatformEffector2D` one-way, `surfaceArc = 170`) e `TM_Hazards` (`HazardDamage.cs`).
  - **Rampas 45° lisas:** Custom Physics Shape triangular configurado em `slope_up_45` e `slope_down_45`.
  - **4 Zonas jogáveis:** Câmara de Despertar (00–15), Corredor de Tiroteio com fosso de plasma e passarela (16–31), Setor Vertical com rampas e `CheckpointTerminal` desativando a barreira (32–47) e Arena do Chefe com `BossArenaController.cs` travando a câmera (`CameraFollow2D.cs`), ativando o HUD do Boss e enfrentando o `Boss_AndroideElite` (`1.2x`, `300 HP`).
  - **Métricas:** Câmera `orthographicSize = 5.0`, personagens em `240 PPU` (~2 unidades), `walk/run = 4.5 / 7.5 u/s`, `jumpForce = 12.8`.

### v9 — 2026-11-30
- Correção da detecção vertical de ataque em `AndroidEnemyAI.cs`: adicionada checagem `dy <= maxVerticalAttackRange` (`0.85`) tanto no disparo do ataque quanto na aplicação do dano, impedindo que inimigos no chão acertem o Player quando ele está em cima das plataformas.

### v8 — 2026-11-30
- Correção das colisões e refinamento visual do layout em `CyberPrototypeSceneBuilder.cs`:
  - Substituição dos colisores individuais por tile por **colisores contínuos únicos** no chão (`GroundLayer`) e nas paredes (`WallColliderLeft` / `WallColliderRight`), além de `PhysicsMaterial2D` com atrito zero (`NoFriction`) para eliminar travamentos nas emendas.
  - Remoção da colisão bloqueadora de `crate_tech` no meio da arena (props decorativos em `sortingOrder = 6`).
  - Alinhamento simétrico na grade do laboratório: teto (`ceiling_left/mid/right`), paredes laterais alinhadas sem sobreposição, janelas de laboratório em linha (`y = 2.5`), pilares simétricos e plataformas one-way contínuas (`y = 1.5` e ponte central `y = 2.7`).

### v7 — 2026-11-30
- Correção do bug em `DragonBonesArmaturePlayer.cs` onde `Awake()` rodava antes da atribuição de `resourceFolder`, `characterName` e `pixelsPerUnit` ao usar `AddComponent` (o que criava cópias gigantes do Player no spawn). Movido para `Start()` e padrão `pixelsPerUnit = 360f`.
- Desativado o spawn automático contínuo em `EnemySpawner.cs` (`autoSpawn = false`), mantendo apenas o Player e os 2 inimigos iniciais (esquerda e direita) na cena `MainPrototype.unity`.

### v6 — 2026-11-30
- Montagem do cenário completo com o Tileset Sci-Fi (`Assets/Resources/Tilesets/`):
  - Camada de fundo (`BackgroundLayer`): painéis `bg_wall_panel`, janelas `bg_lab_window` e pilares `pillar_mid`.
  - Terreno sólido (`GroundLayer`): `ground_top_*`, `ground_fill_a/b` e paredes laterais `wall_left`/`wall_right`.
  - Plataformas elevadas atravessáveis (`PlatformsLayer` com `PlatformEffector2D` one-way): `plat_left/mid/right` e `bridge_grate`.
  - Objetos de cenário (`PropsLayer`): `crate_tech` (cobertura), `terminal_holo` e `hazard_plasma`.
- Integração da HUD Sci-Fi de 4 camadas (`Assets/Resources/UI/HUD/` + `SciFiHUDController.cs`):
  - Canto superior esquerdo: `player_portrait`, barra de vida ciano (`player_hp_*` com damage trail branco) e barra de munição magenta (`player_ammo_*` ligada ao `CurrentAmmo` e `reload`).
  - Canto superior direito: `boss_portrait` e barra carmesim (`boss_hp_*` preenchimento da direita para esquerda com damage trail) acompanhando o inimigo alvo mais próximo.

### v5 — 2026-11-30
- Colisão de morte nos inimigos (`AndroidEnemyAI.cs`): ao morrer, o `BoxCollider2D` é desativado e o `Rigidbody2D` passa a `Kinematic`, permitindo atravessar o corpo caído sem bloqueio.
- Dano mútuo e morte do Player (`CyberPlayerController.cs` + `AndroidEnemyAI.cs`):
  - Player possui `maxHp = 100`, recebe dano dos ataques do inimigo (`attack_punch` / `attack_kick`), reproduz `hit` e `death` ao zerar o HP (com respawn automático após 2,5s).
  - Ataques do Player (`attack_shoot`, `attack_burst`, `attack_melee`) causam dano e `hit`/`death` nos inimigos.
- Múltiplos inimigos de direções diferentes (`EnemySpawner.cs` + `CyberPrototypeSceneBuilder.cs`): 2 inimigos iniciais (esquerda e direita) e spawn contínuo alternado pelos dois lados da arena (até 4 simultâneos).

### v4 — 2026-11-30
- Mapeamento do botão **A** do Xbox (`buttonSouth`) para o ataque corpo a corpo (`attack_melee` / coronhada) em `CyberPlayerController.cs` (corrida continua controlada pela pressão do analógico esquerdo e `LB` / `Shift`).
- Nova redução da escala dos personagens (`pixelsPerUnit = 360` em ambos os `DragonBonesArmaturePlayer`, ~1,35 unidades de altura) com `BoxCollider2D` ajustados para `(0.36, 1.35)` e câmera com `orthographicSize = 3.8`.
- Remoção completa do arquivo `PrototypeHUD.cs` do projeto e reconstrução da cena `MainPrototype.unity` sem erros.

### v3 — 2026-11-30
- Nova redução da malha dos personagens (`pixelsPerUnit = 260` em ambos os `DragonBonesArmaturePlayer`, ~1,85 unidades de altura) com `BoxCollider2D` ajustados para `(0.48, 1.85)` e `attackRange = 1.05`.
- Alinhamento exato do disparo: adicionado `GetBoneTransform("muzzle_flash")` em `DragonBonesArmaturePlayer.cs` para o projétil nascer diretamente na posição mundial do osso `muzzle_flash` do rifle.
- Remoção do objeto `PrototypeHUD` da cena `MainPrototype.unity`.

### v2 — 2026-11-30
- Redução da escala/malha de ambos os personagens ajustando `pixelsPerUnit` para `185` no `DragonBonesArmaturePlayer` (~2,6 unidades de altura na cena).
- Adição e ajuste de colisões:
  - `BoxCollider2D` ajustados para `(0.65, 2.5)` em `Player_PersonagemCibernetica` e `Enemy_AndroideBranco`.
  - Barreiras laterais (`WallLeft` e `WallRight` com `BoxCollider2D`) para impedir que os personagens saiam da arena.
  - Detecção de chão por `Physics2D.RaycastAll` e colisão de ataque corpo a corpo (`PerformMeleeHit` com `Physics2D.OverlapCircleAll`), além de ajuste de `muzzleLocalOffset` e `attackRange` para a nova escala.
- Cena `MainPrototype.unity` reconstruída e validada sem erros no `Editor.log`.

### v1 — 2026-11-30
- Criação do projeto `CyberPrototype2D` em `D:\Projetos\Unity\CyberPrototype2D` via `unity projects create` com `com.unity.pipeline` (`1.0.1`).
- Importação dos pacotes DragonBones (`_ske.json`, `_tex.json`, `_tex.png`) para `Assets/Resources/DragonBones/`:
  - **Player (`PersonagemCibernetica`):** 10 animações (`idle`, `walk`, `run`, `jump`, `attack_shoot`, `attack_burst`, `attack_melee`, `reload`, `hit`, `death`).
  - **Enemy (`AndroideBranco`):** 8 animações (`idle`, `walk`, `run`, `jump`, `attack_punch`, `attack_kick`, `hit`, `death`).
- Implementação do runtime DragonBones 5.5 sem dependências externas (`SimpleJson.cs`, `DragonBonesArmaturePlayer.cs`) com suporte a Z-order, `displayFrame` (`muzzle_flash`) e blending contínuo entre `walk` e `run` via `PlayBlended`.
- Implementação do controle de Xbox + Teclado (`CyberPlayerController.cs`), projétil de plasma (`PlasmaProjectile.cs`), IA do inimigo (`AndroidEnemyAI.cs`) e HUD (`PrototypeHUD.cs`).
- Construção da cena `Assets/Scenes/MainPrototype.unity` via `CyberPrototypeSceneBuilder.BuildScene()`:
  - Fundo roxo (`PurpleBackground`).
  - Chão branco com `BoxCollider2D` (`WhiteGround`).
  - Player e Inimigo posicionados e validados em Play Mode sem erros de compilação ou execução.

---

## Controles (Xbox & Teclado)

| Ação | Controle Xbox | Teclado |
|---|---|---|
| Andar / Correr (blending por pressão) | Analógico Esquerdo (ou D-Pad) | `A` / `D` ou Setas |
| Correr (forçar corrida) | `A` | `Shift` |
| Disparar projétil (`attack_shoot`) | `B` | `J` |
| Recarregar (`reload`) | `X` | `R` |
| Pular (`jump`) | `Y` | `Espaço` / `W` |
| Rajada 3 tiros (`attack_burst`) | `RB` | `K` |
| Coronhada (`attack_melee`) | `LB` | `L` |

---

## Estrutura Principal

- `D:\Projetos\Unity\CyberPrototype2D\Assets\Resources\DragonBones\` — Arquivos `_ske.json`, `_tex.json` e `_tex.png` de ambos os personagens.
- `D:\Projetos\Unity\CyberPrototype2D\Assets\Scripts\DragonBones\` — `SimpleJson.cs` e `DragonBonesArmaturePlayer.cs`.
- `D:\Projetos\Unity\CyberPrototype2D\Assets\Scripts\Gameplay\` — `CyberPlayerController.cs`, `AndroidEnemyAI.cs`, `PlasmaProjectile.cs`, `PrototypeHUD.cs`.
- `D:\Projetos\Unity\CyberPrototype2D\Assets\Scripts\Editor\CyberPrototypeSceneBuilder.cs` — Construtor automático da cena.
- `D:\Projetos\Unity\CyberPrototype2D\Assets\Scenes\MainPrototype.unity` — Cena principal pronta para Play Mode.
