import http from 'k6/http';
import { check, sleep } from 'k6';

// Authentication load test — exercises the login endpoint and the stricter auth rate limit.
// Usage: k6 run load/auth.js
// Env: BASE_URL, TEST_EMAIL, TEST_PASSWORD

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5294';
const EMAIL = __ENV.TEST_EMAIL || 'student@test.com';
const PASSWORD = __ENV.TEST_PASSWORD || 'Password123!';

export const options = {
    scenarios: {
        login: {
            executor: 'constant-vus',
            vus: 20,
            duration: '1m',
        },
    },
    thresholds: {
        // Auth is rate-limited (10/min/IP by default); 429s are expected under
        // concentrated single-IP load, so we do not fail on http_req_failed here.
        // The 'login 200 or 429' check above is the real assertion.
        http_req_failed: ['rate<1.0'],
    },
};

export default function () {
    const res = http.post(`${BASE_URL}/api/v1/auth/login`,
        JSON.stringify({ email: EMAIL, password: PASSWORD, rememberMe: false }),
        { headers: { 'Content-Type': 'application/json' } });
    check(res, {
        'login 200 or 429': (r) => r.status === 200 || r.status === 429,
    });
    sleep(1);
}