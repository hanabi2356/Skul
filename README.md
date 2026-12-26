# 개요
프로젝트 명 : Skul 모작<br>
개발 기간 : 2026/05/02 ~ <br>
사용된 엔진 : Unity 6.3<br>

# 기능
**Input**<br>
이동 : 방향키<br>
대시 : Z<br>
점프 : C<br>
공격 : X<br>
스킬 : A,S<br>
상호작용 : F<br>
인벤토리 : TAB<br>
교체 : Space<br>



# Architecture<br>
**InputSystem**<br>
- PlayerInput을 GlobalInputManager라는 빈 오브젝트에 넣어 관심사를 분리<br>

**DataManagement(이전 방식)**<br>
- Data파일은 csv파일을 파싱하여 관리<br>
- EditorUtility.SetDirty를 사용하여 물리적 디스크에 저장<br>
- AssetDatabase를 사용하여 에셋을 코드를 사용하여 자동 생성<br>

**공용 Singleton**<br>
- DataManager, SoundManager등을 만들 때 Singleton을 적용하여 만들거기 때문데 코드의 중복을 막기 위해 공용 스크립트 제작<br>

**FSM패턴**<br>
- FSM패턴을 상태별 스크립트를 만들어 상태별 스크립트 내부에서 상태를 전환하는 로직을 구성하여 PlayerBase의 코드가 비대해지고 GodClass가 되는것을 방지함<br>
- PlayerBase Awake에서 상태 스크립트들을 미리 캐싱하여 매번 new를 하여 생기는 메모리 부담을 줄인다<br>
- Enum형도 같이 선언하여 Boolean형식 대신 사용하여 불필요한 Boolean형식 선언을 방지<br>

**LabelAttribute**<br>
- 변수 명은 개인적인 견해가 많이 들어가기 때문에 LabelAttribute를 이용하여 한글로 인스펙터에 노출시켜 어떤 거에 대한 변수인지 기획자에게 명확히 인지 시킨다<br>

**맵 정보 저장**<br>
- 모든 맵 파일을 무거운 prefab원본을 저장하기 보다는 prefab을 직렬화 하여 json 파일로 저장하여 용량을 최소화함<br>
- 런타임 중 맵 로드 시에 역직렬화를 하여 tilemap이 있는 prefab을 직접적으로 참조하지 않고 json파일을 참조하여 맵 로드 시 기존 prefab 파일 오염 방지<br>
- 맵 정보를 추출하기 전에 맵의 유효성을 검사하는 코드를 추가하여 맵 파일의 데이터 무결성을 보장한다<br>
- 원본 맵을 만드는 prefab의 레이어를 기능 별로 나누어서 맵에 대한 데이터가 단일 레이어로 묶이는 것을 방지하고 파일을 열였을 때의 가독성을 보장함<br>
- 맵의 정보를 파일로 들고 있기 때문에 개발 파트를 거치지 않고 기획 파트에서 바로 추가 및 수정을 지원한다<br>

**MVP 패턴**
- mvp 패턴을 적용하여 데이터를 받아오는 view와 오브젝트에게 필요한 데이터는 model로 관리함으로 써 관심사를 분리해 model의 데이터 오염을 막는다<br>
- presenter/controller라는 view와 model을 중개 하는 객체를 두어 view와 model이 서로 간섭하는 것을 방지한다<br>
- controller는 순수 C# 클래스로 구성하여 불필요한 Component를 줄였다<br>

**Zenject**
- Zenject를 도입한 이유는 크게 3가지 이다.
  - 싱글톤의 한계 극복이다. 싱글톤은 Static으로 선언하여 어디에서든 접근이 가능하여 오염될 가능성이 있고 코드 또한 스파게티 코드가 될 우려가 있기 때문이다.
  - Find 계열 함수에 대한 비용 문제이다. FindAnyObject 함수가 추가되면서 기존보다는 비용 문제가 개선되었다고 할지라도 작동 원리는 Scene에 배치되어 있는 모든 Object를 검사하는 것이기 때문에 시간 복잡도는 O(N)이 나오지만 Zenject를 활용해 의존성을 주입하면 탐색에 대한 비용이 0에 가깝기 때문이다.
  - 초기화 순서를 보장하기 위해서 이다. Unity에서는 Awake/Start 호출 순서 문제로 NullReferenceException을 방지하기 위함이다. Zenject에는 Initialize함수를 별도로 제공하는데 이 함수는 Unity의 Awake보다 먼저 호출되어 초기화에 대한 순서를 보장할 수 있다.
- 사용 함으로써 얻는 이점
  - 낮은 결합도와 높은 유연성: 인터페이스 기반 설계로 특정 클래스 구현 변경 시 다른 코드에 미치는 영향 최소화
  - 코드 재사용성 증가: 모듈화된 바인딩 구조로 기능 단위의 재사용 및 교체가 용이
  
**Addressables**
- Addressables 사용 이유
  - 게임에 필요한 모든 에셋을 빌드에 직접 포함시키지 않고 필요한 시점에 동적으로 로드 및 해제하기 위해 사용한다. 만약 사용하지 않으면 인스펙터에 할당을 하여 로드 하여야 하는데 이렇게 되면 사용하지 않는 Prefab과 혼동이 올 수도 있고 일일이 찾아서 인스펙터에 할당을 해야하기 때문에 불편 하기 때문이다.
  - Addressables를 사용하면 Prefab을 포함한 csv, json파일 등등을 외부 서버에 올릴 수 있게 돼서 메모리 및 빌드 용량을 최적화 시킬 수 있다. 그리고 외부 서버에 올려두면 업데이트를 하더라도 갱신된 정보를 Addressables를 이용해 서버에 올려두면 변경된 부분에 대한 용량만 받으면 패치가 되기 때문에 유저들이 매 업데이트마다 대용량의 다운로드를 할 필요가 없어진다.
  
- AssetBundle 대신 Addressables를 사용한 이유
  - 기존의 AssetBundle도 좋은것은 맞으나 관리에 있어서 큰 불편함이 있기 때문이다. AssetBundle은 다른 두 대의 번들이 동일한 데이터를 참조할 때 종속성을 수동으로 처리하지 않으면 파일의 크기가 불필요하게 증가 하지만, Addressables는 에디터가 자동으로 분석하여 에셋 간의 종속성을 관리해준다.
  - 에셋의 실제 물리적 위치나 번들 파일명이 변경되어도 주소(Addressables Name / Key)만 변경되지 않는다면 코드를 수정하지 않아도 되기 때문이다.
  - 메모리 해제를 AssetBundle에 비해 간소화 시켰기 때문이다. Addressables는 번들의 참조 카은팅을 시스템 내부에서 처리하므로 해제로직 없이도 안전하게 메모리를 관리할 수 있다. 
- 사용 시 얻는 이점
  - 비동기 로딩의 코드를 표준화 하여 코드를 일관되고 깔끔하게 관리할 수 있게된다.
  - 로컬 에셋 로딩과 원격 에셋 로딩 간의 전환이 설정 변경만으로 가능하여 라이브 서비스 대응에 용이하다.
  - 에셋의 생명주기와 참조 카운트가 시각적으로 관리되어 메모리 누수 위험이 감소한다

**ObjectPool**
- ObjectPool을 사용한 이유는 빈번한 객체 생성/파괴를 짧은 주기 동안 대량으로 생성되고 파괴되면서 메모리 할당 비용과 GC 부하가 지속적으로 증가하기 때문. 그리고 작은 동적 할당(new)으로 인해 GC 오버헤드로 인한 프레임 드랍 및 메모리 파편화 현상이 발생하기 때문.
- ObjectPool을 사용함 으로써 얻는 이점은 크게 2가지로 볼 수 있다.
  - GC 오버헤드 최적화: 객체를 파괴하는 대신 풀에 반환하여 재사용 함으로써 GC 호출 빈도를 크게 감소
  - 생성 및 메모리 할당 비용 절감: 초기화 시점에 필요한 만큼의 객체를 미리 생성해 두고 재활용하여 런타임 시점의 메모리 할당 오버헤드를 제거

**Spread Sheet To Sqlite DB**
- 도입 이유
  - 기존에는 스탯·아이템 데이터를 CSV로 관리하고 데이터 종류별 임포터로 ScriptableObject를 생성했으며, 적 스탯은 이를 다시 JSON으로 추출해 사용했다.
  - CSV는 수정할 때마다 프로젝트 파일을 열고 저장소에 올려야 팀원이 확인할 수 있었다. Spread Sheet는 권한만 있다면 어디서든 수치를 확인 및 수정할 수 있어 접근성이 높고, 변경 내용이 팀원에게 바로 공유된다.
  - 데이터 종류마다 임포트를 따로 실행해야 해서 일부 데이터의 갱신이 누락될 수 있었다. 현재는 버튼 한 번으로 모든 탭을 하나의 DB 파일로 만들어 누락 가능성을 줄였다.
- 데이터 흐름
  - Google Spread Sheet => Apps Script로 탭 목록 조회 => 탭별 CSV 다운로드 => 검증 및 타입 변환 => GameData.db 생성 => 게임 시작 시 로드 및 캐싱
  - CSV는 시트 데이터를 내려받는 중간 형식으로만 사용하며 프로젝트에 파일로 저장하지 않는다.
- 사용 방법
  1. Spread Sheet에서 수치를 수정한다.
  2. Unity 메뉴의 Tools > Build GameData에서 Web App URL과 Spreadsheet ID를 확인하고 Build GameData를 실행한다.
  3. 갱신된 StreamingAssets/GameData.db를 저장소에 올린다.
- 시트 작성 규칙
  - 탭 이름이 테이블 이름이 되며, `_`로 시작하는 탭은 제외된다.
  - 첫 번째 행은 `이름:타입` 형식으로 작성한다. (예: `maxHP:int`, 지원 타입: int, float, string)
  - 첫 번째 컬럼은 ID(Primary Key)이며 비어 있거나 중복될 수 없다.
- 데이터 무결성
  - 헤더 형식, 타입, 빈 값, ID 중복을 검사하고 오류가 난 탭과 위치를 표시한다.
  - 오류가 하나라도 있으면 DB를 갱신하지 않는다. DB는 임시 파일에 트랜잭션으로 작성하고 성공했을 때만 교체하여 기존 데이터를 보호한다.
- 런타임 로드
  - GameDataRepository가 DB를 읽기 전용으로 한 번 열어 EnemyStatData, SkulStatData, ItemsData를 Dictionary에 캐싱하고, 이후에는 DB에 접근하지 않는다.
  - Zenject의 ProjectContext에 등록하여 Player, Enemy, Item이 같은 저장소를 주입받아 사용한다.
- 한계
  - 시트 수정 후 Build GameData를 실행해야 게임에 반영된다.
  - 새로운 테이블이나 컬럼을 게임에서 사용하려면 DTO와 로드 코드도 추가해야 한다.

# 수정사항 or 버그<br>
- TraceCamera 이동시 Player에 잔상이 생기는 현상 수정하기<br>
- 점프 후 OneWayPlatform에 걸쳤을 때 겹쳐져서 안내려 오는 현상<br>
  <img width="722" height="405" alt="image" src="https://github.com/user-attachments/assets/bab5a854-db86-44db-a74b-160302eff513" />
- 특정 상황에서 AttackState로 고정되는 버그(원인은 아직 모름)<br>

- StoreScene에서 플레이어가 움직일 때 인풋이 들어가도 Move에 대한 값이 변경되지 않는 현상



# 해결된 버그
- <img width="965" height="42" alt="image" src="https://github.com/user-attachments/assets/26e28207-3e76-423a-a364-9ba29893379e" />
  - 해결한 방법: OnDestory => OnDisable로 변경
- GazeVector의 x가 -1일 때 DownArrow를 누르면 GazeVector의 x가 +1로 변경됨<br>
  - 해결한 방법: GazeVector를 MoveInput의 x값이 0이상일 때만 수정하도록 변경
- **런타임 중 혹은 플레이 종료 시 Presenter Object가 파괴되는 버그<br>**
- StoreScene에서 아이템 Reroll을 하면 HUD에 Item의 Price가 나오지 않는 현상
- 
# 해야 할 일<br>
**진행중:보스 제작<br>**

~~- Player 리팩토링(6월29일 ~ 7월 5일)~~ 7월 12일 완료<br>
~~- Enemy 행동 로직 및 FSM(7월 6일 ~ 7월 19일)~~ 8월 17일 완료<br>
~~- 전투 시스템(7월 20일 ~ 7월 21일)~~ 8월 23일 완료<br>
~~- 오브젝트 만들기(후 순위)<br>~~
~~- UI 만들기(7월 22일 ~ 7월 28일)<br>~~
  ~~- Pause UI버튼에 기능 바인딩 하기<br>~~
 ~~- 장비 장착 UI 만들기<br>~~
~~- 재화 시스템(7월 29일 ~ 7월 30일)<br>~~
~~- 아이템 시스템(7월 31일 ~ 8월 1일)<br>~~
~~Data DB연동~~
- 스테이지 시스템(스폰 위치, 클리어 여부)<br>
- 실제 빌드 시 맵을 랜덤으로 불러 올 수 있는 맵 로더 로직<br>
    1. 실제 맵 구성도 (일반 맵 => 일반 맵 => 상점 => 중간 보스 => 일반 맵 => 스테이지 최종 보스)<br>
- QA용 Cheat/Debug Tool(맵 즉시 클리어, 스테이지 강제 이동, 재화 강제 추가...)<br>
~~- 현재 데이터를 관리하는 CSV 파일을 Google 시트로 옮긴 후 로드하는 코드 추가~~

# Class Diagram
- [https://lucid.app/lucidchart/48678b1b-6ea4-42b7-8a84-4a580e97bc66/edit?viewport_loc=-1773%2C-916%2C2690%2C1357%2C8Fl9sWhwAIUX&invitationId=inv_3435e6d8-a0d4-40ea-a246-153f193e9eb5]
 
# 피드백
xml 적용<br>
NormalEnemy load시 맵에 배치를 하되 플레이어를 기준으로 영역 밖에 있는 NormalEnemy의 Active를 false로 설정하여 연산부하를 줄인다<br>
AI를 이용한 TileMap 제작 툴 만들기<br>
보스 제작 시 제작된 패턴을 가지고 AI에게 학습을 시키고 새로운 패턴 1가지를 생성 시키기<br>
FSM teplate화<br>
Addressables 구글 드라이브 같은 곳에 올려놓고 로드하는 로직<br>
stat data관리 csv=>json 보다는 csv 자체를 바로 로드 하도록하고 csv도 db혹은 구글 드라이브에 올려두고 로드 하는 방식으로 변경<br>
ppt에 프로젝트별 목록 추가<br>
# 사용된 외부 툴 및 Unity Package
- zenject
- Addressables
- Microsoft.Data.Sqlite 8.0.34
- NuGetForUnity
- Google Apps Script
