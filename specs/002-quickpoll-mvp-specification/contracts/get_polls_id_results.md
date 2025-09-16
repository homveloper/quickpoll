# Endpoint: GET /api/polls/{id}/results

- **Description**: Retrieves the results for a specific poll.
- **URL Parameters**:
  - `id`: The ID of the poll.
- **Response Body**:
  ```json
  {
    "pollId": "string",
    "title": "string",
    "totalVotes": "number",
    "options": [
      { "text": "string", "votes": "number", "percentage": "number" }
    ]
  }
  ```
- **Status Codes**:
  - `200 OK`
  - `404 Not Found`
