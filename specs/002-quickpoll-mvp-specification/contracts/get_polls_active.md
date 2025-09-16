# Endpoint: GET /api/polls/active

- **Description**: Retrieves a list of currently active polls (based on recent vote activity).
- **Query Parameters**:
  - `limit` (optional, default: 10)
- **Response Body**:
  ```json
  {
    "polls": [
      {
        "id": "string",
        "title": "string",
        "totalVotes": "number",
        "lastVoteAt": "datetime"
      }
    ]
  }
  ```
- **Status Codes**:
  - `200 OK`
