# Endpoint: GET /api/polls/trending

- **Description**: Retrieves a list of trending polls (based on activity in the last 24 hours).
- **Query Parameters**:
  - `limit` (optional, default: 10)
- **Response Body**:
  ```json
  {
    "polls": [
      {
        "id": "string",
        "title": "string",
        "totalVotes": "number"
      }
    ]
  }
  ```
- **Status Codes**:
  - `200 OK`
