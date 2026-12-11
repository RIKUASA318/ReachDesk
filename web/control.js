// Protocol, input mapping and video decoding use the Ferry core (AGPL-3.0).
import { connectSession, connectWs, InputController, VideoStream, WorkerVideoSink, videoLoginOption } from 'ferry-core';

import { enablePublicDemo, publicConnection } from './public-demo.js';

const demo = document.documentElement.hasAttribute('data-public-demo');
const get = id => document.getElementById(id);
const form = document.querySelector('form');
const status = get('status');
let current;

function finish(run, message) {
  if (current !== run) return;
  current = undefined;
  run.input?.detach();
  run.session?.close();
  run.video?.close();
  for (const socket of run.sockets) socket.close();
  get('screen').replaceChildren();
  get('connect').hidden = false;
  get('device').disabled = get('start').disabled = false;
  get('end').hidden = true;
  if (demo) get('signout').disabled = false;
  get('end').textContent = '取消请求';
  status.textContent = message;
}
get('end').onclick = () => current && finish(current, '连接已结束。');
window.addEventListener('pagehide', () => current && finish(current, '连接已结束。'));

async function ownConnection() {
  const response = await fetch('./config.json', {cache: 'no-store'});
  if (!response.ok) throw Error('连接服务未配置');
  const {publicKey, gatewayOrigin = location.origin} = await response.json();
  const gateway = new URL(gatewayOrigin);
  if (gateway.origin !== gatewayOrigin ||
      (gateway.protocol !== 'https:' && gateway.origin !== location.origin)) {
    throw Error('连接服务地址无效');
  }
  if (!/^[a-zA-Z0-9+/]{43}=$/.test(publicKey)) throw Error('连接服务公钥无效');
  return {idServer: gateway.hostname, serverKey: publicKey, endpoint(url) {
    const port = new URL(url).port;
    if (!['21118','21119'].includes(port)) throw Error('服务端口不匹配');
    const target = new URL(port === '21118' ? '/ws/id' : '/ws/relay', gateway.origin);
    target.protocol = gateway.protocol === 'https:' ? 'wss:' : 'ws:';
    return target.href;
  }};
}

if (demo) enablePublicDemo();

form.onsubmit = async event => {
  event.preventDefault();
  if (current) return;
  const peerId = get('device').value.replace(/ /g, '');
  if (!/^\d{6,16}$/.test(peerId)) { status.textContent = '请输入完整的数字设备码。'; return; }
  if (!window.isSecureContext || !window.VideoDecoder) { status.textContent = '请使用支持视频解码的桌面浏览器，通过 HTTPS 打开网页。'; return; }
  const run = { sockets: new Set() };
  current = run;
  if (demo) get('signout').disabled = true;
  get('device').disabled = get('start').disabled = true;
  get('end').hidden = false;
  status.textContent = '正在请求连接…';
  try {
    const config = demo ? publicConnection() : await ownConnection();
    if (current !== run) return;
    const canvas = document.createElement('canvas');
    canvas.setAttribute('aria-label', '远程电脑桌面');
    const sink = new WorkerVideoSink(new Worker('./video-worker.js', {type: 'module'}), canvas, {
      onStats(stats) {
        if (current === run && run.session && stats.rendered > 0) {
          canvas.dataset.rendered = 'true';
          status.textContent = '已连接 · ' + peerId;
        }
      },
      onFatal() { finish(run, '浏览器无法显示远程画面，连接已结束。'); },
    });
    run.video = new VideoStream({sink});
    const result = await connectSession({
      idServer: config.idServer, serverKey: config.serverKey, token: config.token, peerId, password: '',
      myId: config.clientId ?? crypto.randomUUID(), myName: 'ReachDesk Web', myPlatform: 'Web', version: '1.6.4',
      pageIsHttps: location.protocol === 'https:', requireDisplay: true,
      autoAckVideo: false, option: videoLoginOption({}),
      connect: async (url, options) => {
        if (current !== run) throw Error('请求已取消');
        const socket = await connectWs(config.endpoint(url), options);
        if (current !== run) { socket.close(); throw Error('请求已取消'); }
        run.sockets.add(socket);
        return socket;
      },
      onWaitingForApproval() { if (current === run) status.textContent = '等待对方允许本次连接…'; },
      onEvent(event) { if (current === run) run.video.onEvent(event); },
    });
    const {session} = result;
    if (current !== run) { await session.close(); return; }
    run.session = session;
    run.video.attach(session);
    const display = session.peerInfo.displays[session.peerInfo.currentDisplay] ?? session.peerInfo.displays[0];
    get('connect').hidden = true;
    get('end').textContent = '断开连接';
    get('screen').replaceChildren(canvas);
    run.input = new InputController({element: canvas, geometry: display, peerPlatform: session.peerInfo.platform, send: msg => session.send(msg)});
    canvas.focus();
    status.textContent = '对方已允许，正在接收画面…';
    session.closed.then(() => finish(run, '远程会话已结束。'));
  } catch (error) {
    finish(run, '连接未完成。' + (error.message || '请检查设备码和对方的连接状态。'));
  }
};
