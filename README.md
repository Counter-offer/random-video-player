# Random Video Player | 랜덤 영상 플레이어

Windows 폴더에서 영상 파일을 무작위로 뽑아 재생하는 데스크톱 앱입니다. 여러 편을 한 번에 고를 수 있고, 원하면 추첨 이력을 기억해 아직 뽑지 않은 영상부터 선택합니다.

## 다운로드

[최신 릴리스에서 Windows용 ZIP을 받으세요](../../releases/latest). 압축을 푼 뒤 `랜덤_영상_플레이어.exe`를 실행하면 됩니다. 별도의 Python 설치는 필요하지 않습니다.

## 주요 기능

- 폴더에서 원하는 개수의 영상을 무작위로 선택
- 하위 폴더 검색 선택
- 최근 사용 폴더 최대 8개 기억
- 중복 방지 옵션: 폴더별 추첨 기록을 저장해 다음 실행 때도 이어서 사용
- 남은 미추첨 영상이 요청 개수보다 적으면 남은 영상과 새 회차 영상을 섞어 선택
- PotPlayer가 설치되어 있으면 우선 사용하고, 없으면 Windows 기본 영상 앱으로 열기
- 임시 재생목록을 사용해 긴 경로에서 발생하는 재생 오류를 줄임

지원 확장자: 3GP, AVI, M2TS, M4V, MKV, MOV, MP4, MPEG, MPG, MTS, TS, WEBM, WMV

## 소스 코드

- `RandomVideoPlayer.cs`: Windows 실행 파일에 사용된 C# WinForms 버전
- `랜덤_영상_재생기.pyw`: Python 3 표준 라이브러리(Tkinter) 버전

설정과 중복 방지 이력은 각 PC의 사용자 AppData에 저장되며, 영상 파일 자체는 수정하지 않습니다.

## 실행 파일 정보

릴리스 ZIP: `random-video-player-windows.zip`  
SHA-256: `19DC43E507E3ADA931BA9102B6E5D0F05E0A2BFE65F738E484052CD2EC5AF735`

실행 파일은 코드 서명되지 않았으므로 Windows SmartScreen 또는 백신에서 경고할 수 있습니다. 실행 전에는 소스를 검토하고, 필요하면 위 SHA-256 값을 다운로드 파일과 비교해 주세요.

## 라이선스

저장소는 공개되어 있지만, 별도 오픈소스 라이선스는 지정하지 않았습니다.

---

## English

A lightweight Windows desktop app that randomly selects videos from a folder and opens them in your preferred player.

### Download

Download the [latest Windows ZIP release](../../releases/latest), extract it, and run `랜덤_영상_플레이어.exe`. Python is not required for the bundled executable.

### Features

- Randomly select a configurable number of videos
- Optionally include subfolders
- Remember up to 8 recently used folders
- Optional repeat prevention with persistent, folder-specific draw history
- When a draw uses up the remaining videos, continue with a new cycle; if needed, combine the remaining items with picks from the next cycle
- Prefer PotPlayer when installed; otherwise use the Windows default app for video files
- Use a temporary playlist to avoid command-line length problems with long file paths

Supported formats: 3GP, AVI, M2TS, M4V, MKV, MOV, MP4, MPEG, MPG, MTS, TS, WEBM, and WMV.

### Source code

- `RandomVideoPlayer.cs`: C# WinForms source used for the Windows executable
- `랜덤_영상_재생기.pyw`: Python 3 / Tkinter version

Settings and draw history are stored in the current Windows user's AppData folder. The app does not modify video files.

### Executable and security

Release ZIP: `random-video-player-windows.zip`  
SHA-256: `19DC43E507E3ADA931BA9102B6E5D0F05E0A2BFE65F738E484052CD2EC5AF735`

The executable is unsigned, so Windows SmartScreen or antivirus software may show a warning. Review the source code and compare the SHA-256 checksum if desired.

### License

This repository is public, but no open-source license has been specified.
