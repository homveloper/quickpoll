# Endpoint: POST /api/polls

- **Description**: Creates a new poll.
- **Request Body**:
  ```json
  {
    "title": "string",
    "options": ["string"]
  }
  ```
- **Response Body**:
  ```json
  {
    "id": "string",
    "shareUrl": "string"
  }
  ```
- **Status Codes**:
  - `201 Created`
  - `400 Bad Request`
