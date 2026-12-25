# CouchOn 변경 기록 · Changelog

## 1.15.1 (2026-12-25) — 창 크기와 업데이트 고침 · Window size and update fixes
- 설정 창이 최대화 · 최소화에서 돌아올 때마다 길어져 아래쪽이 화면 밖으로 나가던 문제를 고쳤습니다
- 앱 안에서 업데이트하면 지금 쓰는 CouchOn 이 그 자리에서 바뀝니다. 모든 사용자용으로 폴더를 직접 골라 설치했을 때 사용자 폴더에 하나 더 깔리고 쓰던 것은 옛 버전으로 남던 문제를 고쳤습니다

---
- The settings window no longer gets taller each time it returns from maximised or minimised, which pushed its lower part off the screen
- Updating from inside the app now replaces the CouchOn you use. If it was installed for all users in a folder of your choice, a second copy went into your user folder and the one in use stayed old

## 1.15.0 (2026-12-25) — 새 이름 CouchOn · New name: CouchOn
- **이름이 CouchOn 으로 바뀌었습니다** (옛 이름 PlayNow). 설정과 기록은 그대로 이어집니다. 게임 목록, 키 맵핑, 자동 실행 · 서비스 방식, 연결한 기기도 그대로입니다.
- **PlayNow Host 의 새 이름은 StreamOn 입니다**. 이미 설치한 Host 는 다시 설치하지 않아도 지금처럼 스트리밍됩니다. CouchOn 폴더에 남는 PlayNow.exe 는 그 Host 가 부르는 파일이니 지우지 마세요.
- **새 아이콘 · 시작 화면 · 색**: 아이콘과 시작 애니메이션을 새로 그리고, 홈과 설정의 강조 색을 맞췄습니다.
- **업데이트한 뒤 다시 켜기**: 업데이트가 끝나면 CouchOn 을 다시 열지 고를 수 있습니다.
- **명령줄**: `CouchOn status`, `games`, `quit`, `hide`, `version` 에 `--json` 을 붙이면 다른 프로그램이 읽기 좋은 한 줄로 답합니다. 옛 명령 `PlayNow` 도 그대로 됩니다.

---
- **PlayNow is now called CouchOn.** Settings and history carry over, with your game list, key mapping, start-up or service mode and paired devices.
- **PlayNow Host is now called StreamOn.** The Host you installed keeps streaming without a new installation. Leave the PlayNow.exe that stays in the CouchOn folder: that Host calls it.
- **New icon, start animation and colours** in the home screen and settings.
- **Reopen after updating**: choose whether CouchOn opens again when an update is finished.
- **Command line**: add `--json` to `CouchOn status`, `games`, `quit`, `hide` or `version` for a one-line answer that other programs can read. The old command `PlayNow` still works.

## 1.14.1 (2026-12-23) — 밖에서 연결 보강 · Outside connections
- **밖에서 연결 (P2P)**: 연결을 도와주는 중계 서버 두 곳을 함께 씁니다. 한 곳이 막혀도 연결되고, 연결 코드로 PC 를 찾지 못하던 문제를 고쳤습니다
- PlayNow Host 업데이트가 파일 이름이 다른 릴리스를 건너뛰던 문제를 고쳤습니다

---
- **Connect from outside (P2P)** now uses both signalling servers, so it still works when one is blocked, and finding a PC by its connection code works again
- PlayNow Host updates no longer skip releases with a different file name

## 1.14.0 (2026-12-22) — 앱 안에서 업데이트 · In-app updates
- **PlayNow 업데이트 창**: 새 버전 확인 → 달라진 점 → 받기 → 설치 → 다시 열기까지 브라우저를 열지 않고 앱 안에서 끝납니다. PlayNow 에 맞는 안내가 나오고, '끝낼 때 설치' 와 '이 버전 건너뛰기' 를 고를 수 있습니다
- 설치 권한 요청을 취소하면 앱을 끄지 않고 지금 버전을 그대로 씁니다

---
- **PlayNow update window**: check, read what changed, download, install and reopen without leaving the app or opening a browser. It shows guidance written for PlayNow, plus "Install on exit" and "Skip this version"
- Cancelling the administrator prompt now leaves the app running on the current version

## 1.13.1 (2026-12-22) — 깜빡임 · 끊김 고침 · Flicker fixes
- **페이지를 바꿀 때 깜빡이던 것 고침**: 예전에는 덜 그려진 화면이 최대 0.1초 동안 조각조각 보였습니다. 이제 다 그린 뒤 한 번에 바뀝니다
- **창이 사라졌다 나타나지 않음**: 테마 · 언어 · 모니터 배율이 바뀔 때 새 창을 다 그린 뒤 바꿔 끼웁니다. 알림 영역에 있거나 최소화한 창은 저절로 튀어나오지 않고, 다른 프로그램(게임)을 쓰는 중이면 포커스를 가져오지 않으며, 최대화한 창은 그대로 최대화됩니다
- 게임 전체 화면 전환처럼 배율이 잠깐 바뀔 때 여러 번 다시 그리지 않음 · 같은 페이지를 다시 그려도 보던 자리 유지
- **알림 영역 아이콘이 없어졌다 생기지 않음**: 탐색기가 다시 시작되거나 화면 배율이 바뀌어도 아이콘을 다시 넣고 (관리자 권한으로 켠 경우 포함), 끝낼 때 남는 유령 아이콘을 지웁니다
- 알림 영역으로 시작할 때 창이 한순간 번쩍이던 것 고침

---
- **No more flicker when switching pages**: half-drawn pages used to show for up to 0.1 s; the new page now appears all at once
- **The window no longer vanishes and comes back** when the theme, language or monitor scale changes. Hidden or minimized windows stay put, focus is not taken from the app or game you are using, and maximized windows stay maximized
- Brief scale changes (a game going full screen) no longer redraw the window several times; refreshing a page keeps your scroll position
- **The notification area icon stays**: it is put back when Explorer restarts or the scale changes (also when running as administrator), and no ghost icon is left after exit
- No window flash when starting in the notification area

## 1.13.0 (2026-12-18) — 밖에서 연결 (자체 VPN · P2P) · Connect from outside (built-in VPN · P2P)
- **밖에서 연결 (자체 VPN · P2P 터널)** (홈 설정 › 원격 › 자체 VPN (P2P) · 설정 창 › 원격 · 화면, 기본 꺼짐 · 켤 때 경고): 포트를 열지 않고 인터넷 너머의 PlayNow 앱(Android 0.8.0 이상)과 직접 연결합니다. 공개 MQTT 서버(broker.emqx.io, 안 되면 broker.hivemq.com)로 연결 코드의 키로 봉한 신호만 주고받고, STUN · 같은 망 · IPv6 후보로 양쪽 공유기에 구멍을 뚫어 PlayNow Host 의 스트리밍 포트를 AES-256-GCM 터널로 잇습니다. 영상 · 소리 · 조작(UDP)은 다시 보내지 않고 그대로(지연 최소), 짝짓기 · 정보 · RTSP(TCP)는 다시 보내기가 있는 흐름으로. Host 의 포트(기본 47984 · 47989 · 48010 · 47998~48000, sunshine.conf 의 port 를 따름)만 이어 주고, PIN 짝짓기 · 기기 권한은 그대로 필요합니다. PlayNow 가 켜져 있는 동안 동작합니다.
- **연결 코드 · QR**: 24글자 코드와 QR 코드(playnow://p2p). 폰 카메라로 찍으면 PlayNow 앱이 열려 해당 PC 에 코드를 넣습니다. '새 연결 코드' 로 바꾸면 예전 코드는 더 이상 연결되지 않습니다.
- **내 PC 찾기**: 이름 · Host id · Tailscale 주소 · (UPnP 가 켜져 있고 공유기 바깥 IP 가 공인 IP 이면) 바깥 주소 · NAT 종류를 봉해서 중계에 남겨 둡니다(끄면 지움). 폰은 같은 망 → Tailscale → UPnP 바깥 주소 → P2P 터널 순서로 시도합니다. CGNAT · 이중 NAT 이면 UPnP 직접 연결이 안 된다고 알려 줍니다.
- 상태: 중계 서버 · 이 PC 의 NAT 종류(대칭 NAT 경고) · 연결된 기기(경로 · 지연 · 주고받은 양).
- 중계(TURN) 서버가 없어 양쪽 모두 대칭 NAT 이면 연결되지 않습니다 — 그럴 땐 Tailscale 이나 RemoteNow.
- 명령줄: `PlayNow p2p on | off | code | new | run` (run = 창 없이 터널만).
---
- **Connect from outside (built-in VPN · P2P tunnel)** (home Settings › Remote › Built-in VPN (P2P), settings window › Remote · Display; off by default, warns when turned on): connects directly to the PlayNow app (Android 0.8.0+) over the internet without opening ports. Only signals sealed with the connection code's key go through a public MQTT server (broker.emqx.io, falling back to broker.hivemq.com); STUN, same-network and IPv6 candidates punch through both routers, and PlayNow Host's streaming ports travel in an AES-256-GCM tunnel. Video, sound and controls (UDP) are passed as they are (never resent, lowest latency); pairing, info and RTSP (TCP) go over a stream with resends. Only the Host's ports are reachable (47984 · 47989 · 48010 · 47998–48000 by default, following `port` in sunshine.conf); pairing with a PIN and device permissions still apply. Works while PlayNow is running.
- **Connection code · QR**: a 24-letter code and a QR code (playnow://p2p). Scanning it with the phone camera opens PlayNow and links the code to this PC. "New connection code" makes the old code stop working.
- **Find my PC**: a sealed note on the signalling server with the name, Host id, Tailscale address, the outside address (when UPnP is on and the router's outside IP is public) and the NAT type (removed when turned off). The phone tries same network → Tailscale → UPnP outside address → P2P tunnel, and is told when CGNAT / double NAT rules out a direct UPnP connection.
- Status: signalling server, this PC's NAT type (symmetric NAT warning), connected devices (way, latency, traffic).
- There is no relay (TURN) server: it cannot connect when both sides are behind a symmetric NAT — use Tailscale or RemoteNow there.
- Command line: `PlayNow p2p on | off | code | new | run` (run = tunnel only, no window).

## 1.12.0 (2026-12-18) — 처음 설정 새로 · New first-time setup
- **처음 설정을 새로 만들었습니다** (처음 켤 때 한 번, 홈 위에 패드로 고르는 7단계): ① 모양 (홈 스타일 · 다크 · 라이트 · 언어) ② 시작 (Windows 가 켜지면 · 재부팅 후 잠금 화면에서도 원격 접속 · 시작 설정 점검 — 관리자 권한이 필요한 것은 고를 때만 UAC) ③ 원격 (PlayNow Host · 기기 연결 · 기기 권한 · 원격이 연결되면 홈 열기 · UPnP 경고와 함께) ④ 컨트롤러 (데스크톱 마우스 · 게임 프로필 키 맵핑 · 가이드 버튼 · 진동 · 충돌 검사 · 키 맵핑) ⑤ 홈 (배경 음악 · 효과음 · 부팅 애니메이션 · 커서 숨기기) ⑥ 실험실 (원래 경고 창 그대로) ⑦ 끝 (요약).
- 단계마다 다음 · 이전 · 건너뛰기. 기본값은 그대로라 아무것도 바꾸지 않고 넘기면 동작이 바뀌지 않습니다. 업데이트 뒤에는 다시 뜨지 않습니다.
- **처음 설정 다시**: 홈 설정 › 일반, 설정 창 › 설정 › PlayNow.
- 홈 화면의 실험실 이름 앞 🧪 가 네모로 보이던 것을 뺐습니다.
---
- **New first-time setup** (once on first start, seven gamepad steps over the home): ① Look (home style, dark / light, language) ② Startup (when Windows starts, remote access at the lock screen after a restart, startup check — UAC only when you pick something that needs it) ③ Remote (PlayNow Host, pair a device, device permissions, open home on remote connect, UPnP with its warning) ④ Controller (desktop mouse, game profile key mapping, guide button, rumble, conflict check, key mapping) ⑤ Home (music, UI sounds, boot animation, hide cursor) ⑥ Labs (with their usual warnings) ⑦ Done (summary).
- Next, Back and Skip on every step. Defaults stay as they are, so skipping through changes nothing. It does not show again after an update.
- **Run first-time setup again**: home Settings › General, settings window › Settings › PlayNow.
- The 🧪 in front of lab names on the home (drawn as a box) is gone.

## 1.11.0 (2026-12-18) — 에뮬레이터 · 가상화 · 원격 탭, 시작 설정 복구, 잠금 화면 원격, UPnP · Emulator / VM / Remote tabs, startup repair, lock-screen remote, UPnP
- **시작 설정 점검 · 복구**: PlayNow 를 켤 때마다 서비스 · 관리자 작업 · 자동 실행(로그인)이 없는 파일이나 다른 버전 · 다른 곳의 PlayNow 를 가리키는지 봅니다. 문제가 있으면 알림을 띄우고, 홈 설정 › 일반 › 시작 상태 · 설정 창 › 설정 › 시작 상태에 무엇이 잘못됐는지와 **복구 (관리자 확인)** 버튼이 나옵니다 (누를 때만 UAC). 명령으로는 `PlayNow.exe --repair-boot`. 다른 곳에 설치된 PlayNow 도 알려 줍니다 (지우지는 않음).
- 알림 영역 시작(자동 실행 · `--tray`)이 다른 세션의 PlayNow 에 넘겨지고 조용히 끝나는 일이 없게, 실행 중인 PlayNow 를 찾는 통로를 세션마다 따로 씁니다. 시작할 때마다 로그에 한 줄 남깁니다.
- **에뮬레이터 · 가상화(SteamOS) · 원격 프로그램 자동 감지**: 제거 목록 · App Paths · 시작 메뉴 · 알려진 설치 폴더(scoop · winget) · Store 앱에서 RetroArch · Dolphin · PCSX2 · RPCS3 · PPSSPP · DuckStation · Cemu · Ryujinx · Eden · Citron · Sudachi · xemu · Xenia · Vita3K · MAME · melonDS · mGBA · Azahar · shadPS4 · ES-DE · LaunchBox · Playnite · Android 에뮬레이터 등, Hyper-V · VMware · VirtualBox · QEMU · Windows Sandbox · WSL 배포판 · 각 VM, RemoteNow · Moonlight · Sunshine/Apollo 웹 설정 · Parsec · Steam Link · Chrome 원격 데스크톱 · RustDesk · AnyDesk · TeamViewer · 원격 데스크톱(mstsc) · Windows App · Xbox · PS Remote Play · GeForce NOW · Shadow · Splashtop · NoMachine · VNC 를 찾습니다. 결과는 저장해 두고 뒤에서 다시 찾아 홈이 느려지지 않습니다 (라이브러리 새로 고침 때도).
- 라이브러리 위에 **분류 탭 줄** (모든 게임 · 스토어 · 직접 추가 · 에뮬레이터 · 가상화 · SteamOS · 원격 — 찾은 것이 있을 때만). LT · RT 또는 Y 로 바꾸고, 눌러도 됩니다. 크로스 테마는 홈의 가로 분류에도 같은 분류가 생깁니다. 아이콘은 프로그램의 큰 아이콘, SteamOS 를 돌리는 VM · 배포판에는 SteamOS 표시.
- **바로가기**: 각 탭의 '바로가기 추가' 와 항목의 X(옵션)로 홈 첫 줄에 고정 · VirtualBox VM · VMware .vmx · Hyper-V VM(vmconnect, 관리자) · WSL 배포판 · RetroArch 코어 + 게임 · 에뮬레이터 + 게임 파일 · 원격 앱 + 접속 주소 · 웹 주소 · 아무 프로그램 + 인자. 이름 바꾸기 · 지우기 · 숨기기. 설정 창 › 게임에도 목록 · 추가 · 다시 찾기.
- **재부팅 후 잠금 화면에서도 원격 접속 켜기** (홈 설정 › 원격 · 설정 창 › 원격 · 화면): PlayNow Host 서비스를 자동 시작 · 실행으로, PlayNow 실행 방식을 '서비스' 로. 바꿀 것이 있을 때만 관리자 확인 창. Host 서비스 상태 · 실행 방식 · 잠금 화면에서 되는 것(스트리밍 · 패드 조작)을 보여 줍니다. 끄면 PlayNow 실행 방식만 돌리고 Host 서비스는 그대로 둡니다.
- **UPnP 로 공유기 포트 자동 열기** (기본 꺼짐): PlayNow Host 의 upnp 설정을 켜고 끄며 Host 를 다시 시작합니다 (관리자 확인 창). 켤 때 인터넷에 포트가 열린다는 경고를 보여 주고(PIN 짝짓기는 그대로 필요), 공유기의 바깥 IP 와 열린 Host 포트를 읽어서 보여 줍니다.
---
- **Startup check and repair**: on every start PlayNow checks whether the service, admin task or sign-in startup entry points to a missing file or to another version or copy of PlayNow. If so it shows a notice, and home Settings › General › Startup status and the settings window list what is wrong with a **Repair (administrator)** button (UAC only when pressed). From the command line: `PlayNow.exe --repair-boot`. Other PlayNow installs are reported (not removed).
- The tray start (startup entry, `--tray`) no longer hands off to a PlayNow in another session and quietly exits: the channel to a running PlayNow is per session. Each start writes one log line.
- **Emulators, virtualization (SteamOS) and remote apps are detected automatically** from the uninstall list, App Paths, the Start menu, known install folders (scoop, winget) and Store apps — RetroArch, Dolphin, PCSX2, RPCS3, PPSSPP, DuckStation, Cemu, Ryujinx, Eden, Citron, Sudachi, xemu, Xenia, Vita3K, MAME, melonDS, mGBA, Azahar, shadPS4, ES-DE, LaunchBox, Playnite, Android emulators and more; Hyper-V, VMware, VirtualBox, QEMU, Windows Sandbox, WSL distros and each VM; RemoteNow, Moonlight, Sunshine/Apollo web settings, Parsec, Steam Link, Chrome Remote Desktop, RustDesk, AnyDesk, TeamViewer, Remote Desktop (mstsc), Windows App, Xbox, PS Remote Play, GeForce NOW, Shadow, Splashtop, NoMachine, VNC. Results are cached and refreshed in the background, so the home stays fast (also on library refresh).
- A **category tab row** above the library (All games, stores, Added by you, Emulators, Virtualization · SteamOS, Remote — only when something was found). Switch with LT / RT or Y, or click. The Cross theme gets the same categories on its home row. Items use the program's large icon; VMs and distros running SteamOS get a SteamOS badge.
- **Shortcuts**: "Add shortcut" in each tab and X (options) on an item — pin to the home's first row, VirtualBox VM, VMware .vmx, Hyper-V VM (vmconnect, administrator), WSL distro, RetroArch core + game, emulator + game file, remote app + address, web address, any program + arguments. Rename, remove, hide. The settings window › Games lists them too, with Add and Search again.
- **Remote access at the lock screen after a restart** (home Settings › Remote, settings window › Remote · Display): sets the PlayNow Host service to start automatically and run, and PlayNow's start mode to "service". The administrator prompt appears only when something has to change. Shows the Host service state, the start mode and what works at the lock screen (streaming, gamepad). Turning it off only switches PlayNow's start mode back; the Host service is left as it is.
- **Open router ports automatically with UPnP** (off by default): turns PlayNow Host's upnp setting on or off and restarts the Host (administrator prompt). Turning it on shows a warning that ports are opened to the internet (pairing with a PIN is still required); the router's external IP and the open Host ports are read and shown.

## 1.10.0 (2026-12-18) — 실험실 2 · Labs round 2
- **실험실에 새 기능** (모두 기본 꺼짐, Windows 설정을 바꾸는 것은 켤 때 무엇을 바꾸는지 · 생길 수 있는 문제 · 되돌리는 법을 보여 주고 '이해했고 켭니다' 를 눌러야 켜짐):
  - 🧪 게임 중 마우스 가속 끄기 — 게임 동안 '포인터 정확도 향상' 을 끄고 끝나면 원래 값으로 (SPI_SETMOUSE)
  - 🧪 게임 중 투명 효과 · 창 애니메이션 끄기 — EnableTransparency · 창 애니메이션을 게임 동안만 끔
  - 🧪 게임 중 절전 · 화면 꺼짐 막기 — 패드로만 하는 게임 · 스트리밍 중 PC 가 잠들지 않게
- 바꾸기 전 값을 저장해 두고 게임이 끝나면 그대로 되돌립니다. PlayNow 가 비정상 종료돼도 다음 실행 때 원래대로 돌립니다.
- **실험실 › 모두 되돌리기**: 바꿔 둔 Windows 설정을 모두 원래 값으로 돌리고 시스템을 건드리는 실험 기능을 끕니다.
---
- New labs (all off by default; the ones that change Windows settings show what they change, possible problems and how to undo, and turn on only after "I understand"): mouse acceleration off while gaming, transparency and window animations off while gaming, keep the PC awake while gaming.
- Values are saved before any change and put back when the game ends, also on the next start after a crash.
- Labs › Restore all puts every changed Windows setting back and turns the system labs off.

## 1.9.1 (2026-12-18) — 음악 크기 기본값 · Music volume default
- 홈 배경 음악 크기의 기본값을 35% 에서 20% 로 낮췄습니다 (직접 바꾼 값은 그대로).
---
- The home music volume now defaults to 20% instead of 35% (a value you set yourself is kept).

## 1.9.0 (2026-12-18) — 홈 배경 음악 · Home music
- **홈 배경 음악** (홈 설정 › 일반, 기본 켜짐): 홈이 보이는 동안 잔잔한 음악이 반복해서 나옵니다. 곡 3가지(유리 정원 · 부드러운 패드 · 잔잔한 피아노)와 음악 크기를 고를 수 있습니다. 게임을 열거나 홈을 닫으면 천천히 줄어들며 멈추고, 다시 열면 이어서 나옵니다. 음악은 Pixabay 무료 음악입니다 (SOUNDS.md).
---
- Home music (home Settings › General, on by default): quiet music loops while the home is showing; three tracks and a volume; fades out when a game opens or the home closes and continues when it opens again. Pixabay music (SOUNDS.md).

## 1.8.4 (2026-12-18) — 기기 권한 화면 고침 · Device permissions fix
- 설정 창 › 기기 권한에서 기기 카드의 스위치와 '연결 해제' 버튼이 기기 이름 위에 겹쳐 그려지던 문제를 고쳤습니다. 이제 이름 아래에 한 줄씩 놓입니다.
---
- Fixed: in Device permissions, each device card drew its switches and the Unpair button on top of the device name. They are now listed one per line under the name.

## 1.8.3 (2026-12-18) — 설정 화면 고침 · Settings screen fixes
- 홈 설정에서 열린 카테고리를 가리키는 왼쪽 막대가 엉뚱한 줄 옆에 그려지던 문제를 고쳤습니다 (카테고리 목록이 스크롤되면 그만큼 아래로 밀렸음).
- 슬라이더 값 '100%' 가 '10...' 으로 잘리던 문제를 고쳤습니다.
---
- Fixed: in the home's settings, the bar marking the open category was drawn beside the wrong row when the category list was scrolled.
- Fixed: slider values such as "100%" were cut to "10...".

## 1.8.2 (2026-12-18) — 효과음이 나지 않던 문제 · Sounds fixed
- 1.8.0 부터 효과음이 전혀 나지 않던 문제를 고쳤습니다. 새 효과음 파일 머리말에 정보 블록이 더 있었는데, 음량을 맞추는 과정이 그 머리말을 망가뜨렸습니다. 이제 음량은 소리 데이터 부분에만 적용하고, 효과음 파일도 기본 머리말로 다시 저장했습니다.
---
- Fixed: no UI sounds since 1.8.0. The new sound files had an extra header block, and applying the volume setting corrupted the header. The volume is now applied to the sound data only, and the files were re-saved with a plain header.

## 1.8.1 (2026-12-18) — 업데이트 확인 고침 · Update check fix
- 1.8.0 의 업데이트 확인이 사이트 releases.json 의 생성 시각(숫자)을 읽지 못해 GitHub 로 바로 가던 문제를 고쳤습니다.
---
- Fixed: 1.8.0's update check could not read the site's releases.json timestamp (a number) and always went to GitHub.

## 1.8.0 (2026-12-18) — 스포트라이트 테마 · 새 효과음 · Spotlight theme, new sounds
- **새 홈 테마 '스포트라이트'**: 위에 작은 기능 줄, 고른 칸이 커지는 가로 게임 줄, 아래 게임 정보와 Ⓐ 시작 · Ⓧ 옵션 버튼. 진한 파란 배경.
- **효과음 전부 교체**: 테마별 7종(움직임 · 고르기 · 뒤로 · 켜고 끄기 · 실행 · 오류 · 시작)을 Pixabay 효과음으로 바꿨습니다. 출처는 SOUNDS.md.
- **이름 정리**: 다른 회사 상표가 들어간 이름을 일반 이름으로 바꿨습니다 (게임 종료 동작 · 홈 테마 · 컨트롤러 이름 등).
- **아이콘 정가운데**: 아이콘이 칸 안에서 위 · 왼쪽으로 1~3px 치우쳐 보이던 것을 모양 기준으로 정가운데에 그리도록 고쳤습니다. '연결 끊기'는 'PlayNow 종료'와 다른 아이콘을 씁니다.
- **업데이트 확인**: 사이트의 releases.json 을 먼저 읽어 GitHub 요청 한도(403)에 덜 걸립니다.
---
- New home theme "Spotlight": a small function row on top, a horizontal game row whose focused tile grows, and game info with Start / Options below.
- All UI sounds replaced with Pixabay sound effects (see SOUNDS.md).
- Names that used other companies' trademarks were changed to plain names.
- Icons are now drawn exactly centred in their boxes (they sat 1–3 px up and left). "Disconnect" no longer shares the "Quit PlayNow" icon.
- Update checks read the site's releases.json first, so they hit GitHub's rate limit (403) less often.

## 1.7.0 (2026-12-18) — 실험실 · Labs
- **실험실** (홈 설정 › 실험실, 설정 창 › 성능 · 호환): 불안정하거나 바뀔 수 있는 기능, 모두 기본 꺼짐.
  - 🧪 게임 중 최고 성능 전원 — PlayNow 에서 연 게임이 켜져 있는 동안만 얼티밋 · 고성능 전원, 끝나면 원래대로
  - 🧪 게임 중 알림 끄기 — 게임 동안 Windows 알림 배너를 끄고 끝나면 원래대로 (켤 때 한 번 더 확인)
  - 🧪 고른 항목 읽어 주기 — 홈 · 메뉴에서 고른 게임 · 메뉴 이름을 Windows 음성으로
  - 🧪 움직일 때 짧은 진동 — 홈 · 메뉴에서 움직일 때마다 컨트롤러가 살짝 떨림
---
- Labs (home Settings › Labs, settings window › Performance): experimental features, all off by default — top performance power while gaming, notifications off while gaming, read the focused item aloud, short rumble when moving.

## 1.6.1 (2026-12-18) — 더 부드러운 화면 · Smoother screens
- **프레임이 고르게**: 화면 갱신 (vsync) 몇 번마다 한 프레임인지를 정해 늘 같은 간격으로 그림. 프레임 제한이 주사율을 나누어떨어지지 않으면 (144Hz 에 120fps) 생기던 툭툭 끊김 해결, 그리기가 늦은 PC 에서는 들쑥날쑥 대신 한 단계 낮춰 고르게.
- 크로스 테마 'PC' 분류에서 프레임마다 열린 창 · 볼륨을 다시 읽어 느려지던 문제 수정, 물결 배경도 고른 간격으로.
- 화면 전환 시계를 정밀하게 (15 ms 단위로 튀던 것), 움직임은 프레임마다 한 번씩만 진행.
- **화면이 튀어나가던 곳 수정**: 크로스 — 가장자리에 걸친 분류 아이콘 · 목록이 이름을 덮던 것, 메트로 — 큰 칸 옆으로 넘어오던 칸, 라이브러리 · 컴팩트 — 맨 위 줄이 반쯤 잘리던 것 (줄 단위로 넘김), 하이브리드 — '연결 끊기' 버튼 아이콘.
- 작은 칸의 게임 이름이 덜 잘리게.
---
- Even frame pacing: frames land on a fixed number of display refreshes, fixing the stutter when the frame cap doesn't divide the refresh rate (120 fps on 144 Hz); slow PCs step down evenly instead of jittering.
- Cross theme's PC category no longer re-reads windows and volume every frame; the wave background runs at an even interval; transitions use a precise clock.
- Layout fixes: Cross icons and list, Metro tiles beside the pinned tile, half-cut top rows in Library and Compact (scrolls by whole rows), Hybrid disconnect icon; game names on small tiles are cut less.

## 1.6.0 (2026-12-18) — 테마마다 다른 홈 · 스트리밍 연결 끊기 · Themes change the whole home, end streaming
- **테마를 바꾸면 홈의 구성과 조작이 통째로 바뀜** (모바일 PlayNow 처럼):
  - 크로스: 가로 아이콘 줄 (게임 · PC · 설정 · 전원) + 고른 아이콘 아래 세로 목록, ◀▶ 분류 · ▲▼ 고르기
  - 메트로: 글자 탭 + 크게 고정된 최근 게임 + 정사각 칸 두 줄
  - 하이브리드: 큰 정사각 칸 한 줄 (위에 고른 이름) + 아래 둥근 버튼 줄
  - 컴팩트: 왼쪽 가는 메뉴 줄 + 넓은 최근 줄 + 촘촘한 칸
  - 다크 · 라이트 · 자동은 지금의 PlayNow 홈
- **스트리밍 연결 끊기**: 홈 빠른 메뉴 · 홈의 B 메뉴 · 가이드 메뉴 · 설정 (원격) · 트레이 · 설정 창 › 원격 · 명령 줄 `PlayNow disconnect`. 게임 · 앱은 PC 에서 그대로 (PlayNow Host 0.1.6 이상).
- **PlayNow 를 끝내면 스트리밍 연결도 끊음**: 'PlayNow 종료' · '런처 + 프로그램 닫기' · 트레이 '끝내기'.
---
- Changing the theme now changes the whole home layout and navigation, like PlayNow for Android: Cross (icon row with a vertical list), Metro (large pinned tile and two rows of squares), Hybrid (one row of big tiles with round buttons), Compact (slim side rail, wide recent strip, dense grid); Dark, Light and Auto keep the PlayNow home.
- End the streaming connection from the home quick menu, the home's B menu, the Guide, Settings › Remote, the tray, the settings window or `PlayNow disconnect`; games keep running (needs PlayNow Host 0.1.6+).
- Quitting PlayNow (Quit PlayNow, Close launcher + program, tray Exit) also ends the streaming connection.

## 1.5.2 (2026-12-18) — 연결이 끊기면 해상도 원래대로 · Resolution back when the connection drops
- **연결이 끊기면 해상도 원래대로** (기본 켜짐, 설정 창 › 화면 · 홈 설정 › 화면에서 끄기): 스트리밍 연결이 5초 넘게 끊기면 PC 해상도를 원래대로. 컨트롤러가 없어도 동작. 다시 연결해서 같은 게임을 이어 하면 스트리밍 해상도로 다시 맞춤.
- **설정이 프로그램끼리 어긋나던 문제 수정**: 스트리밍 서버 · 명령 줄 · 관리자 실행이 바꾼 설정을 켜져 있는 PlayNow 가 몰랐고, 나중에 저장하면서 덮어쓰기도 했음 (그래서 해상도를 바꾼 걸 몰라 되돌리지 못했음). 이제 바뀐 설정 파일을 다시 읽음.
---
- Restore the resolution when the connection drops (on by default, can be turned off): after 5 seconds without a streaming connection the PC resolution goes back, with or without a controller; resuming the same game after a reconnect sets the streaming resolution again.
- Settings changed by another PlayNow process (the streaming server, the command line, an admin re-run) are now seen by the running PlayNow instead of being missed and overwritten — the reason the resolution was never put back.

## 1.5.1 (2026-12-18) — 홈에서 B = 메뉴 · B on the home opens a menu
- 홈 첫 화면에서 B 를 누르면 바로 닫히지 않고 메뉴: 계속 · 데스크톱으로 · 잠금 · 런처 닫기 · 다시 시작 · 잠자기 · 로그아웃 · PC 다시 시작 · 종료.
---
- B on the first home screen no longer closes it at once: a menu with Continue, To the desktop, Lock, close or restart the launcher, Sleep, Sign out, Restart and Shut down.

## 1.5.0 (2026-12-18) — 부드러운 화면 · 게임 종료 후 동작 · 극한 성능 · Smooth screens, after-game action, extreme performance
- **화면 전환이 훨씬 부드럽게**: 홈 한 프레임을 그리는 시간 1080p 기준 약 95 ms → 6 ms (표지 · 배경을 칸 크기로 미리 줄여 두고, 설정 값은 프레임마다 다시 읽지 않음). 144Hz 모니터에서도 설정한 프레임에 맞게.
- **크로스 테마 물결 배경**이 버튼을 눌러야만 움직이던 문제 수정.
- **게임이 끝나면**: 기억하기 (게임을 연 곳으로) · PlayNow 홈 · Steam 빅 픽처 · Xbox 모드 · 스트리밍 연결 끊기 · 아무것도 안 함. PlayNow 에서 연 게임과 Steam 게임을 감지. 설정 창 › 게임, 홈 설정 › 게임 목록. (연결 끊기는 PlayNow Host 0.1.6 이상)
- **⚠ 극한 성능 프리셋** (성능 · 호환): 전원 · 화면 주사율 · Windows 최적화 전부 · PlayNow 화면 프레임 · PlayNow Host 인코더 초저지연을 한 번에. 경고 후 적용, 바꾸기 전 값으로 되돌리기. (Host 설정은 0.1.6 이상)
- **창 모드**를 화면 설정에서 따로 분리: 모드마다 한 줄, 설명이 다 보임.
- 화상 키보드 설정의 막대가 값과 맞지 않고 100% 가 잘려 보이던 문제 수정.
---
- Much smoother screens: one home frame at 1080p drops from about 95 ms to 6 ms (covers and backdrops pre-scaled, setting values not re-read every frame), so 144 Hz monitors get the frame rate you set.
- The cross theme's wave background no longer moves only when a button is pressed.
- When a game ends: remember (back where it was started), PlayNow home, Steam Big Picture, Xbox mode, end the streaming connection, or nothing. Detects games started from PlayNow and Steam games. (Ending the connection needs PlayNow Host 0.1.6+.)
- ⚠ Extreme performance preset (Performance): power, refresh rate, every Windows optimisation, PlayNow frame rate and the PlayNow Host ultra-low-latency encoder in one go, with a warning and an undo. (Host settings need 0.1.6+.)
- Window mode has its own page, one row per mode with its description.
- On-screen keyboard sliders now match their values and "100%" is no longer cut off.

## 1.4.1 (2026-12-18) — Host 설치 · 삭제 수정 · Host install and removal fixes
- `PlayNow.exe --install-host` 를 명령 줄에서 바로 실행해도 관리자 권한을 묻고 설치 (전에는 권한 없이 진행돼 서비스 · 방화벽이 빠진 채 '완료' 로 끝날 수 있었음). 서비스가 실제로 등록됐는지 확인.
- Host 폴더를 찾지 못해도 남은 데이터 · 서비스 · 방화벽 규칙이 있으면 PlayNow 삭제 (LauncherNow 포함) · 'Host 삭제' 때 모두 지움.
---
- `PlayNow.exe --install-host` run from the command line now asks for admin rights (before, it could finish as "done" without the service and firewall rules); the service is checked after install.
- Removing PlayNow (also from LauncherNow) or "Remove Host" also clears leftover Host data, service and firewall rules when the Host folder itself is gone.

## 1.4.0 (2026-12-18) — Host 관리 · 스토어 · Windows 설정 · 창 모드 · Host management, stores, Windows settings, window modes
- **PlayNow Host 관리**: 설정 창 › 원격에서 Host 받아서 설치 (압축 해제 · 서비스 · 방화벽 · 가상 패드 드라이버까지 자동, 관리자 확인 1번) · 다시 설치 · 삭제. Host 는 언제나 PlayNow 폴더 안 (Host 폴더). 감지가 안 되면 새로 고침 · 스캔 · 직접 지정, 다른 곳에 있으면 'PlayNow 폴더로 옮기기' (설정 · 짝지은 기기 유지). '웹에서 설정' 도 그대로.
- **기기 권한**: 웹 대신 프로그램에서 기기마다 권한 (입력 · 클립보드 · 파일 · 명령 · 앱 실행) 을 켜고 끄고, 짝 끊기. '새로 연결하는 기기에 모든 권한' 은 경고 후 확인 문구를 입력해야 켜짐. 처음 설정에서도 안내.
- **PlayNow 를 지우면 Host 도**: 제거할 때 (LauncherNow 에서 지워도) PlayNow Host 서비스 · 파일 · 데이터까지 지움.
- **게임 목록 스토어**: Steam · Epic · GOG GALAXY · Ubisoft Connect · EA app · Battle.net · Xbox(PC) 게임. 스토어마다 켜기/끄기 (기본은 Steam 만), 설정 창 › 게임 · 홈 설정 › 게임 목록. Battle.net 게임은 Battle.net 으로 실행.
- **Windows 설정** (홈 설정 › Windows, 게임패드로): 전원 관리 옵션 · 화면 끄기 · 절전 시간, 밝기 · HDR · 야간 모드, 소리 · 출력 장치, 네트워크 상태 · Wi-Fi · 블루투스, 어두운 모드 · 투명 효과 · 게임 모드 · 알림 배너, Windows 업데이트 · 저장 공간 · 앱 · PC 정보. 바로 못 바꾸는 것은 Windows 설정의 해당 화면을 엶.
- **창 모드**: 보더리스 (기본, 작업 표시줄까지 덮음) · 전체 화면 · 창 포커스 · 일반 창. 해상도가 바뀌면 바로 다시 맞춤.
- **마우스 커서 숨기기** (기본 켜짐): 홈에서는 커서를 숨기고, 마우스를 움직이면 잠깐 보임.
- **화면**: 주사율 · 디스플레이 배율 바꾸기, PlayNow UI 크기 (자동 = 배율에 맞춤, 70–200%). 화면이 더 부드럽게 (프레임 맞춤 · 더 빠른 움직임).
- **화상 키보드**: 투명도 · 위치 (아래 · 가운데 · 위 · 끌어서 직접) · 크기 · 너비 · 높이.
- **가이드 버튼 충돌 검사**: 처음 설정 · 컨트롤러 설정에서 Steam (가이드 버튼으로 Steam 열기 · 가이드 버튼 단축키) · Xbox Game Bar 등을 찾아, 끌 수 있으면 확인 후 끄고 아니면 끄는 법 안내.
- **키 맵핑은 기본 꺼짐**, 처음 설정에서 켤 수 있음. 홈에서 Start 를 누르면 사이드 메뉴로 포커스.
- **효과음이 스트리밍 중 폰에서도 들리게**: 소리마다 지금의 기본 출력 장치로 재생.
- 라이브러리를 내리면 게임 표지가 위 줄을 덮던 문제 수정.
---
- PlayNow Host management in Settings › Remote: download and install (unpack, service, firewall and virtual gamepad driver, one admin prompt), reinstall and remove. Host always lives in the PlayNow folder; refresh, scan or choose it when it isn't detected, and move an outside copy in (keeping settings and pairings). "Settings on the web" stays.
- Per-device permissions in the app instead of the web page, plus unpairing. "Full permissions for new devices" needs a warning and a typed confirmation; the first-run setup explains it.
- Uninstalling PlayNow (also from LauncherNow) removes PlayNow Host, its service and data.
- Game list stores: Steam, Epic, GOG GALAXY, Ubisoft Connect, EA app, Battle.net and Xbox (PC), each on or off (Steam only by default).
- Windows settings with a gamepad: power plan, screen-off and sleep times, brightness, HDR, night light, sound devices, network, Wi-Fi, Bluetooth, dark mode, transparency, Game Mode, notification banners, Windows Update, storage, apps and About; anything not set directly opens its Windows Settings page.
- Window modes: borderless (default, covers the taskbar), full screen, focused window, normal window; refits at once when the resolution changes.
- Hides the mouse cursor on the home (on by default; moving the mouse shows it briefly).
- Refresh rate, display scale and PlayNow UI size (auto follows the scale); smoother motion.
- On-screen keyboard opacity, position (bottom, center, top or dragged), size, width and height.
- Guide-button conflict check (Steam guide-button settings, Xbox Game Bar and others) in first-run setup and controller settings.
- Key mapping is off by default; Start on the home focuses the side menu; sound effects follow the current default output so they reach the phone while streaming; library covers no longer draw over the header.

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
