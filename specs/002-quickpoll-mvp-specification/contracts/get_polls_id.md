# Endpoint: GET /api/polls/{id}

- **Description**: Retrieves details for a specific poll.
- **URL Parameters**:
  - `id`: The ID of the poll to retrieve.
- **Response Body**:
  ```json
  {
    "id": "string",
    "title": "string",
    "options": [
      { "text": "string", "votes": "number" }
    ],
    "totalVotes": "number",
    "isActive": "boolean"
  }
  ```
- **Status Codes**:
  - `200 OK`
  - `404 Not Found`
