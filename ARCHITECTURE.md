# LobotomyUIRemake Architecture

## 1. 기술 스택 및 필수 제약
- **타깃 런타임:** `.NET Framework 3.5` (`net35` / C# 3.0 문법 준수 — 문자열 보간 `$""`, `?.`, `nameof` 등 C# 6+ 문법 사용 금지)
- **엔진:** Unity `2017.4.7f1` (Mono)
- **패치 라이브러리:** 게임 `Managed\0Harmony.dll` (**Harmony 1.x API**: `Harmony`, `HarmonyInstance`, `HarmonyMethod`)
- **BaseMod 진입점 규약:**
  - 빌드된 `LobotomyUIRemake.dll`은 모드 폴더 최상위(`BaseMods\LobotomyUIRemake\`)에 배치
  - 진입 클래스는 `public class Harmony_Patch`, 진입 생성자는 `public Harmony_Patch()`

## 2. 저작권 및 비배포 원칙
- 게임 원본 파일(`Assembly-CSharp.dll`, `.assets` 등)은 절대 수정하거나 프로젝트/GitHub 저장소에 포함하지 않는다.
- `_ReferenceOriginals/`, `CustomUI/*.png`, `bin/`, `obj/`, `*.dll`, `mod_log.txt`, `dumped_sprites.txt`는 `.gitignore`로 차단한다.

## 3. 모듈 구조 (`src/`)
- `src/Core/`
  - `Harmony_Patch.cs`: BaseMod 진입점 및 모듈 초기화 조율
  - `ModConfig.cs`: `config.txt` 파싱 및 모듈/최적화 스위치 관리
  - `ModLogger.cs`: `mod_log.txt` 스레드 안전 로깅
  - `AssetLoader.cs`: `CustomUI/`·`CustomWorld/` PNG 로드·캐싱 및 고해상도(2x~4x) `pixelsPerUnit`·`border` 보정 `Sprite` 생성
  - `BundleManager.cs`: `CustomWorld/Bundles/` 3D AssetBundle 및 프리팹 캐싱 로드
  - `Scene3DHelper.cs`: 공통 3D 조명, 월드 스케일 보정, 경로 탐색, 카메라 시야 컬링 판별
- `src/Visual/`
  - `UIReplacer.cs`: 공통 `UnityEngine.UI.Image` 자동 교체, 스프라이트 덤프 및 원본 밑그림 추출
  - `WorldSpriteReplacer.cs`: 인게임 `SpriteRenderer` 자동 교체, 바닐라 오버레이 숨김, 월드 덤프 (`EnableInGameVisual`)
  - `Room3DReplacer.cs`: 데이터 테이블 기반 3D 디오라마(지휘팀 메인실·보조실 `malkuth_subsefira_3d`·복도 `malkuth_hallway_3d`·격리실 `isolate_room_3d`) 소환, 시차 및 시야 밖 라이트 컬링 (`EnableRoom3D`)
  - `IsolateLightController.cs`: 격리실 평시/작업 유형(본능·통찰·애착·억압)/폭주·탈출 동적 포인트 라이트 제어
  - `Door3DReplacer.cs`: 3D 문 프리팹 소환 및 `PassageDoor` 열림/닫힘 Harmony 연동 (`EnableDoor3D`)
  - `Title/TitleRemake.cs`: `NewTitleScene` 3D 시설 리메이크 조율, 배경/로고 문구/그룹 오프셋 적용
  - `Title/TitleButtonManager.cs`: 6개 메뉴 버튼 3D 철판 PNG 교체, 호버/비활성 상태, `TitleSelect` 검은 테두리 숨김
  - `Title/TitleEffects.cs`: 2.5D 패럴랙스, 비상등 호흡, 형광등 깜빡임, 먼지 입자, 좌하단 그라데이션
- `src/Optimize/`
  - `OptimizeModule.cs`: `UI.Text` 중복 리빌드 차단, 씬 전환 시 미사용 에셋 정리 (`EnableOptimization`)
- `src/Abnormalities/`
  - `AbnormalityModule.cs`: 향후 신규 환상체/E.G.O 추가 모듈 (`EnableAbnormalities`)

## 4. 3D 카툰 디오라마 공통 규격 (`ToonOutline.shader` & Maya)
- **셰이더 (`UnityAssets/Shaders/ToonOutline.shader`):**
  - 외곽선 기본색: 딥 웜 차콜 `#161311` (`_OutlineScale` 위계 배율: 캐릭터·환상체 `1.15x`, 구조·기계 `1.00x`, 배관·소품 `0.60x`)
  - 그림자 틴트: 다크 슬레이트 틸 `#263038` 블렌드 + 림라이트 강도 상한 `0.25` + `ForwardAdd` 포인트 라이트 과노출 억제
- **Maya 공통 상수 (`C:\AI\lobotomy_3d\diorama_common.py`):**
  - 뒷벽 테이퍼 비율 및 바닥 기준선 통일(`TAPER_RATIO = 0.80`), Unity 배치 시 `Euler(0, 180, 0)` 보정
