import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '30s', target: 100 },
    { duration: '45s', target: 500 },
    { duration: '45s', target: 1500 },
    { duration: '45s', target: 3000 },
    { duration: '30s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<400', 'p(99)<800'],
    http_req_failed: ['rate<0.02'],
  },
};

const BASE_URL = __ENV.TARGET_API_URL || 'http://localhost:8080';

export default function () {
  const playerId = `capy_vu_${__VU}_${__ITER % 50}`;
  const payload = JSON.stringify({
    playerId: playerId,
    waveReached: Math.floor(Math.random() * 25) + 1,
    goldEarned: Math.floor(Math.random() * 500) + 50,
    gachaPulls: 1,
  });

  const params = {
    headers: { 'Content-Type': 'application/json' },
    timeout: '5s',
  };

  const res = http.post(`${BASE_URL}/api/v1/match/sync`, payload, params);
  check(res, {
    'status is 200 or 201': (r) => r.status === 200 || r.status === 201,
  });

  sleep(0.2);
}
