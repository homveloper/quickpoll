import http from 'k6/http';
import { check, sleep } from 'k6';

// Load test configuration
export const options = {
  scenarios: {
    vote_load_test: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: '30s', target: 20 },  // Ramp up to 20 users
        { duration: '1m', target: 50 },   // Stay at 50 users
        { duration: '30s', target: 0 },   // Ramp down
      ],
    },
  },
  thresholds: {
    http_req_duration: ['p(95)<500'], // 95% of requests should be below 500ms
    http_req_failed: ['rate<0.1'],    // Error rate should be below 10%
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5000';

export function setup() {
  console.log('Starting QuickPoll load test...');

  // Create a poll for testing
  const pollCreateResponse = http.post(`${BASE_URL}/Create`, {
    'Title': 'Load Test Poll',
    'Options[0]': 'Option A',
    'Options[1]': 'Option B',
    'Options[2]': 'Option C',
  });

  if (pollCreateResponse.status === 302) {
    const location = pollCreateResponse.headers.Location;
    const pollIdMatch = location.match(/\/Poll\/([^\/]+)/);
    if (pollIdMatch) {
      const pollId = pollIdMatch[1];
      console.log(`Created poll with ID: ${pollId}`);
      return { pollId };
    }
  }

  console.error('Failed to create poll for load testing');
  return null;
}

export default function (data) {
  if (!data || !data.pollId) {
    console.error('No poll ID available for testing');
    return;
  }

  const pollId = data.pollId;

  // Simulate different user behaviors
  const scenarios = [
    () => viewPoll(pollId),
    () => submitVote(pollId, Math.floor(Math.random() * 3)), // Random option 0-2
    () => viewHomePage(),
  ];

  // Randomly select a scenario
  const scenario = scenarios[Math.floor(Math.random() * scenarios.length)];
  scenario();

  sleep(1 + Math.random() * 2); // Random sleep between 1-3 seconds
}

function viewPoll(pollId) {
  const response = http.get(`${BASE_URL}/Poll/${pollId}`);

  check(response, {
    'poll page status is 200': (r) => r.status === 200,
    'poll page loads in reasonable time': (r) => r.timings.duration < 1000,
    'poll page contains title': (r) => r.body.includes('Load Test Poll'),
  });
}

function submitVote(pollId, optionIndex) {
  const payload = {
    optionIndex: optionIndex,
  };

  const params = {
    headers: {
      'Content-Type': 'application/x-www-form-urlencoded',
      'HX-Request': 'true', // Simulate HTMX request
    },
  };

  const response = http.post(`${BASE_URL}/Poll/${pollId}/Vote`, payload, params);

  check(response, {
    'vote submission handled': (r) => [200, 400, 429].includes(r.status),
    'vote response time acceptable': (r) => r.timings.duration < 2000,
  });

  // If rate limited, that's expected behavior
  if (response.status === 429) {
    console.log('Rate limited - this is expected behavior');
  }
}

function viewHomePage() {
  const response = http.get(BASE_URL + '/');

  check(response, {
    'home page status is 200': (r) => r.status === 200,
    'home page loads quickly': (r) => r.timings.duration < 500,
    'home page contains QuickPoll': (r) => r.body.includes('QuickPoll'),
  });
}

export function teardown(data) {
  console.log('Load test completed');
  if (data && data.pollId) {
    console.log(`Test used poll ID: ${data.pollId}`);
  }
}