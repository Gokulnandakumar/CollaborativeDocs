import ws from 'k6/ws';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '20s', target: 50 },
    { duration: '1m', target: 200 },
    { duration: '2m', target: 500 },
    { duration: '20s', target: 0 },
  ],
  thresholds: {
    ws_connecting: ['p(95)<1000'],
  },
};

const WS_URL = __ENV.WS_URL || 'ws://localhost:5000/hubs/collaboration';
const TEST_DOC_ID = __ENV.DOC_ID || '00000000-0000-0000-0000-000000000001';

export default function () {
  const url = `${WS_URL}?access_token=sample_test_token`;

  const res = ws.connect(url, {}, function (socket) {
    socket.on('open', () => {
      // Send SignalR Handshake protocol JSON
      socket.send('{"protocol":"json","version":1}\x1e');

      // Join Document Group
      const joinMsg = JSON.stringify({
        type: 1,
        target: 'JoinDocument',
        arguments: [TEST_DOC_ID]
      }) + '\x1e';

      socket.send(joinMsg);

      // Periodically send simulated Y.js binary delta updates
      socket.setInterval(() => {
        const updateMsg = JSON.stringify({
          type: 1,
          target: 'SendYjsUpdate',
          arguments: [TEST_DOC_ID, 'AQABAgMEBQ==']
        }) + '\x1e';

        socket.send(updateMsg);
      }, 1000);
    });

    socket.on('message', (data) => {
      // Validate incoming SignalR messages
      check(data, {
        'message received': (d) => d.length > 0
      });
    });

    socket.on('close', () => {
      // Socket closed
    });

    socket.setTimeout(() => {
      socket.close();
    }, 15000);
  });

  check(res, { 'connected successfully': (r) => r && r.status === 101 });
  sleep(1);
}
