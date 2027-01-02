# (kor) Warhammer: Vermintide 2

Warhammer: Vermintide 2(워해머: 버민타이드 2, Steam)를 한국어로 즐기기 위한 비공식 **한글 덧자막** 프로그램입니다. **대사 자막과 스킬 설명을 한글로 보는 용도**이며, 화면에 나온 영어를 읽어 같은 자리에 한글을 띄웁니다.

**[내려받기 (v1.2.10)](VT2_Korean_Overlay.zip)** (열린 화면에서 "Download raw file"을 누르세요)

![대사 자막](images/subtitle.jpg)
![대사 자막](images/subtitle2.jpg)
![여는 영상](images/intro.jpg)
![임무 목표](images/objective.jpg)

### 임무를 불러올 때 나오는 설명도 한글로
게임은 임무 설명을 한 줄씩 위로 흘려보내지만, 덧자막은 첫 줄이 보이면 **전체 글을 한 번에** 띄워 둡니다. 맵을 훑는 장면이 끝나고 화면이 어두워지면 3초 뒤에 사라집니다. 아래쪽 도움말도 한글로 나옵니다.

![불러오기 화면에서 임무 설명 전체를 한글로 보여 준다](images/story.jpg)
![맵을 훑는 장면에서도 그대로 남아 있다](images/story2.jpg)

### 스킬 설명을 볼 때는 F9, 잘 안 되면 F8
대사와 임무 목표는 저절로 한글로 나옵니다. **`F9`는 탤런트나 무기의 설명을 읽을 때만 켜고, 다 읽으면 다시 눌러 끄세요.** 영어가 남거나 이상하면 **`F8`** 을 누르세요. `F9`가 꺼져 있어도 `F8`만 누르면 함께 켜집니다.

![F9로 본 탤런트 화면. 스킬 설명이 한글로 나온다](images/talent.jpg)
![F9로 본 스킬 설명](images/skills.jpg)
![F9와 F8을 쓰기 전과 후](images/skill.jpg)

(위의 두 그림은 게임 안에서 그대로 찍은 것이고, 바로 위의 전후 비교는 게임 캡처를 이 프로그램에 넣어 만든 것입니다. 숫자가 든 설명은 한글로 바뀌기까지 몇 초 걸리거나 영어로 남기도 합니다.)

![F9로 본 무기 설명](images/tooltip.jpg)
![제목 화면의 단축키 안내](images/keys.jpg)

## 왜 덧자막인가
창작마당의 [비공식 한글패치](https://steamcommunity.com/sharedfiles/filedetails/?id=2430437198)는 승인을 받지 못해 모드 서버(Modded Realm)에서만 쓸 수 있습니다. Fatshark는 2023년 2월 [포럼 답변](https://forums.fatsharkgames.com/t/75529)에서 승인할 수 없다고 밝혔습니다. 그래서 모드도 파일 수정도 아닌, 게임 밖에서 도는 프로그램으로 만들었습니다.

## 작동 방식
화면에 나온 영어를 읽고, 게임 위에 띄운 별도의 창에 한글을 보여 줍니다. 안티치트가 막는 게임 파일 변조, 메모리 접근, 코드 주입을 하지 않는 방식이며, 공식 서버에서 안티치트를 켠 채로 해 보았을 때 걸리지 않았습니다. Fatshark와 관계없는 비공식 프로그램입니다.

## 쓰는 법
1. 창작마당 [비공식 한글패치](https://steamcommunity.com/sharedfiles/filedetails/?id=2430437198)를 구독해 내려받습니다. **실행기의 MODS에서 켤 필요는 없습니다.** 이 프로그램이 번역문을 읽어 오는 데만 씁니다. 없어도 돌아가지만, 새로 번역한 문장만 한글로 나옵니다.
2. 내려받은 `VT2_Korean_Overlay.zip`의 압축을 풀고, 생긴 `VT2_Korean_Overlay` 폴더를 **게임 폴더에 통째로 붙여 넣습니다.** 게임 폴더는 Steam에서 버민타이드 2를 오른쪽 단추로 눌러 **속성 > 설치된 파일 > 로컬 파일 탐색**을 누르면 열립니다. 폴더 하나를 옆에 놓을 뿐, 원래 있던 게임 파일은 바꾸지 않습니다.

   ![설치된 파일에서 로컬 파일 탐색을 누르고, 열린 폴더에 VT2_Korean_Overlay 폴더를 붙여 넣는 그림](images/place.png)

3. 게임 설정에서 언어는 **영어**, 화면은 **테두리 없는 전체 화면(Borderless)** 또는 창 모드로 두고, **자막(Subtitles)을 켭니다.**
4. `VT2KoreanOverlay.exe`를 실행하고 게임을 합니다. 순서는 상관없습니다. "Windows의 PC 보호" 창이 뜨면 "추가 정보 > 실행"을 누릅니다. 서명이 없는 프로그램이라 나오는 경고입니다.

| 키 | 하는 일 |
|---|---|
| (자동) | 대사, 영상 자막, 임무 목표, 임무 설명을 한글로 표시 |
| `F9` | **스킬 설명을 볼 때** 켜고, 다 보면 다시 눌러 끔. 탤런트와 무기 설명의 영어를 지우고 그 자리에 한글을 씀 |
| `F8` | **잘 안 되면** 처음부터 다시 번역. `F9`가 꺼져 있으면 함께 켬 |
| `F7` | 대사 자막 켜기/끄기 (v1.2.4까지는 `F10`이었는데, 게임의 매칭 취소 키와 겹쳐 옮겼습니다) |
| `F6` | **지금 떠 있는 한글만 닫기.** 임무 설명이 화면을 가리거나 글이 남아 있을 때 누릅니다. 다음에 나오는 새 글은 그대로 한글로 나옵니다 |

제목 화면이 뜨면 오른쪽 위에 "한글패치 적용됨"과 단축키, 켜짐/꺼짐이 나옵니다. 이 안내가 없으면 프로그램이 켜져 있지 않은 것입니다. 키를 누를 때도 지금 상태(ON/OFF)를 같은 자리에 잠깐 보여 줍니다. 자막은 켜진 상태로 시작합니다. 단축키는 게임 창이 앞에 있을 때만 듣습니다. 임무 설명이 나오는 동안에도 같은 자리에 단축키 목록이 보입니다. 장비와 탤런트 창에서는 맨 위 빈 자리에 `F9 한글로 보기`라고 짧게 알려 줍니다.

### 어떻게 보여 주나
- **영어 자막보다 화면을 더 가리지 않습니다.** 영어가 쓰던 줄 수와 자리를 지키고, 넘치면 글자를 줄입니다. 무작위 대사로 재 보니 가린 넓이가 영어 자막과 거의 같습니다(v1.1은 약 1.8배).
- **틀린 한글보다 영어가 낫다고 보고 만들었습니다.** 어느 문장인지, 숫자가 맞는지 확실하지 않으면 영어로 둡니다. 그래서 F9 화면에는 영어가 조금 남거나 숫자가 든 줄이 조금 늦게 바뀔 수 있습니다. 그럴 때는 `F8`을 눌러 보세요.
- 스트랭글러, 블랙랫, 스톰버민, 질럿처럼 고유한 이름은 뜻으로 풀지 않고 소리를 살렸습니다.

### Steam에서 게임과 함께 켜기
**1) 덧자막의 주소를 복사합니다.** 게임 폴더에 넣은 `VT2_Korean_Overlay` 안의 `VT2KoreanOverlay.exe`를 오른쪽 단추로 눌러 **경로로 복사**를 고릅니다. 따옴표까지 붙은 주소가 한 번에 복사됩니다. (윈도우 10에서는 `Shift`를 누른 채 오른쪽 단추를 누르세요.)

![VT2KoreanOverlay.exe를 오른쪽 단추로 눌러 경로로 복사를 고르는 그림](images/path1.png)

**2) Steam에 붙여 넣습니다.** 라이브러리에서 버민타이드 2를 오른쪽 단추로 눌러 **속성 > 일반**을 열고, 맨 아래 **실행 옵션** 칸에 붙여 넣습니다. 그 뒤에 **한 칸 띄우고** `%command%`를 적습니다.

![Steam 속성의 일반 화면, 맨 아래 실행 옵션 칸에 한 줄을 넣은 모습](images/steam.png)

다 적으면 이런 모양입니다. **게임을 Steam 기본 위치(C 드라이브)에 설치했다면 아래 줄을 그대로 복사해 붙여 넣어도 됩니다.**

```
"C:\Program Files (x86)\Steam\steamapps\common\Warhammer Vermintide 2\VT2_Korean_Overlay\VT2KoreanOverlay.exe" %command%
```

**"경로로 복사"가 안 보이면: 속성에서 위치와 파일 이름을 합치기**

파일을 오른쪽 단추로 눌러 **속성**을 열고, **위치**와 **파일 이름**을 `\`로 잇습니다. 화면에 따라 `\`가 `₩`로 보이지만 같은 글자입니다.

![속성 창의 위치와 파일 이름을 합치는 그림](images/path2.png)

이제 Steam에서 "플레이"를 누르면 덧자막이 켜지고 이어서 게임이 실행됩니다. 게임 exe를 바꾸지 않으므로 업데이트해도 그대로입니다. 새 버전은 같은 폴더에 덮어쓰면 됩니다. 전에 다운로드 폴더에 풀어 쓰던 분은 그대로 써도 됩니다. **폴더를 옮기거나 지우려면 실행 옵션부터 지우세요.** 그대로 두면 게임이 켜지지 않습니다.

**게임을 끄면 덧자막도 스스로 꺼집니다.** 실행 옵션으로 켰다면 게임과 실행기가 모두 끝나고 10초쯤 뒤에(게임을 켜지 않고 실행기만 닫았다면 30초쯤 뒤에), 직접 켰다면 게임 창이 사라지고 5분 뒤에 꺼집니다. 실행기(PLAY를 누르는 창)가 떠 있는 동안은 시간을 세지 않으므로 천천히 시작해도 됩니다. 스스로 꺼지는 것은 실제 게임으로 확인했고, 실행 옵션 방식도 이 순서 그대로 해서, 공식 서버로 게임을 켰다 끄는 것까지 확인했습니다. 게임을 끄고 18초 뒤에 Steam이 게임이 끝난 것으로 처리했습니다.

여러 번 켜도 덧자막은 하나만 돕니다. 나중에 켠 것은 조용히 물러납니다.

끝내려면 작업 표시줄 오른쪽의 아이콘을 오른쪽 단추로 눌러 "끝내기"를 고릅니다.

실행할 때 붙일 수 있는 옵션: `--size 1.2`(자막 크기), `--second`(게임 화면이 아니라 두 번째 모니터에 한글을 표시).

## 알아두기
- 윈도우 10/11에 들어 있는 글자 인식 기능을 씁니다. 영어나 한국어의 "광학 문자 인식"이 설치되어 있어야 하며, 한국어 윈도우에는 보통 들어 있습니다.
- 윈도우 10에서는 창 캡처 때문에 게임 가장자리에 노란 테두리가 보일 수 있습니다.
- 한글과 영어가 번갈아 깜빡이던 문제: v1.2.8까지는 창 캡처가 한 번만 실패해도 자막을 지웠다 그리는 방식으로 바뀌어 깜빡였습니다. v1.2.9부터는 창 캡처를 다시 시도하고, 그래도 안 되면 깜빡이지 않는 다른 방법 두 가지를 차례로 씁니다. 실제 윈도우 10에서는 아직 확인하지 못했습니다. 계속 깜빡이면 `%LOCALAPPDATA%\Vermintide2KoreanOverlay\error.log` 파일을 Issues에 올려 주세요.
- 끝난 자막이 화면에 남지 않게, 읽기가 멈추거나 오류가 나면 몇 초 안에 스스로 지웁니다(v1.2.9).
- 화면을 읽는 방식이라 자막이 조금 늦게 뜨고, 배경이 밝거나 글자가 작으면 놓치기도 합니다. 채팅, 다른 플레이어 이름, 그림 속 글자는 옮기지 않습니다.
- 윈도우 11, 1920×1080에서 주로 확인했습니다. 16:10(1440×900), 21:9(1840×788), 5:4(1200×960), 1280×720 창에서도 탤런트 화면이 나오는 것을 보았습니다. 임무 설명은 16:9와 16:10에서만 실제로 확인했습니다. F9는 글자를 계속 읽으므로 CPU를 더 씁니다. 설명을 볼 때만 켜고 전투 중에는 꺼 두세요. 이상한 곳은 Issues에 스크린샷으로 알려 주세요. 다른 사람의 이름은 가려 주세요.
- 창작마당 한글패치에 없는 문장 21,564개를 새로 번역했습니다. 새 번역은 Claude로 했으며 사람이 전체를 감수하지는 않았습니다. 화자를 알 수 없는 짧은 대사는 말투가 어긋날 수 있습니다.
- 2026년 12월 현재 Steam판에서 만들었습니다. 게임이 업데이트되어 문장이 바뀌면 그 문장은 영어로 남을 수 있습니다.

## exe가 걱정된다면
소스는 [`src`](src) 폴더에 모두 있고, 저장소를 내려받아 Git Bash에서 `build.sh`를 실행하면 Windows에 들어 있는 C# 컴파일러로 직접 만들 수 있습니다.

| 파일 | 하는 일 |
|---|---|
| `App.cs` | 게임 창의 위치를 찾고, 별도의 투명 창에 한글을 그림. 단축키, Steam 실행 옵션, 자동 종료 |
| `Capture.cs` | 윈도우의 공식 창 캡처 기능(Windows.Graphics.Capture)으로 게임 창의 그림을 받음 |
| `Reader.cs` | 윈도우 글자 인식으로 영어를 읽고 줄을 이음 |
| `Scene.cs` | F9 화면 번역. 영어 획만 지우고 같은 크기와 색으로 한글을 씀. 툴팁처럼 방금 바뀐 곳을 먼저 읽음 |
| `Matcher.cs` | 읽은 영어와 게임 문장을 대조해 한글을 찾고 숫자를 채움 |
| `GameText.cs`, `Zstd.cs` | 게임과 창작마당 한글패치의 문장표를 **읽기만** 함 |

- 인터넷 접속, 레지스트리 쓰기, 시작 프로그램 등록, 관리자 권한 요구가 없습니다. 레지스트리는 Steam 설치 경로를 읽기만 합니다.
- 화면은 저장하거나 보내지 않습니다. `%LOCALAPPDATA%\Vermintide2KoreanOverlay`에 불러온 문장 수(`last.log`)와 오류(`error.log`)만 적습니다.

| 파일 | SHA-256 |
|---|---|
| `VT2_Korean_Overlay.zip` | `588dc3605d0f09c2048f3560c8dabc018659e9a9a4559059c274b53a041f6260` |
| `VT2KoreanOverlay.exe` | `5497ed88dbe5bec838226ee1be1bd14db6726cafc250ad6e391c59a2618b9b24` |

## 제거
Steam 실행 옵션에 적은 줄을 지우고, 프로그램을 끝낸 뒤 폴더를 지웁니다. 게임에는 되돌릴 것이 없습니다.

## 저장소 구성
- `src/`, `build.sh`: 소스와 빌드
- `korean_extra.tsv`: 새로 번역한 문장, `korean_fix.tsv`: 기존 번역을 바로잡은 문장, `korean_terms.tsv`: 소리를 살릴 고유 명칭
- [`GUIDE.md`](GUIDE.md): 인물별 말투와 용어, [`PROMPTS.md`](PROMPTS.md): 만든 방법

## 글꼴과 권리
글꼴은 송명(Song Myung)입니다([SIL Open Font License 1.1](fonts/OFL-SongMyung.txt)). 게임의 원문과 창작마당 한글패치의 번역문은 들어 있지 않으며, 각자의 PC에 설치된 파일에서 읽습니다. 기존 번역의 공은 비공식 한글패치 제작진에게 있습니다. Warhammer와 Vermintide는 소유자의 상표이며 이 프로그램과 관련이 없습니다.

## 한국어 패치 목록
- [Field of Glory II (필드 오브 글로리 2)](https://github.com/moonhosang/kor-Field-of-Glory-2)
- [Field of Glory II: Medieval (필드 오브 글로리 2: 미디블)](https://github.com/moonhosang/kor-Field-of-Glory-2-Medieval)
- [Sengoku Jidai (전국시대 - 필드 오브 글로리)](https://github.com/moonhosang/kor-Sengoku-Jidai)
- [Sonic Adventure DX (소닉 어드벤처 DX)](https://github.com/moonhosang/kor-Sonic-Adventure-DX)
- [Super Mega Baseball 4 (슈퍼 메가 베이스볼 4)](https://github.com/moonhosang/kor-Super-Mega-Baseball-4)
- [Wizardry 8 (위저드리 8)](https://github.com/moonhosang/kor-Wizardry-8)
- [Stranger of Sword City (스트레인저 오브 소드 시티)](https://github.com/moonhosang/kor-Stranger-of-Sword-City)
- [Mordheim: City of the Damned (모드하임: 저주받은 자들의 도시)](https://github.com/moonhosang/kor-Mordheim)
- [METAL GEAR SOLID V: THE PHANTOM PAIN (메탈기어 솔리드 V: 더 팬텀 페인)](https://github.com/moonhosang/kor-Metal-Gear-Solid-V)
- [Warhammer: Vermintide 2 (워해머: 버민타이드 2)](https://github.com/moonhosang/kor-Warhammer-Vermintide-2)
- [Heroes of Might & Magic III - HD Edition (히어로즈 오브 마이트 앤 매직 3 HD)](https://github.com/moonhosang/kor-Heroes-3-HD)
- [Mary Skelter Finale (신옥탑 메리스켈터 Finale)](https://github.com/moonhosang/kor-Mary-Skelter-Finale)
- [XenoShyft (제노쉬프트)](https://github.com/moonhosang/kor-XenoShyft)
- [Heroes of Might and Magic III (히어로즈 오브 마이트 앤 매직 III)](https://github.com/moonhosang/kor-Heroes-of-Might-and-Magic-III)
