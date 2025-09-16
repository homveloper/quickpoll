# QuickPoll

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)
![HTMX](https://img.shields.io/badge/HTMX-3366CC?style=for-the-badge&logo=htmx&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)

QuickPoll은 ASP.NET Core와 Redis Stack으로 구축된 투표 애플리케이션 사이드 프로젝트입니다. 사용자는 즉시 투표를 생성하고, 투표하며, 결과를 확인할 수 있습니다.

이 프로젝트는 **Spec Driven Development** 및 **C# 웹서버 프로토타이핑**을 위한 학습 목적으로 개발되었으며, GitHub Speckit을 기반으로 진행되었습니다.

## 📸 스크린샷

<table>
  <tr>
    <td width="33%"><img src="docs/images/index.png" alt="메인 페이지" width="100%"></td>
    <td width="33%"><img src="docs/images/poll.png" alt="투표 생성" width="100%"></td>
    <td width="33%"><img src="docs/images/voted.png" alt="투표 결과" width="100%"></td>
  </tr>
  <tr>
    <td align="center"><strong>🏠 메인 페이지</strong></td>
    <td align="center"><strong>➕ 투표 생성</strong></td>
    <td align="center"><strong>🗳️ 투표 결과</strong></td>
  </tr>
</table>

## 🚀 주요 기능

- **즉시 투표 생성**: 몇 초 안에 여러 옵션으로 투표 생성
- **HTMX 투표**: HTMX를 사용한 페이지 새로고침 없는 투표
- **시각적 결과**: 애니메이션 진행 막대로 투표 결과 확인
- **피드 시스템**: 최신 및 인기 투표 둘러보기
- **투표 제한**: 토큰 버킷 알고리즘을 사용한 투표 스팸 보호
- **반응형 디자인**: 데스크톱과 모바일에서 원활한 작동
- **중복 투표 방지**: 사용자당 투표당 한 번만 투표 보장
- **소셜 공유**: 트위터나 직접 링크로 투표 공유
- **탭별 투표**: 개발환경에서 탭별 독립적인 투표 가능

## 🏗️ 아키텍처

이 프로젝트는 다음 구조로 클린 아키텍처 원칙을 따릅니다:

- **QuickPoll.Web**: ASP.NET Core 웹 애플리케이션 (프레젠테이션 레이어)
- **QuickPoll.Core**: 도메인 엔티티 및 비즈니스 로직 인터페이스
- **QuickPoll.Infrastructure**: Redis Stack을 사용한 데이터 액세스 레이어
- **QuickPoll.UnitTests**: 단위 및 통합 테스트

## 🛠️ 기술 스택

- **백엔드**: ASP.NET Core 8.0 with Razor Pages
- **데이터베이스**: Redis Stack (Redis + RedisJSON + RedisSearch)
- **프론트엔드**: HTMX, Bootstrap 5, Font Awesome
- **테스팅**: xUnit, Moq, ASP.NET Core Testing
- **부하 테스팅**: K6
- **컨테이너화**: Docker & Docker Compose