# Endpoint: GET /api/polls/recent

- **Description**: Retrieves a list of recently created polls.
- **Query Parameters**:
  - `page` (optional, default: 1)
  - `size` (optional, default: 20)
- **Response Body**:
  ```json
  {
    "polls": [
      {
        "id": "string",
        "title": "string",
        "totalVotes": "number",
        "createdAt": "datetime"
      }
    ],
    "hasMore": "boolean",
    "nextPage": "number" or "null"
  }
  ```
- **Status Codes**:
  - `200 OK`
