# 개발자 안내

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
