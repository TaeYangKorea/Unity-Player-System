# Unity Player System

Unity 6 기반의 3인칭 액션 게임에서 직접 구현한 플레이어 이동 및 회피 시스템입니다.

## 주요 기능

### PlayerMove.cs
- 카메라 방향 기반 플레이어 이동
- 달리기, 점프 및 공중 이동 제어
- 가속 및 감속 처리
- 락온 및 애니메이션 연동
- 외부 힘 및 발소리 처리

### PlayerDodge.cs
- 방향별 회피 및 속도 보정
- 회피 중 이동 제한
- 무적 프레임 및 쿨타임 처리
- 회피 애니메이션 연동

## 개발 환경

- Unity 6
- C#
- Unity Input System
- Rigidbody 기반 물리 처리

## 의존성 및 참고사항

본 저장소는 기존 게임 프로젝트에서 직접 구현한 플레이어 시스템의 일부 소스코드를 추출하여 정리한 것입니다.

PlayerMove와 PlayerDodge는 서로 연동되며, 기존 프로젝트의 다음 클래스에도 의존합니다.

- LockOnController
- SwordEquipController
- CameraTargetController
- GameAudioManager

따라서 현재 저장소는 전체 실행 가능한 게임 프로젝트가 아닌 플레이어 시스템의 구현 구조와 핵심 로직을 공유하기 위한 저장소입니다.
