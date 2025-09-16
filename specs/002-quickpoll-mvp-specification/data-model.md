# Data Model and Storage

This document outlines the data models for the QuickPoll application and how they are stored and managed within Redis Stack.

## 1. Core Data Models

### Poll (투표)
Represents a single poll created by a user.

```typescript
{
  id: string,           // Unique ID (e.g., ULID)
  title: string,        // Poll title (max 200 chars)
  options: {
    text: string,
    votes: number
  }[],
  totalVotes: number,
  isActive: boolean,
  createdAt: datetime,
  lastVoteAt: datetime
}
```

### Vote (투표 기록)
Represents a single vote cast by a user on a specific poll.

```typescript
{
  id: string,           // Unique ID
  pollId: string,       // ID of the poll
  optionIndex: number,  // Index of the selected option
  voterHash: string,    // Hash to identify the voter for duplicate prevention
  createdAt: datetime
}
```

## 2. Redis Stack Storage Strategy

### Primary Storage (RedisJSON)
Core data is stored as JSON documents, allowing for a flexible, schema-less structure.

- **Polls**: Stored using key `poll:{id}`.
  - Each poll is a single JSON document.
  - The `options` array within the JSON will have its vote counts updated directly.
- **Votes**: Stored using key `vote:{id}`.
  - Each vote is a separate JSON document. This provides a detailed audit trail.

### Indexing (RedisSearch)
To enable efficient querying (e.g., for feeds), `RedisSearch` is used to create indexes on the JSON documents.

- **Indexed Fields on Polls**:
  - `createdAt` (for "recent" feed)
  - `lastVoteAt` (for "active" feed)
  - `totalVotes` (for "trending" feed)

### High-Performance Structures (Core Redis)

- **Counters**: While vote counts are stored in the main `Poll` JSON, for extremely high-throughput scenarios, option counts can be mirrored in a Redis Hash for atomic `HINCRBY` operations: `poll:counters:{id}`. The JSON document is then updated periodically.
- **Duplicate Vote Prevention**: A Redis Set with key `poll:voters:{id}` stores the `voterHash` for each user who has voted, allowing for O(1) checking.
- **Feeds**: Sorted Sets are used to maintain ordered lists of poll IDs for the different feeds.
  - `polls:recent` (score: `createdAt` timestamp)
  - `polls:trending` (score: `totalVotes` or a time-decayed score)
- **HTML Fragment Caching**: Rendered HTML for feeds or result charts are cached as strings with a short TTL (e.g., 5 seconds) to handle traffic spikes. Key: `feed:cache:{type}`.