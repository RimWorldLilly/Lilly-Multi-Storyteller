# AI 작업 가이드

- 대상: RimWorld 1.7, .NET SDK 10. PackageId Lilly.MultiStoryteller.
- 공통 지침: https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD
- Source/MultiStoryteller.cs: 설정, 게임별 추가 Storyteller 저장, Find.Storyteller 문맥 패치 및 기본 틱 후 실행.
- 기본 월드 스토리텔러는 교체하지 않는다. 중복 및 고정 상한 없는 추가 수량을 유지한다.
- 추가 인스턴스 실행 중에만 Find.Storyteller를 임시 전환하고 finally에서 복원한다. 직접 Game.storyteller 참조는 전환되지 않는다.
- 원본 Storyteller.ExposeData는 컴포넌트 상태 자체를 저장하지 않는다. 저장·로드 후 타이머 재초기화 여부를 검증해야 한다.
- 실제 DLL 빌드 및 게임 테스트 미실행. plan.md 참조.
