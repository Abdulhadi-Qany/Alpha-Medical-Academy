import http from 'k6/http';
import { check, sleep } from 'k6';

// Public catalog load test — read-only, no auth.
// Usage: k6 run load/catalog.js
// Env: BASE_URL (default http://localhost:5294)

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5294';

export const options = {
    scenarios: {
        catalog: {
            executor: 'ramping-vus',
            startVUs: 0,
            stages: [
                { duration: '30s', target: 50 },
                { duration: '1m', target: 200 },
                { duration: '1m', target: 200 },
                { duration: '30s', target: 0 },
            ],
            gracefulRampDown: '10s',
        },
    },
    thresholds: {
        http_req_duration: ['p(95)<800'],
        http_req_failed: ['rate<0.01'],
    },
};

export default function () {
    const res = http.get(`${BASE_URL}/api/v1/courses?page=1&pageSize=20`);
    check(res, { 'courses 200': (r) => r.status === 200 });
    sleep(1);
}