# PlayNow 변경 기록 · Changelog

## 1.3.0 (2026-12-17) — 실행 대상 · Host 업데이트 · 소리 복구 · Launch targets, Host update, sound restore
- **원격 게임패드 수정**: 폰에 연결한 패드가 PC 에서 Xbox 패드로 잡혀 홈 · 게임에서 바로 동작 (PlayNow Host 0.1.4). PlayStation 으로 고른 패드(DualShock 4)도 PlayNow 홈에서 읽음.
- **"앱이 없다" 오류 수정**: 해상도 맞추기 단계가 실패해도 실행이 막히지 않고, apps.json 의 모든 앱에 uuid 를 넣고 저장 전에 검사.
- **소리 출력 장치 복구**: 스트리밍이 끝나거나 PlayNow 를 끝낼 때, 기본 출력이 가상 스피커(Steam Streaming Speakers)에 남아 있으면 원래 스피커로 되돌림. 설정 창 › PlayNow Host 에 경고 · 'PC 스피커' 고르기.
- **전원 메뉴**: 런처만 닫기 (PlayNow 는 계속) · 런처 + 프로그램 닫기 · 런처 다시 시작 · 런처 + 프로그램 다시 시작 · PC 다시 시작 · 컴퓨터 종료. 잠금 외에는 모두 한 번 더 확인.
- **PlayNow Host 업데이트**: 설정 창 › PlayNow Host 에 설치된 버전 · 최신 버전 · '업데이트 확인' · '업데이트' (파일 크기 · SHA-256 확인, 실패하면 되돌림, 스트리밍 중에는 안 함). 시작할 때와 하루 한 번 자동 확인. 0.1.4 미만에서는 Windows 확인 창 1번.
- **폰 앱 업데이트 요청**: 연결된 폰에 업데이트를 알리도록 요청.
- **Xbox 모드 실행 대상**: 폰에서 'Xbox 모드'를 고르면 Windows 전체 화면 환경으로 전환 (Windows 11 24H2 이상).
- **부팅 화면**: 시작 중 화면이 바빠도 끝으로 건너뛰지 않고, 연 버튼을 떼는 것만으로는 닫히지 않음.
- **가이드 창**: 열 때 흰 화면이 번쩍이지 않음.
---
- Remote gamepads now show up as Xbox pads on the PC (PlayNow Host 0.1.4); PlayStation-type pads (DualShock 4) are read by the PlayNow home too.
- Fixed "app not found": a failing resolution step never blocks a launch; every app in apps.json gets a uuid and the file is checked before saving.
- Puts the PC speaker back when a stream or PlayNow ends and Windows was left on Steam Streaming Speakers; warning and speaker picker in Settings › PlayNow Host.
- Power menu: close launcher only, close launcher + program, restart launcher, restart launcher + program, restart PC, shut down — each asks once more (except Lock).
- PlayNow Host update: installed vs latest, check and update (size and SHA-256 checked, rollback on failure, never mid-stream); checks at start and daily. Hosts older than 0.1.4 need one Windows prompt.
- Ask the phone to update; Xbox mode launch target (Windows 11 24H2+); boot screen no longer skips to the end; no white flash when the Guide opens.

## 1.2.0 (2026-12-17) — 스트리밍 소리 · Streaming sound
- **스트리밍 소리**: 스트리밍할 때 소리가 나는 곳을 고름 — 폰에서만 · PC 기본 출력 장치 · PC 의 다른 출력 장치 · PC 와 폰 둘 다. 설정 창 › PlayNow Host, 홈 설정 › 원격. PlayNow for Android 와 같은 설정(Host 에 저장)이고, 스트리밍 중에 바꾸면 바로 적용됩니다. PlayNow Host 0.1.3 이상 필요.
- Streaming sound: choose where the sound plays while streaming (phone only, PC default device, another PC device, or both), shared with PlayNow for Android and applied at once mid-stream. Needs PlayNow Host 0.1.3+.

## 1.1.1 (2026-12-17) — 끊김 없는 탭 전환 · Seamless tabs
- 홈에서 LB · RB 로 탭을 바꿀 때 위 줄 · 배경은 그대로, 내용만 진행 방향에서 부드럽게 미끄러져 들어옴 (Windows 애니메이션 설정을 따름).
- Home tabs switch with a short slide of the content only; header and background stay still.

## 1.1.0 (2026-12-17) — 한 프로그램 · 테마 · 효과음 · One program, themes, sounds
- **PlayNow Host 와 하나로**: Host 는 트레이 아이콘 없이 뒤에서만 돌고(Host 0.1.2), 폰이 연결을 요청하면 PlayNow 가 바로 PIN 입력 창을 띄움 (홈이 열려 있으면 패드 · 화상 키보드로). 설정 창 › 원격에 '기기 연결 (PIN)' · '스트리밍 설정' · 'Host 다시 시작', 홈 설정 › 원격에도 같은 메뉴.
- **PlayNow 종료**: 홈 아래 줄과 가이드 메뉴에 'PlayNow 종료' — 바꾼 해상도를 되돌리고 Windows 로.
- **테마**: 다크 · 라이트 · 자동 · 크로스 · 메트로 · 하이브리드 · 컴팩트 (색 · 칸 모양 · 크기가 다름, 크로스는 물결 배경). 홈 설정 › 테마.
- **부팅 애니메이션**: 홈을 처음 열 때 테마마다 다른 애니메이션 (클릭 · 키로 건너뜀), 켜고 끄기 · 미리 보기.
- **효과음**: 메뉴 이동 · 선택 · 뒤로 · 실행 · 부팅 소리, 테마마다 음색이 다름 (PlayNow 용으로 합성한 소리). 켜고 끄기 · 크기.
- One program with PlayNow Host (PIN prompt in PlayNow, no host tray icon), Exit PlayNow, 6 themes with boot animations, UI sounds.

## 1.0.5 (2026-12-17) — 게임 표지 · Game art
- Steam 언어별 표지(…_koreana.jpg 등)도 찾아 표지가 글자 칸으로 나오던 게임을 고침.
- 홈의 넓은 첫 칸과 배경에 Steam 가로 그림(library_hero)을 씀. 표지가 없으면 가로 그림으로.
- Finds Steam's per-language art (…_koreana.jpg etc.), so games that showed a letter tile now get their cover.
- The wide first tile and the home backdrop use Steam's wide hero art; coverless games fall back to it.

## 1.0.4 (2026-12-17) — 실제 환경 점검 · Real-setup checks
- `PlayNow status`: 찾은 스트리밍 서버(PlayNow Host 상태 · Sunshine/Apollo 의 PlayNow 앱 등록 여부)도 보여 줌.
- 콘솔 설정 › 원격: PlayNow Host 는 처음부터 PlayNow 앱이 있으므로 '앱 등록' 항목에서 뺌.
- `PlayNow status` also lists the streaming servers it finds (PlayNow Host state; whether the PlayNow app is added to Sunshine/Apollo).
- Console Settings › Remote: PlayNow Host already includes the PlayNow app, so it's no longer offered for registration.

## 1.0.3 (2026-12-17) — 다듬기 · Polish
- 홈: 게임이 없을 때 안내 문구 자리 · 문구('라이브러리 › 게임 추가') 고침.
- 사이트 · 스크린샷: 원격 연결 표시(위쪽 막대)가 보이도록.
- Home: fixed the position and wording ('Library › Add game') of the no-games message.
- Site screenshots now show the remote-connection badge in the top bar.

## 1.0.2 (2026-12-17) — PlayNow Host 연동 · PlayNow Host integration
- 원격 · 화면: PlayNow Host · PlayNow for Android 카드 — Host 설치 · 켜짐 · 기기 연결 · 스트리밍 상태와 받기 버튼. 콘솔 설정 › 원격에도 Host 상태.
- 해상도 카드: '지금' 과 '바꿀 해상도' 를 나눠 글자가 줄바꿈되지 않게. 성능 · 호환 메뉴에 고유 아이콘.
- Remote & display: a PlayNow Host · PlayNow for Android card with Host status (installed, on, device connected, streaming) and download buttons; Host status also in console Settings › Remote.
- Resolution card: "Now" and "Change to" on separate rows so nothing wraps; Performance · Compat gets its own icon.

## 1.0.1 (2026-12-17) — 다듬기 · Polish
- 잠금 화면: 패드 조작 안내(스틱 = 마우스 · A = 클릭 · Y = 화상 키보드)가 화면 아래에 잠깐 뜸. 가이드 버튼을 누르면 다시 보여 줌.
- 영어 화면: 잘리던 버튼 안내(Game options 등) · 라이브러리 추가 칸 이름, 번역되지 않던 "2시간 전" · "12개" 고침.
- 안내 줄: LB · RB 를 한 표시로 묶음.
- Lock screen: a short gamepad hint (stick = mouse, A = click, Y = on-screen keyboard) at the bottom; press Guide to show it again.
- English UI: fixed cut-off button hints and the library "Add game" tile, and untranslated "2 h ago" and counts.
- Hint bar: LB and RB shown as one badge.

## 1.0.0 (2026-12-17) — 첫 버전 · First release
- 콘솔 홈: 최근 게임 · 바로 가기 · 라이브러리(Steam · Epic 자동, 직접 추가) · 설정을 게임패드로. LB/RB 탭, 큰 글씨, 다크/라이트(자동).
- 가이드 메뉴(가이드 버튼 · Back + Start): 게임으로 돌아가기 · 화상 키보드 · 볼륨 · 밝기 · 해상도 · 이 게임 키 맵핑 · 열린 창 · 스크린샷 · 게임 닫기 · 전원.
- 화상 키보드(Back + Y): 게임패드로 한글(두벌식 조합) · 영어 · 기호, 앞 창에 바로 입력.
- 키 맵핑: 데스크톱 마우스 모드와 게임별 프로필(패드를 지원하지 않는 게임을 키보드 · 마우스로).
- 원격 플레이: Sunshine · Apollo · Parsec 연결을 감지해 홈 열기, 기기 화면에 맞춘 해상도(Steam Deck · AYN · Retroid · Anbernic 프리셋)와 끝나면 되돌리기, Sunshine · Apollo 에 PlayNow 앱 등록.
- 성능 · 호환: 되돌릴 수 있는 원격 플레이 최적화(전원 · 게임 녹화 · 게임 모드 · 네트워크 · 작업 우선순위 · GPU 예약), 게임 호환 모드(경고 두 번).
- 실행 방식: 실행 안 함 · 로그인하면 자동 실행 · 관리자 권한으로 자동 실행 · 서비스(부팅부터 — 잠금 화면 · UAC 확인 창에서도 패드로 마우스 · 화상 키보드로 PIN 입력).
- PC 설정 창 · 알림 영역 · CLI(`res` · `home` · `status`) · 한국어/English · 자동 업데이트.

- Console home: recent games, shortcuts, a library (Steam and Epic found automatically, plus your own) and settings, all with a gamepad. LB/RB tabs, large text, dark/light (auto).
- Guide menu (Guide button or Back + Start): back to game, on-screen keyboard, volume, brightness, resolution, per-game key mapping, open windows, screenshot, close game, power.
- On-screen keyboard (Back + Y): Korean (2-set composition), English and symbols with a gamepad, typed straight into the front window.
- Key mapping: desktop mouse mode and per-game profiles (keyboard and mouse for games without gamepad support).
- Remote play: detects Sunshine, Apollo and Parsec sessions and opens the home, matches the resolution to the device (Steam Deck, AYN, Retroid, Anbernic presets) and restores it afterwards, and adds a PlayNow app to Sunshine or Apollo.
- Performance and compatibility: reversible remote-play tuning (power, game recording, Game Mode, network, task priority, GPU scheduling) and a game compatibility mode (two warnings).
- Startup modes: don't start, at sign-in, as administrator, or as a service (from boot — gamepad mouse and on-screen keyboard for the PIN on the lock screen and UAC prompts).
- PC settings window, notification area, CLI (`res`, `home`, `status`), Korean/English, auto-update.
