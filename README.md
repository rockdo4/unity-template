# Unity Template

Unity 6.7 / URP 17.7 기반 프로젝트 템플릿. GitHub **템플릿 저장소(Template repository)** 로 새 프로젝트를 만들 수 있습니다.

## 새 프로젝트 시작

1. GitHub에서 **Use this template** → 새 저장소 생성 (또는 `git clone` 후 `origin` 변경).
2. Unity Hub로 프로젝트 열기 → **Edit > Project Settings > Player**에서 `companyName`, `productName` 변경.
3. 이 README를 프로젝트 소개로 교체.
4. 최초 1회 로컬 개발 환경 초기화(에이전트의 `/setup` 스킬로도 실행 가능):

```bash
bash .agents/skills/setup/setup.sh
```

5. 쓰지 않는 추가 패키지([목록](#공식-템플릿에-더한-것))는 제거한다. NuGet 패키지는 에디터의 **NuGet > Manage NuGet Packages**에서, 나머지는 에디터를 연 상태에서:

```bash
unity command package remove --project-path . --name <패키지> --confirm true --wait true
```

6. 에이전트는 `unity` CLI(`com.unity.pipeline`)로 열린 에디터를 다룬다. 연결 확인: `unity status`.
7. Windows에서는 `.claude/skills` 심볼릭 링크를 위해 개발자 모드를 켜고 `git config core.symlinks true` 후 체크아웃한다.
8. 스토어에 올리려면 프로젝트마다 앱 식별자(2번의 회사명·제품명에서 자동으로 정해짐), 서명 키, AAB 빌드 설정(**Build App Bundle (Google Play)**)이 필요하다.
9. GitHub Actions의 Claude 워크플로(`.github/workflows/`)를 쓰려면 `claude setup-token`으로 만든 토큰을 새 저장소의 **Settings > Secrets and variables > Actions**에 `CLAUDE_CODE_OAUTH_TOKEN`으로 등록한다. 시크릿은 템플릿에서 복사되지 않는다. 쓰지 않으면 워크플로 파일을 지운다.

## 공식 템플릿에 더한 것

유니티 공식 **Universal 3D** 템플릿(`com.unity.template.urp-blank` 17.3.2)을 기준으로 아래 항목만 더했다.

| 추가 패키지       | 이유                                                                          |
| ----------------- | ----------------------------------------------------------------------------- |
| UniTask           | 비동기 처리. `SceneLoader`와 테스트가 사용하므로, 제거하려면 함께 지운다      |
| R3 (UPM + NuGet)  | 반응형 이벤트 처리                                                            |
| VContainer        | 의존성 주입                                                                   |
| NuGetForUnity     | NuGet 패키지 설치                                                             |
| CsvHelper (NuGet) | CSV 읽기·쓰기                                                                 |
| Newtonsoft Json   | JSON 직렬화                                                                   |
| Unity Pipeline    | `unity` CLI로 에디터 제어                                                     |
| Test Framework    | 테스트 실행(공식 템플릿에도 의존성으로 포함)                                  |
| 내장 모듈         | 오디오, 2D 물리, 파티클, 비디오, 지형, 타일맵, 웹 요청 등 자주 쓰는 엔진 기능 |

추가 코드:

- `Assets/Scripts/Core/`: 비동기 씬 전환 `SceneLoader`, 단일 컴포넌트 `SingletonBehaviour<T>`
- `Assets/Tests/`: 위 코드의 테스트. **Window > General > Test Runner**에서 실행한다.

추가 설정:

- Android: IL2CPP, ARM64(Google Play 64비트 요구)
- TextMesh Pro 기본 폰트: Pretendard(한글)

공식 템플릿의 `Readme.asset`과 `TutorialInfo`는 넣지 않았다.

## 공식 유니티 템플릿 업데이트 반영

Unity Hub의 Universal 3D 템플릿이 업데이트되면 에이전트의 `/update-from-unity-template` 스킬을 실행한다. 마지막으로 반영한 버전 이후 공식 템플릿에서 바뀐 부분을 보여주고, 고른 항목만 적용한다. 비교만 하려면:

```bash
bash .agents/skills/update-from-unity-template/diff-template.sh
```

대용량 바이너리가 많아지면, 새 저장소에서 [Git LFS](https://git-lfs.github.com/)를 별도로 도입하면 됩니다.
