# Dramon

Unity로 개발 중인 2D 탑다운 게임 **Dramon** 프로젝트입니다.
지뢰찾기(Minesweeper)의 규칙과 구조를 기반으로, 그 위에 Dramon만의 테마와 결투 시스템을 얹어 만들고 있습니다.

> 플레이어는 어두운 숲을 탐험하며 드래곤의 굴을 찾아냅니다.
> 드래곤은 레몬을 싫어해서, 굴이라고 생각하는 곳에 레몬을 놓아 막아 둡니다.
> 굴을 모두 막고 나면 검을 들고 굴에 잠든 드래곤과 카드 결투를 벌이고,
> 얻은 보상금과 재료로 상점에서 능력을 강화합니다.

## 키워드 게임 제작

Dramon은 게임 개발 동아리 **Yggdrasil**의 **랜덤 키워드 게임** 과제로 시작한 게임입니다.
게임잼 주제 생성기에서 단어 세 개(명사 2개 + 형용사 1개)를 무작위로 뽑고, 그 키워드로 게임을 기획·제작합니다.

### 뽑은 키워드: 용 · 검 · 신

| 키워드 | 품사 | 게임에 담은 방식 |
| --- | --- | --- |
| **용** | 명사 | 드래곤. 지뢰찾기의 지뢰가 숲에 숨은 **드래곤의 굴(둥지)**이 됩니다. 결투 상대인 드래곤 10종과, 일반 모드 마지막에 랜덤으로 정해지는 **보스 드래곤**까지 이어집니다. |
| **검** | 명사 | 굴을 모두 막은 뒤 커서가 레몬에서 **검**으로 바뀌고, 검으로 막아 둔 굴을 골라 드래곤을 사냥합니다. 결투는 검을 든 주인공의 **카드 결투**로 진행됩니다. |
| **신** | 형용사 (맛이 시다) | 신맛의 대표 **레몬**. "드래곤은 레몬을 싫어한다"는 설정을 만들어, 지뢰찾기의 깃발 대신 레몬을 놓아 굴을 막습니다. 카드 결투에서도 에너지가 **레몬 에너지**이고, 레몬 폭탄·상큼한 기운으로 드래곤에게 **산미** 상태(공격마다 추가 피해)를 겁니다. |

### 키워드에서 게임으로

1. **지뢰찾기를 뼈대로**: 숨은 위험(지뢰)을 숫자로 추리해 찾는 구조가 "숲에 숨은 드래곤의 굴"과 잘 맞아서 지뢰찾기 규칙을 그대로 가져왔습니다.
2. **용 + 신 → 레몬으로 굴 막기**: 신 레몬을 싫어하는 드래곤이라는 설정으로, 깃발 꽂기를 "레몬으로 굴 막기"로 바꿨습니다. 표시를 틀리면 즉시 게임 오버, 빨리 끝낼수록 보상금이 늘어납니다.
3. **검 → 사냥과 결투**: 지뢰찾기에는 없는 다음 단계로, 레몬으로 막은 굴을 검으로 골라 드래곤과 카드 결투를 하게 했습니다.
4. **한 판으로 끝나지 않게**: 결투 보상(드래곤 재료)을 상점에 팔아 카드를 사고 강화하며, 스테이지마다 숲과 둥지가 늘어나는 덱빌딩 구조로 확장했습니다. 일반 모드(보스전·엔딩)와, 일반 모드를 클리어하면 열리는 무한 모드가 있습니다.

| 지뢰찾기 | Dramon |
| --- | --- |
| 지뢰 | 드래곤의 굴 (용) |
| 깃발 | 레몬으로 굴 막기 (신) |
| 숫자 | 주변 8칸의 굴 수 |
| 지뢰를 밟음 | 굴을 열거나 레몬을 잘못 놓으면 게임 오버 |
| 없음 | 검 사냥 · 카드 결투 (검) · 상점 · 스테이지 · 보스 |

## 개발 환경

| 항목 | 내용 |
| --- | --- |
| 엔진 | Unity 6.6 (`6000.6.9f1`) |
| 렌더 파이프라인 | URP 2D (Renderer2D) + Pixel Perfect Camera (32 PPU, 640×360 기준) |
| 입력 | Input System (New Input System 전용) |
| UI | uGUI (Canvas) |

## 시작하기

1. 저장소를 클론합니다.
   ```bash
   git clone https://github.com/DALTW/Dramon.git
   ```
2. Unity Hub에서 **Add → 클론한 폴더**를 선택해 프로젝트를 추가합니다. (Unity `6000.6.9f1` 필요)
3. `Assets/Dramon/Scenes/Forest.unity`를 열고 ▶ Play를 누릅니다.
   - Game 뷰 해상도를 1920×1080으로 두면 픽셀아트가 실제 비율로 보입니다.

## 게임 흐름

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| 1. 레몬 표시 | 지뢰찾기처럼 칸을 열고, 굴이라고 생각하는 칸에 레몬을 놓는다. 걸린 시간으로 보상금 지급 | ✅ 구현 |
| 2. 검 사냥 | 레몬으로 막아 둔 굴을 검으로 고르면 드래곤이 나타나 결투가 시작된다 | ✅ 등장 연출까지 구현 (결투는 임시 버튼) |
| 3. 카드 결투 | 손패·레몬 에너지·턴 종료로 드래곤과 싸움. 이기면 재료 드랍, 지면 게임 오버 | 🔨 1단계 구현 (기본 규칙·기본 덱·할퀴기·연타·방어) |
| 4. 상점 | 검 사냥 중·스테이지 클리어 뒤 열기. 재료 판매 → 카드 구매·강화·제거, 능력 강화(체력·에너지·행운) | ✅ 구현 |

## 조작법

### 레몬 표시 단계 (커서: 레몬)

| 입력 | 동작 |
| --- | --- |
| 왼쪽 클릭 | 칸 열기 (숫자 = 주변 8칸의 굴 수, 0이면 연쇄로 열림) |
| 오른쪽 클릭 | 그 칸에 레몬 놓기 (굴 표시) |
| 숫자 칸 왼쪽 클릭 · 휠 클릭 | 주변 레몬 수가 숫자와 같으면 남은 주변 칸을 한꺼번에 열기 |

- 첫 번째로 여는 칸과 그 주변 8칸은 항상 안전합니다. 첫 칸을 열기 전에는 레몬을 놓을 수 없습니다.
- 레몬을 굴이 아닌 칸에 놓거나, 굴을 직접 열면 **즉시 게임 오버**입니다.
- 레몬을 놓은 칸은 다시 열거나 레몬을 뺄 수 없습니다.

### 검 사냥 단계 (커서: 검)

| 입력 | 동작 |
| --- | --- |
| 봉인된 굴 클릭 | 드래곤 등장 → 결투 화면 |
| 상점 버튼 | 상점 열기 (이 단계에서만 활성화) |

### 상점 (커서: 기본)

| 입력 | 동작 |
| --- | --- |
| 탭 버튼 | 재료 판매 / 카드 구매 / 카드 강화 / 덱 / 능력 강화 전환 |
| 마우스 휠 · 드래그 | 목록 스크롤 |
| 닫기 버튼 | 상점 닫기 → 검 사냥으로 |

### 일시정지 (모든 단계)

| 입력 | 동작 |
| --- | --- |
| ESC | 일시정지 메뉴 열기 / 다시 누르면 닫고 이어서 진행 |
| 다시하기 | 지금 모드를 1 스테이지부터 다시 시작 (골드·덱·강화 초기화) |
| 메인으로 | 모드 선택 화면으로 (저장된 기록은 그대로) |
| 게임 종료 | 게임 끄기 (에디터에서는 플레이 모드 종료) |
| 소리 (전체 · 음악 · 효과음) | 슬라이더로 크기 조절 (다음 실행에도 유지) |
| Language / 언어 | [한국어] [English] 중 고르기 (누르는 즉시 바뀌고 다음 실행에도 유지) |

- 세 버튼은 누르면 확인 창이 뜹니다. 확인 창에서 ESC는 [아니오]와 같습니다.
- 메뉴가 떠 있는 동안 배경음악은 작아지고 게임 효과음은 멈춥니다 (UI 소리는 그대로).
- 메뉴가 떠 있는 동안 타이머·애니메이션·등장 연출이 멈추고, 숲 칸 클릭·카드·상점 버튼이 막히며, 일반 마우스 커서로 바뀝니다.
- 게임 오버·엔딩·모드 선택 화면에서는 열리지 않습니다.
- 상점에서 ESC를 누르면 상점은 열린 채로 일시정지 메뉴가 열립니다.

## 게임 규칙

### 레몬 표시 단계

- **완료 조건**: 굴을 모두 레몬으로 표시하고, 안전한 칸도 모두 열어야 단계가 끝납니다.
- **시간**: 첫 칸을 연 순간부터 재고, 단계가 끝나는 순간 멈춥니다.
- **보상금**: 걸린 시간에 따라 지급되어 플레이어 지갑에 들어갑니다.

  | 걸린 시간 | 보상금 |
  | --- | --- |
  | 60초 이하 | 100 |
  | 120초 이하 | 70 |
  | 180초 이하 | 40 |
  | 그 이상 | 20 |

- 완료하면 안내 창(걸린 시간, 보상금)이 뜨고, 확인을 누르면 커서가 검으로 바뀌며 검 사냥 단계가 시작됩니다.
- 레몬으로 막은 굴은 "봉인된 굴"(드러난 둥지 위에 레몬)로 바뀝니다.
- **실수** (수치와 예전 "바로 게임 오버" 방식 선택은 `Settings/Stage/MarkingMistakeRules`):
  - **둥지 칸을 열면 → 기습 결투**: 드래곤이 행동 순서의 첫 행동을 먼저 하고 결투가 시작됩니다. 이기면 가진 골드 −50%(내림, 0이면 손실 없음)·전리품은 평소대로, 그 둥지는 찾음 + 정화, 이번 스테이지 깨어난 둥지 −1, 레몬 표시로 돌아가 이어서 진행. 지면 게임 오버. 레몬 표시 타이머는 결투 중에도 흐릅니다.
  - **빈칸에 레몬을 놓으면 → 벌칙**: 레몬 대신 칸이 열리고 숫자가 보입니다. 가진 골드 −20%(내림), 이번 스테이지 레몬 표시 보상 −5%씩 누적(다음 스테이지에서 초기화). 알림과 함께 HUD에 "보상 −N%"가 보입니다.

### 드래곤 등장 (검 사냥 단계)

봉인된 굴을 검으로 고르면, 이 숲에서 나올 수 있는 드래곤 목록(`ForestDragonSpawnList`)에서 한 마리가 무작위로 나옵니다.
바로 전에 나온 드래곤은 연속으로 나오지 않습니다.

등장 연출 (포켓몬 팬게임의 야생 몬스터 등장 방식을 참고, 각 단계 시간·켜고 끄기는 Inspector에서 조절):

1. 둥지가 깨어나는 둥지 그림으로 바뀌고, 둥지 위에 깨어나는 드래곤(빛나는 수면 그림) + 화면 번쩍임
2. 화면을 검게 덮는 전환
3. 결투 화면: 화면이 검게 덮인 동안 배경이 그 드래곤의 **결투 둥지**로 바뀌고, 드래곤 쪽·플레이어 쪽이 둥지 발판 위치로 양옆에서 슬라이드 인. 이때부터 드래곤은 **날갯짓 비행 모션**(프레임 반복 + 위아래 흔들림)을 계속함
4. 드래곤이 어두운 색으로 들어왔다가 원래 색으로 돌아옴 (드래곤별 울음소리)
5. 드래곤 **체력 막대만** 표시 (이름·레벨 등 다른 정보 없음)
6. 메시지: "앗! 둥지에서 ○○ 드래곤이 깨어났다!"
7. 임시 [결투 승리] / [결투 패배] 버튼

- 이기면 드래곤이 **쓰러지는 모션**(패배 프레임, 마지막 프레임에서 멈춤)을 보인 뒤 재료를 떨어뜨리고 **전리품 창**이 뜹니다. [확인]을 누르면 숲 화면으로 돌아오고, 그 둥지는 해당 드래곤의 정화된 둥지로 바뀝니다.
- 지면 재료 없이 즉시 게임 오버입니다.

### 재료 드랍 (결투 승리)

- 드래곤의 재료 드랍표에서 재료마다 확률을 따로 굴립니다. 나오면 최소~최대 개수 중 하나 (흔함 1~3개, 보통 1~2개, 희귀 1개).
- 아무것도 안 나오면 흔함 재료 1개를 보장합니다 (`LootRoller`에서 켜고 끄기).
- **행운 강화**(상점 능력 강화)를 올리면 단계마다 고급 +5%p · 희귀 +2%p, 2단계마다 비늘 최대 개수 +1 (드래곤 드랍표 자체는 그대로).
- 드래곤을 이길 때마다 **골드 +20** (일반·기습·보스 결투 모두). 전리품 창 오른쪽 위에 "골드 +20".
- 메시지 창: "○○ 드래곤이(가) ○○을(를) 떨어뜨렸다!"
- 얻은 재료는 인벤토리에 재료별 개수로 쌓이고, HUD에 "재료 n개"로 표시됩니다. 상점에서 팔 수 있습니다.
- 게임 오버만으로는 돈·재료를 그대로 두고, **Restart(다시 시작)** 를 누르면 둘 다 비웁니다.

| 번호 | 흔함 (80%) | 보통 (40%) | 희귀 (10%) |
| --- | --- | --- | --- |
| 01 화염 | 불꽃 비늘 15 | 용암 발톱 40 | 불씨 심장 120 |
| 02 숲 | 이끼 비늘 15 | 가지 뿔 조각 40 | 생명의 씨앗 120 |
| 03 폭풍 | 뇌운 비늘 15 | 폭풍 날개막 40 | 번개 결정 120 |
| 04 그림자 | 흑요 비늘 20 | 핏빛 날개막 50 | 그림자 눈 150 |
| 05 황금 | 황금 비늘 30 | 보석 박힌 발톱 70 | 황금 진주 200 |
| 06 서리 | 서리 비늘 15 | 얼음 송곳니 40 | 영원의 얼음 결정 120 |
| 07 독늪 | 독 비늘 15 | 독샘 주머니 40 | 보랏빛 독침 120 |
| 08 해류 | 물결 비늘 15 | 산호 뿔 조각 40 | 바다 진주 120 |
| 09 바위 | 바위 비늘 15 | 화강 발톱 40 | 대지의 핵 120 |
| 10 수정 | 수정 비늘 20 | 수정 뿔 조각 50 | 마력 수정 핵 150 |

(숫자 = 판매가)

### 상점

- 검 사냥 단계에서만 열립니다. 열려 있는 동안 단계 이름은 "상점"이고, 보드·둥지는 클릭되지 않습니다.
- 돈은 창 오른쪽 위에 `숫자 G`로 표시하고, 바뀔 때마다 숫자가 잠깐 커집니다.
- **재료 판매**: 가진 재료만 보입니다. [1개 팔기] · [모두 팔기] · [재료 전부 팔기](확인 창 [판다] [취소]). 희귀 재료를 [모두 팔기]할 때는 한 번 더 묻습니다.
- **카드 구매**: 상점 카드 + 동전(60 G, 최대 2장). 완성 카드 그림이 없는 카드(동전)는 손패처럼 틀 + 그림으로 보입니다.
- **카드 강화** (카드 종류 단위, 덱의 같은 카드 모두에 적용): **비늘 + 골드**
  - 비늘: 흔함 재료 "○○ 비늘" 10종 중 아무거나 섞어서. +1·+2는 1개, 그 뒤 2단계마다 1개씩 늘어남. 판매가가 낮은 비늘부터 자동으로 빠지고, [강화] 위에 "사용될 비늘: …"
  - 골드: 카드별 시작 금액 + 단계마다 10
  - 상점 카드: +1 강화하면 코스트 −1, 수치는 +2부터 / 시작 덱 카드·드래곤 슬레이어: +1부터 수치 증가 (단계당 1씩, 산미는 +3·+6·+9마다)
  - 드래곤 슬레이어: 코스트 3 (강화해도 3), 피해 20 (+1부터 단계마다 +1), 산미가 있으면 +10
  - 동전: 최대 +1 (비늘 1 + 골드 30, "카드 1장 뽑기" 추가). 최대 단계면 "최대 단계"
  - 카드 이름 뒤에 단계 "+N" (손패·상점·덱), 강화 탭에는 다음 단계에서 바뀌는 숫자를 "지금→다음"(초록색)으로
- **덱 (카드 제거)**: 항상 20 G
- **능력 강화**
  - 체력 증가 (단계 제한 없음, 단계마다 최대 체력 +10): 골드만 40 / 70 / 100 / 130 … (30씩 증가)
  - 에너지 강화 (최대 3단계, 결투 최대 에너지 3 → 6): 클리어 증표 1 + 희귀 재료 1 / 2 / 3개, 골드 없음. 사용될 희귀 재료는 판매가가 낮은 것부터 최대 3종까지 미리보기 (넘으면 "외 N종")
  - 행운 (최대 5단계): 골드 50 / 80 / 120 / 170 / 230. 지금·다음 단계 드랍 확률을 함께 표시
- **클리어 증표**: 스테이지를 클리어할 때마다 1개. HUD 위 막대 "증표 N"(마우스를 올리면 설명), 상점 창 위쪽 "보유 증표 N"
- 결투 최대 에너지는 스테이지와 관계없이 3에서 시작하고 에너지 강화로만 늘어납니다.
- 창 위쪽에 보유 비늘 합계, 재료 판매 탭의 비늘 이름 옆에 "강화 재료". 보통 재료는 판매 전용, 희귀 재료는 판매·에너지 강화용
- **아이템 구매** (v3부터 탭 숨김, 결투용 소모품): 회복 약초 30 G · 레몬 폭탄 45 G · 연막 구르기 40 G. 재고 무제한, 아이템마다 최대 5개 보유.
- 살 수 없으면 버튼이 어두워지고 이유(돈이 모자라요 / 비늘이 모자라요 / 최대 단계 / 품절 / 더 가질 수 없어요)가 보입니다. 모자란 비늘·골드 숫자는 빨간색.
- **Restart(다시 시작)** 를 누르면 돈·재료·아이템·강화 단계를 모두 비웁니다.

### 드래곤 10종

| 번호 | 이름 | 에셋 폴더 |
| --- | --- | --- |
| 01 | 화염 드래곤 | `Art/Dragon/Types/01_Ember` |
| 02 | 숲 드래곤 | `Art/Dragon/Types/02_Forest` |
| 03 | 폭풍 드래곤 | `Art/Dragon/Types/03_Storm` |
| 04 | 그림자 드래곤 | `Art/Dragon/Types/04_Shadow` |
| 05 | 황금 드래곤 | `Art/Dragon/Types/05_Gold` |
| 06 | 서리 드래곤 | `Art/Dragon/Types/06_Frost` |
| 07 | 독늪 드래곤 | `Art/Dragon/Types/07_Toxic` |
| 08 | 해류 드래곤 | `Art/Dragon/Types/08_Tide` |
| 09 | 바위 드래곤 | `Art/Dragon/Types/09_Stone` |
| 10 | 수정 드래곤 | `Art/Dragon/Types/10_Crystal` |

종류마다 모션 시트(`Dragon##_*_MotionSheet`: 비행 4 · 공격 4 · 피격 2 · 패배 2 프레임), 필드 수면 / 빛나는 수면 그림과 결투 둥지 배경(`Art/Battle/Nests/BattleBG_Nest##_*`)이 있습니다.
드래곤별 둥지 그림은 아직 없어서 `NestSprites##` 에셋에 기본 둥지 그림이 임시로 연결되어 있습니다.

## 폴더 구조

```
Assets/
├─ Dramon/
│  ├─ Art/            # 아트 에셋 (임포트 설정·파일 이름은 변경 금지)
│  │  ├─ Board/  Lemon/  Player/  Battle/  UI/
│  │  ├─ Battle/Nests/  # 드래곤별 결투 둥지 배경 10장
│  │  ├─ Items/Materials/  # 재료 아이콘 시트 (원본 + 투명 사본, 아이콘 30개로 자름)
│  │  ├─ Items/Shop/   # 상점 아이콘 (강화 4 · 아이템 3 · 동전, 원본 시트)
│  │  └─ Dragon/Types/01_Ember … 10_Crystal
│  ├─ Audio/          # 소리 파일 (출처·제작 방법: Audio/CREDITS.md)
│  │  ├─ BGM/         # 배경음악 6곡 · 징글 3개 · 밤 숲 환경음 (ogg 스테레오, Streaming)
│  │  └─ SFX/         # 효과음 79개 (wav 모노) Forest · Encounter · Dragon · Battle · Boss · Shop · UI
│  ├─ Localization/   # 번역 표 Dramon_Strings.csv (key·ko·en·note), 용어집·고유명사 대조표 Glossary.md
│  ├─ Scenes/         # Forest.unity (메인 Scene)
│  ├─ Prefabs/
│  │  ├─ Board/       # ForestTile (Ground / Number / Lemon 레이어)
│  │  └─ UI/          # HudButton, LootRow (전리품 창 재료 한 줄), ConfirmDialog (확인 창)
│  │     └─ Shop/     # ShopSellRow, ShopUpgradeRow, ShopBuyRow (상점 목록 한 줄)
│  ├─ Settings/       # ForestTileSpriteSet, MarkingRewardSettings, PhaseCursorSettings, ToolSettings
│  │  ├─ Dragons/     # DragonSpecies 10종, ForestDragonSpawnList, Nests/NestSprites 10종
│  │  ├─ Materials/   # 재료 MaterialData 30개 (Mat01_Ember_Common …)
│  │  ├─ Shop/        # ShopCatalog, Upgrades/ 강화 4종, Items/ 아이템 3종
│  │  ├─ Audio/       # DramonMixer (믹서), SoundLibrary (소리 목록), PhaseMusicMap (단계별 음악)
│  │  └─ Localization/ # LanguageSettings (번역 표 연결·첫 실행 언어·저장 키)
│  ├─ Scripts/
│  │  ├─ Board/       # 숲 보드 규칙, 칸 표시, 둥지 배치, 프레임 애니메이션
│  │  ├─ Game/        # 게임 단계 관리 (GamePhaseController)
│  │  ├─ Marking/     # 레몬 표시 단계: 입력, 칸 열기, 레몬 놓기, 집계, 타이머, 보상금
│  │  ├─ SwordHunt/   # 검 사냥 단계: 봉인된 굴 감지, 드래곤 등장 시작
│  │  ├─ Encounter/   # 등장 연출: 번쩍임, 화면 전환, 슬라이드 인, 메시지, 깨어나는 드래곤
│  │  ├─ Duel/        # 드래곤 데이터, 등장 목록, 결투 세션, 드래곤 체력·그림, 결투 배경, 재료 드랍
│  │  ├─ Items/       # 재료 데이터 (MaterialData)
│  │  ├─ Economy/     # 플레이어 지갑, 인벤토리, 강화 단계, 아이템 가방
│  │  ├─ Shop/        # 상점 데이터(강화·아이템·목록), 판매·강화·구매 처리
│  │  ├─ Pause/       # ESC 일시정지: 입력, 일시정지 켜기·끄기, 게임 종료
│  │  ├─ Audio/       # 소리 재생(효과음·음악·환경음), 볼륨 저장, 게임 이벤트 → 소리 연결(Hooks)
│  │  ├─ Localization/ # 다국어: 번역 표 읽기, 언어 저장·변경, 고정 문구 번역, 언어 선택 버튼
│  │  ├─ UI/          # HUD, 커서, 완료·게임 오버·결투 화면, 체력 표시 (UI/Shop = 상점 창)
│  │  ├─ Exploration/ # (예전 도구 전환 방식, 꺼 둠)
│  │  └─ Tools/       # (예전 도구 전환 방식, 꺼 둠)
│  └─ Editor/         # Scene 구성·기능 설치·보드 재생성 에디터 도구
└─ Minesweeper/       # 초기 지뢰찾기 프로토타입 (참고용, Assets/Scenes/Minesweeper.unity)
Tools/AudioGen/         # 소리 만드는 파이썬 스크립트 (효과음 레시피, 배경음악 작곡·합성, 크레딧 표)
_AudioRaw/              # 소리 원본·미리듣기 (git 제외)
Builds/                 # 빌드 결과 (git 제외)
```

## Scene 구성 (`Forest.unity`)

```
Forest
├─ Main Camera                Pixel Perfect Camera
├─ Global Light 2D
├─ Managers
│  ├─ GamePhaseController     단계 관리 (레몬 표시 → 완료 안내 → 검 사냥 ⇄ 상점, 검 사냥 → 등장 → 결투 / 게임 오버)
│  ├─ PlayerWallet            돈 보관
│  ├─ PlayerInventory         재료 보관 (재료별 개수)
│  ├─ PlayerUpgrades          강화 단계 보관 (능력별 보너스 계산)
│  ├─ PlayerItemBag           산 아이템 보관 (아이템별 개수)
│  ├─ Shop                    MaterialSeller (재료 판매), UpgradePurchaser (강화 구매), ItemPurchaser (아이템 구매·재고)
│  ├─ Marking                 MarkingInput, TileOpener, LemonMarker, NestMarkCounter, MarkingTimer, MarkingRewardCalculator
│  ├─ SwordHunt               SealedNestHoverDetector, DragonEncounterTrigger,
│  │                          DuelSession (드래곤 선택·결투 시작/종료, DragonHealth), LootRoller (재료 드랍)
│  ├─ Pause                   PauseInput (ESC 입력), PauseState (일시정지 켜기·끄기), GameExitAction (게임 종료)
│  ├─ Language                LanguageManager (지금 언어·언어 바꾸기·PlayerPrefs 저장, 첫 실행은 English)
│  ├─ Sound                   VolumeSettings (볼륨 저장), PhaseMusicHooks (단계별 음악·환경음), PauseSoundHooks
│  │  ├─ SfxPlayer            효과음 재생 (GameVoice_0~7 · UiVoice_0~3)
│  │  ├─ BgmPlayer            배경음악 (MusicA·MusicB 교차 페이드) · 징글
│  │  ├─ AmbientPlayer        환경음 (밤 숲)
│  │  └─ Hooks                Board · Encounter · Battle · Shop · UI SoundHooks (게임 이벤트 → 효과음)
│  └─ (회색, 꺼 둠)           예전 도구 전환 방식 오브젝트들
├─ Forest
│  └─ ForestBoard             ForestBoard + NestPlacer
│     └─ Tile_x_y …           ForestTile Prefab 81개
├─ Effects                    NestWakeSprite (깨어나는 드래곤)
└─ UI
   ├─ HUD Canvas
   │  ├─ TopBar               남은 굴 수(레몬 카운터) · 경과 시간 · 단계 이름 · 재료 개수(MaterialPanel) · 상점
   │  ├─ MarkingResult        레몬 표시 완료 창 (평소 꺼짐)
   │  ├─ GameOver             게임 오버 창 (평소 꺼짐)
   │  ├─ DuelScreen           결투 화면: 배경, 드래곤 쪽(Dragon/Motion/Sprite = 비행 모션)·플레이어 쪽(PlayerSide/Hero/Motion/Sprite = 검사, 예전 Player는 꺼 둠), 플레이어 체력 창 자리(꺼 둠), 체력 창, 메시지 창, 임시 버튼, 전리품 창(LootWindow) (평소 꺼짐)
   │  ├─ ShopWindow           상점 창 (ShopWindowUI · ShopConfirmDialog)
   │  │  └─ Panel (평소 꺼짐) Dim · Window(Title · Money · CloseButton · Tabs · Pages/SellPage·UpgradePage·BuyPage · Toast) · ConfirmDialog
   │  ├─ EncounterOverlay     화면 번쩍임 · 화면 전환
   │  ├─ ModeSelect/Panel/LanguageSelector   모드 선택 화면 오른쪽 위 언어 선택 (LanguageSelector Prefab)
   │  └─ PauseMenu            일시정지 메뉴 (HUD Canvas 맨 앞, 평소 꺼짐)
   │     └─ Panel             어두운 배경 · Window(제목 · 다시하기 · 메인으로 · 게임 종료 · LanguageSelector · Volume 슬라이더 3개) · ConfirmDialog
   ├─ Cursor Canvas
   │  └─ PhaseCursor          단계별 커서 (레몬 / 검)
   └─ EventSystem
```

## 스크립트

| 폴더 | 스크립트 | 역할 |
| --- | --- | --- |
| Board | `ForestBoard` | 둥지 배치, 칸 열기(연쇄), 레몬 놓기, 둥지 상태(봉인·결투 중·정화), 완료 판정 |
| Board | `NestPlacer` | 첫 칸을 연 뒤 둥지 배치 (둥지 수·첫 칸 안전·고정 시드) |
| Board | `ForestTile` | 칸 하나의 외형 (바닥·숫자·레몬 레이어) |
| Board | `ForestTileSpriteSet` | 칸 상태별 스프라이트 묶음 |
| Board | `SpriteFrameAnimator` | 둥지 프레임 애니메이션 |
| Game | `GamePhaseController` | 현재 단계 관리, 단계가 바뀌면 알림 |
| Marking | `MarkingInput` | 왼쪽 클릭 = 칸 열기, 오른쪽 클릭 = 레몬 놓기, Hover |
| Marking | `TileOpener` / `LemonMarker` | 칸 열기 / 레몬 놓기·판정 |
| Marking | `NestMarkCounter` | 남은 굴 수 집계, 완료 조건 확인 |
| Marking | `MarkingTimer` / `MarkingRewardCalculator` / `MarkingRewardSettings` | 경과 시간 / 시간 → 보상금 / 보상 구간 표 |
| SwordHunt | `SealedNestHoverDetector` / `DragonEncounterTrigger` | 커서 아래 봉인된 굴 감지 / 등장 시작 |
| Encounter | `EncounterIntroSequence` | 등장 연출 순서 진행 |
| Encounter | `ScreenFlashUI` / `ScreenWipeTransition` / `DuelStageSlideIn` / `EncounterMessageUI` / `NestWakeSpriteView` | 연출 단위별 처리 |
| Duel | `DragonSpecies` / `NestSpriteSet` / `DragonSpawnList` | 드래곤 데이터 / 둥지 그림 / 나올 수 있는 드래곤 목록 |
| Duel | `DuelSession` / `DuelManager` | 결투 시작·종료 |
| Duel | `DragonHealth` / `DragonBattlerView` | 드래곤 체력 / 결투 화면 드래곤 그림 (비행·공격·피격·패배 모션, 크기 배율, 테스트 단축키) |
| Duel | `DragonFrameAnimator` / `DragonHoverMotion` | 프레임 재생 (반복 / 한 번 / 마지막 프레임에서 멈춤, Pivot 맞추기) / 비행 중 위아래 흔들림 |
| Duel | `DuelBackgroundView` | 결투 배경을 드래곤별 결투 둥지로 교체 / 기본 배경 복귀 |
| Duel | `LootRoller` | 드랍표로 얻을 재료 굴리기 (흔함 재료 보장) |
| Items | `MaterialData` | 재료 하나의 이름·아이콘·희귀도·판매가 |
| Economy | `PlayerWallet` | 돈 보관 (넣기 / 쓰기) |
| Economy | `PlayerInventory` | 재료별 개수 보관 (넣기 / 빼기) |
| Economy | `PlayerUpgrades` / `PlayerItemBag` | 강화 단계 보관·능력별 보너스 / 산 아이템 개수 보관 |
| Shop | `ShopUpgradeData` / `ShopItemData` / `ShopCatalog` / `UpgradeStat` | 강화 한 종류 / 아이템 한 종류 / 상점에 보일 목록·재료 순서 / 능력 종류 |
| Shop | `MaterialSeller` / `UpgradePurchaser` / `ItemPurchaser` | 재료 판매 / 강화 구매 (가격·최대 단계 확인) / 아이템 구매 (재고·최대 보유 확인) |
| Hero | `HeroBattlerView` | 결투 화면 검사: 대기·걷기·카드 동작·피격·속성 반응·승리·쓰러짐 (DragonFrameAnimator·DragonHoverMotion 재사용) |
| Hero | `HeroSpriteSet` / `HeroReactionType` | 검사 동작별 프레임·fps / 속성 반응 종류 |
| Duel | `DuelLayoutSettings` | 결투 화면 구도 값 (검사 위치·크기, 플레이어 체력 창) |
| Battle | `CardBattleController` | 카드 결투 진행 (내 턴 ↔ 드래곤 턴, 승패 → DuelSession) |
| Battle | `PlayerTurn` / `DragonTurn` | 내 턴 (뽑기·카드 사용·턴 끝) / 드래곤 턴 (방어 초기화·행동) |
| Battle | `CardEffectResolver` / `DragonIntentPicker` / `DragonActionExecutor` | 카드 효과 처리 / 다음 행동 고르기 / 드래곤 행동 실행 |
| Battle | `PlayerDeck` / `DrawPile` / `DiscardPile` / `ExhaustPile` / `Hand` | 영구 덱 / 뽑을·버린·소멸 더미 / 손패 |
| Battle | `PlayerBattleStats` / `DragonBattleStats` | 플레이어 체력·방어·에너지 / 드래곤 방어 (체력은 DragonHealth) |
| Battle | `BattleRules` / `CardData` / `StarterDeck` / `DragonActionData` | 규칙 / 카드 / 기본 덱 / 드래곤 행동 데이터 |
| UI/Battle | `HandView` / `CardView` | 손패 부채꼴·마우스·드래그 / 카드 한 장 |
| UI/Battle | `EnergyUI` / `PileCountUI` / `EndTurnButtonUI` / `PlayerHealthUI` / `DragonHealthTextUI` / `DragonBlockUI` / `BattleLogMessage` | 에너지 / 더미 장수 / 턴 종료 / 플레이어 체력 창 / 드래곤 체력 숫자 / 드래곤 방어 / 진행 문구 |
| UI | `PhaseCursorView` / `PhaseCursorSettings` | 단계별 커서 |
| UI | `NestCounterUI` / `MarkingTimerUI` / `PhaseNameUI` / `ShopButtonUI` | HUD 표시 |
| UI | `MarkingResultUI` / `GameOverUI` / `DuelScreenUI` / `DragonHealthUI` | 창·결투 화면·체력 막대 |
| UI | `LootResultUI` / `LootRowView` / `MaterialCountUI` | 전리품 창 / 재료 한 줄 / HUD 재료 개수 |
| UI/Shop | `ShopWindowUI` | 상점 열기·닫기, 탭 전환, Play 중 테스트 버튼 (ESC는 일시정지 메뉴가 먼저 받음) |
| Pause | `PauseInput` | ESC 입력, 열 수 있는 단계·화면인지 확인 |
| Pause | `PauseState` | timeScale 0, 입력·감지 스크립트 끄기, 일반 커서 |
| Pause | `GameExitAction` | 게임 종료 |
| UI | `PauseMenuUI` / `ConfirmDialogUI` | 일시정지 메뉴 창 / 확인 창 |
| Audio | `SoundLibrary` | 소리 목록: 키 → 클립(여러 개면 무작위)·크기·피치 범위·믹서 그룹·최소 간격·동시 재생 수 |
| Audio | `SfxPlayer` / `BgmPlayer` / `AmbientPlayer` | 효과음 재생(Voice 돌려 쓰기) / 배경음악 교차 페이드·징글 / 환경음 |
| Audio | `PhaseMusicMap` / `PhaseMusicHooks` | 단계별 음악·징글·환경음 표 / 단계가 바뀌면 음악 고르기 (타이틀·보스·결투 승리 포함) |
| Audio | `BoardSoundHooks` / `EncounterSoundHooks` / `BattleSoundHooks` / `ShopSoundHooks` / `UISoundHooks` / `PauseSoundHooks` | 게임 이벤트 → 효과음 (칸 열기·레몬, 등장 연출·울음, 카드·전투·상태 효과, 상점, 버튼, 일시정지) |
| Audio | `VolumeSettings` / `VolumeSliderUI` | 믹서 볼륨 저장·불러오기 / 일시정지 메뉴 슬라이더 |
| Audio | `SoundPlayLog` | 실제로 재생된 소리 알림 (확인용, 게임 동작엔 영향 없음) |
| Hero | `HeroAction` | 검사 동작 종류 (효과음 고르기에 사용) |
| UI/Shop | `ShopSellListUI` / `ShopUpgradeListUI` / `ShopBuyListUI` | 탭별 목록 만들기·버튼 처리 |
| UI/Shop | `ShopSellRow` / `ShopUpgradeRow` / `ShopBuyRow` | 목록 한 줄 표시 |
| UI/Shop | `ShopMoneyUI` / `ShopToastUI` / `ShopConfirmDialog` | 돈 표시(G) / 거래 안내 문구·효과음 / 확인 창 |
| UI/Shop | `ShopCardUpgradeListUI` / `ShopScaleTotalUI` | 카드 강화 탭 (비늘·골드·사용될 비늘·다음 단계 숫자) / 보유 비늘 합계 |
| Shop | `CardUpgrader` / `UpgradeCostRules` / `UpgradeScalePicker` | 카드 강화 (비늘 + 골드, 단계 제한 없음) / 강화 비용 규칙 (비늘 수·고르는 순서·골드 단계당 증가) / 낼 비늘 고르기·빼기, 보유 비늘 합계 |
| Battle | `CardUpgradeState` / `CardLevelGrowth` | 카드 종류별 강화 단계 / +2부터 단계당 증가량 한 줄 |
| Battle | `CardStatCalculator` / `CardText` | 카드 최종 수치 (강화 단계 → 능력 강화 → 공포·젖음)·이름 "+N" / 설명 숫자 채우기·색 |
| Battle | `AttackDamageMath` | 공격 피해 계산 한 곳 ((카드 피해 + 강화 + 산미 보너스) → 공포 → + 산미, 레몬 폭발은 산미 × 배수 + 추가 피해만). 실제 피해·손패 설명·검증 계산표가 같이 씀 |
| Battle | `BattleLog` / `BattleStatusLogger` | 결투 기록 쌓기 (턴 구분·카드·피해 계산·방어·회복·반사·뽑기·승패) / 상태 효과 걸림·줄어듦·풀림 기록 |
| UI/Battle | `BattleLogPanel` | 로그 창 (평소 최근 3줄, 클릭·L키로 전체 펼치기·스크롤) |
| Battle | `StatusDefinition` / `DragonIntentTexts` | 상태 아이콘 설명 문구 / 드래곤 예고 설명 문구 |
| UI | `TooltipUI` / `TooltipTrigger` / `ITooltipSource` | 아이콘 설명 창 (화면 안으로 자동 위치) / 마우스 올림 감지 / 설명 내용 |
| UI/Battle | `BlockTooltipSource` / `DragonIntentTooltipSource` | 방어 아이콘 / 드래곤 예고 아이콘 설명 내용 |
| Duel | `BreathEffectView` | 숨결 이펙트: 드래곤 입 → 검사 쪽, 닿는 프레임에 검사 반응·피해 |
| Marking | `MarkingMistakeRules` / `NestAmbushHandler` / `WrongLemonPenalty` | 레몬 표시 실수 규칙 / 둥지를 열면 기습 결투 / 빈칸 레몬 벌칙 (골드·보상 감소) |
| UI | `MarkingPenaltyToastUI` / `RewardPenaltyLabelUI` / `AmbushNoteUI` | 빈칸 알림 / HUD "보상 −N%" / 전리품 창 "기습당해 골드 −N" |
| UI | `HideInWebBuild` | 웹(WebGL) 빌드에서 붙은 오브젝트를 끔 (ESC 메뉴 [게임 종료] — 브라우저 게임은 스스로 꺼질 수 없음) |
| UI | `BossGlowOutline` | 보스 드래곤 모양을 따라 빛나는 테두리 (`Shaders/UISilhouette`) |
| Localization | `GameLanguage` / `LanguageSettings` | 언어 종류(Korean·English) / 번역 표 CSV 연결·첫 실행 언어·PlayerPrefs 키 (`Settings/Localization`) |
| Localization | `LocalizationTable` / `Loc` | CSV를 읽어 키 → 한국어·English 사전 / 다른 스크립트가 글자를 가져오는 곳 (`Loc.GetOr`·`Loc.FormatOr`, 키가 없으면 한국어 원문) |
| Localization | `LanguageManager` | 지금 언어·언어 바꾸기·저장 (`Managers/Language`), 바꾸면 "언어 바뀜" 알림 |
| Localization | `LocalizedText` | 고정 문구 Text에 붙여 키의 글자로 바꾸기 (스크립트가 글자를 넣는 Text에는 안 붙임) |
| Localization | `LanguageSelectorUI` | [한국어] [English] 버튼과 지금 언어 강조 (`Prefabs/UI/LanguageSelector`) |
| Localization | `ILocalizedSource` / `LocKeyProviderAttribute` | 컴포넌트·데이터가 쓰는 키와 한국어 원문 알려 주기 (빠진 번역 검사용) |

## 에디터에서 수정하기

- **보드 크기**: `ForestBoard`의 Width / Height 변경 후 **"칸 다시 만들기"**
- **둥지 수 · 첫 칸 안전 · 고정 시드**: `ForestBoard`의 `NestPlacer`
- **완료 조건 (안전한 칸도 열어야 하는지)**: `Managers/Marking/NestMarkCounter`
- **보상 구간**: `Settings/MarkingRewardSettings`
- **커서 (스프라이트·크기·클릭 기준점)**: `Settings/PhaseCursorSettings`
- **드래곤 (이름·체력·그림·둥지 그림·울음소리)**: `Settings/Dragons/Dragon##_*`
- **드래곤 모션 (프레임·fps·흔들림)**: `Dragon##_*`의 [모션 프레임]·[비행 흔들림] / **드래곤별 위치·크기**: `Dragon##_*`의 [결투 둥지] 드래곤 발판 위치·결투 크기 배율 / **크기 배율·테스트 단축키**: `DuelScreen/Panel/DragonSide/Dragon`의 `DragonBattlerView`
- **결투 둥지 배경·발판 위치**: `Dragon##_*`의 [결투 둥지] (발판 위치는 배경 왼쪽 아래 = 0,0 비율)
- **재료 드랍 확률·개수**: `Dragon##_*`의 [재료 드랍표] / **재료 이름·아이콘·판매가**: `Settings/Materials/Mat##_*`
- **흔함 재료 보장**: `Managers/SwordHunt/LootRoller` / **전리품 문구**: `DuelScreen`의 `LootResultUI`
- **검사 동작 프레임·fps**: `Settings/Hero/HeroSpriteSet` / **숨쉬기·쓰러짐 시간·테스트 단축키**: `DuelScreen/Panel/PlayerSide/Hero`의 `HeroBattlerView`
- **검사 크기·위치 구도**: `Settings/DuelLayoutSettings` → [포켓몬 구도 적용] / **드래곤별 검사 반응**: `Dragon##_*`의 [플레이어 피격 반응]
- **드래곤 공격 뒤 검사 반응까지 시간**: `Managers/SwordHunt/DuelSession`
- **카드 결투 규칙 (체력·에너지·뽑기·손패 최대)**: `Settings/Battle/BattleRules` / **카드**: `Settings/Cards/Card_*` (이름·종류·코스트·그림·설명·효과·소멸·검사 동작·상점 가격) / **기본 덱**: `Settings/Cards/StarterDeck`
- **드래곤 행동 순서**: `Dragon##_*`의 [카드 결투 행동] / **행동 수치**: `Settings/Dragons/Actions/Act##_*`
- **손패 배치·마우스 올림·사용 방식**: `DuelScreen/Panel/Battle/Hand`의 `HandView` / **카드 모양**: `Prefabs/UI/Battle/CardView`
- **진행 시간·문구**: `Managers/Battle/CardBattleController`·`DragonTurn`·`Dragon/DragonActionExecutor`·`PlayerTurn` / **결투 테스트 버튼**: Play 중 `CardBattleController` Inspector 아래
- **다시 시작할 때 비우기**: `PlayerWallet` / `PlayerInventory` / `PlayerUpgrades` / `PlayerItemBag`
- **강화 (이름·아이콘·설명·능력·단계마다 오르는 양·최대 단계·단계별 가격)**: `Settings/Shop/Upgrades/Upgrade_*`
- **아이템 (이름·아이콘·설명·가격·재고·최대 보유)**: `Settings/Shop/Items/Item_*`
- **상점에 보일 강화·아이템과 순서, 판매 목록 재료 순서**: `Settings/Shop/ShopCatalog`
- **상점 문구·희귀도 색·확인 창 켜고 끄기**: `ShopWindow/Panel/Window/Pages/*Page`의 `Shop*ListUI` / **효과음·안내 시간**: `.../Window/Toast`의 `ShopToastUI` / **동전 아이콘**: `.../Window/Money`의 `ShopMoneyUI`
- **상점 테스트 (돈·재료 넣기, 강화 초기화)**: Play 중 `HUD Canvas/ShopWindow`의 `ShopWindowUI` Inspector 아래 버튼
- **강화 비용 (비늘 수·비늘 고르는 순서·카드 골드 단계당 증가)**: `Settings/Shop/UpgradeCostRules` / **카드별 +1 골드·단계당 증가량**: `Card_*`의 [카드 강화] / **체력 증가 가격 규칙·비늘 수·단계 제한 없음**: `Settings/Shop/Upgrades/Upgrade_MaxHealth`
- **에너지 강화 (증표 수·희귀 재료 시작 개수·단계마다 늘어나는 수·최대 단계)**: `Settings/Shop/Upgrades/Upgrade_MaxEnergy` / **스테이지별 에너지 증가 켜고 끄기**: `Settings/Stage/StageRules`
- **행운 (단계별 가격·최대 단계)**: `Settings/Shop/Upgrades/Upgrade_Luck` / **단계마다 오르는 확률·비늘 개수**: `Settings/Shop/LuckRules` / **드랍 테스트**: `Managers/SwordHunt/LootRoller` Inspector 아래
- **클리어 증표 (시작 개수·다시 시작할 때 비우기, 테스트 버튼)**: `Managers/ClearTokenWallet` / **클리어마다 주는 수**: `Managers/Stage/ClearTokenReward`
- **결투 승리 골드**: `Managers/SwordHunt/DuelWinGoldReward` / **카드 제거 가격**: `Managers/Shop/CardRemover`
- **카드별 강화 방식·최대 강화 단계·"에너지 N 필요" 설명 창 켜고 끄기**: `Card_*`의 [카드 강화]·[표시]
- **레몬 표시 실수 (기습 결투·빈칸 벌칙 수치, 예전 게임 오버 방식)**: `Settings/Stage/MarkingMistakeRules`
- **스테이지별 종별 체력·결투당 증가 끄기**: `Settings/Stage/StageRules`의 스테이지 덮어쓰기 (2스테이지)
- **숨결 입 위치**: `Dragon##_*`의 숨결 입 위치 / **숨결 크기·속도·타이밍·검사 쪽 지점**: `DuelScreen/Panel/BreathFX`의 `BreathEffectView`, `PlayerSide/BreathTarget`
- **전투 로그 (줄 색·최대 줄 수·펼치는 키)**: `DuelScreen/Panel/Battle/BattleLogPanel` / **기록 문구**: `Managers/Battle/BattleLog`·`CardEffectResolver`
- **아이콘 설명 문구**: `Settings/Battle/Tooltips/Status_*`·`DragonIntentTexts` / **나타나는 시간**: `UI/Tooltip Canvas`의 `TooltipUI`
- **화면 겹침·글자 넘침 찾기**: Play 중 `Dramon/점검 - 화면 겹침·글자 넘침 찾기` (Shift+F9) → Console·`Logs/Dramon_LayoutCheck.txt`
- **테스트 (고정 드래곤, 드랍 100%)**: `Managers/SwordHunt/DuelSession`의 [테스트] (에디터에서만)
- **나올 수 있는 드래곤 목록**: `Settings/Dragons/ForestDragonSpawnList`
- **등장 연출 시간·켜고 끄기·등장 메시지 문구**: `EncounterIntroSequence`
- **표시 문구**: 각 UI 컴포넌트 (`GameOverUI`, `PhaseNameUI`, `MarkingResultUI` 등)
- **HUD·창 위치와 크기**: Scene에서 `UI/HUD Canvas` 아래 오브젝트를 직접 이동

- **소리 (클립·크기·피치·최소 간격·동시 재생 수)**: `Settings/Audio/SoundLibrary` / **단계별 음악·징글·환경음**: `Settings/Audio/PhaseMusicMap`
- **소리 채널 크기 (전체·음악·환경음·효과음·UI)**: `Settings/Audio/DramonMixer` / **볼륨 기본값**: `Managers/Sound`의 `VolumeSettings`
- **어떤 이벤트에 어떤 소리**: `Managers/Sound/Hooks`의 각 `*SoundHooks` (키 이름) / **드래곤 울음·숨결**: `Dragon##_*`의 울음·숨결 소리
- **새 소리 넣기**: `Assets/Dramon/Audio` 아래에 키 이름으로 파일을 넣고 `Dramon/사운드 - 폴더에서 소리 자동 연결` (이미 연결된 칸은 덮어쓰지 않음)
- **소리 다시 만들기**: `Tools/AudioGen/sfx_recipes.py` (효과음) · `bgm_songs.py` (배경음악·환경음) — 원본은 `_AudioRaw/src`

- **번역 (영어 글자)**: `Assets/Dramon/Localization/Dramon_Strings.csv`의 `en` 칸 (아래 "번역 고치는 법") / **첫 실행 언어·저장 키**: `Settings/Localization/LanguageSettings`
- **번역 키 앞부분**: 데이터 에셋·UI 컴포넌트의 [번역] Loc Key (비워 두면 에셋 이름 · 기본 키). Inspector의 한국어 문구 칸은 원문이고, 화면에는 번역 표 글자가 나와요

Scene에 배치한 오브젝트와 Inspector 설정은 실행 중 스크립트가 덮어쓰지 않습니다.

### 에디터 메뉴 (`Dramon`)

| 메뉴 | 내용 |
| --- | --- |
| `1단계 - Forest Scene 만들기` | Forest Scene이 없을 때 처음 구성 (이미 있으면 아무것도 바꾸지 않음) |
| `기능 설치 - 도구 전환 (현재 Scene)` | (예전 방식) 도구 전환 기능 추가 |
| `기능 설치 - 레몬 표시 단계 (현재 Scene)` | 레몬 표시 단계 추가, 예전 도구 전환 오브젝트는 꺼 둠 |
| `기능 설치 - 드래곤 등장·결투 화면 (현재 Scene)` | 드래곤 데이터·등장 연출·결투 화면 추가 |
| `기능 설치 - 드래곤 비행 모션 (현재 Scene)` | 모션 시트 Import·4×3 자르기, 드래곤 10종 모션 프레임·기본값 연결, 모션 전용 자식(Dragon/Motion/Sprite) 추가 |
| `기능 설치 - 결투 둥지 배경·재료 드랍 (현재 Scene)` | 둥지 배경·재료 아이콘 Import·자르기, 재료 데이터, 드랍표, 전리품 창·재료 개수 HUD 추가 |
| `기능 설치 - 결투 검사·포켓몬 구도 (현재 Scene)` | 검사 시트 Import·자르기, HeroSpriteSet·DuelLayoutSettings, 드래곤 10종 피격 반응, PlayerSide/Hero·플레이어 체력 창 추가 |
| `기능 설치 - 카드 결투 (현재 Scene)` | 규칙·카드 13종·기본 덱·드래곤 행동 데이터, CardView Prefab, Managers/Battle, 결투 화면 손패·에너지·더미·턴 종료·체력 창 |
| `기능 설치 - v3 1단계 (결투 상태 효과·스테이지 데이터, 현재 Scene)` | 스테이지·보스·모드 데이터, 새 카드 2종·카드 강화 수치·보스 힌트, 상태 효과·의도 아이콘·떠오르는 숫자·모션 연결 (카드 결투가 없으면 먼저 설치) |
| `기능 설치 - v3 2단계 (스테이지 진행, 현재 Scene)` | 스테이지 진행·깨어난 둥지 고르기, 카메라 칸 크기 맞춤·이동, 스테이지 번호·클리어 창, 레몬 표시 보상 시간·결투 배율 연결 (v3 1단계가 없으면 먼저 설치) |
| `기능 설치 - v3 3단계 (상점 개편, 현재 Scene)` | 상점 탭을 재료 판매·카드 구매·카드 강화·덱(제거)·체력 증가로, 카드 구매·강화·제거 처리, 카드 한 줄 Prefab, 스테이지 클리어 창 [상점] (아이템 구매 탭은 숨김) |
| `기능 설치 - v3 4단계 (모드·보스, 현재 Scene)` | 기록 저장·보스전, 붉은 기운·보스 이름 띠(임시), 보스 힌트·모드 선택 화면(배경·제목 그림 칸)·엔딩·게임 오버 기록 창 |
| `기능 설치 - v3 정식 그림 (현재 Scene)` | v3 정식 그림 Import 설정·이펙트 시트 자르기, 레몬 폭탄·연막 구르기 카드 그림, 잠든 둥지, 클리어 띠·붉은 기운·이름 띠·모드 선택·엔딩 그림, 연타·필살 숨결 예고, 반사·무효 아이콘 연결, 분노·숨결 이펙트 오브젝트 추가 (임시 그림이거나 비어 있을 때만 바꿈) |
| `기능 설치 - ESC 일시정지 메뉴 (현재 Scene)` | 확인 창 Prefab, Managers/Pause, HUD Canvas/PauseMenu 추가, 위 막대 Restart 버튼 지우기 |
| `기능 설치 - 사운드 시스템 (현재 Scene)` | 믹서·소리 목록·단계별 음악 표, Managers/Sound(재생기·이벤트 연결), 일시정지 메뉴 볼륨 슬라이더 추가 |
| `기능 설치 - v4 전투 로그 (현재 Scene)` | 로그 한 줄 Prefab, Managers/Battle/BattleLog, 결투 화면 로그 창(접힘·펼침), 기록 쓰는 곳 연결 |
| `기능 설치 - v4 아이콘 설명 (현재 Scene)` | 상태·예고 설명 문구 데이터, 설명 창 Prefab·Tooltip Canvas, 상태·방어·예고 아이콘에 설명 연결 |
| `기능 설치 - v4 화면 겹침 정리 (현재 Scene)` | 보스 빛 테두리, 결투·숲·창 화면 배치 정리 (처음 설치 값 그대로일 때만 바꿈) |
| `점검 - 화면 겹침·글자 넘침 찾기 (Play 중, 지금 화면)` | 지금 화면에서 겹치는 UI·넘치는 글자를 Console·`Logs/Dramon_LayoutCheck.txt`에 적기 (Shift+F9) |
| `기능 설치 - v4 2차 1단계 (2스테이지 체력·연막 구르기·카드 문구)` | 2스테이지 종별 체력, 연막 구르기 너프, 상큼한 기운 문구, 상점 줄 설명 Best Fit |
| `기능 설치 - v4 2차 2단계 (숨결 이펙트: 드래곤 입 → 검사)` | 드래곤 10종 숨결 입 위치, PlayerSide/BreathTarget, 숨결 이펙트 연결 |
| `기능 설치 - v4 2차 3단계 (둥지 실수: 기습 결투·빈칸 벌칙)` | 실수 규칙 데이터, 기습 결투·빈칸 벌칙 처리, 보상 −N% 표시·빈칸 알림·기습 골드 안내 |
| `기능 설치 - v4 2차 4단계 (강화: 비늘 + 골드, 단계 제한 없음)` | 강화 비용 규칙, 카드 15종 +1 골드·단계당 증가량, 체력 증가 무제한·가격 규칙, 카드 강화 줄 Prefab Variant, 보유 비늘 합계 |
| `기능 설치 - v5 1단계 (드래곤·카드 밸런스, 강화 비용)` | 스테이지 공격·체력 배율, 바위 숨결, 카드 수치·코스트·강화 방식, 카드 제거 20 G, 체력 증가 골드만, 카드 강화 비늘 수, "에너지 N 필요" 설명 창 |
| `기능 설치 - v5 2단계 (에너지 3 고정·클리어 증표·에너지 강화)` | 스테이지별 에너지 증가 끄기, 에너지 강화 데이터, 클리어 증표 보관·보상, HUD 증표 칸·상점 보유 증표, 위 막대 칸 오른쪽 정렬, 탭 이름 "능력 강화" |
| `기능 설치 - v5 3단계 (행운 강화)` | 행운 규칙·행운 강화 데이터, LootRoller에 행운 연결, 능력 강화 탭 드랍 확률 표시 |
| `기능 설치 - v5 4단계 (동전 카드)` | 동전 카드 데이터, 카드 구매 목록에 추가, 상점 카드 줄 Prefab에 틀 + 그림 표시 |
| `기능 설치 - v5 5단계 (승리 골드·재료 전부 팔기)` | 결투 승리 골드, 전리품 창 골드 글자, [재료 전부 팔기] 버튼·확인 창 글자 |
| `기능 설치 - v5.1 1단계 (드래곤 슬레이어)` | 드래곤 슬레이어 코스트 3 고정·+1부터 피해 증가, 이 카드만 "에너지 N 필요" 설명 창 끔 |
| `기능 설치 - v5.1 2단계 (동전 카드 그림)` | 손패 CardView·상점 카드 줄 Prefab에 그림 배경·틀 덮개 추가 (그림 뒤가 비치지 않게) |
| `기능 설치 - v5.1 3단계 (에너지 강화 비용)` | 에너지 강화 희귀 재료 2·4·6 → 1·2·3 |
| `기능 설치 - 다국어 1단계 (기반·언어 선택·고정 문구)` | LanguageSettings·번역 표 연결, Managers/Language, 언어 선택 Prefab을 모드 선택 화면·ESC 메뉴에 배치, 고정 문구 Text에 LocalizedText (이미 있으면 그대로) |
| `Localization/빠진 번역 검사` | en 빈칸 · 쓰는데 CSV에 없는 키 · CSV에만 있는 키 (+ 한국어 원문과 다른 ko · 겹치는 키 · 자리 표시 차이)를 Console·`Logs/Dramon_LocalizationCheck.txt`에 |
| `Localization/글자 넘침 검사` | Play가 아닐 때: 고정 문구(한국어·English)와 카드 16종 이름·설명이 칸에 들어가는지. Play 중: 지금 화면의 모든 글자. Console·`Logs/Dramon_OverflowCheck.txt` |
| `Localization/저장된 언어 초기화` | 저장된 언어를 지워 다음 실행을 처음 실행처럼 (English) |
| `검증/산미 피해 계산표` | 카드 데이터를 실제 결투와 같은 계산으로 돌려 기대값과 비교 (산미 0·3·5·공포, 강화 단계, 공격력 강화) → Console·`Logs/Dramon_SourDamageTable.txt` |
| `사운드 - 폴더에서 소리 자동 연결` | `Assets/Dramon/Audio`의 파일을 이름으로 빈 소리 칸에 연결 (소리 목록 · 드래곤 울음·숨결 · 상점 안내 효과음) |
| `사운드 - 빈 소리 목록` | 아직 비어 있는 소리 칸을 Console에 출력 |
| `사운드 - 재생할 때마다 Console에 적기` | 켜면 소리가 날 때마다 한 줄씩 기록. 플레이를 멈추면 들린 소리 수·안 들린 목록 정리 (`Logs/Dramon_SoundPlayCheck.txt`) |
| `빌드 - itch.io 웹 WebGL (Builds 폴더)` | `Builds/WebGL`에 웹 빌드 + `Builds/Dramon_<버전>_WebGL.zip` (index.html이 맨 위). itch.io용 Gzip + Decompression Fallback, 웹 화면 기본값이면 1280×720, [게임 종료] 버튼에 HideInWebBuild. 끝나면 원래 플랫폼으로 되돌림 |
| `빌드 - 베타 Windows 64bit (Builds 폴더)` | Build Profiles에서 켜진 Scene으로 `Builds/Beta/Dramon.exe` 빌드 (버전은 Player Settings) |
| `포켓몬 구도 적용 (현재 Scene)` | DuelLayoutSettings 값을 PlayerSide·플레이어 체력 창에 써 넣기 (누를 때만) |
| `기능 설치 - 상점 (현재 Scene)` | 강화 4종·아이템 3종·상점 목록 데이터, 목록 줄 Prefab 3개, 강화·아이템 보관과 판매·구매 처리, 상점 창 추가, 상점 버튼 연결 |
| `Minesweeper/Build Minesweeper Scene` | 초기 지뢰찾기 프로토타입 Scene 구성 |

## 다국어 (한국어 / English)

- 언어는 **모드 선택 화면 오른쪽 위**와 **ESC 메뉴**에서 고릅니다. 누르는 즉시 열려 있는 화면 글자가 바뀌고, 게임 진행(보드·결투·골드·덱)은 그대로입니다.
- 처음 실행하면 항상 English. 고른 언어는 PlayerPrefs(`Dramon.Language`)에 저장돼 다음 실행에도 유지됩니다.
- 모든 글자는 번역 표 하나(`Assets/Dramon/Localization/Dramon_Strings.csv`, 열: `key` · `ko` · `en` · `note`)에서 옵니다. Unity 공식 Localization 패키지는 쓰지 않습니다.
  - `ko`는 원래 게임의 한국어 그대로, `note`는 쓰이는 곳
  - `{0}` `{1}`은 숫자·이름이 들어갈 자리, `{?1}` `{0b}` 같은 카드 설명 토큰은 `ko`와 `en`에 똑같이 둬야 합니다
  - `.one` / `.other`로 끝나는 키는 영어 단수·복수 (예: "Drew 1 card" / "Drew 5 cards")
- 용어집과 카드·드래곤·행동·재료·상태 효과·상점·모드 이름 대조표: `Assets/Dramon/Localization/Glossary.md`
- 이미 화면에 찍힌 전투 로그 줄과 위쪽 한 줄 알림은 처음 쓴 언어로 남고, 새로 나오는 줄부터 바뀐 언어로 나옵니다.

### 번역 고치는 법

1. `Assets/Dramon/Localization/Dramon_Strings.csv`를 엑셀로 엽니다.
2. 고칠 줄을 `key`나 한국어(`ko`)로 찾아 **`en` 열**만 고칩니다. (`key` · `ko`는 바꾸지 않기, `{0}` 같은 자리는 그대로 두기)
3. **CSV UTF-8 (쉼표로 분리)** 형식으로 저장합니다. (일반 "CSV"로 저장하면 한글이 깨집니다)
4. Unity로 돌아와 플레이합니다. Play 중에 저장해도 바로 바뀝니다.
5. 확인: `Dramon/Localization/빠진 번역 검사` (빈칸·자리 표시 차이) · `Dramon/Localization/글자 넘침 검사` (칸을 넘치는 글자, Play 중에는 지금 화면)

- 글자가 칸을 넘치면 먼저 영어를 짧게 고치고, 그래도 넘치면 그 Text만 Best Fit(최소 글자 크기 10)을 켭니다.
- 처음 실행 상태로 테스트하려면 `Dramon/Localization/저장된 언어 초기화`.

## 작업 기록

### 2026-12-01
- **v5 2단계: 에너지 3 고정 · 클리어 증표 · 에너지 강화**
  - 결투 최대 에너지는 스테이지와 관계없이 3 (`StageRules`의 스테이지별 에너지 증가 끔, 예전 값은 보관)
  - 클리어 증표: 스테이지 클리어마다 +1, HUD 위 막대 "증표 N"(마우스를 올리면 설명)·상점 "보유 증표 N"
  - 에너지 강화(최대 3단계 = 에너지 6): 증표 1 + 희귀 재료, 골드 없음. 상점 탭 이름 "체력 증가" → "능력 강화"
  - 고침: 스테이지 클리어 창의 다음 스테이지 에너지 글자가 강화 뒤 바로 바뀌게, 희귀 재료 미리보기 칸 넓히고 최대 3종 + "외 N종"
  - 고침: 16:10 화면에서 위 막대 재료 칸이 단계 이름 칸을 덮던 문제 → 상점·증표·재료 칸을 오른쪽으로 붙여 정렬 (처음 위치 그대로일 때만)
- **v5 3단계: 행운 강화** — 골드만 50 / 80 / 120 / 170 / 230 (최대 5단계), 단계마다 고급 +5%p · 희귀 +2%p, 2단계마다 비늘 최대 개수 +1. 일반·기습·보스 결투 드랍 모두 적용, 능력 강화 탭에 지금·다음 드랍 확률. `LootRoller` Inspector에 드랍 시뮬레이션 버튼
- **v5 4단계: 동전 카드** — 특수, 코스트 0, 이번 턴 에너지 +1(최대를 넘어도 됨), 소멸. +1(최대 단계)에서 카드 1장 뽑기 추가. 상점 60 G, 최대 2장
  - 카드에 "최대 강화 단계" 칸 추가 (0 = 제한 없음), 강화 탭에 "최대 단계" 표시
  - 카드 구매·카드 강화·덱 탭에서 완성 카드 그림이 없는 카드는 손패처럼 틀 + 그림으로 표시
  - 그림은 임시 (상점 골드 동전 아이콘). 정식: `Art/Battle/Cards/Composed/Card_Coin.png` 260×408, 특수 틀
- **v5 5단계: 골드 수급** — 드래곤을 이길 때마다 +20 G(전리품 창 "골드 +20"), 판매 탭 [흔함 재료 전부 팔기] → [재료 전부 팔기] (확인 창 [판다] [취소])
- **베타 빌드 0.9.3-beta (Windows 64bit)**: v5 전체 포함, `Builds/Dramon_0.9.3-beta_Win64.zip` (git 제외). 빌드에서 16:10 위 막대 겹침이 사라진 것 확인
- **v5.1 1단계: 드래곤 슬레이어** — 코스트 3 고정(강화해도 3, 이 카드만 "+1부터 수치"), 피해 20 → 21 → 22 …, 산미가 있으면 +10. 이 카드만 "에너지 N 필요" 설명 창 끔 (카드별 Inspector 칸 추가)
- **v5.1 2단계: 동전 카드 그림 비침 고침** — 틀의 그림 창이 투명하고 동전 그림 배경도 투명해서 뒤가 비쳤음 → 틀 → 단색 배경 → 그림 → 틀 덮개 순서로 (손패 `CardView`, 상점 `ShopCardRow` Prefab)
- **v5.1 3단계: 에너지 강화 비용** — 희귀 재료 2 · 4 · 6 → 1 · 2 · 3 (+ 증표 1씩). 시작 개수·단계마다 늘어나는 수는 `Upgrade_MaxEnergy` Inspector
- **플레이 확인**: 에너지 강화 3단계(희귀 1·2·3, 증표 1씩 빠짐, 6에서 "최대 단계"), 드래곤 슬레이어 +2까지 코스트 3·피해 20·21·22, 동전 카드가 손패·카드 구매·카드 강화·덱 탭에서 비치지 않음
- **베타 빌드 0.9.4-beta (Windows 64bit)**: v5.1 1~3단계 포함, `Builds/Dramon_0.9.4-beta_Win64.zip` (git 제외)
- **다국어 (한국어 / English)** — 화면에 나오는 모든 글자를 두 언어로. 번역 표 CSV 1개(`Localization/Dramon_Strings.csv`, 키 445개), 공식 Localization 패키지는 안 씀
  - 1단계 기반: `Scripts/Localization`(번역 표 읽기·`Loc`·`LanguageManager`·`LocalizedText`·`LanguageSelectorUI`), `Managers/Language`, 언어 선택 Prefab을 모드 선택 화면 오른쪽 위·ESC 메뉴(게임 종료 아래)에 배치, 고정 문구 Text에 LocalizedText. 첫 실행 English, 고른 언어 PlayerPrefs 저장, 누르는 즉시 열린 화면 갱신
  - 2단계 데이터: 카드·드래곤·드래곤 행동·재료·상태 효과·의도 설명·상점·모드·보스 데이터에 `locKey` 칸 (비우면 에셋 이름으로 키, 기존 에셋 파일·한국어 칸은 그대로). 손패·설명 창·의도·보스 이름 띠가 언어를 바꾸면 바로 바뀜
  - 3단계 실행 중 문장: 전투 로그·전리품·기습 안내·등장 연출·상점 5개 탭·확인 창·스테이지 클리어·엔딩·게임 오버·판 기록·레몬 표시 결과·빈칸 알림을 문장 단위 키로 (`{0}` 자리, 한국어 조사는 한국어일 때만, 영어 단수·복수 `.one`/`.other`)
  - 4단계 점검: 한국어·English 각각 모드 선택 → 레몬 표시 → 검 사냥 → 결투(손패·설명 창·의도·로그·산미 표시) → 전리품 → 상점 → 스테이지 클리어 → 보스전(이름 띠·분노) → 엔딩 · 게임 오버 · 무한 모드 확인, 결투·상점·결과 창이 떠 있는 중에 언어 바꾸기 확인. 빠진 번역 검사 0건, Console 에러 0건
  - 영어가 칸을 넘친 곳은 영어를 줄여서 해결 (판매 탭 희귀도 Com./Unc., 부족 안내 "Need …", HUD 증표 숫자만, 빈칸 알림·무한 모드 기록 문장 줄임). Best Fit 추가·패널 크기 변경 없음 (ESC 메뉴 창만 언어 줄 자리만큼 높이 250 → 282)
  - 새 메뉴: `Dramon/Localization/빠진 번역 검사` · `글자 넘침 검사` · `저장된 언어 초기화`. 용어집·고유명사 대조표 `Localization/Glossary.md`
- **산미 · 추가 피해 고침**
  - 레몬 폭발에 산미가 두 번 들어가던 것 고침: "산미 × 배수 (+ 추가 피해)"에 때릴 때마다 붙는 +산미까지 더해져 산미 5 → 10이 아니라 15였음. 이제 산미 × 배수 (+ 추가 피해)만 (공격력 강화·공포는 그대로 적용). `CardEffectResolver` [피해 규칙]에 "산미 비례 피해에도 +산미 더하기" 칸 (기본 끔)
  - 드래곤 슬레이어 +10이 보이게: 기록 "20 + 보너스 10 + 산미 3 = 33 피해", 떠오르는 숫자 "-33" 옆 "+10 +3" (공포가 있으면 실제로 늘어난 만큼 "+7")
  - 피해 계산을 `AttackDamageMath` 한 곳으로 모음 → 실제 피해·손패 설명·떠오르는 숫자·기록이 같은 값. 산미는 카드를 내기 시작할 때 값 (이번 카드가 준 산미는 이번 카드 피해에 안 들어감, 지금 카드들은 원래도 그랬음)
  - 기록: 레몬 폭발 "산미 3 × 2 = 6 피해", 공포가 있으면 "20 + 보너스 10 = 30 → 공포 22 + 산미 3 = 25 피해". 방어에 다 막힌 공격에는 "+3" 보조 숫자를 붙이지 않음
  - 검증 메뉴 `Dramon/검증/산미 피해 계산표`: 26개 경우 모두 일치. 플레이 확인: 드래곤 슬레이어 33(공포·방어 10 → 27, 17 들어감), 검 베기 9, 레몬 던지기 7, 레몬 폭발 10(공포 7), 연속 베기 공포 7 × 2, 산미 감소·상큼한 기운 그대로. 한국어·English 기록, Console 에러 0건
  - 번역 키 5개 추가 (`log.card.sourScaled` · `scaledBonusPart` · `upgradePart` · `slayerPart` · `subtotalPart`), 카드 수치·에셋은 그대로
- **웹 빌드 0.9.4-beta (WebGL, itch.io용)**: `Builds/Dramon_0.9.4-beta_WebGL.zip` (79.5 MB, git 제외). 다국어·산미 고침 포함
  - itch.io가 압축 헤더를 안 보내서 Gzip + Decompression Fallback, 웹 화면 기본 크기 1280×720, 템플릿 Default(전체 화면 버튼·로딩 막대)
  - 웹에서는 게임을 끌 수 없어 ESC 메뉴 [게임 종료]를 웹 빌드에서만 숨김 (`HideInWebBuild`, Windows 빌드·에디터는 그대로)
  - 메뉴 `Dramon/빌드 - itch.io 웹 WebGL (Builds 폴더)` 추가 (빌드 뒤 원래 플랫폼으로 되돌림)
- **베타 빌드 0.9.5-beta (Windows 64bit)**: 다국어(한국어 / English)·산미 피해 고침·웹 빌드 설정 포함, `Builds/Dramon_0.9.5-beta_Win64.zip` (98 MB, git 제외)

### 2026-11-30
- **v4 1차: 전투 로그 · 산미 피해 표시 · 연막 구르기 카드 · 아이콘 설명 · 화면 겹침 정리**
  - 연막 구르기 완성 카드 그림(`Card_SmokeRoll.png`)을 손패·상점·덱 어디서나 쓰도록 연결, 임시 표시 지움
  - 전투 로그 창: 결투마다 새로 시작, 턴 구분 줄, 줄 종류별 색, 평소 최근 3줄 → 클릭·L키로 전체 펼치기(자동 스크롤, 최대 300줄). 기존 한 줄 메시지도 같은 기록 사용
  - 산미로 늘어난 피해 보여 주기 (계산은 그대로): 떠오르는 숫자 옆 레몬색 "+N", 로그 "검 베기! 6 + 산미 3 = 9 피해"(공포·방어 막힘 포함), 손패 피해 숫자에 산미를 더해 레몬색
  - 상태·예고 아이콘에 마우스를 올리면 설명 창 (0.3초 뒤, 화면 밖으로 안 나감, ESC 메뉴가 열리면 닫힘). 문구는 상태별 데이터(`Settings/Battle/Tooltips`)
  - 화면 겹침 정리: 보스 붉은 기운 → 드래곤 모양 빛 테두리, 드래곤 방어를 체력 바 아래 상태 줄로, 메시지 창·로그 창·플레이어 체력 창·재료 칸·엔딩 그림 자리 정리, 겹침 점검 메뉴(Shift+F9)
- **v4 2차 1단계: 데이터·문구**
  - 2스테이지만 드래곤 체력 직접 지정 (폭풍 80 · 그림자 84 · 서리 84 · 화염 85 · 독늪 85 · 해류 86 · 숲 87 · 수정 88 · 황금 90 · 바위 90), 2스테이지는 결투마다 +5% 끔 (공격 배율·다른 스테이지는 그대로)
  - 연막 구르기 너프: 코스트 2 (강화해도 2), 강화(+1)하면 카드 1장 뽑기, 다음 드래곤 공격 1번의 피해만 무효 (숨결 상태 효과는 걸림, 방어·회복·강화 행동에는 안 쓰임)
  - 강화로 코스트가 낮아진 카드는 코스트 숫자 초록색, 상큼한 기운 문구 "내 턴 시작마다 / 산미 N 추가 / 소멸"
- **v4 2차 2단계: 숨결 이펙트** — 드래곤 입(종마다 입 위치)에서 검사 쪽으로 뿜어지게, 이펙트가 닿는 프레임에 검사 반응·피해. 크기·속도·타이밍은 `BreathEffectView` Inspector, 테스트 버튼 추가
- **v4 2차 3단계: 레몬 표시 실수 처리** — 게임 오버 대신 둥지를 열면 기습 결투(드래곤 선공, 이기면 골드 −50%·깨어난 둥지 −1·레몬 표시로 복귀), 빈칸에 레몬을 놓으면 칸이 열리고 골드 −20%·보상 −5% 누적. 예전 게임 오버 방식도 Inspector 선택지로 남김. 테스트: `StageProgress` [기습 결투 바로 시작]
- **v4 2차 4단계: 강화를 비늘 + 골드로, 단계 제한 없이**
  - 카드 강화: 비늘 3개(판매가 낮은 비늘부터) + 골드(카드별 시작 금액 + 단계마다 10), +2부터 카드별 단계당 증가량, 이름 "+N"
  - 체력 증가: 비늘 3개 + 골드 40 / 70 / 110 / 160 / 220 / 290 / 370 …, 모드별 최대 단계(일반 5)는 "단계 제한 없음"이 켜져 있으면 안 씀
  - 레몬 폭발: 공식이 "산미 × 배수 + 추가 피해"로 (카드 효과에 "추가 수치" 칸 추가), +2부터 "+ 추가 피해 N" 줄
  - 상점: 카드 강화 줄 Prefab Variant(`ShopCardUpgradeRow`), 다음 단계에서 바뀌는 숫자 "지금→다음", 모자란 비늘·골드 빨간색, 사용될 비늘 미리보기, 보유 비늘 합계, 판매 탭 "강화 재료"
  - 플레이 확인: 검 베기 +3까지(골드 90·100·110, 피해 9·10·11), 연막 구르기 +2 방어 줄, 연속 베기 +3, 드래곤 슬레이어 +2(코스트 2·피해 23), 레몬 폭발 +2(21 + 산미 5 = 26 피해), 체력 증가 6단계(최대 체력 110)
- **베타 빌드 0.9.2-beta (Windows 64bit)**: v4 전체 포함, `Builds/Dramon_0.9.2-beta_Win64.zip` (git 제외)
- **v5 1단계: 드래곤·카드 밸런스, 강화 비용**
  - 드래곤 공격 배율 1 · 1.0 · 1.1 · 1.15 · 1.2, 체력 배율 3~5스테이지 2.4 · 2.6 · 2.8, 바위 숨결 방어 무시 50% → 25%
  - 카드: 연속 베기 3 × 2, 질풍 구르기 방어 3, 강철 방패 방어 8, 레몬 폭발 산미 × 2. 상점 카드 11종 코스트 +1 · "+1은 코스트 −1, 수치는 +2부터", 시작 덱 4종 "+1부터 수치", 단계당 증가량 모두 1 (산미는 +3·+6·+9마다)
  - 카드 제거 항상 20 G, 체력 증가 골드만 40 · 70 · 100 · 130 …, 카드 강화 비늘 +1·+2는 1개 → 2단계마다 1개씩
  - 에너지가 모자란 카드에 마우스를 올리면 "에너지 N 필요" 설명 창

### 2026-11-29
- **사운드 시스템**: 믹서(전체 › 음악·환경음·효과음·UI), 소리 목록(SoundLibrary), 효과음·음악·환경음 재생기, 단계별 음악 표, 게임 이벤트 → 소리 연결, 일시정지 메뉴 볼륨 슬라이더 3개(저장됨)
  - 소리 파일 자동 연결 메뉴·빈 소리 목록, 처음 들어오는 소리 Import 설정 자동 적용(효과음 모노·Decompress On Load, 음악·환경음 Streaming)
  - 기존 스크립트에는 이벤트 알림만 추가 (게임 동작은 그대로)
- **소리 89개 준비·연결 (빈 칸 0)**: 효과음 79 · 배경음악 6 · 징글 3 · 환경음 1
  - 효과음: Kenney·OpenGameArt의 CC0 소리를 자르고 겹치고 피치·필터를 바꿔 만듦 (드래곤 10종 울음·숨결은 종마다 다른 재료), 일부는 합성 레이어 추가
  - 배경음악·징글: 스크립트로 직접 작곡·합성 (타이틀·레몬 표시·검 사냥·결투·보스·엔딩, 결투 승리·스테이지 클리어·게임 오버), 마디 단위 이음새 없는 루프
  - 밤 숲 환경음: CC0 바람 + 합성 돌풍·나뭇잎·귀뚜라미·먼 부엉이 (60초 루프)
  - 출처·라이선스·수정 내용: `Assets/Dramon/Audio/CREDITS.md` (CC-BY 없음), 다시 만들기: `Tools/AudioGen/`
- **플레이 확인**: 레몬 표시 → 검 사냥 → 결투 2번(바위·화염) → 상점 → 일시정지 → 게임 오버 2종까지 진행해 51개 소리가 제때 나는 것 확인, 콘솔 오류 없음
  - 확인 도구: 플레이를 멈추면 들린 소리 수와 안 들린 목록을 Console·`Logs/`에 정리
  - 게임에 해당 동작이 없어 안 나는 소리: SFX_Lemon_Remove(레몬 줍기 없음), SFX_Tool_Switch(도구 전환 꺼짐)
- **베타 빌드 0.9.1-beta (Windows 64bit)**: ESC 메뉴·사운드 포함, `Builds/Beta` + `Builds/Dramon_0.9.1-beta_Win64.zip` (git 제외), 이전 0.9.0-beta 빌드는 삭제
  - `Dramon/빌드 - 베타 Windows 64bit (Builds 폴더)` 메뉴 추가
- **ESC 일시정지 메뉴**: 다시하기 / 메인으로 / 게임 종료 (확인 창 Prefab 하나를 같이 씀). 레몬 표시·검 사냥·등장 연출·결투(내 턴·드래곤 턴)·상점·스테이지 클리어에서 ESC → 이어하기, 타이머 정지, 입력 차단, 다시하기·메인으로 동작을 확인함
  - Inspector 조절: 키(기본 ESC), 확인 창 사용 여부, 열지 않을 단계(게임 오버·엔딩)·화면(모드 선택), 버튼 글자·확인 문구, 배경 투명도, 일시정지 중 끌 스크립트 목록
- **위 막대 Restart 버튼 제거**: 다시하기는 ESC 메뉴로 옮김. 상점 버튼 위치 조정(Pos X −88 → −52)
- **베타 빌드 0.9.0-beta (Windows 64bit)**: 빌드에는 Forest Scene만 포함, 결과는 `Builds/Beta` (git 제외)
  - 주의: 이 빌드는 ESC 메뉴 추가 전 버전 (0.9.1-beta로 교체됨)
- **README: 키워드 게임 제작 설명 추가** — 동아리 랜덤 키워드 과제에서 뽑은 키워드(용·검·신)와 각 키워드를 게임에 담은 방식, 지뢰찾기와의 대응표

### 2026-11-28
- **v3 1단계: 카드 결투 2단계 + 스테이지·보스·모드 데이터**
  - 정한 것: 결투 2단계를 v3 1단계에 합침 / 드래곤 배율은 v3 규칙(스테이지 배율 × 같은 스테이지 결투마다 +5%), 예전 +6% 규칙은 `BattleRules`에서 꺼 둠(코드는 남김) / 카드 강화는 추천값 / 결투 중 아이템 칸은 만들지 않음
  - 데이터: `Settings/Stage/StageRules`(둥지·숲 크기·깨어난 둥지·에너지·뽑기·보상 시간·체력/공격 배율·클리어 골드, 1~3 스테이지 숲 크기는 5×5·6×6·7×7로 덮어씀), `Settings/Stage/BossRules`, `Settings/Modes/Mode_Normal`·`Mode_Endless`
  - 새 카드: 레몬 폭탄(특수 1, 피해 8 + 산미 2, 소멸, 70G) / 연막 구르기(방어 1, 다음 드래곤 공격 1번 무효, 소멸, 80G). 그림은 임시로 레몬 던지기·구르기 그림을 쓰고 카드의 `Temp Asset Note`에 적어 둠
  - 카드 15종 강화 수치(카드 종류 단위 "+", 강화 후 효과·코스트·가격) — 상점 강화 탭은 3단계에서
  - 상태 효과: 산미(공격마다 +산미 피해, 드래곤 턴 끝 1 감소), 화상(내 턴 끝 피해, 방어로 막음)·중독(방어 무시), 감전(에너지 −1)·빙결(뽑기 −1)·젖음(방어 −50%)은 한 턴, 공포(공격 −25%)·출혈(카드 낼 때마다 1 피해)은 내 턴 끝 1 감소
  - 피해 순서: 카드 피해 + 강화 → 공포 −25%(내림) → + 산미 → 드래곤 방어
  - 드래곤 숨결 상태·회복·강화(다음 공격 +), 반격 자세 반사, 연막 구르기 무효, 검사 카드 모션·피격·속성 반응, 드래곤 공격·피격 모션
  - 화면: 드래곤 다음 행동 아이콘 + 수치(드래곤 체력 숫자 아래), 상태 아이콘 줄(플레이어 체력 창 위, 드래곤 체력 창 아래 오른쪽), 떠오르는 숫자(피해 빨강·방어 파랑·회복 초록·상태 보라), 카드 설명 숫자는 최종값(오르면 초록·내리면 빨강), 강화 카드 이름 뒤 "+"
  - 체력 증가 강화가 결투 시작 체력에 더해짐. 에너지·뽑기 장수는 `StageRules`에서 (1 스테이지 = 3 / 5장)
  - 테스트: `CardBattleController` Inspector에 상태 효과 주기 버튼(화상·중독·감전·빙결·젖음·공포·출혈·드래곤 산미), `DragonScaling`의 Test Force Stage(배율 강제)
- **v3 2단계: 스테이지 진행**
  - 판 시작 = 1 스테이지. 스테이지마다 `StageRules` 값으로 숲 크기(5×5 → … 최대 24×16)·둥지 수(4 + 2씩)를 맞춤
  - 숲 칸: Scene에 놓인 칸이 그 크기와 같으면 그대로 쓰고, 다르면 칸 Prefab으로 실행 중에 `ForestBoard/StageTiles`를 만들고 Scene 칸은 잠시 숨김 (Scene 칸은 지우거나 옮기지 않음). `StageProgress`의 Apply Stage Board를 끄면 예전처럼 Scene 칸 그대로
  - 레몬 표시가 끝나면 깨어난 둥지(2 + (스테이지−1)÷2, 최대 6)를 무작위로 고르고, 나머지 둥지는 정화된 둥지 모습으로 끝 (검을 대도 반응 없음)
  - 깨어난 둥지의 드래곤을 모두 쓰러뜨리면 스테이지 클리어 창(새 단계 `StageClear`): 클리어 보상 30 × 스테이지 골드, 다음 스테이지 안내, [다음 스테이지]
  - 다음 스테이지로 가도 돈·재료·덱·강화는 그대로, Restart만 1 스테이지로
  - 최대 에너지·뽑기는 스테이지 값 (3/5 → 4/5 → 5/6 → 6/6 … 최대 10/8), 드래곤은 스테이지 배율 × 같은 스테이지 결투마다 +5%
  - 레몬 표시 보상 시간 = 칸 수 × 0.8 / 1.6 / 2.4초 (보상 금액은 `MarkingRewardSettings` 그대로)
  - 숲이 커지면 칸을 32px에서 최소 20px까지 줄이고(픽셀 퍼펙트 카메라 Assets PPU), 그래도 넘치면 방향키·WASD·마우스 휠로 카메라 이동
  - 화면: 위 막대 아래 왼쪽에 스테이지 번호(결투 중엔 숨김), 스테이지 클리어 창(그림 칸 Banner는 비어 있음 — 임시)
  - 테스트: `StageProgress`의 Test Start Stage, Inspector [스테이지 클리어]·[이 스테이지부터 다시 시작], `AwakenedNestPicker`의 Test Awakened Count
- **v3 3단계: 상점 개편**
  - 탭: 재료 판매 / 카드 구매 / 카드 강화 / 덱 / 체력 증가. 예전 아이템 구매 탭(BuyTab·BuyPage)은 숨김만 (켜면 다시 보임)
  - `ShopCatalog`에 카드 목록 추가(상점 카드 11종, 가격순). 강화 목록에서 검 단련·방패 보강·공격력 증가를 빼고 아이템 목록은 비움 (에셋·스크립트는 그대로)
  - 카드 구매: 카드의 Shop Price, 카드마다 최대 보유 수(Max Owned)까지. 산 카드는 바로 덱에
  - 카드 강화: 덱에 있는 카드 종류마다 "지금 → 강화 후" 설명·코스트, 강화 가격. 한 번 강화하면 덱의 그 카드 모두 "+"
  - 덱: 카드 종류·장수 보기, [제거]는 확인 창을 거쳐 1장 빼기. 가격 50골드부터 뺄 때마다 +25, 덱이 5장 이하면 못 뺌 (Restart하면 처음 가격·처음 덱)
  - 체력 증가: 단계당 +10, 최대 단계는 모드별 (일반 5, 무한 50 — `GameModeData`의 Max Health Upgrade Level)
  - 스테이지 클리어 창에 [상점] 버튼, HUD 상점 버튼도 클리어 창에서 열림. 상점을 닫으면 클리어 창으로 돌아옴
  - 스크립트: `CardPurchaser`·`CardUpgrader`·`CardRemover`(Managers/Shop), `ShopCardBuyListUI`·`ShopCardUpgradeListUI`·`ShopDeckListUI`(상점 페이지), `ShopCardRow`(Prefabs/UI/Shop/ShopCardRow)
- **v3 4단계: 모드와 보스**
  - 모드 선택 화면(`HUD Canvas/ModeSelect`, Play를 누르면 열림): [일반 모드] [무한 모드]. 무한 모드는 일반 모드를 클리어해야 열림 (잠긴 동안 흐린 버튼 + "일반 모드를 클리어하면 열려요"). 아래에 기록 표시
  - 기록 저장(`Managers/Stage/ProgressSave`, PlayerPrefs): 일반 모드 클리어 여부·최고 클리어 시간·마지막 보스, 무한 모드 최고 스테이지
  - 일반 모드 보스(`Managers/Stage/BossFight`): 판을 시작할 때 10종 중 1마리를 무작위로 보스로 정하고 이번 판 일반 결투에서 뺌 (DragonSpawnList 에셋은 그대로)
  - 3 스테이지부터 스테이지 시작 때 보스 힌트 (`DragonSpecies`의 Boss Hint, 위 막대 아래 가운데 4초)
  - 5 스테이지의 깨어난 둥지를 모두 정화하면 숲 가운데에서 보스전: 5 스테이지 값 × 체력 1.8·공격 1.2, 1.25배 크기, 붉은 기운(임시), 이름 띠 "숲의 주인 – ○○ 드래곤"(임시), 에너지 6
  - 체력 절반 아래에서 분노: 문구 + "분노!" + 기운이 진해짐, 행동 순서에 필살 숨결(숨결 피해 × 1.5, 상태 2배)을 더하고 바로 예고
  - 보스를 이기면 엔딩 화면(`HUD Canvas/Ending`): 쓰러뜨린 보스, 클리어 시간·최고 기록, 무한 모드 열림 안내, [모드 선택] [다시 하기]
  - 게임 오버 때 기록 창(`HUD Canvas/RunRecord`): 무한 모드면 도달·최고 스테이지, 일반 모드면 쓰러진 스테이지, [모드 선택]
  - 무한 모드: 보스 없음, 10종 모두 무작위, 스테이지 끝없음, 체력 증가 50단계까지
  - 테스트: `StageProgress` Inspector [보스전 바로 시작]·[골드 +500]·[무한 모드 잠금 해제]·[기록 지우기], `BossFight`의 Test Boss(보스 고정), `ModeSelectUI`의 Show On Start
- **v3 5단계: 마무리 (전체 흐름 테스트·에셋 목록)**
  - 시험용 임시 스크립트로 전체 흐름을 2번 끝까지 돌림 (실제 버튼에 클릭 이벤트를 보내서 누름, 오류 로그 0): 모드 선택(무한 모드 잠김) → 일반 1~5 스테이지 (레몬 표시 → 검 사냥 → 결투 → 클리어 → 상점 5개 탭에서 사고·강화·빼기) → 보스전·분노 → 엔딩 → 무한 모드 열림 → 무한 1~3 스테이지 → 4 스테이지 게임 오버 기록 → 일반 모드 게임 오버 기록. 덱 빼기는 따로 확인 (확인 창 → 50·75·100·125·150 G, 5장이 되면 버튼이 흐려지고 "덱이 너무 작아요"). 임시 스크립트는 지웠고, 테스트 기록(PlayerPrefs)도 지움
  - 고친 것: 보스(1.25배)의 날개·머리가 화면 위로 잘림 (10종 중 7종) → `DragonBattlerView`에 Lower When Enlarged(기본 1) 추가. 실행 중 크게 키운 만큼 드래곤(Dragon 오브젝트)을 아래로 내려서 위쪽 끝이 보통 크기 때와 같은 높이. 보통 결투(배율 1)는 그대로, 보스전이 끝나면 원래 자리로. Scene 배치는 건드리지 않음
  - 추가: 모드 선택 화면 그림 칸 `HUD Canvas/ModeSelect/Panel/TEMP_Background`(배경, 화면 전체)·`Panel/Window/TEMP_TitleLogo`(제목 그림 240×40). `ModeSelectUI`의 Background Picture·Title Picture·Title Label에 연결, 그림이 비어 있으면 숨기고 제목 그림을 넣으면 "Dramon" 글자를 숨김. `기능 설치 - v3 4단계`가 없을 때만 만듦
  - 테스트 중 본 것 (값·설정이라 고치지 않음): 2 스테이지부터 드래곤 체력이 크게 뜀 (`StageRules` 체력 배율 1 → 3, 46 → 145~164). 강화 없이 카드만 단순하게 쓰면 2~3 스테이지 결투마다 체력 35~40을 잃고 4 스테이지에서 쓰러짐 / 같은 드래곤이 연속으로 나올 수 있음 (`ForestDragonSpawnList`의 Avoid Same Twice In A Row 꺼짐) / 반격 자세(반사)·연막 구르기(무효)는 화면에 표시가 없음 / 보스를 이기면 전리품 창 → 엔딩 순서
  - 정식 그림·소리가 필요한 자리는 5단계 보고의 에셋 목록 표에 정리
- **v3 정식 그림 넣기 (Meshy 18장)**
  - 받은 그림(`Downloads/Meshy_images_20261128_222438`)을 마젠타 배경 빼기·자르기·크기 맞추기만 해서 새 파일로 넣음 (기존 그림은 바꾸지 않음). Import: Sprite, Point, 압축 없음, PPU 32
    - `Art/Battle/Cards/Art/CardArt_LemonBomb`(카드 그림 시트의 레몬 폭탄 칸)·`CardArt_SmokeRoll`, `Art/Battle/Cards/Composed/Card_LemonBomb`(비용 보석 안은 다른 카드처럼 레몬색으로 채움)
    - `Art/Battle/Cards/Icons/Icon_Intent_MultiHit`·`Icon_Intent_Finisher`·`Icon_Status_Reflect`·`Icon_Status_Negate`, `Art/Board/Nest_Dormant`(32×32, 아래 "DRAGON NEST" 글자는 잘라냄)
    - `Art/UI/UI_StageClear_Banner`·`UI_BossNameBand`(양끝 모양은 두고 가운데만 늘려 460×44)·`UI_Title_Logo`·`UI_Icon_Lock`·`UI_ModeSelect_BG`(640×360)·`UI_Ending_Picture`(520×160로 위아래 자름)
    - `Art/Battle/FX/FX_BossAura`, `FX_BossEnrage_Sheet`(4칸 128×128), `FX_Breath_Sheet`(5칸 160×120, 흰색 — 실행 중 속성 색을 곱함)
  - 정한 것: 연막 구르기 완성 카드(Meshy 그림 속 인물이 검은 닌자)는 넣지 않고 Composed Image를 비워 둠 → 기본 방어 틀 + 검사가 나오는 카드 그림으로 보임. 카드 그림 시트의 나머지 14칸(기존 카드의 새 버전)은 쓰지 않음
  - 새 칸: `ForestTileSpriteSet` Nest Dormant(잠든 둥지, 비우면 정화된 둥지), `DragonIntentUI` Finisher Icon·Boss Fight(필살 숨결 예고), `StatusIconsUI` Guard Source·Reflect Icon·Negate Icon(플레이어 줄에 반격 자세 반사량·연막 구르기 남은 횟수), `BossFight` Enrage Effect, `DragonActionExecutor` Breath Effect
  - 새 스크립트: `UIFramePlayer`(UI Image 프레임 재생, 한 번 보이고 숨김), `BreathEffectView`(숨결 때 드래곤 피격 반응별 색으로 숨결 재생, 색 목록은 Inspector)
  - 새 오브젝트: `DuelScreen/Panel/DragonSide/Dragon/EnrageFX`(분노 때 한 번), `DuelScreen/Panel/BreathFX`(드래곤과 검사 사이, 15° 기울임 — 위치·크기·각도는 Scene에서 바꿔도 됨)
  - 바꾼 값: 붉은 기운 `BossAuraView` Color 빨강 → 흰색(그림 색 그대로), 밝기 0.15~0.45 → 0.5~0.85 (분노 0.35~0.8 → 0.8~1), 이름 띠 `TEMP_Band`는 Simple·흰색. 임시 에셋 메모(Temp Asset Note)는 비움
  - Play로 확인: 모드 선택(배경·로고·잠금 → 클리어 뒤 잠금 사라짐), 잠든 둥지, 폭풍 드래곤 연타 예고, 새 카드 2장(손패·상점), 반사·무효 아이콘, 숨결 4색, 클리어 띠, 보스 기운·이름 띠·분노 이펙트·필살 숨결 예고, 엔딩 그림. 오류 로그 0. 테스트 기록은 지움
- **규칙 변경: 레몬을 놓은 둥지 모두와 결투**
  - 깨어난 둥지만 고르던 방식(나머지는 잠든 둥지로 끝)이 이미 클리어한 둥지처럼 보여 헷갈려서, 모든 둥지가 깨어나 결투하도록 바꿈: `Managers/Stage/AwakenedNestPicker`의 Use Awakened Count 끔 (켜면 예전 방식, 코드·`StageRules`의 깨어난 둥지 값은 그대로)
  - 결투 수 = 둥지 수 (1~5 스테이지 4·6·8·10·12, 일반 모드 전체 40번 — 예전 14번). 드래곤 배율은 같은 스테이지 결투마다 +5%라 뒤쪽 결투일수록 더 세짐
  - 스테이지 클리어 창 "다음: … 결투 N"이 Use Awakened Count에 맞게 나오도록 `StageClearUI`에 Nest Picker 칸 추가·연결 (`기능 설치 - v3 2단계`도 비어 있으면 연결)

### 2026-11-27
- **카드 결투 1단계** (임시 승패 버튼 → 실제 카드 결투)
  - 정한 것: Restart하면 산 카드도 비움 / 카드는 클릭·위로 끌기 둘 다 / 결투마다 체력 가득 / 카드 빼기 기능은 이번엔 없음
  - 규칙(`Settings/Battle/BattleRules`): 체력 50, 턴마다 에너지 3·5장 뽑기, 손패 최대 10. 방어는 내 턴 시작에 0, 드래곤 방어는 드래곤 턴 시작에 0
  - 기본 덱 10장(검 베기 4·방패 막기 4·레몬 던지기 1·구르기 1), 카드 데이터 13종(`Settings/Cards`), 드래곤 10종 행동(`Settings/Dragons/Actions`)과 체력(40~52)
  - 드래곤은 행동 목록을 순서대로 반복. 1단계에서는 할퀴기·연타·방어와 숨결 피해만 (숨결 상태·회복·강화·산미는 2단계)
  - 화면: 손패(부채꼴, 마우스 올리면 커짐, 클릭·위로 끌어서 사용, 에너지가 모자라면 흐리게), 에너지, 뽑을·버린 더미, 턴 종료, 플레이어 체력 창(막대·숫자·방어), 드래곤 체력 숫자·방어
  - 메시지 창은 손패 자리를 비우려고 위 가운데로 옮김 (Scene에서 다시 옮겨도 유지)
  - 임시 승패 버튼은 `DuelScreenUI`의 [테스트] 켜기에서만 보임 (에디터 전용)
- **상점 아이콘 교체**
  - 상점 아이콘 시트(분홍 배경)에서 배경을 투명하게 하고 글자를 뺀 아이콘 8개를 `Art/Items/Shop/Shop_*.png`로 잘라 넣음 (원본은 `ShopIcons_Sheet.png`)
  - 능력 강화 4종·아이템 3종 아이콘을 임시 카드 그림에서 새 아이콘으로 교체, 상점 돈 표시에 동전 아이콘 추가
  - `기능 설치 - 상점`은 아이콘이 비어 있거나 처음 넣은 임시 카드 그림일 때만 바꿈 (직접 고른 그림은 그대로)
- **플레이어 위치를 발판 가운데로**
  - 드래곤 10종의 플레이어 발판 위치를 발판 윗면 가운데로 다시 맞춘 뒤, 검사로 바꾸면서 0.03씩 위로 올림
- **결투 화면 플레이어를 검사(레몬 검사)로 교체**
  - 시트 A v2(마젠타 배경)를 투명 사본 `Hero_LemonSwordsman_Back_SheetA_v2.png`로 가공 (분홍 가장자리는 안쪽 색으로 채움), 예전 시트 A는 그대로 두고 쓰지 않음
  - 시트 A v2·B: Sprite Multiple, Point, 압축 없음, Max 2048, PPU 32, 4×4(256×256)로 다시 자르기, Pivot = 칸마다 발밑 가운데로 미세 조정
  - `HeroSpriteSet`(동작별 프레임·fps), `HeroReactionType`(속성 반응), `DuelLayoutSettings`(검사 위치·크기, 플레이어 체력 창 자리), `HeroBattlerView`(검사 프레임 재생)
  - 등장 슬라이드 인 중 걷기 → 도착하면 대기(3fps + 숨쉬기 1px), 승리 = 승리 자세(전리품 창까지), 패배 = 피격 → 쓰러짐을 잠깐 보여 준 뒤 게임 오버
  - 카드 결투에서 쓸 함수: PlaySlash / PlayBlock / PlayRoll / PlayLemonThrow / PlayLemonSqueeze / PlayHerb / PlayDrawCard / PlayHit / PlayDragonBreathReaction, 드래곤 공격 + 검사 반응 = `DuelSession.PlayDragonAttack()`
  - `DragonSpecies`에 플레이어 피격 반응 (화염·황금 화상, 숲·독늪 중독, 폭풍 감전, 그림자 공포, 서리 빙결, 해류 젖음, 바위 돌 맞음, 수정 결정 박힘)
  - 크기·위치는 요청에 따라 예전 뒷모습 플레이어와 같게 (키 약 64px, 드래곤별 작은 발판). `DuelLayoutSettings`의 Stand On Nest Platform을 끄고 [포켓몬 구도 적용]을 누르면 화면 앞쪽 큰 구도로 바꿀 수 있음
  - 플레이어 체력 창 자리(빈 틀, 꺼 둠): 오른쪽 아래, 메시지 창 바로 위
  - 테스트: `HeroBattlerView` 오른쪽 클릭 메뉴(모든 동작), Play 중 1 베기 / 2 방패 / 3 레몬 던지기 / 4 속성 반응 (겹치지 않게 드래곤 테스트 단축키는 꺼 둠)

### 2026-11-26
- **상점 (재료 판매 · 능력 강화 · 아이템 구매)**
  - 검 사냥 중 HUD 상점 버튼으로 열고 [닫기]·Esc로 닫음. 열려 있는 동안 새 단계 "상점" (보드·둥지 클릭 막힘)
  - 재료 판매: 1개 / 모두 / 흔함 재료 전부, 희귀 재료 모두 팔기는 확인 창
  - 능력 강화 4종 (검 단련 · 방패 보강 · 체력 증가 · 공격력 증가), 최대 5단계, 단계별 가격
  - 아이템 3종 (회복 약초 · 레몬 폭탄 · 연막 구르기), 재고·최대 보유 개수 설정 가능
  - 돈은 `숫자 G`로 표시, 거래마다 안내 문구 (효과음 칸은 비어 있음)
  - Restart 시 돈·재료·아이템·강화를 모두 비움
  - 강화·아이템 효과는 보관만 하고, 카드 결투 단계에서 `PlayerUpgrades.GetBonus` / `PlayerItemBag`으로 가져다 쓸 예정
- **드래곤 비행 모션 (프레임 애니메이션)**
  - 드래곤별 모션 시트 10장을 `Art/Dragon/Types/##_*/Dragon##_*_MotionSheet.png`로 복사·가공
    - 칸 테두리에서 시작하는 flood fill로 배경(검정·흰색·짙은 회색)만 투명하게, 몸과 날개 사이에 갇힌 배경도 제거
    - 오른쪽을 보는 칸만 좌우 반전 (원본에 이미 왼쪽을 보는 칸이 섞여 있어 칸마다 판단)
    - 4열 × 3행 자르기 (Fly_0~3 / Attack_0~3 / Hurt_0~1·Defeat_0~1), Pivot = 발밑 가운데, 비행 프레임 17칸은 몸 위치가 맞도록 Pivot 미세 조정
    - 확인용 `Art/Dragon/Types/_MotionPreview.png` (10종 Fly_0~3)
  - `DragonSpecies`에 모션 프레임·fps·비행 흔들림 추가, 드래곤별 성격에 맞는 기본값
  - 결투 화면 슬라이드 인부터 비행 모션 반복 + 위아래 흔들림 (정수 픽셀), 공격·피격은 한 번 재생 후 비행으로
  - 결투 승리 → 패배 모션(쓰러짐에서 멈춤) → 전리품 창 순서로 연결
  - 테스트: `DragonBattlerView` 오른쪽 클릭 메뉴(비행·공격·피격·패배), Play 중 1 공격 / 2 피격 / 3 패배
- **드래곤 위치를 둥지 안으로**
  - 드래곤 발판 위치를 둥지 안쪽 바닥(앞쪽)으로 다시 재고, 드래곤마다 결투 크기 배율(0.74~0.94)을 정해 날 때 화면 위로 잘리지 않게 함
  - 패배 프레임(Defeat_0·1)의 Pivot을 쓰러진 몸의 가운데·맨 아래로 맞춰, 쓰러지는 모습이 10종 모두 둥지 안에서 끝나게 함

### 2026-11-25
- **드래곤별 결투 둥지 배경**
  - 둥지 배경 10장을 `Art/Battle/Nests`로 복사 (Sprite, Point, 압축 없음, Max 2048)
  - 그림마다 드래곤 둥지·플레이어 발판의 윗면 가운데를 재서 `DragonSpecies`에 배경과 발판 위치 입력
  - 등장 연출 중 화면이 검게 덮인 동안 배경을 바꾸고, 드래곤·플레이어를 그 발판 위치로 슬라이드 인
  - 숲으로 돌아오거나 게임 오버·다시 시작이면 기본 배경과 Scene 배치 위치로 복귀
- **승리 시 재료 드랍**
  - 재료 아이콘 시트의 검은 배경을 투명하게 만든 사본을 만들고 아이콘 30개로 자름
  - 재료 데이터 `MaterialData` 30개, 드래곤별 드랍표(흔함 80% / 보통 40% / 희귀 10%) 작성
  - 같은 재료가 여러 개 나올 수 있게 함 (흔함 1~3, 보통 1~2, 희귀 1)
  - 전리품 창 + 드랍 메시지, [확인]을 누르면 숲으로. 인벤토리에 쌓고 HUD에 "재료 n개" 표시
  - Restart를 누를 때만 돈·재료를 비우고, 게임 오버만으로는 유지

### 2026-11-23
- **설계 변경: 레몬 표시 → 검 사냥 → 상점**
  - 예전 R키 도구 전환(레몬 ↔ 검)은 지우지 않고 꺼 둠 (`ToolSwitcher`의 Switching Enabled 끔, 관련 오브젝트 비활성)
- **레몬 표시 단계 구현**
  - 왼쪽 클릭 = 칸 열기, 오른쪽 클릭 = 레몬 놓기. 굴이 아닌 칸에 레몬을 놓거나 굴을 직접 열면 게임 오버
  - 완료 조건: 굴을 모두 레몬으로 표시 + 안전한 칸 모두 열기
  - 경과 시간 측정, 시간 구간별 보상금(60초 100 / 120초 70 / 180초 40 / 그 이상 20) → 플레이어 지갑
  - 완료 창, 게임 오버 창, 봉인된 굴(Nest_Revealed + Lemon_Ground) 표시
  - 단계별 커서 (레몬 → 검), 창이 떠 있을 때는 일반 커서
  - HUD: 레몬 카운터(남은 굴 수), 경과 시간, 단계 이름, 상점 버튼(검 사냥 단계에서만 활성)
- **드래곤 등장 시스템 구현**
  - 드래곤 10종 그림 추가, `DragonSpecies` 10종·`ForestDragonSpawnList`·`NestSpriteSet` 10종 데이터 작성
  - 검으로 봉인된 굴을 고르면 드래곤 등장: 번쩍임 → 화면 전환 → 슬라이드 인 → 색 복귀 → 체력 막대만 표시 → 메시지
  - 결투 화면(배경·발판·드래곤·플레이어·체력 창·메시지 창)을 Scene에 배치, 결투 결과는 임시 버튼
  - 검 커서 그림(`Cursor_Sword`) 교체

### 2026-11-22
- **Dramon 기획 반영 및 1단계 완료**
  - 기존 지뢰찾기 구현을 검토해 Dramon 구조로 옮겨 확장하기로 결정
  - `Assets/Dramon` 아래에 숲 보드(`ForestBoard`, `ForestTile`, `NestPlacer`, `ForestTileSpriteSet`) 작성
  - `Forest.unity` Scene 구성: 숲 칸 Prefab 81개, Pixel Perfect Camera, HUD(9-slice 창, 버튼 Sprite Swap)
  - 숲 타일·숫자·경고 표식·둥지 에셋 연결, 마우스 올림(Hover) 표시
- **도구 전환 기능 추가 (레몬 ↔ 검)** — 2026-11-23 설계 변경으로 현재는 꺼 둠
  - R키(Input Action)로 도구 전환, 결투 중 전환 차단
  - 도구 모양 커서(UI Image)와 전환 연출, 창 밖·결투 중에는 일반 커서
  - 왼쪽 아래 도구 표시 HUD (아이콘 + "R: 도구 바꾸기")
  - 도구 + 칸 종류별 결과 처리 분리 (레몬 두기 / 둥지 봉인 / 검 헛손질 / 결투 시작)
  - 둥지 상태 추가: 결투 중(Nest_Active 프레임 반복), 봉인·정화(Nest_Purified)
  - 점수 시스템: 레몬 사용·검 헛손질 감점
  - 카드 결투 전까지 쓰는 임시 결투 패널 ([결투 승리] / [결투 패배])
  - 재시작 단축키를 없애고 Restart 버튼으로만 재시작

### 2026-11-21
- GitHub 저장소 연결 및 첫 커밋 (Unity `.gitignore` / `.gitattributes` 추가)
- README 작성

### 2026-11-18
- Unity 6.6 2D URP 프로젝트 생성
- 지뢰찾기 프로토타입 제작
- Scene·Inspector에서 직접 편집할 수 있는 구조로 재작성
  - 보드·칸을 Scene 오브젝트와 Prefab으로 배치, 스프라이트를 PNG 에셋으로 저장
  - 스크립트를 역할별(Board / Game / UI)로 분리
  - 보드 재생성·난이도별 카메라 저장 에디터 도구 추가

## 개발 원칙

- 맵 · 캐릭터 · 카메라 · UI 등은 Scene / Hierarchy에 실제 오브젝트로 배치하고, 반복되는 오브젝트는 Prefab으로 만든다.
- 플레이를 눌러야 나타나는 방식으로 만들지 않는다. 자동화 스크립트를 쓰더라도 결과는 Scene / Prefab으로 저장한다.
- 스크립트는 에셋별·기능별로 나누고, 하나의 스크립트는 하나의 역할만 맡으며 이름만 보고 기능을 알 수 있게 짓는다.
- 조절할 값은 Inspector에 노출하고, 필요한 값에는 한국어 Tooltip을 단다.
- 예전 기능은 바로 지우지 않고 Inspector 토글이나 비활성으로 꺼 둔다.
- Art 폴더의 임포트 설정과 파일 이름은 바꾸지 않는다.
