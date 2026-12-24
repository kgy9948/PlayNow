# CouchOn

(옛 이름: PlayNow · Formerly PlayNow)

**원격 플레이 · 휴대용 게임기를 위한 PC 콘솔 홈.** UMPC · 레트로이드 · AYN · 앤버닉 같은 기기에서 이 PC 를 원격으로 할 때(또는 TV 앞에서), 게임패드 하나로 게임 고르기 · 메뉴 · 글자 입력 · 설정까지 합니다.

🌐 https://kgy9948.github.io/CouchOn/ · ⬇ [릴리스](https://github.com/kgy9948/CouchOn/releases/latest)

## 기능
- **콘솔 홈** — 최근 게임 · 바로 가기 · 라이브러리(Steam · Epic 자동, 직접 추가) · 설정. LB/RB 로 탭, A 선택, B 뒤로.
- **가이드 메뉴** (가이드 버튼 짧게 · Back + Start) — 게임으로 돌아가기 · 화상 키보드 · 볼륨 · 밝기 · 해상도 · 이 게임 키 맵핑 · 열린 창 · 스크린샷 · 게임 닫기 · 전원. 가이드 꾹 = 홈.
- **화상 키보드** (Back + Y) — 한글 두벌식 조합 · 영어 · 기호. B 지우기 · X 띄어쓰기 · Y 대문자 · LS 한/영 · RT 입력.
- **키 맵핑** — 데스크톱 마우스 모드(스틱 = 마우스, A = 클릭)와 게임별 프로필(패드를 지원하지 않는 게임을 키보드 · 마우스로). 동작 종류는 GripOn 과 같음.
- **원격 플레이** — Sunshine · Apollo · Parsec 연결 감지 → 홈 자동 열기, 원격 중 잠들지 않기, 기기 화면에 맞춘 해상도와 끝나면 되돌리기, Sunshine · Apollo 앱 목록에 CouchOn 등록(해상도 자동 맞춤 + 바로 홈).
- **실행 방식** — 실행 안 함 · 로그인하면 자동 실행 · 관리자 권한으로 자동 실행 · 서비스(부팅부터: 로그인 전 잠금 화면 · UAC 확인 창에서도 패드로 마우스 · 화상 키보드로 PIN 입력). 서비스용 exe 는 관리자만 쓸 수 있는 ProgramData 에 복사해 씁니다.
- **성능 · 호환** — 바꾸기 전 값을 저장해 두는 원격 플레이 최적화, 게임 호환 모드(CouchOn 이 게임에 끼어드는 것을 줄임 · 경고 두 번). 안티치트를 속이는 기능은 넣지 않습니다.

## CLI
```
couchon home | guide | keyboard     # 열기
couchon res 1280x800@60             # 해상도 (Sunshine 준비 명령용)
couchon res restore
couchon status
couchon selftest                    # 한글 조합 · 버튼 조합 · 키 맵핑 시험
```

## 앱 성격
| 항목 | CouchOn |
|---|---|
| 관리자 권한 | X (선택: 관리자 · 서비스 방식, Sunshine 등록 · 일부 최적화는 그때 물음) |
| 자동 실행 | O (선택: 로그인 · 관리자 권한 · 서비스(잠금 화면부터)) |
| NowDock 실행 · 관리 · 업데이트 | O |
| 자체 자동 업데이트 | O |
| CLI | O |

## 빌드
`dotnet build CouchOn.csproj -c Release` (.NET Framework 4.8). 시험: `CouchOn.exe selftest`.

## English
CouchOn is a PC console home for remote play and handhelds. With just a gamepad you can pick games (Steam, Epic and your own), use a guide menu (volume, brightness, resolution, windows, screenshot, power), type Korean or English on an on-screen keyboard, and map the gamepad to keyboard and mouse. It detects Sunshine, Apollo and Parsec sessions, opens the home automatically, matches the resolution to the device and restores it afterwards. It can start as a service from boot, so the gamepad works as a mouse with an on-screen keyboard on the lock screen and UAC prompts. Reversible performance tuning and a game compatibility mode are included. MIT License.
