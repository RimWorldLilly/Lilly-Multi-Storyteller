# AI 작업 가이드

- 대상: RimWorld 1.7, .NET SDK 10. PackageId: Lilly.MultiStoryteller.
- 공통 지침: https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD
- 프로젝트: `Source/LillyMultiStoryteller.csproj`, AssemblyName `LillyMultiStoryteller`, RootNamespace `Lilly.MultiStoryteller`.
- 출력 DLL: `Assemblies/LillyMultiStoryteller.dll`.
- `Build.bat`: 모드 루트 기준 상대경로로 게임 루트의 Assembly-CSharp.dll / UnityStubs.dll 및 Harmony 3.0의 RimWorld 1.7 DLL을 검사하고 .NET SDK 10 Release 빌드를 실행한다.
- `.github/workflows/build.yml`: Windows 러너에서 .NET SDK 10과 RimWorldModBase 저장소의 `dll/` 참조 DLL을 사용해 빌드한다. 성공 및 DLL 존재를 확인한 경우에만 모드 DLL을 커밋한다. 생성 DLL 커밋은 About 버전과 CHANGELOG도 함께 갱신한다.
- `Source/MultiStoryteller.cs`: 설정, 게임별 추가 Storyteller 저장, Find.Storyteller 문맥 패치 및 기본 틱 후 실행.
- 기본 월드 스토리텔러는 교체하지 않는다. 중복 및 고정 상한 없는 추가 수량을 유지한다.
- 추가 인스턴스 실행 중에만 Find.Storyteller를 임시 전환하고 finally에서 복원한다. 직접 Game.storyteller 참조는 전환되지 않는다.
- 원본 Storyteller.ExposeData는 컴포넌트 상태 자체를 저장하지 않는다. 저장·로드 후 타이머 재초기화 여부를 검증해야 한다.
- 게임 내 세이브·로드, 컴포넌트 상태, 타이밍, 성능 및 다른 모드 호환성은 별도 테스트가 필요하다.
- 현재 코드의 컴파일 성공은 게임 내 동작 검증을 의미하지 않는다. 실제 수행한 빌드와 게임 테스트만 완료로 기록한다.
- 계획 및 테스트 상태: `plan.md`.
