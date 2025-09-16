# Quickstart Guide: QuickPoll

This guide provides instructions on how to set up, run, and test the QuickPoll application based on the MVP specification.

## 1. Setup and Local Development

### Prerequisites
- Docker and Docker Compose
- .NET 8 SDK

### Running the Application
1.  **Clone the repository.**
2.  **Navigate to the project root.**
3.  **Start the services using Docker Compose:**
    ```bash
    docker-compose up -d
    ```
    This will start the Redis Stack container and the QuickPoll web application.
4.  **Access the application:**
    - The web application will be available at `http://localhost:8080` (or the configured port).

## 2. Core Feature Validation (User Scenarios)

This section describes how to manually test the core user stories.

### Scenario 1: Create a Poll
1.  Open your web browser and navigate to the application's main page.
2.  Click the "Create Poll" button.
3.  Fill in the "Title" field (e.g., "What is your favorite color?").
4.  Add at least two options (e.g., "Blue", "Red", "Green").
5.  Click the "Create" button.
6.  **Expected Result**: You should be redirected to the results page for your new poll, and a unique shareable URL will be displayed.

### Scenario 2: Vote on a Poll
1.  Access a poll page using its shareable URL.
2.  Select one of the radio button options.
3.  Click the "Vote" button.
4.  **Expected Result**: The results chart should update in real-time to reflect your vote. The total vote count should increase by one.
5.  Try to vote again on the same poll from the same browser.
6.  **Expected Result**: The vote should be rejected to prevent duplicates.

### Scenario 3: Browse Poll Feeds
1.  Navigate to the application's main page.
2.  You should see a list of "Recent Polls" by default.
3.  Verify that newly created polls appear at the top of this list.
4.  Click on the "Trending" or "Active" tabs to view those feeds.
5.  **Expected Result**: The respective feeds should load, showing polls ranked by total votes (Trending) or recent activity (Active).

## 3. Load Testing
The performance of the application can be validated using the K6 scripts located in the `tests/QuickPoll.LoadTests/` directory.

1.  **Navigate to the load tests directory.**
2.  **Run the desired test script:**
    ```bash
    k6 run scenarios/vote_load_test.js
    ```
3.  **Expected Result**: The test should complete successfully, with the output showing that performance goals (e.g., p95 response time < 200ms) were met.