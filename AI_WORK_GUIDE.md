# AI 작업 가이드

- 저장소: RimWorldLilly/Lilly-Multi-Storyteller, main
- 대상: RimWorld 1.7, .NET SDK 10
- 현재 상태: 기획 단계. C# 및 모드 리소스 미구현.
- 설계 및 테스트 상태: [plan.md](plan.md)
- 공통 규칙: [RimWorldModBase](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)
- 기본 월드 스토리텔러를 교체하지 않는다. 추가 스토리텔러의 중복 등록과 고정 상한 없는 구성을 유지한다.
- 게임 API는 1.7 참조 DLL과 대조하고 미검증 패치 대상을 확정하지 않는다.
