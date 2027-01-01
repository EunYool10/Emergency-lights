# 개발자 안내

## 게임

Unity 6000.3.31f1(Unity 6.3 LTS), URP로 만듭니다. 저장소 폴더를 Unity Hub에서 그대로 엽니다.

| 위치 | 내용 |
| --- | --- |
| Assets/Scenes/Title.unity | 시작 화면 |
| Assets/Settings/TitleEvents.asset | 이벤트마다의 대기 시간, 실행 시간, 확률 |
| Assets/Scripts/Title/EventScheduler.cs | 모든 이벤트의 시작, 종료, 겹침 방지 |
| Assets/Scripts/Title/GuardAnimator.cs | 경비원의 고개, 눈, 머리카락, 호흡, 시선 |
| Assets/Scripts/Title/TitleGlitch.cs | 제목 글리치 |
| Assets/Scripts/Title/CctvFeed.cs | CCTV 영상, 시각, 신호 오류 |
| Assets/Scripts/Title/CctvShadow.cs | 복도를 지나는 그림자 |
| Assets/Editor/TitleSceneBuilder.cs | 시작 화면 장면과 재질을 만드는 편집기 메뉴 |
| tools/installer | 설치 파일을 만드는 Inno Setup 스크립트 |
| tools/title_art | 원본 그림을 레이어로 나누고 효과음을 만드는 파이썬 스크립트 |

편집기 메뉴 `창변 > 시작 화면 다시 만들기`는 시작 화면을 처음부터 다시 만들고, 장면에서 직접 고친 내용을 덮어씁니다. `창변 > Windows 빌드`는 build/windows에, `창변 > 개발자용 테스트 빌드`는 build/dev에 실행 파일을 만듭니다.

설치 파일은 두 빌드를 만든 뒤 Inno Setup 6으로 만들고, build/setup에 생깁니다.

~~~sh
ISCC tools/installer/changbyeon.iss
ISCC /DDev tools/installer/changbyeon.iss
~~~

개발자용 테스트 빌드는 `-probe shots|menu|keys|calendar|soak -out 폴더` 인자로 화면 저장, 메뉴 점검, 달력 점검, 장시간 점검을 합니다.

## 저장소 구성

- README.md는 프로젝트 소개와 자동 갱신 기여자 목록을 담습니다.
- CONTRIBUTORS.md는 기본 브랜치의 커밋 작성자와 공동 작성자 목록입니다.
- scripts/update_contributors.mjs는 GitHub API에서 커밋 작성자와 공동 작성자(Co-authored-by)를 집계합니다.
- scripts/update_contributors.test.mjs는 기여자 계정 집계 함수를 검사합니다.
- .github/workflows/contributors.yml은 README와 기여자 목록을 갱신합니다.
- .github/workflows/check.yml은 문서와 스크립트를 검사합니다.
- .github/dependabot.yml은 GitHub Actions 업데이트를 확인합니다.
- SECURITY.md는 보안 신고 방법과 처리 절차를 담습니다.

## 로컬 확인

Node.js 20 이상과 Git을 설치합니다.

~~~sh
node --check scripts/update_contributors.mjs
node scripts/update_contributors.mjs
node --test scripts/update_contributors.test.mjs
git diff -- README.md CONTRIBUTORS.md
~~~

두 번째 명령은 GitHub API를 호출하고 로컬 문서를 수정합니다. 공동 작성자는 GITHUB_TOKEN이 있을 때 집계합니다. 비공개 저장소에서는 적절한 읽기 권한의 GITHUB_TOKEN과 GITHUB_REPOSITORY를 환경변수로 설정합니다. 토큰을 커밋하지 않습니다.

## 변경 및 검토

작업 브랜치에서 수정하고 풀 리퀘스트를 엽니다. main에 푸시되면 GitHub Actions가 기여자 표를 갱신합니다. README의 contributors 시작 및 종료 주석 사이 영역은 자동으로 관리됩니다.

워크플로가 커밋하려면 저장소의 Actions 설정에서 해당 워크플로에 콘텐츠 쓰기 권한을 허용해야 합니다. 브랜치 보호 규칙이 직접 푸시를 막으면 워크플로 권한과 저장소 규칙을 확인합니다.
