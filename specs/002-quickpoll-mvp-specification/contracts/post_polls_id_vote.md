# Endpoint: POST /api/polls/{id}/vote

- **Description**: Submits a vote for a specific poll option.
- **URL Parameters**:
  - `id`: The ID of the poll.
- **Request Body**:
  ```json
  {
    "optionIndex": "number"
  }
  ```
- **Response Body**:
  ```json
  {
    "success": "boolean",
    "results": {
      "pollId": "string",
      "totalVotes": "number",
      "options": [
        { "text": "string", "votes": "number", "percentage": "number" }
      ]
    }
  }
  ```
- **Status Codes**:
  - `200 OK`
  - `400 Bad Request` (e.g., duplicate vote)
  - `404 Not Found`
