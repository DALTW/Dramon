# Dramon 번역 용어집 · 고유명사 대조표

번역 표: `Assets/Dramon/Localization/Dramon_Strings.csv` (키 445개). 고치고 싶은 영어가 있으면 표의 **키**로 CSV에서 찾아 `en` 칸을 바꿔요.

이 문서는 2026-12-01 기준 CSV에서 만든 목록이에요. CSV를 고친 뒤에는 이 문서가 아니라 CSV가 기준이에요.


## 핵심 용어

| 한국어 | English | 쓰이는 곳 · 메모 |
| --- | --- | --- |
| 레몬 | Lemon |  |
| 레몬 표시 (단계) | Lemon Marking | `hud.phase.lemonMarking` |
| 굴 · 둥지 | Nest | `marking.result.title` "You found every nest!" |
| 빈칸 | Empty cell | `marking.penalty.*` |
| 검 사냥 (단계) | Sword Hunt | `hud.phase.swordHunt` |
| 결투 | Duel | `hud.phase.duel`, 스테이지 안내 "Duels" |
| 기습 (결투) | Ambush | `encounter.ambushMessage`, `loot.ambush.*` |
| 드래곤 | Dragon |  |
| 검사 (플레이어) | Hero | `duel.player.title` |
| 숲의 주인 (보스) | Forest Lord | `boss.nameFormat` "Forest Lord – {0}" |
| 분노 | Enraged | `boss.enrage`, `battle.float.enrage` |
| 필살 숨결 | Deadly Breath | `boss.finisher.name` |
| 에너지 | Energy |  |
| 코스트 | Cost |  |
| 피해 | damage | 카드 설명 "Deal 6 damage." |
| 방어 | Block | "Gain 5 Block." |
| 산미 | Sour | "Apply 2 Sour." |
| 소멸 | Exhaust | 카드 설명 끝 "Exhaust." |
| 반사 | Reflect |  |
| 무효 | Negate / Negated | 카드 설명 Negate, 떠오르는 글자 Negated |
| 카드 N장 뽑기 | Draw N | "Draw 1." |
| 뽑을 더미 · 버린 더미 | draw pile · discard pile | `log.turn.*` |
| 손패 | Hand |  |
| 덱 | Deck |  |
| 강화 (카드) | Upgrade · 이름 뒤 "+N" | 상점 탭 Upgrade Cards |
| 능력 강화 (상점 탭) | Abilities | `shop.tab.ability` |
| 단계 (강화 단계) | Lv | `shop.ability.level` "Lv 0 / 5" |
| 재료 | Materials · Mats | HUD "Mats 3" |
| 비늘 (흔함 재료) | Scales | `shop.ability.material.Common` |
| 재료 등급 흔함 · 고급(보통) · 희귀 | Common · Uncommon · Rare | 판매 탭 희귀도 칸만 Com. · Unc. · Rare (칸이 좁아서) |
| 강화 재료 (판매 탭 표시) | Upgrade mat. |  |
| 골드 · 돈 | Gold · G |  |
| 클리어 증표 | Clear Token (Tokens) | HUD는 숫자만 (칸이 좁아서) |
| 보상 · 보상금 | Reward |  |
| 전리품 | Loot |  |
| 상점 | Shop |  |
| 스테이지 · 스테이지 클리어 | Stage · Stage Clear |  |
| 일반 모드 · 무한 모드 | Normal Mode · Endless Mode |  |
| 행운 | Luck |  |
| 게임 오버 | Game Over |  |
| 일시정지 | Paused | ESC 메뉴 제목 |

## 카드 (16)

| 한국어 | English | 키 |
| --- | --- | --- |
| 동전 | Coin | `card.Coin.name` |
| 반격 자세 | Counter Stance | `card.CounterStance.name` |
| 구르기 | Dodge Roll | `card.DodgeRoll.name` |
| 연속 베기 | Double Slash | `card.DoubleSlash.name` |
| 드래곤 슬레이어 | Dragon Slayer | `card.DragonSlayer.name` |
| 회복 약초 | Healing Herb | `card.HealingHerb.name` |
| 강철 방패 | Iron Shield | `card.IronShield.name` |
| 레몬 폭탄 | Lemon Bomb | `card.LemonBomb.name` |
| 레몬 폭발 | Lemon Burst | `card.LemonBurst.name` |
| 레몬즙 뿌리기 | Lemon Splash | `card.LemonJuice.name` |
| 질풍 구르기 | Gale Roll | `card.QuickRoll.name` |
| 방패 막기 | Shield Block | `card.ShieldBlock.name` |
| 연막 구르기 | Smoke Roll | `card.SmokeRoll.name` |
| 검 베기 | Sword Slash | `card.SwordSlash.name` |
| 레몬 던지기 | Lemon Toss | `card.ThrownLemon.name` |
| 상큼한 기운 | Zest Aura | `card.ZestAura.name` |

## 드래곤 (10)

| 한국어 | English | 키 |
| --- | --- | --- |
| 수정 드래곤 | Crystal Dragon | `dragon.Crystal.name` |
| 화염 드래곤 | Ember Dragon | `dragon.Ember.name` |
| 숲 드래곤 | Forest Dragon | `dragon.Forest.name` |
| 서리 드래곤 | Frost Dragon | `dragon.Frost.name` |
| 황금 드래곤 | Gold Dragon | `dragon.Gold.name` |
| 그림자 드래곤 | Shadow Dragon | `dragon.Shadow.name` |
| 바위 드래곤 | Stone Dragon | `dragon.Stone.name` |
| 폭풍 드래곤 | Storm Dragon | `dragon.Storm.name` |
| 해류 드래곤 | Tide Dragon | `dragon.Tide.name` |
| 독늪 드래곤 | Toxic Dragon | `dragon.Toxic.name` |

## 드래곤 행동 (30)

| 드래곤 | 한국어 | English | 키 |
| --- | --- | --- | --- |
| Crystal Dragon | 할퀴기 | Claw | `action.Crystal_1.name` |
| Crystal Dragon | 수정 숨결 | Crystal Breath | `action.Crystal_2.name` |
| Crystal Dragon | 강화 | Power Up | `action.Crystal_3.name` |
| Ember Dragon | 할퀴기 | Claw | `action.Ember_1.name` |
| Ember Dragon | 할퀴기 | Claw | `action.Ember_2.name` |
| Ember Dragon | 화염 숨결 | Fire Breath | `action.Ember_3.name` |
| Forest Dragon | 할퀴기 | Claw | `action.Forest_1.name` |
| Forest Dragon | 회복 | Heal | `action.Forest_2.name` |
| Forest Dragon | 포자 숨결 | Spore Breath | `action.Forest_3.name` |
| Frost Dragon | 할퀴기 | Claw | `action.Frost_1.name` |
| Frost Dragon | 서리 숨결 | Frost Breath | `action.Frost_2.name` |
| Frost Dragon | 할퀴기 | Claw | `action.Frost_3.name` |
| Gold Dragon | 방어 | Block | `action.Gold_1.name` |
| Gold Dragon | 할퀴기 | Claw | `action.Gold_2.name` |
| Gold Dragon | 황금 숨결 | Golden Breath | `action.Gold_3.name` |
| Shadow Dragon | 할퀴기 | Claw | `action.Shadow_1.name` |
| Shadow Dragon | 그림자 숨결 | Shadow Breath | `action.Shadow_2.name` |
| Shadow Dragon | 방어 | Block | `action.Shadow_3.name` |
| Stone Dragon | 방어 | Block | `action.Stone_1.name` |
| Stone Dragon | 할퀴기 | Claw | `action.Stone_2.name` |
| Stone Dragon | 바위 숨결 | Rock Breath | `action.Stone_3.name` |
| Storm Dragon | 연타 | Flurry | `action.Storm_1.name` |
| Storm Dragon | 번개 숨결 | Lightning Breath | `action.Storm_2.name` |
| Storm Dragon | 할퀴기 | Claw | `action.Storm_3.name` |
| Tide Dragon | 할퀴기 | Claw | `action.Tide_1.name` |
| Tide Dragon | 물결 숨결 | Wave Breath | `action.Tide_2.name` |
| Tide Dragon | 방어 | Block | `action.Tide_3.name` |
| Toxic Dragon | 꼬리치기 | Tail Whip | `action.Toxic_1.name` |
| Toxic Dragon | 독 숨결 | Poison Breath | `action.Toxic_2.name` |
| Toxic Dragon | 할퀴기 | Claw | `action.Toxic_3.name` |

## 재료 (30)

| 한국어 | English | 키 |
| --- | --- | --- |
| 수정 비늘 | Crystal Scale | `material.Crystal_Common.name` |
| 마력 수정 핵 | Mana Crystal Core | `material.Crystal_Rare.name` |
| 수정 뿔 조각 | Crystal Horn Shard | `material.Crystal_Uncommon.name` |
| 불꽃 비늘 | Flame Scale | `material.Ember_Common.name` |
| 불씨 심장 | Ember Heart | `material.Ember_Rare.name` |
| 용암 발톱 | Lava Claw | `material.Ember_Uncommon.name` |
| 이끼 비늘 | Moss Scale | `material.Forest_Common.name` |
| 생명의 씨앗 | Seed of Life | `material.Forest_Rare.name` |
| 가지 뿔 조각 | Branch Horn Shard | `material.Forest_Uncommon.name` |
| 서리 비늘 | Frost Scale | `material.Frost_Common.name` |
| 영원의 얼음 결정 | Eternal Ice Crystal | `material.Frost_Rare.name` |
| 얼음 송곳니 | Ice Fang | `material.Frost_Uncommon.name` |
| 황금 비늘 | Gold Scale | `material.Gold_Common.name` |
| 황금 진주 | Golden Pearl | `material.Gold_Rare.name` |
| 보석 박힌 발톱 | Jeweled Claw | `material.Gold_Uncommon.name` |
| 흑요 비늘 | Obsidian Scale | `material.Shadow_Common.name` |
| 그림자 눈 | Shadow Eye | `material.Shadow_Rare.name` |
| 핏빛 날개막 | Crimson Wingskin | `material.Shadow_Uncommon.name` |
| 바위 비늘 | Rock Scale | `material.Stone_Common.name` |
| 대지의 핵 | Earth Core | `material.Stone_Rare.name` |
| 화강 발톱 | Granite Claw | `material.Stone_Uncommon.name` |
| 뇌운 비늘 | Thundercloud Scale | `material.Storm_Common.name` |
| 번개 결정 | Lightning Crystal | `material.Storm_Rare.name` |
| 폭풍 날개막 | Storm Wingskin | `material.Storm_Uncommon.name` |
| 물결 비늘 | Wave Scale | `material.Tide_Common.name` |
| 바다 진주 | Sea Pearl | `material.Tide_Rare.name` |
| 산호 뿔 조각 | Coral Horn Shard | `material.Tide_Uncommon.name` |
| 독 비늘 | Venom Scale | `material.Toxic_Common.name` |
| 보랏빛 독침 | Violet Stinger | `material.Toxic_Rare.name` |
| 독샘 주머니 | Venom Sac | `material.Toxic_Uncommon.name` |

## 상태 효과 (12)

| 한국어 | English | 키 |
| --- | --- | --- |
| 출혈 | Bleed | `status.Bleed.name` |
| 화상 | Burn | `status.Burn.name` |
| 드래곤 방어 | Dragon Block | `status.DragonBlock.name` |
| 젖음 | Soaked | `status.Drenched.name` |
| 공포 | Fear | `status.Fear.name` |
| 빙결 | Freeze | `status.Frozen.name` |
| 무효 | Negate | `status.Negate.name` |
| 방어 | Block | `status.PlayerBlock.name` |
| 중독 | Poison | `status.Poison.name` |
| 반사 | Reflect | `status.Reflect.name` |
| 감전 | Shock | `status.Shock.name` |
| 산미 | Sour | `status.Sour.name` |

## 능력 강화 (상점) (6)

| 한국어 | English | 키 |
| --- | --- | --- |
| 공격력 증가 | Attack Up | `upgrade.AttackPower.name` |
| 행운 | Luck | `upgrade.Luck.name` |
| 에너지 강화 | Energy Up | `upgrade.MaxEnergy.name` |
| 체력 증가 | Health Up | `upgrade.MaxHealth.name` |
| 방패 보강 | Shield Reinforcement | `upgrade.ShieldReinforce.name` |
| 검 단련 | Sword Training | `upgrade.SwordTraining.name` |

지금 상점에 보이는 것은 체력 증가 · 에너지 강화 · 행운이에요 (`ShopCatalog`). 나머지 3개는 예전 강화라 목록에서 빠져 있어요.

## 상점 아이템 (3)

| 한국어 | English | 키 |
| --- | --- | --- |
| 회복 약초 | Healing Herb | `item.HealingHerb.name` |
| 레몬 폭탄 | Lemon Bomb | `item.LemonBomb.name` |
| 연막 구르기 | Smoke Roll | `item.SmokeRoll.name` |

아이템 구매 탭은 지금 숨겨져 있어요 (`ShopCatalog`의 아이템 목록이 비어 있음).

## 모드 (2)

| 한국어 | English | 키 |
| --- | --- | --- |
| 무한 모드 | Endless Mode | `mode.Endless.name` |
| 일반 모드 | Normal Mode | `mode.Normal.name` |

## 보스 이름

| 한국어 | English | 키 |
| --- | --- | --- |
| 숲의 주인 – {0} | Forest Lord – {0} | `boss.nameFormat` |
| 필살 숨결 | Deadly Breath | `boss.finisher.name` |
| {0}이(가) 분노했다! | {0} is enraged! | `boss.enrage` |
