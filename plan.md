# Lilly Multi Storyteller 개발 계획

## 요구사항
- R1: 월드 기본 스토리텔러 유지.
- R2: 모드 옵션에서 추가 종류와 수량 선택. 동일 종류 중복, 고정 상한 없음.
- R3: 추가 인스턴스별 실행 및 세이브별 상태 유지.
- R4: 설치된 모드의 StorytellerDef 선택.
- R5: 원본을 보존하는 편집용 StorytellerDef 복제 및 프로필 저장.
- R6: 기본 필드와 컴포넌트 필드 편집, 컴포넌트 추가·삭제·순서 변경.

## 구현 상태
- [~] 설정 UI 및 수량 관리: Source/MultiStoryteller.cs
- [~] 기본 StorytellerTick 이후 추가 인스턴스 실행 및 Find.Storyteller 문맥 전환.
- [~] GameComponent를 통한 인스턴스 저장.
- [x] 편집 프로필 복제·저장 및 재시작 후 Def 재등록 코드.
- [x] 기본/컴포넌트 스칼라 필드 편집 및 컴포넌트 구성 편집 UI.
- [x] T7a: GitHub Actions에서 .NET SDK 10 Release 빌드 성공 및 DLL 생성 확인. Run #2, 0 warnings / 0 errors.
- [ ] T7b: 실제 게임 실행 및 모드 옵션 UI 확인.
- [ ] T8: 복제본 필드 변경 후 저장·재시작·새 게임 선택창 노출 확인.
- [ ] T9: 컴포넌트 추가·삭제·이동 및 기존 필드 오버라이드 재배치 확인.

## 기술 근거
RimWorldLib의 Assembly-CSharp/RimWorld/Storyteller.cs에서 생성자, StorytellerTick, ExposeData를 확인했다. Find.Storyteller는 Current.Game.storyteller를 반환한다. 원본 Storyteller는 컴포넌트를 재초기화하며 모든 컴포넌트 내부 상태를 직렬화하지 않는다. 일부 게임 상태(대상 StoryState, 적응도 등)는 공유된다. 직접 Game.storyteller를 참조하는 코드와 다른 모드의 동작은 별도 검증이 필요하다.

## 검증 계획
- [ ] T1: 추가 0명일 때 기본 동작 유지.
- [ ] T2: 동일 종류 5명 이상 등록 및 독립 실행.
- [ ] T3: 다른 종류 혼합, 실행 중 수량 변경.
- [ ] T4: 저장·불러오기 후 큐와 컴포넌트 타이머 확인.
- [ ] T5: 다수 인스턴스 성능 및 예외 확인.
- [ ] T6: 다른 스토리텔러 모드와 호환성.
- [ ] T7b: 게임 내 UI 및 동작 확인.

설정은 전역이며 세이브별 인스턴스와 동기화된다. 누락된 Def는 건너뛴다. 수량 감소 시 뒤쪽 인스턴스를 제거한다.

## 현재 검증 결과
- 컴파일: 통과. GitHub Actions Windows 러너, .NET SDK 10.0.405, Release 구성.
- 산출물: `Assemblies/LillyMultiStoryteller.dll` 생성 및 저장소 반영 완료.
- 컴파일 진단: 0 warnings, 0 errors.
- 게임 실행·세이브/로드·UI·호환성 테스트: 아직 수행하지 않음.


## 스토리텔러 편집 기능 범위
- 원본 StorytellerDef를 직접 수정하지 않는다. 처음 편집을 누르면 LillyMulti_ 접두사 복제 Def와 전역 프로필을 만든다.
- 복제 Def는 기존 모드 옵션 목록에 독립된 항목으로 표시되며, + / - 로 다중 인스턴스에 사용할 수 있다.
- 기본 필드와 StorytellerCompProperties 필드 중 bool, 정수/실수, 문자열, enum, Def 참조를 편집한다.
- 컴포넌트 선택, 삭제, 위/아래 순서 변경을 지원한다. 변경된 컴포넌트 인덱스에 맞춰 저장된 필드 오버라이드 경로도 재배치한다.
- 리스트, SimpleCurve, FloatRange, 중첩 객체 및 사용자 정의 복합 타입은 미지원이다.
- 편집된 정의는 모드 초기화 시 재등록된다. 이미 생성된 런타임 Storyteller 인스턴스의 컴포넌트 객체는 자동 재생성되지 않으므로, 현재 세이브에 적용 여부는 게임 내 검증이 필요하다.
