# Tasks: Real-time Polling System MVP

This document lists the actionable, dependency-ordered tasks to implement the QuickPoll feature.

## Path Conventions
- **Source**: `src/`
- **Tests**: `tests/`
- Projects will follow a .NET Clean Architecture style: `QuickPoll.Web`, `QuickPoll.Core`, `QuickPoll.Infrastructure`.

## Phase 1: Project Setup
- [ ] **T001**: Create .NET solution and project structure: `QuickPoll.sln`, `src/QuickPoll.Web`, `src/QuickPoll.Core`, `src/QuickPoll.Infrastructure`, `tests/QuickPoll.UnitTests`, `tests/QuickPoll.LoadTests`.
- [ ] **T002**: Add initial NuGet packages: `StackExchange.Redis` to `Infrastructure`, `xUnit` to `UnitTests`, `HTMX.Net` to `Web`.
- [ ] **T003**: Create `docker-compose.yml` at the repo root to configure and run a `redis/redis-stack` container.
- [ ] **T004**: Configure basic dependency injection, logging, and error handling middleware in `src/QuickPoll.Web/Program.cs`.

## Phase 2: Core Domain and Interfaces
- [ ] **T005** [P]: Define the `Poll` entity in `src/QuickPoll.Core/Entities/Poll.cs` as specified in `data-model.md`.
- [ ] **T006** [P]: Define the `Vote` entity in `src/QuickPoll.Core/Entities/Vote.cs`.
- [ ] **T007** [P]: Define the `IPollRepository` interface in `src/QuickPoll.Core/Interfaces/IPollRepository.cs` with methods for creating, retrieving, and updating polls.
- [ ] **T008** [P]: Define the `IPollService` interface in `src/QuickPoll.Core/Interfaces/IPollService.cs` for core business logic.

## Phase 3: Tests First (TDD) ⚠️
**CRITICAL: These tests MUST be written and MUST FAIL before implementation.**
- [ ] **T009** [P]: Write a failing unit test for `PollService.CreatePollAsync` in `tests/QuickPoll.UnitTests/ServiceTests/PollServiceTests.cs`.
- [ ] **T010** [P]: Write a failing unit test for `PollService.SubmitVoteAsync` in `tests/QuickPoll.UnitTests/ServiceTests/PollServiceTests.cs`.
- [ ] **T011** [P]: Write a failing integration test for the Poll Creation user story in `tests/QuickPoll.UnitTests/IntegrationTests/PollFlowTests.cs`.
- [ ] **T012** [P]: Write a failing integration test for the Voting user story in `tests/QuickPoll.UnitTests/IntegrationTests/PollFlowTests.cs`.

## Phase 4: Implementation
- [ ] **T013**: Implement the `RedisPollRepository` in `src/QuickPoll.Infrastructure/Data/RedisPollRepository.cs`, ensuring it correctly implements `IPollRepository` using RedisJSON and other Redis structures.
- [ ] **T014**: Implement the `PollService` in `src/QuickPoll.Core/Services/PollService.cs`. Dependencies: `T013`.
- [ ] **T015**: Implement the Poll Creation page (`Pages/Create.cshtml` and `Pages/Create.cshtml.cs`) in `src/QuickPoll.Web`. This page should handle form submission for creating a new poll. Dependencies: `T014`.
- [ ] **T016**: Implement the main Poll display and voting page (`Pages/Poll.cshtml` and `Pages/Poll.cshtml.cs`). This page will display poll details and results, and handle vote submissions via HTMX. Dependencies: `T014`.
- [ ] **T017**: Implement the Feed display on the main `Index.cshtml` page, including partial views for rendering poll lists. Dependencies: `T014`.
- [ ] **T018**: Implement the Token Bucket rate limiting logic as a custom middleware in `src/QuickPoll.Web/Middleware/RateLimitingMiddleware.cs`.

## Phase 5: Polish and Validation
- [ ] **T019** [P]: Add comprehensive unit tests for all services, repositories, and helper methods to ensure high code coverage.
- [ ] **T020**: Create and configure K6 load test scripts (e.g., `vote-scenario.js`) in `tests/QuickPoll.LoadTests/` based on `quickstart.md`.
- [ ] **T021** [P]: Write a detailed `README.md` at the repository root with project overview, setup instructions, and usage examples.
- [ ] **T022**: Manually test all user scenarios from `quickstart.md` to ensure the application is fully functional and bug-free.

## Parallel Execution Example
```
# The following tasks from Phase 2 and 3 can be run in parallel:
Task: "T005 [P]: Define the Poll entity..."
Task: "T006 [P]: Define the Vote entity..."
Task: "T007 [P]: Define the IPollRepository interface..."
Task: "T008 [P]: Define the IPollService interface..."
Task: "T009 [P]: Write a failing unit test for PollService.CreatePollAsync..."
Task: "T010 [P]: Write a failing unit test for PollService.SubmitVoteAsync..."
Task: "T011 [P]: Write a failing integration test for the Poll Creation..."
Task: "T012 [P]: Write a failing integration test for the Voting user story..."
```
