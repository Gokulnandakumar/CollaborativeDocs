import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '30s', target: 50 },   // Ramp-up to 50 users
    { duration: '1m', target: 200 },    // Spike to 200 users
    { duration: '2m', target: 1000 },   // Stress test at 1,000 users
    { duration: '30s', target: 0 },     // Ramp-down
  ],
  thresholds: {
    http_req_duration: ['p(95)<150', 'p(99)<300'], // 95% of requests must complete within 150ms
    http_req_failed: ['rate<0.01'],                 // Error rate < 1%
  },
};

const BASE_URL = __ENV.API_URL || 'http://localhost:5000/api';

export default function () {
  // 1. User Login
  const loginPayload = JSON.stringify({
    email: `loadtest_${__VU}@example.com`,
    password: 'Password123!',
  });

  const loginRes = http.post(`${BASE_URL}/auth/login`, loginPayload, {
    headers: { 'Content-Type': 'application/json' },
  });

  let token = '';
  if (loginRes.status === 200) {
    token = loginRes.json('accessToken');
  }

  const authHeaders = {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`,
  };

  // 2. Fetch User Documents (Testing EF Core Query + Redis Cache)
  const docsRes = http.get(`${BASE_URL}/documents?page=1&pageSize=20`, { headers: authHeaders });

  check(docsRes, {
    'status is 200 or 401': (r) => r.status === 200 || r.status === 401,
    'response time < 100ms': (r) => r.timings.duration < 100,
  });

  sleep(1);
}
