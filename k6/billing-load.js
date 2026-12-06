import http from 'k6/http';
import { check, sleep } from 'k6';

const baseUrl = __ENV.BASE_URL || 'http://localhost:5080';

export const options = {
  scenarios: {
    billing_create: { executor: 'constant-arrival-rate', rate: 5, timeUnit: '1s', duration: '30s', preAllocatedVUs: 10 },
  },
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.05'],
  },
};

export function setup() {
  const loginRes = http.post(
    `${baseUrl}/api/v1/auth/login`,
    JSON.stringify({ username: 'admin', password: 'admin' }),
    { headers: { 'Content-Type': 'application/json' } },
  );
  check(loginRes, { 'login 2xx': (r) => r.status >= 200 && r.status < 300 });
  const body = JSON.parse(loginRes.body);
  return { token: body.accessToken };
}

export default function (data) {
  const headers = {
    'Content-Type': 'application/json',
    Authorization: `Bearer ${data.token}`,
  };
  const patient = JSON.stringify({
    name: 'Load Patient',
    cnic: '3520212345678',
    phone: '03001234567',
    province: 'Punjab',
    district: 'Lahore',
  });
  const pRes = http.post(`${baseUrl}/api/v1/patients`, patient, { headers });
  check(pRes, { 'patient 2xx': (r) => r.status >= 200 && r.status < 300 });
  sleep(0.2);
}