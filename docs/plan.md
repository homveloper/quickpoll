
# QuickPoll - Implementation Plan Document

## 🏗️ 기술 아키텍처

### 기술 스택
- **Backend**: C# ASP.NET Core 8.0
- **Database & Cache**: Redis Stack (RedisJSON, Search)
- **Frontend**: Razor Pages, HTMX, Alpine.js
- **Container**: Docker & Docker Compose
- **Testing**: K6 (부하 테스트), xUnit (단위 테스트)

### 아키텍처 패턴
- **Backend**: Clean Architecture (3-Layer)
- **API & UI**: Server-Side Rendering (SSR) with Razor Pages. Dynamic UI updates via HTMX (HTML over the wire).
- **Data**: In-Memory (L1 Cache) + Redis Stack (Primary Storage)


## 🔗 API 명세

### RESTful Endpoints

#### 투표 관리
```yaml
POST /api/polls
  설명: 새 투표 생성
  요청: { title: string, options: string[] }
  응답: { id: number, shareUrl: string }
  
GET /api/polls/{id}
  설명: 특정 투표 상세 정보 조회
  응답: { id, title, options, totalVotes, isActive }
  
POST /api/polls/{id}/vote
  설명: 투표 참여
  요청: { optionIndex: number }
  응답: { success: boolean, results: {...} }
  
GET /api/polls/{id}/results  
  설명: 투표 결과 조회
  응답: { pollId, title, totalVotes, options: [{text, votes, percentage}] }
```

#### 피드 관련
```yaml
GET /api/polls/recent
  설명: 최근 생성된 투표 목록
  쿼리: ?page=1&size=20
  응답: { polls: [...], hasMore, nextPage }
  
GET /api/polls/trending
  설명: 인기 투표 목록 (24시간 기준)
  쿼리: ?limit=10
  응답: { polls: [...] }
  
GET /api/polls/active
  설명: 현재 활발한 투표 목록
  쿼리: ?limit=10
  응답: { polls: [...] }
```

### 응답 상태 코드
- `200 OK`: 성공
- `201 Created`: 투표 생성 성공
- `400 Bad Request`: 잘못된 요청 (중복 투표 등)
- `404 Not Found`: 투표를 찾을 수 없음
- `429 Too Many Requests`: Rate Limit 초과

---

## 📊 데이터 모델

### Poll (투표)
```typescript
{
  id: number                // 고유 ID
  title: string            // 투표 제목 (최대 200자)
  options: string[]        // 선택지 배열 (2-10개)
  totalVotes: number       // 총 투표 수
  isActive: boolean        // 활성 상태
  createdAt: datetime      // 생성 시간
  lastVoteAt: datetime     // 마지막 투표 시간
}
```

### Vote (투표 기록)
```typescript
{
  id: number               // 고유 ID
  pollId: number          // 투표 ID
  optionIndex: number     // 선택한 옵션 인덱스
  voterHash: string       // 투표자 식별 해시
  createdAt: datetime     // 투표 시간
}
```

### PollFeedItem (피드 아이템)
```typescript
{
  id: number              // 투표 ID
  title: string           // 투표 제목
  optionCount: number     // 선택지 개수
  totalVotes: number      // 총 투표 수
  createdAt: datetime     // 생성 시간
  createdAgo: string      // "3분 전" 형식
  isHot: boolean          // 인기 투표 여부
}
```

---

## 📈 성능 요구사항

### 기능적 성능 목표
- **응답 시간**: 95%의 요청이 200ms 이내 응답
- **동시 사용자**: 최소 1,000명 동시 접속 지원
- **처리량**: 초당 100개 이상의 투표 처리 (100 TPS)
- **가용성**: 99.9% 이상 (일일 다운타임 1.44분 이하)

### 사용자 경험 목표
- 페이지 초기 로드: 3초 이내
- 투표 결과 반영: 즉시 (< 100ms)
- 피드 업데이트: 5초 이내 자동 갱신
- 오류율: 0.1% 이하

---

## 🔒 보안 요구사항

### 필수 보안 기능
- **중복 투표 방지**: IP + User-Agent 조합으로 고유 사용자 식별
- **Rate Limiting**: IP당 분당 최대 10회 투표 제한
- **입력 검증**: SQL Injection, XSS 방어
- **HTTPS**: 모든 통신 암호화

### 개인정보 처리
- IP 주소는 해시 처리하여 저장
- 개인정보 수집 최소화 (익명 서비스)
- 데이터 보관 기간: 30일 후 자동 삭제

---

## 📁 프로젝트 구조

```
QuickPoll/
├── src/
│   ├── QuickPoll.API/              # Presentation Layer
│   ├── QuickPoll.Core/             # Domain Layer
│   ├── QuickPoll.Infrastructure/   # Data Access Layer
│   └── QuickPoll.Client/           # Frontend Application
├── tests/
│   ├── QuickPoll.UnitTests/
│   └── QuickPoll.LoadTests/
├── docker/
└── docs/
```

---

## 💾 데이터베이스 설계

### Redis Stack 데이터 구조
- **Primary Storage (RedisJSON)**
  - **Polls**: `poll:{id}` - `RedisJSON`을 사용하여 투표 전체 데이터를 JSON 문서로 저장.
  - **Votes**: `vote:{id}` - 개별 투표 기록을 JSON 문서로 저장.
  - **Indexing**: `RedisSearch`를 사용해 JSON 문서 내의 필드(예: `createdAt`)에 대한 보조 인덱스를 생성하여 빠른 조회를 지원.

- **Counters & Feeds (Core Redis)**
  - **Hash**: `poll:counters:{id}` - 옵션별 투표 수를 저장하는 실시간 카운터.
  - **Set**: `poll:voters:{id}` - 중복 투표 방지를 위한 투표자 해시 목록.
  - **Sorted Set**: `polls:recent`, `polls:trending` - 피드 목록을 위한 ID 추적.
  - **String**: `feed:cache:{type}` - 렌더링된 피드 HTML 조각을 캐시 (TTL 5초).

---

## 🔄 핵심 처리 플로우

### 투표 생성 플로우
1. 입력 검증 (제목, 옵션 수)
2. 고유 ID 생성
3. `RedisJSON`을 사용해 Poll 정보를 JSON 문서로 저장
4. Redis 카운터 초기화 (Hash)
5. 피드 목록 업데이트 (Sorted Set)
6. 생성된 Poll ID 및 URL 반환

### 투표 참여 플로우
1. 투표자 식별 (IP + User-Agent 해시)
2. Redis Set을 사용해 중복 투표 여부 체크
3. Redis 트랜잭션(MULTI/EXEC)으로 다음을 한번에 처리:
   a. `RedisJSON`으로 Vote 정보 저장
   b. 투표 카운터(Hash) 증가
   c. 중복 방지 Set에 투표자 추가
4. 활발한 투표 목록(Sorted Set) 점수 업데이트
5. 실시간 결과 반환

### 피드 조회 플로우
1. HTML 조각 캐시 확인 (Memory → Redis String)
2. 캐시 미스 시, `RedisSearch`로 Poll 문서 조회
3. 조회된 데이터로 HTML 렌더링
4. 결과 HTML을 Redis String에 캐싱 (TTL 설정)
5. 클라이언트 응답

---

## 📈 성능 최적화 전략

### 캐싱 전략
- **L1 캐시**: 메모리 (1초) - 매우 빈번한 요청
- **L2 캐시**: Redis (5초-5분) - 피드, 결과
- **캐시 무효화**: 투표 생성/참여 시 관련 캐시 삭제

### 동시성 처리
- Redis의 Atomic Operation (INCR, HINCRBY 등) 적극 활용
- `MULTI/EXEC` 트랜잭션을 통해 데이터 일관성 보장
- WATCH를 이용한 Optimistic Locking으로 동시 쓰기 충돌 방지

### Rate Limiting
- **전략**: 토큰 버킷(Token Bucket) 방식 채택
- **제한**: IP 기반 분당 최대 10회 요청 (순간 버스트 허용)
- **핵심 아이디어**:
  - 각 사용자마다 정해진 크기의 '토큰 버킷'이 있고, 정해진 속도로 토큰이 다시 채워집니다.
  - 요청 시 토큰을 하나 사용하며, 토큰이 없으면 요청이 거부됩니다.
  - 순간적인 트래픽 버스트를 허용하면서도 평균 요청률을 제어하는 데 효과적입니다.
- **Redis 구현**:
  - **데이터**: 사용자별 해시(Hash) 키에 `남은 토큰 수`와 `마지막 리필 시간`을 저장합니다.
  - **원자성 보장**: 여러 명령어를 안전하게 실행하기 위해 전체 로직을 Lua 스크립트로 작성하여 `EVAL` 명령어로 실행합니다.

---

## 🧪 테스트 계획

### 부하 테스트 시나리오
1. **투표 생성 부하**: 동시 10개 투표 생성
2. **투표 참여 부하**: 1000명 동시 투표
3. **피드 조회 부하**: 1000명 동시 접속
4. **혼합 시나리오**: 읽기/쓰기 동시 진행

### 테스트 도구
- K6 스크립트로 시나리오 구현
- Ramp-up, Peak, Ramp-down 단계 설정
- 응답 시간, TPS, 에러율 측정

---

## 📅 개발 일정

### Day 1-2: 기초 구축
- 프로젝트 구조 설정
- Docker 환경 구성
- Redis 데이터 구조 설계 및 `RedisSearch` 인덱스 정의
- 기본 모델 및 DTO 정의

### Day 3-4: API 개발
- 투표 CRUD 엔드포인트
- 투표 참여 로직 구현
- 피드 조회 API
- Redis 기반 데이터 로직 구현
- Rate Limiting 구현

### Day 5-6: 클라이언트 개발
- 메인 피드 페이지
- 투표 생성 폼
- 투표 참여 페이지
- 결과 차트 컴포넌트
- 반응형 디자인 적용

### Day 7: 마무리
- K6 부하 테스트 실행
- 성능 병목 지점 개선
- 버그 수정
- 문서화 (README, API 문서)
- Docker Compose로 배포 준비

---

## 🚀 배포 전략

### 개발 환경
- Docker Compose로 전체 스택 실행
- Redis Stack 컨테이너
- Hot Reload 지원

### 프로덕션 준비
- Dockerfile 최적화 (Multi-stage build)
- 환경 변수 분리
- 로깅 설정 (Serilog)
- Health Check 엔드포인트

---

## 📊 모니터링 지표

### 추적할 메트릭
- API 응답 시간
- 초당 요청 수 (RPS)
- L1 캐시 히트율
- Redis 클라이언트 연결 상태
- Redis 메모리 사용량 및 성능 지표
- 에러율 및 에러 타입

### 로깅 전략
- 구조화된 로깅 (JSON)
- 로그 레벨 분리 (Debug, Info, Warning, Error)
- 요청/응답 로깅 (민감 정보 제외)

---

## ✅ 체크리스트

### 개발 전 준비
- [ ] 개발 환경 설정 완료
- [ ] Git 저장소 생성
- [ ] 프로젝트 구조 생성
- [ ] Docker 환경 테스트

### 개발 중
- [ ] API 엔드포인트 구현
- [ ] Redis 캐싱 적용
- [ ] 클라이언트 UI 구현
- [ ] 단위 테스트 작성

### 개발 후
- [ ] 부하 테스트 완료
- [ ] 성능 목표 달성 확인
- [ ] 문서화 완료
- [ ] 배포 준비 완료