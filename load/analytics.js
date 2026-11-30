import http from 'k6/http';
import { check, sleep } from 'k6';

// Authenticated analytics load test — logs in once, then hammers a heavy report + export.
// Usage: k6 run load/analytics.js
// Env: BASE_URL, TEST_EMAIL, TEST_PASSWORD

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5294';
const EMAIL = __ENV.TEST_EMAIL || 'admin@test.com';
const PASSWORD = __ENV.TEST_PASSWORD || 'Password123!';

export function setup() {
    const res = http.post(`${BASE_URL}/api/v1/auth/login`,
        JSON.stringify({ email: EMAIL, password: PASSWORD, rememberMe: false }),
        { headers: { 'Content-Type': 'application/json' } });
    const body = res.json();
    return { token: body.accessToken };
}

export const options = {
    scenarios: {
        reports: {
            executor: 'ramping-vus',
            startVUs: 0,
            stages: [
                { duration: '20s', target: 10 },
                { duration: '1m', target: 50 },
                { duration: '20s', target: 0 },
            ],
        },
    },
    thresholds: {
        http_req_duration: ['p(95)<2000'],
        http_req_failed: ['rate<0.02'],
    },
};

export default function (data) {
    const params = { headers: { Authorization: `Bearer ${data.token}` } };
    const report = http.get(`${BASE_URL}/api/v1/admin/analytics/revenue`, params);
    check(report, { 'revenue 200': (r) => r.status === 200 });

    const exportRes = http.get(`${BASE_URL}/api/v1/admin/analytics/revenue/export?format=csv`, params);
    check(exportRes, { 'export 200': (r) => r.status === 200 });
    sleep(1);
}