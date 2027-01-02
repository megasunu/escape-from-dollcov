# 모드 만드는 법

돌코프 탈출은 처음부터 모드로 자료와 외형을 바꿀 수 있게 짜여 있습니다.
코드를 몰라도 글 파일(제이슨 형식)만으로 물건·지도·임무·상인·적 수치·외형 색을 바꾸거나 새로 더할 수 있습니다.

## 1. 모드 폴더 위치
다음 두 곳의 `Mods` 폴더를 모두 읽습니다. 없으면 직접 만들면 됩니다.

| 위치 | 설명 |
|---|---|
| 게임 실행 파일 옆 `Mods` | 내려받은 게임 폴더. 편집기에서 실행할 때는 `GAME/Mods` |
| 저장 파일 폴더 안 `Mods` | 편집기 메뉴 **돌코프 → 저장 파일 폴더 열기** 로 열리는 곳 |

`Mods` 안의 폴더 하나가 모드 하나입니다.

```
Mods/
  golden-pistol/
    mod.json        모드 소개 (없어도 됨)
    items.json      자료 바꾸기 목록 (이름은 자유, 파일 이름 순서로 적용)
    traders.json
    looks.json
    art/            그림·소리 바꾸기 (준비 중)
```

예시 모드가 `ETC/Docs/Tech/modding-example/golden-pistol` 에 있습니다 (새 권총에 총검 자리를 따로 켜고, 총검이 되는 새 근접 무기를 만드는 예도 들어 있습니다). 이 폴더를 통째로 `Mods` 안에 복사하면 바로 적용됩니다.
적용되면 제목 화면 왼쪽 아래에 **모드 N개 적용** 이 뜹니다. 문제가 있는 줄은 무시되고, 오류 기록 창에 이유가 나옵니다.

## 2. mod.json
```json
{
  "id": "golden-pistol",
  "name": "황금 권총 예시",
  "author": "만든 사람",
  "version": "1.0",
  "description": "설명",
  "order": 0
}
```
`order` 가 작은 모드부터 적용됩니다. 같으면 폴더 이름 순서입니다. 나중에 적용된 모드가 앞의 것을 덮어씁니다.

## 3. 자료 바꾸기 파일
`mod.json` 을 뺀 모든 `.json` 파일은 아래 형식입니다.

```json
{
  "patches": [
    { "op": "set",    "table": "items", "id": "wpn_ar_t2", "field": "Weapon.Damage", "value": "40" },
    { "op": "copy",   "table": "items", "from": "wpn_hg_t3", "id": "wpn_hg_gold" },
    { "op": "remove", "table": "quests", "id": "q_final" }
  ]
}
```

- **`value` 는 숫자라도 반드시 따옴표로 감쌉니다.** (`"40"`, `"true"`)
- `op` 를 비우면 `set` 으로 봅니다.

| op | 하는 일 |
|---|---|
| `set` | `table` 의 `id` 항목에서 `field` 값을 `value` 로 바꿉니다 |
| `copy` | `from` 항목을 통째로 복사해 `id` 라는 새 항목을 만듭니다. 새 물건·지도·임무는 이렇게 만든 뒤 `set` 으로 고칩니다 |
| `remove` | `id` 항목을 지웁니다 |

물건이나 지역을 지우면, 모드를 모두 적용한 뒤 그것을 가리키던 자료도 함께 정리합니다: 상인의 판매 목록과 제작법은 사라지고, 시설·동료·방이 달라던 것은 빠지며, 마칠 수 없게 된 임무는 지워집니다. 무엇을 정리했는지는 기록에 남습니다.
모드를 꺼서 없어진 물건과 임무 기록은 저장 파일에 그대로 맡아 두었다가, 모드를 다시 켜면 물건은 창고로 돌아옵니다.

### field 쓰는 법
| 쓰는 법 | 뜻 |
|---|---|
| `Name` | 바로 아래 칸 |
| `Weapon.Damage` | 안쪽 묶음의 칸. 묶음이 비어 있으면 새로 만듭니다 (예: 총이 아니던 물건에 `Weapon` 을 붙이기) |
| `Offers[3].Price` | 목록의 3번째 줄 (0부터 셉니다) |
| `Offers[+].ItemId` | 목록 끝에 새 줄을 만들고 그 칸을 바꿈 |
| `Offers[last].Price` | 목록의 마지막 줄 (방금 만든 줄을 이어서 고칠 때) |
| `CategoryRates[Medical]` | 이름으로 찾는 표 |

### value 쓰는 법
| 칸 형식 | 예 |
|---|---|
| 정수 | `"1500"`, 색은 `"#FFD34D"` 또는 `"0xFFD34D"` |
| 소수 | `"0.85"` (점으로) |
| 참/거짓 | `"true"`, `"false"` |
| 종류 이름 | `"Medical"`, `"Weapon"` (대소문자 상관없음) |
| 등급 | `"1"`, `"2"`, `"3"` (`"T2"`, `"2등급"` 도 됨) |
| 무기 성격 | `"주무기"`, `"보조무기"` (`"Primary"`, `"Secondary"` 도 됨) |
| 비워 둘 수 있는 칸 | `Weapon.Role`, `Weapon.BayonetMount` 는 `"기본"`(또는 `"null"`, 빈 글자)으로 기본값에 되돌림 |
| 이름표 목록 | `"Valuable, Key"` (쉼표로 나누면 목록을 통째로 바꿈) |
| 물건과 개수 | `"med_kit:2"` (임무 보상, 제작 재료 등) |

## 4. 바꿀 수 있는 표
| table | id 예시 | 새로 더하기 | 원래 자료 위치 |
|---|---|---|---|
| `items` | `wpn_ar_t2`, `ammo_9`, `med_kit` | 가능 | `GAME/Assets/Data/Items/BaseItems.cs` |
| `maps` | `factory`, `resort`, `woods` | 가능 (모양은 기존 배치 방식 중 고름) | `Data/Maps/BaseMaps.cs` |
| `quests` | `q_first_steps` | 가능 | `Data/Quests/BaseQuests.cs` |
| `traders` | `mira`, `kasha` | 가능 | `Data/Traders/BaseTraders.cs` |
| `recipes` | `r_ammo9` | 가능 | `Data/Hideout/BaseHideout.cs` |
| `stations` | `workbench`, `storage`, `infirmary`, `training`, `generator`, `kitchen`, `garden`, `exchange`, `tailor`, `lab`, `study` | 불가 (효과가 코드) | `Data/Hideout/BaseHideout.cs` |
| `companions` | `mushoe`, `haedam`, `pureum`, `galpi` … (11명) | 가능 (시설 하나에 한 명, 모습은 `HairColor`, `IrisColor`, `SkinColor`, `HairStyle`, `Outfit`(옷 색 번호), `Wear`(의상, 아래 참고), `Accessory`(예전 장식 번호, `Wear` 가 비었을 때만)) | `Data/Hideout/BaseCompanions.cs` |
| `rooms` | `g_hall`, `s_bed1`, `t_gallery`, `r_garden` … (22곳) | 가능 | `Data/Hideout/BaseDwelling.cs` |
| `containers` | `junk`, `weapons`, `medical`, `safe`, `enemybody` | 불가 | `Data/Loot/BaseContainers.cs` |
| `enemies` | `soldier`, `rusher`, `sniper`, `elite`, `boss`, `bomber` | 불가 (행동이 코드) | `Data/Enemies/BaseEnemies.cs` |
| `hair`, `eyes`, `outfits`, `skin`, `lips`, `sclera`, `nails` | `pink`, `blue`, `navy`, `fair`, `rose`, `white`, `red` | 가능 | `Data/Appearance/BaseLooks.cs` |
| `body_shapes` | `front_straight`, `eyes_round`, `twin` | 가능 (생김새는 복사한 모양을 따름) | `Data/Appearance/BaseBody.cs` |
| `nail_patterns`, `nail_finishes`, `nail_charms` | `french`, `glitter`, `gem` | 가능 | `Data/Appearance/BaseBody.cs` |
| `outfit_pieces` | `top_sailor`, `head_ribbon`, `feet_loafers` | 가능 (생김새는 복사한 조각의 `Style` 을 따름) | `Data/Appearance/BaseOutfits.cs` |

적의 몸 모습은 `enemies` 표의 `Body` 칸으로 고칩니다. 예) `"Field": "Body.Pools[hair_back]", "Value": "buns:2, twin:1"`, `"Field": "Body.ColorPools[hair]", "Value": "#F2E09E"`.

칸 이름은 원래 자료 파일에 적힌 이름 그대로입니다. 예를 들어 물건은 `Name`, `Description`, `BasePrice`, `Width`, `Height`, `MaxStack`, `LootWeight`, `Color`, `Weight`, `Tier`, `Category`, 그리고 묶음 `Weapon`, `Melee`, `Ammo`, `Armor`, `Medical`, `Throwable`, `Attachment`, `Backpack` 의 칸들이 있습니다.

물건의 등급은 `Tier` 칸입니다. 1등급이 가장 낮고 3등급이 가장 좋으며, 정하지 않은 새 물건은 1등급입니다. 등급에 따라 화면의 색, 상인 재고(1등급 무제한, 2등급 5개, 3등급 3개), 상자를 뒤지는 시간, 3등급 물건의 전리품 가중치 배수가 달라집니다.
예전 모드 파일의 희귀도 칸과 값도 그대로 읽습니다. 칸 이름은 `Tier` 로 보고, 값은 일반 → 1등급, 고급 → 2등급, 희귀·전설 → 3등급으로 바꿉니다.

총의 분류는 `Weapon.Class` 칸입니다. 값은 아래 여덟 가지 중 하나이고, 대소문자는 상관없습니다. 복사한 총은 원래 총의 분류를 그대로 물려받으며, 분류를 정하지 않은 새 총은 `HG`(권총)가 됩니다.

| 값 | 분류 | 기본 자료 |
|---|---|---|
| `HG` | 권총 | `wpn_hg_t1`, `wpn_hg_t2`, `wpn_hg_t3` |
| `SMG` | 기관단총 | `wpn_smg_t1`, `wpn_smg_t2`, `wpn_smg_t3` |
| `MG` | 기관총 | `wpn_mg_t1`, `wpn_mg_t2`, `wpn_mg_t3` |
| `AR` | 돌격소총 | `wpn_ar_t1`, `wpn_ar_t2`, `wpn_ar_t3` |
| `RF` | 소총 | `wpn_rf_t1`, `wpn_rf_t2`, `wpn_rf_t3` |
| `SR` | 저격소총 | `wpn_sr_t1`, `wpn_sr_t2`, `wpn_sr_t3` |
| `DMR` | 지정사수소총 | `wpn_dmr_t1`, `wpn_dmr_t2`, `wpn_dmr_t3` |
| `SG` | 산탄총 | `wpn_sg_t1`, `wpn_sg_t2`, `wpn_sg_t3` |

예) `{ "op": "set", "table": "items", "id": "wpn_hg_gold", "field": "Weapon.Class", "value": "HG" }`

### 무기 칸 셋과 주무기·보조무기
장비의 무기 칸은 셋입니다: 1·2번 주무기 칸, 3번 근접 무기 칸.

| 칸 | 들어가는 것 |
|---|---|
| 1·2번 (주무기 칸) | 총이든 근접 무기든 모든 무기 (주무기·보조무기 모두) |
| 3번 (근접 무기 칸) | 근접 무기만 (주무기·보조무기 모두) |

모든 무기에는 주무기인지 보조무기인지 표시가 있습니다. 칸을 가르는 데는 쓰지 않고, 근접 공격 키(보조무기 근접 무기만 3번 칸에서 바로 휘두름)와 총검 자리 기본값(주무기 총에만 있음)에 씁니다.
- **총**: `Weapon.Role` 칸. 분류가 아니라 **총마다** 정합니다. 비워 두면 분류로 정한 기본값을 씁니다 (권총·기관단총은 보조무기, 나머지는 주무기). 기본 총 24종은 모두 직접 정해 두었습니다: 권총 셋, `wpn_smg_t1`·`wpn_smg_t2`, `wpn_sg_t1` 이 보조무기이고 나머지는 주무기입니다.
- **근접 무기**: `Melee.Role` 칸.

복사한 총은 원래 총의 성격을 물려받습니다. 예) 짧게 자른 돌격소총을 보조무기로:
`{ "op": "set", "table": "items", "id": "wpn_ar_short", "field": "Weapon.Role", "value": "보조무기" }`

### 근접 무기
근접 무기는 `Category` 가 `Melee` 이고 수치는 `Melee` 묶음에 있습니다 (총의 `Weapon` 묶음은 비워 둡니다).

| 칸 | 뜻 |
|---|---|
| `Melee.Role` | `주무기` / `보조무기`. 보조무기 근접 무기를 3번 칸에 끼우면 손에 들지 않아도 근접 공격 키로 바로 휘두릅니다. 주무기 근접 무기는 손에 들어야 휘두릅니다 |
| `Melee.Kind` | `Blade`(칼), `Blunt`(둔기), `Greatsword`(대검), `Fist`(주먹). 휘두르는 모양과 겉모습이 달라집니다 (한글 이름도 됨) |
| `Melee.Damage` | 한 번 맞혔을 때 피해 |
| `Melee.AttackInterval` | 공격 간격(초) |
| `Melee.Range` | 닿는 거리(미터, 몸 중심에서) |
| `Melee.Penetration` | 방어구 관통력 0~1 |
| `Melee.BleedChance`, `Melee.FractureChance` | 맞혔을 때 더해지는 출혈 확률, 팔다리 골절 확률 (0~1) |
| `Melee.StaminaCost`, `Melee.NoiseRadius` | 휘두를 때 쓰는 달리기 체력, 소리가 들리는 거리 |
| `Melee.Bayonet` | `true` 면 총검으로 총에 끼울 수 있음 |
| `Melee.Length` | 손에 든 모습의 길이(미터, 0이면 성격으로 정함) |

기본 자료: `mel_kitchen`(식칼), `mel_dagger`(단검), `mel_knuckle`(너클), `mel_combat`(군용대검), `mel_bat`(야구방망이), `mel_katana`(일본도), `mel_zweihander`(투핸디드소드), `mel_rose`(장미칼).

예) `{ "op": "copy", "table": "items", "from": "mel_combat", "id": "mel_machete" }`, `{ "op": "set", "table": "items", "id": "mel_machete", "field": "Melee.Damage", "value": "42" }`

### 부착물
부착물에는 등급이 없습니다 (`Tier` 를 바꿔도 화면에 등급이 나오지 않습니다). 자리(`Attachment.Slot`)는 `Optic`(조준경), `Stock`(개머리판), `Magazine`(탄창), `Grip`(손잡이), `Barrel`(총열), `Muzzle`(총구), `Handguard`(총열 덮개), `Rail1`(부착물 1~4) 입니다.

| 칸 | 뜻 |
|---|---|
| `Ammo.Kind` | 탄 종류 (`Standard` `Scrap` `ArmorPiercing` `Piercing` `Tracer` `Incendiary` `Cooling` `Buckshot` `Slug` `Grenade`). 이름 표시와 재장전 순서에 씀 |
| `Ammo.PenetrationAdd` | 총의 관통력에 더하는 값 (-1~1) |
| `Ammo.AccuracyFlat` | 명중률에 더하는 점수 |
| `Ammo.HeatMul` | 과열 빠르기 배율 |
| `Ammo.Tracer` | `true` 면 빛나는 궤적을 남기고, 쏘면 70m 안의 적이 쏜 자리를 안다 |
| `Attachment.Kind` | 종류 (`Suppressor` `Compensator` `RedDot` `Scope` `Magazine` `Stock` `PistolGrip` `ShortBarrel` `LongBarrel` `Handguard` `Foregrip` `Bipod` `Laser` `Flashlight` `GrenadeLauncher` `UnderShotgun` `FlashHider` `Choke` `Duckbill` `Holo` `IronSight`). 충돌 규칙과 같은 종류 겹치기 금지에 씀 |
| `Attachment.Mounts` | 부착물 1~4에 붙는 위치. `Under`(아래) `Left`(왼쪽) `Right`(오른쪽) `Top`(위), 여럿은 쉼표로 (`"Left, Right"`), `Any` 는 모두. 이 칸을 채우면 자리는 부착물 1~4가 됨 |
| `Attachment.Classes` | 붙일 수 있는 총기 분류, 쉼표로 (`"AR, DMR"`). 비우면 모든 총 |
| `Attachment.AccuracyFlat` | 명중률에 더하는 점수 (기본은 총열과 조준경만 씀) |
| `Attachment.AccuracyBonus` | 명중보정(%): 명중률을 이만큼 늘리고 줄임 |
| `Attachment.HeatMul` | 과열 빠르기 배율 (기본은 총열만 씀) |
| `Attachment.SpreadMul` `NoiseMul` `DamageMul` `RangeMul` `MagazineMul` `ReloadMul` | 퍼짐·소리·위력·사거리·탄창·재장전 시간 배율 |
| `Attachment.RecoilMul` `AimTimeMul` `HipSpreadMul` `VisibilityMul` | 반동·정조준 시간·허리 사격 퍼짐·적 눈에 띄는 정도 배율 |
| `Attachment.Zoom` | 조준경 배율 (1~32). 정조준하면 1인칭에서 이만큼 확대됨. `Scope` 종류인데 비워 두면 4배 |
| `Attachment.FlashMul` | 총구 불꽃 크기 배율. 작을수록 소리를 들은 적이 쏜 자리를 잘못 짐작함 |
| `Attachment.PelletSpreadH` `PelletSpreadV` | 산탄의 좌우·위아래 퍼짐 배율 (한 발짜리 탄에는 듣지 않음) |
| `Attachment.RailSlots` | 총열 덮개가 여는 부착물 1~4 자리 수 (1~4) |
| `Attachment.BlocksTop` | `true` 면 위(부착물 4) 자리를 가림 (긴 조준경) |
| `Attachment.BipodSpreadMul` `BipodRecoilMul` | 양각대를 펼쳤을 때 퍼짐·반동 배율 |
| `Attachment.Light` `Attachment.Laser` | 전술 손전등·레이저 |
| `Attachment.Under.*` | 하부 무기의 성능 (총의 `Weapon.*` 와 같은 칸). `Attachment.Launcher` 가 `true` 면 유탄 (`BlastRadius` 폭발 반경, `ArmDistance` 터지지 않는 가까운 거리) |
| `Weapon.Accuracy` | 총의 명중률 (15점마다 퍼짐 절반). 0이면 `Weapon.Spread`(퍼짐, 도)를 명중률로 바꿔 씀 |
| `Weapon.HeatPerShot` | 한 발에 오르는 열 (0이면 총기 분류 기본값) |
| `Weapon.BaseRails` | 총열 덮개 없이 열린 부착물 1~4 자리 수 (비우면 1: 아래만) |

`Weight`(무게)도 중요합니다. 총 무게(총 + 부착물)가 정조준 시간·정조준 중 걸음·움직이며 쏠 때 퍼짐을 바꿉니다.
함께 달 수 없는 종류(짧은 총열↔하부 무기·총검·양각대)는 규칙 파일에 적혀 있어 모드로는 바꾸지 않습니다.

예) 옆에만 붙는 레이저: `{ "op": "copy", "table": "items", "from": "att_laser", "id": "att_side_laser" }`, `{ "op": "set", "table": "items", "id": "att_side_laser", "field": "Attachment.Mounts", "value": "Left, Right" }`

### 총검
`Melee.Bayonet` 이 `true` 인 근접 무기(기본은 식칼·군용대검·장미칼) 물건 자체를 총에 끌어다 놓으면 부착물 1(아래) 자리에 총검으로 끼워집니다. 총검을 단 총을 들고 근접 공격 키를 누르면 그 근접 무기의 피해로 찌르고, 사거리만 0.55미터 더 깁니다. 총의 사격 성능은 바뀌지 않습니다.
- 총검 자리가 있는지는 `Weapon.BayonetMount` 칸으로 **총마다** 정합니다. 비워 두면 주무기 총에는 있고 보조무기 총에는 없습니다. 예외 총은 `"true"`/`"false"` 로 따로 켜고 끕니다.

예) 총검 자리가 있는 의장용 권총: `{ "op": "set", "table": "items", "id": "wpn_hg_gold", "field": "Weapon.BayonetMount", "value": "true" }`

적이 차고 나오는 근접 무기는 `enemies` 표의 `MeleeChance`(차고 나올 확률 0~100), `MeleeWeapons`(물건과 가중치 목록, 총의 `Weapons` 와 같은 꼴), `BayonetChance`(총검 자리가 있는 총에 총검으로 끼워 나올 확률)로 고칩니다.
예) `{ "op": "set", "table": "enemies", "id": "soldier", "field": "MeleeWeapons[+].ItemId", "value": "mel_machete" }`, `{ "op": "set", "table": "enemies", "id": "soldier", "field": "MeleeWeapons[last].Weight", "value": "10" }`

### 방어구 (머리·몸통·신발)
방어구를 입으면 의상 위에 덧입은 모습이 보입니다. 모양은 성능으로 고르고(몸통은 방호 등급, 머리는 피해 배율, 신발은 등급) 색은 `Color` 를 따릅니다. 배낭은 칸 수로 모양과 크기가 정해집니다. 끼워지는 자리는 `Armor.Slot` 칸이고, 자리마다 쓰는 칸이 다릅니다. 그 자리가 쓰지 않는 칸은 기본값(효과 없음)으로 두세요.

| `Armor.Slot` | 장비 칸 | 쓰는 칸 | 기본 자료 |
|---|---|---|---|
| `Head` | 머리 | `Armor.HeadDamageMul` (머리에 맞은 피해에 곱함, 0.55 = 45% 줄임) | `arm_head_t1`, `arm_head_t2`, `arm_head_t3` |
| `Body` | 몸통 | `Armor.ArmorClass` (방호 등급), `Armor.MaxDurability` (내구도) | `arm_body_t1`, `arm_body_t2`, `arm_body_t3` |
| `Feet` | 신발 | `Armor.MoveSpeedMul` (이동 속도 배율), `Armor.StepNoiseMul` (발소리 크기와 적이 듣는 거리 배율) | `arm_feet_t1`, `arm_feet_t2`, `arm_feet_t3` |

`Category` 는 화면 그림과 상자 종류에 쓰입니다 (머리 `Helmet`, 몸통 `Armor`, 신발 `Boots`). 예전 방어구 이름표(`arm_light`, `arm_tactical`, `arm_heavy`, `hel_light`, `hel_heavy`)는 없어졌으니 새 이름표를 쓰세요. 예전 `ProtectsHead` 칸 대신 `Armor.Slot` 을 `Head` 로 정합니다.

예) `{ "op": "copy", "table": "items", "from": "arm_feet_t2", "id": "arm_feet_silent" }`, `{ "op": "set", "table": "items", "id": "arm_feet_silent", "field": "Armor.StepNoiseMul", "value": "0.5" }`

### 의상 (자리 10개)
의상은 겉모습만 있고 방어·성능 수치가 없습니다. 자리는 `Slot` 칸이며 `Head`(머리), `Ear`(귀), `Neck`(목), `Top`(상의), `Bottom`(하의), `Underwear`(속옷), `Arms`(팔), `Hands`(손), `Legs`(다리), `Feet`(발) 중 하나입니다. 생김새는 `Style` 이름표로 정해지고 지금은 기본 조각의 생김새만 있으므로, 있는 조각을 복사해 `Name`·`Rgb`(색, `-1` 이면 인형의 옷 색을 따름)를 바꾸는 방식으로 더합니다.
동료의 의상은 `companions` 표의 `Wear` 칸에 `"top=top_sailor;bottom=bottom_pleated;head=head_cat"` 처럼 적습니다 (자리 이름표=조각 이름표, 비운 자리는 아무것도 입지 않음).

예) `{ "op": "copy", "table": "outfit_pieces", "from": "top_sailor", "id": "top_red" }`, `{ "op": "set", "table": "outfit_pieces", "id": "top_red", "field": "Rgb", "value": "#C03040" }`

## 5. 주의할 점
- 상인 판매 가격은 기본 자료를 등록할 때 계산됩니다. 모드로 물건 값을 바꿔도 이미 있는 판매 가격은 그대로이니, 필요하면 `Offers[n].Price` 도 함께 바꾸세요.
- 외형 색과 물건은 저장 파일에 이름표나 순서로 기록됩니다. 모드를 빼면 그 물건은 보이지 않다가 모드를 다시 넣으면 창고로 돌아오고, 색은 다른 색으로 바뀔 수 있습니다. 색은 지우지 말고 뒤에 더하는 것을 권합니다.
- 모드는 게임을 시작할 때 한 번 읽습니다. 바꾼 뒤에는 게임을 다시 시작하세요.

## 6. 앞으로 더할 것
- **그림·소리 바꾸기**: 모드 폴더의 `art/` 안에 같은 이름의 파일을 넣으면 기본 자료 대신 쓰게 할 예정입니다 (`ModLoader.FindArt`). 지금은 캐릭터가 기본 도형으로 그려지므로, 실제 그림·모형 자료가 들어온 뒤부터 쓰입니다.
- 스팀 창작마당 연결: 구독한 모드를 같은 방식으로 읽게 할 예정입니다.
- 모드 켜고 끄기 화면.

## 개발자용: 구조
```
기본 자료 (GAME/Assets/Data, 어셈블리 Dollcov.Data)
      │  BaseContent.Register()
      ▼
등록부 (Systems/Rules: ItemDatabase, MapDatabase, …)  ◀── DataPatcher.Apply(ModPatch)
      ▲                                                    ▲
      └──── ModLoader.LoadAll() (Systems/Modding) ─────────┘  Mods 폴더의 json 을 읽어 한 줄씩 적용
```
- 등록부는 비어 있는 상태로 시작하고, 게임 시작 때 `ModLoader.LoadAll()` 이 기본 자료 → 모드 순서로 채웁니다.
- `DataPatcher` 는 엔진이 필요 없어 규칙 자동 검사(`ETC/Tools/CoreTests`)에서 시험합니다.
- 새 자료 종류를 만들면: 등록부에 `Register`·`Clear` 를 두고, `ContentRegistry.ClearAll` 과 `DataPatcher` 의 표 목록에 이름을 더합니다.
