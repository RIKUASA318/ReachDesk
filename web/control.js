// YoriDesk Web Controller — login-free direct connection & full remote session controls.
// Protocol, input mapping, audio, clipboard, chat and video decoding use the Ferry core (AGPL-3.0).
import {
  AudioPlayer,
  AudioStream,
  InputController,
  VideoStream,
  WorkerVideoSink,
  chatMessage,
  connectSession,
  connectWs,
  decodingMessage,
  probeDecoders,
  qualityMessage,
  readChatMessage,
  readClipboardMessage,
  textClipboardMessage,
  videoLoginOption,
} from 'ferry-core';

const PUBLIC_ID_SERVER = 'rs-ny.rustdesk.com';
const PUBLIC_SERVER_KEY = 'OeVuKk5nlHiXp+APNn0Y3pC1Iwpwn44JGqrQCsWqmBw=';
const LANG_KEY = 'yoridesk-lang';
const RECENT_KEY = 'yoridesk-web-recent';
const SERVER_KEY = 'yoridesk-web-server';
const CLIENT_VERSION = '1.6.10';

const isPublicDemo = document.documentElement.hasAttribute('data-public-demo');
const get = id => document.getElementById(id);

const I18N = {
  'zh-cn': {
    pageTitle: '网页控制 · YoriDesk',
    brand: 'Yori 远程',
    badge: '网页控制',
    title: '连接远程电脑',
    subtitle: '无需登录账号，直接输入对方 YoriDesk 的设备码即可发起端到端加密协助。',
    subtitleSelf: '在对方电脑的 YoriDesk 中打开「开始协助」，输入本机设备码即可发起端到端加密协助。',
    deviceLabel: '对方设备码',
    deviceHint: '6–16 位数字',
    passwordLabel: '访问密码（可选）',
    passwordHint: '留空将由对方点击「允许」',
    passwordPlaceholder: '留空表示请求对方手动允许',
    connectBtn: '请求连接',
    connectingBtn: '连接中…',
    recentTitle: '最近连接',
    clearRecent: '清空记录',
    serverSummary: '连接线路与自建服务器',
    modePublic: '默认公共线路',
    modeCustom: '自建 WSS 服务器',
    pillPublic: '公共线路',
    pillCustom: '自建线路',
    publicNote: '直连公共中继节点（rs-ny.rustdesk.com），无需登录 GitHub 账号；若需长期稳定私有线路，可切换为自建 WSS 网关。',
    customGatewayLabel: 'WSS 网关地址',
    customKeyLabel: '服务器公钥（Ed25519 Key）',
    saveServer: '保存服务器配置',
    savedServer: '已保存自建服务器配置',
    invalidGateway: '请输入有效的 https:// 网关地址',
    invalidKey: '服务器公钥应为 44 位 Base64（以 = 结尾）',
    idlePublic: '输入对方设备码即可直接发起连接。',
    idleSelf: '被控电脑需先接入 YoriDesk 网页控制服务。',
    cancelRequest: '取消请求',
    disconnect: '断开连接',
    tbQuality: '画质',
    qualityTitle: '画面清晰度',
    qBest: '高清优先',
    qBalanced: '智能均衡',
    qLow: '流畅省流',
    fpsTitle: '帧率上限',
    tbFit: '适应窗口',
    tbOriginal: '原始比例',
    tbAudioOn: '声音已开',
    tbAudioOff: '已静音',
    tbKeys: '快捷键',
    keysSend: '发送组合键',
    keyModeTitle: '输入模式',
    keyModeMap: '键位映射',
    keyModeTranslate: '字符直传',
    tbClip: '剪贴板',
    tbChat: '聊天',
    tbShot: '截屏',
    tbFullscreen: '全屏',
    tbExitFullscreen: '退出全屏',
    clipRemoteLabel: '远端剪贴板内容',
    clipCopyLocal: '复制到本机',
    clipSendLabel: '发送文字到远端剪贴板',
    clipSendBtn: '发送到远端',
    chatEmpty: '暂无消息，可以直接给对方电脑发文字提示。',
    chatPlaceholder: '输入消息…',
    chatSend: '发送',
    footerHome: '返回官网',
    footerGuide: '使用步骤',
    footerSource: '网页端源码',
    footerLicense: '开源许可',
    capHttpsOk: 'HTTPS 安全上下文已就绪',
    capHttpsWarn: '非 HTTPS 环境（仅 localhost 可用）',
    capVideoOk: 'WebCodecs 硬件视频解码已就绪',
    capVideoWarn: '浏览器不支持 WebCodecs 视频解码',
    capNoLogin: '免登录直连 · 端到端加密',
    errInvalidId: '请输入完整的数字设备码（6–16 位）。',
    errNoVideo: '请使用支持视频解码的桌面浏览器（Chrome / Edge），并通过 HTTPS 打开网页。',
    statusRequesting: '正在请求连接…',
    statusWaiting: '等待对方允许本次连接…',
    statusApproved: '对方已允许，正在接收画面…',
    statusConnected: '已连接',
    statusEnded: '连接已结束。',
    statusRemoteEnded: '远程会话已结束。',
    statusVideoFatal: '浏览器无法显示远程画面，连接已结束。',
    statusFailedPrefix: '连接未完成。',
    errOffline: '对方设备不在线或设备码不存在，请确认对方已打开 YoriDesk。',
    errRejected: '对方拒绝了本次连接请求，或连接密码不正确。',
    errTimeout: '连接超时，请检查双方网络后重试。',
    errPublicAuth: '公共中继节点当前限制了匿名网页接入。你可以在上方「连接线路与自建服务器」配置私有 WSS 网关，或直接使用 YoriDesk Windows 客户端连接。',
    toastClipCopied: '已复制到本机剪贴板',
    toastClipSent: '已发送到远端剪贴板',
    toastClipEmpty: '请输入要发送的文字',
    toastShotSaved: '已保存远程画面截图',
    toastKeySent: '已发送快捷键',
    toastQualityUpdated: '画质参数已更新',
    monitorLabel: '屏幕',
  },
  ja: {
    pageTitle: 'Web 操作 · YoriDesk',
    brand: 'YoriDesk',
    badge: 'Web 操作',
    title: 'リモート PC に接続',
    subtitle: 'アカウントログイン不要。相手の YoriDesk デバイス ID を入力するだけで暗号化接続を開始できます。',
    subtitleSelf: '相手 PC の YoriDesk で「サポートを開始」を開き、デバイス ID を入力してください。',
    deviceLabel: '相手のデバイス ID',
    deviceHint: '6〜16 桁の数字',
    passwordLabel: 'パスワード（任意）',
    passwordHint: '空欄の場合は相手側で「許可」を押します',
    passwordPlaceholder: '空欄で相手側の承認をリクエスト',
    connectBtn: '接続をリクエスト',
    connectingBtn: '接続中…',
    recentTitle: '最近の接続',
    clearRecent: '履歴をクリア',
    serverSummary: '接続回線と独自サーバー',
    modePublic: '公開テスト回線',
    modeCustom: '独自 WSS サーバー',
    pillPublic: '公開回線',
    pillCustom: '独自回線',
    publicNote: '公開中継ノード（rs-ny.rustdesk.com）に直接接続します。GitHub ログインは不要です。安定した専用運用には独自 WSS ゲートウェイをご利用ください。',
    customGatewayLabel: 'WSS ゲートウェイ URL',
    customKeyLabel: 'サーバー公開鍵（Ed25519 Key）',
    saveServer: 'サーバー設定を保存',
    savedServer: '独自サーバー設定を保存しました',
    invalidGateway: '有効な https:// URL を入力してください',
    invalidKey: '公開鍵は 44 文字の Base64（末尾 =）で入力してください',
    idlePublic: '相手のデバイス ID を入力して接続を開始してください。',
    idleSelf: '接続先 PC は YoriDesk Web サービスに接続している必要があります。',
    cancelRequest: 'リクエストをキャンセル',
    disconnect: '切断',
    tbQuality: '画質',
    qualityTitle: '画質プリセット',
    qBest: '高画質',
    qBalanced: 'バランス',
    qLow: '低遅延・軽量',
    fpsTitle: '最大フレームレート',
    tbFit: '画面に合わせる',
    tbOriginal: '等倍 (1:1)',
    tbAudioOn: '音声オン',
    tbAudioOff: 'ミュート中',
    tbKeys: 'ショートカット',
    keysSend: '特殊キーを送信',
    keyModeTitle: '入力モード',
    keyModeMap: 'キーマップ',
    keyModeTranslate: '文字変換',
    tbClip: 'クリップボード',
    tbChat: 'チャット',
    tbShot: 'スクショ',
    tbFullscreen: '全画面',
    tbExitFullscreen: '全画面終了',
    clipRemoteLabel: 'リモート側クリップボード',
    clipCopyLocal: '手元にコピー',
    clipSendLabel: 'リモート側へテキストを送信',
    clipSendBtn: 'リモートへ送信',
    chatEmpty: 'メッセージはありません。相手 PC へテキストを送れます。',
    chatPlaceholder: 'メッセージを入力…',
    chatSend: '送信',
    footerHome: '公式サイト',
    footerGuide: '接続ガイド',
    footerSource: 'Web ソースコード',
    footerLicense: 'ライセンス',
    capHttpsOk: 'HTTPS セキュア環境 OK',
    capHttpsWarn: '非 HTTPS 環境（localhost のみ動作）',
    capVideoOk: 'WebCodecs 動画デコード対応',
    capVideoWarn: 'WebCodecs 非対応ブラウザ',
    capNoLogin: 'ログイン不要 · E2E 暗号化',
    errInvalidId: '6〜16 桁の数字デバイス ID を入力してください。',
    errNoVideo: 'WebCodecs 対応のデスクトップブラウザ（Chrome / Edge）で HTTPS 経由で開いてください。',
    statusRequesting: '接続をリクエストしています…',
    statusWaiting: '相手側で「許可」が押されるのを待っています…',
    statusApproved: '許可されました。映像を受信しています…',
    statusConnected: '接続済み',
    statusEnded: '接続を終了しました。',
    statusRemoteEnded: 'リモートセッションが終了しました。',
    statusVideoFatal: 'リモート映像を表示できないため接続を終了しました。',
    statusFailedPrefix: '接続できませんでした。',
    errOffline: '対象デバイスがオフラインか、ID が存在しません。',
    errRejected: '相手側で拒否されたか、パスワードが一致しません。',
    errTimeout: '接続がタイムアウトしました。ネットワークを確認して再試行してください。',
    errPublicAuth: '公開中継ノードが匿名 Web 接続を一時制限しています。上の「独自 WSS サーバー」を設定するか、YoriDesk Windows アプリをご利用ください。',
    toastClipCopied: 'クリップボードにコピーしました',
    toastClipSent: 'リモート側へ送信しました',
    toastClipEmpty: '送信するテキストを入力してください',
    toastShotSaved: 'スクリーンショットを保存しました',
    toastKeySent: 'ショートカットを送信しました',
    toastQualityUpdated: '画質設定を更新しました',
    monitorLabel: 'モニター',
  },
  en: {
    pageTitle: 'Web Control · YoriDesk',
    brand: 'YoriDesk',
    badge: 'Web Control',
    title: 'Connect to Remote PC',
    subtitle: 'No account login required. Enter the host YoriDesk Device ID to start an end-to-end encrypted session.',
    subtitleSelf: 'Open Start Assistance in YoriDesk on the remote PC and enter its Device ID below.',
    deviceLabel: 'Partner Device ID',
    deviceHint: '6–16 digits',
    passwordLabel: 'Password (optional)',
    passwordHint: 'Leave blank to request on-screen approval',
    passwordPlaceholder: 'Leave empty for host approval prompt',
    connectBtn: 'Request Connection',
    connectingBtn: 'Connecting…',
    recentTitle: 'Recent Devices',
    clearRecent: 'Clear',
    serverSummary: 'Connection Line & Custom Server',
    modePublic: 'Public Relay',
    modeCustom: 'Self-Hosted WSS',
    pillPublic: 'Public Line',
    pillCustom: 'Custom WSS',
    publicNote: 'Connects directly through the public relay (rs-ny.rustdesk.com) with no GitHub login. Switch to a self-hosted WSS gateway for private production use.',
    customGatewayLabel: 'WSS Gateway Origin',
    customKeyLabel: 'Server Public Key (Ed25519)',
    saveServer: 'Save Server Settings',
    savedServer: 'Custom server saved',
    invalidGateway: 'Enter a valid https:// gateway URL',
    invalidKey: 'Public key must be 44-char Base64 ending with =',
    idlePublic: 'Enter a Device ID to connect directly without signing in.',
    idleSelf: 'The host PC must be connected to your YoriDesk web service.',
    cancelRequest: 'Cancel Request',
    disconnect: 'Disconnect',
    tbQuality: 'Quality',
    qualityTitle: 'Image Quality',
    qBest: 'Best Quality',
    qBalanced: 'Balanced',
    qLow: 'Low Latency',
    fpsTitle: 'Max Frame Rate',
    tbFit: 'Fit Screen',
    tbOriginal: 'Original 1:1',
    tbAudioOn: 'Audio On',
    tbAudioOff: 'Muted',
    tbKeys: 'Shortcuts',
    keysSend: 'Send Key Combo',
    keyModeTitle: 'Keyboard Mode',
    keyModeMap: 'Map Mode',
    keyModeTranslate: 'Translate Mode',
    tbClip: 'Clipboard',
    tbChat: 'Chat',
    tbShot: 'Screenshot',
    tbFullscreen: 'Fullscreen',
    tbExitFullscreen: 'Exit Fullscreen',
    clipRemoteLabel: 'Remote Clipboard',
    clipCopyLocal: 'Copy to Local',
    clipSendLabel: 'Send Text to Remote Clipboard',
    clipSendBtn: 'Send to Remote',
    chatEmpty: 'No messages yet. Send a quick note to the remote PC.',
    chatPlaceholder: 'Type a message…',
    chatSend: 'Send',
    footerHome: 'Home',
    footerGuide: 'Guide',
    footerSource: 'Web Source',
    footerLicense: 'License',
    capHttpsOk: 'HTTPS secure context ready',
    capHttpsWarn: 'Non-HTTPS context (localhost only)',
    capVideoOk: 'WebCodecs hardware video ready',
    capVideoWarn: 'WebCodecs VideoDecoder unsupported',
    capNoLogin: 'No login required · E2E encrypted',
    errInvalidId: 'Please enter a valid 6–16 digit Device ID.',
    errNoVideo: 'Please open this page over HTTPS in a desktop browser supporting WebCodecs (Chrome / Edge).',
    statusRequesting: 'Requesting connection…',
    statusWaiting: 'Waiting for host approval…',
    statusApproved: 'Approved, receiving remote desktop…',
    statusConnected: 'Connected',
    statusEnded: 'Connection ended.',
    statusRemoteEnded: 'Remote session ended.',
    statusVideoFatal: 'Browser could not render remote video. Connection ended.',
    statusFailedPrefix: 'Connection failed. ',
    errOffline: 'Target device is offline or the ID does not exist.',
    errRejected: 'Connection was declined by the host or password was rejected.',
    errTimeout: 'Connection timed out. Check both networks and try again.',
    errPublicAuth: 'The public relay temporarily restricted anonymous web sessions. Configure your own self-hosted WSS gateway above or use the YoriDesk Windows app.',
    toastClipCopied: 'Copied to local clipboard',
    toastClipSent: 'Sent to remote clipboard',
    toastClipEmpty: 'Enter text to send first',
    toastShotSaved: 'Screenshot downloaded',
    toastKeySent: 'Shortcut sent',
    toastQualityUpdated: 'Quality settings updated',
    monitorLabel: 'Display',
  },
};

function detectLang() {
  try {
    const saved = localStorage.getItem(LANG_KEY);
    if (saved && I18N[saved]) return saved;
  } catch { /* ignore */ }
  const nav = (navigator.language || '').toLowerCase();
  if (nav.startsWith('ja')) return 'ja';
  if (nav.startsWith('zh')) return 'zh-cn';
  if (nav.startsWith('en')) return 'en';
  return 'zh-cn';
}

let lang = detectLang();
const t = key => (I18N[lang] && I18N[lang][key]) || I18N['zh-cn'][key] || key;

function formatDeviceId(raw) {
  const digits = String(raw || '').replace(/\D/g, '').slice(0, 16);
  if (!digits) return '';
  if (digits.length <= 3) return digits;
  const parts = [];
  for (let i = 0; i < digits.length; i += 3) parts.push(digits.slice(i, i + 3));
  return parts.join(' ');
}

let current;
let qualitySetting = { quality: 'balanced', fps: 60 };
let keyboardMode = 'map';
let scaleOriginal = false;
let activeDrawer = null; // 'clip' | 'chat' | null
let toastTimer;

const form = get('connect-form');
const deviceInput = get('device');
const passwordInput = get('password');
const statusEl = get('status');
const controlsEl = get('controls');
const endBtn = get('end');
const screenEl = get('screen');

function showToast(msg) {
  const el = get('session-toast');
  if (!el) return;
  el.textContent = msg;
  el.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { el.hidden = true; }, 2200);
}

function setStatus(message, tone = 'idle') {
  statusEl.textContent = message;
  controlsEl.classList.toggle('is-waiting', tone === 'waiting');
  controlsEl.classList.toggle('is-error', tone === 'error');
}

/* Server settings (public-demo mode supports switching between public relay & custom WSS) */
function loadServerPrefs() {
  try {
    const raw = localStorage.getItem(SERVER_KEY);
    if (raw) {
      const parsed = JSON.parse(raw);
      if (parsed && (parsed.mode === 'public' || parsed.mode === 'custom')) return parsed;
    }
  } catch { /* ignore */ }
  return { mode: 'public', gatewayOrigin: '', publicKey: '' };
}

let serverPrefs = loadServerPrefs();

function saveServerPrefs(next) {
  serverPrefs = next;
  try { localStorage.setItem(SERVER_KEY, JSON.stringify(serverPrefs)); } catch { /* ignore */ }
  renderServerPanel();
}

function renderServerPanel() {
  if (!isPublicDemo || !get('server-panel')) return;
  const custom = serverPrefs.mode === 'custom';
  get('mode-public').classList.toggle('active', !custom);
  get('mode-custom').classList.toggle('active', custom);
  get('server-public-note').hidden = custom;
  get('server-custom-fields').hidden = !custom;
  get('server-current-pill').textContent = custom ? t('pillCustom') : t('pillPublic');
  if (get('custom-gateway') && !get('custom-gateway').value && serverPrefs.gatewayOrigin) {
    get('custom-gateway').value = serverPrefs.gatewayOrigin;
  }
  if (get('custom-key') && !get('custom-key').value && serverPrefs.publicKey) {
    get('custom-key').value = serverPrefs.publicKey;
  }
}

/* Recent devices */
function loadRecent() {
  try {
    const arr = JSON.parse(localStorage.getItem(RECENT_KEY) || '[]');
    if (Array.isArray(arr)) return arr.filter(x => /^\d{6,16}$/.test(x)).slice(0, 6);
  } catch { /* ignore */ }
  return [];
}

function saveRecent(peerId) {
  const list = [peerId, ...loadRecent().filter(x => x !== peerId)].slice(0, 6);
  try { localStorage.setItem(RECENT_KEY, JSON.stringify(list)); } catch { /* ignore */ }
  renderRecent();
}

function renderRecent() {
  const wrap = get('recent-wrap');
  const listEl = get('recent-list');
  if (!wrap || !listEl) return;
  const list = loadRecent();
  wrap.hidden = list.length === 0;
  listEl.replaceChildren();
  for (const id of list) {
    const chip = document.createElement('button');
    chip.type = 'button';
    chip.className = 'recent-chip';
    chip.textContent = formatDeviceId(id);
    chip.onclick = () => {
      deviceInput.value = formatDeviceId(id);
      updateClearButton();
      deviceInput.focus();
    };
    listEl.appendChild(chip);
  }
}

/* Capability badges */
function renderCapabilities() {
  const strip = get('cap-strip');
  if (!strip) return;
  const items = [
    { ok: window.isSecureContext, text: window.isSecureContext ? t('capHttpsOk') : t('capHttpsWarn') },
    { ok: typeof window.VideoDecoder === 'function', text: typeof window.VideoDecoder === 'function' ? t('capVideoOk') : t('capVideoWarn') },
    { ok: true, text: t('capNoLogin') },
  ];
  strip.replaceChildren();
  for (const item of items) {
    const span = document.createElement('span');
    span.className = 'cap-item' + (item.ok ? '' : ' warn');
    const dot = document.createElement('span');
    dot.className = 'cap-dot';
    span.append(dot, document.createTextNode(item.text));
    strip.appendChild(span);
  }
}

/* Language switching */
function applyLanguage(next) {
  lang = I18N[next] ? next : 'zh-cn';
  document.documentElement.lang = lang === 'zh-cn' ? 'zh-CN' : lang;
  document.title = t('pageTitle');
  try { localStorage.setItem(LANG_KEY, lang); } catch { /* ignore */ }
  document.querySelectorAll('[data-i18n]').forEach(el => {
    const key = el.getAttribute('data-i18n');
    if (key && I18N[lang][key]) el.textContent = I18N[lang][key];
  });
  document.querySelectorAll('[data-i18n-placeholder]').forEach(el => {
    const key = el.getAttribute('data-i18n-placeholder');
    if (key && I18N[lang][key]) el.setAttribute('placeholder', I18N[lang][key]);
  });
  document.querySelectorAll('.lang-btn').forEach(btn => {
    btn.classList.toggle('active', btn.getAttribute('data-set-lang') === lang);
  });
  if (!current) {
    setStatus(isPublicDemo ? t('idlePublic') : t('idleSelf'), 'idle');
    endBtn.textContent = t('cancelRequest');
  } else if (current.session) {
    endBtn.textContent = t('disconnect');
  }
  updateFitButton();
  updateAudioButton();
  updateFullscreenButton();
  renderServerPanel();
  renderCapabilities();
}

function updateClearButton() {
  const clearBtn = get('clear-device');
  if (clearBtn) clearBtn.hidden = !deviceInput.value;
}

/* Connection endpoint builders */
function buildCustomConnection(gatewayOrigin, publicKey) {
  let gateway;
  try {
    gateway = new URL(gatewayOrigin.trim());
  } catch {
    throw Error(t('invalidGateway'));
  }
  if (gateway.origin !== gatewayOrigin.trim().replace(/\/+$/, '') ||
      (gateway.protocol !== 'https:' && gateway.origin !== location.origin)) {
    throw Error(t('invalidGateway'));
  }
  const cleanKey = publicKey.trim();
  if (!/^[a-zA-Z0-9+/]{43}=$/.test(cleanKey)) {
    throw Error(t('invalidKey'));
  }
  return {
    idServer: gateway.hostname,
    serverKey: cleanKey,
    endpoint(url) {
      const port = new URL(url).port;
      if (!['21118', '21119'].includes(port)) throw Error('Invalid service port');
      const target = new URL(port === '21118' ? '/ws/id' : '/ws/relay', gateway.origin);
      target.protocol = gateway.protocol === 'https:' ? 'wss:' : 'ws:';
      return target.href;
    },
  };
}

function buildPublicConnection() {
  return {
    idServer: PUBLIC_ID_SERVER,
    serverKey: PUBLIC_SERVER_KEY,
    endpoint(url) {
      const addr = new URL(url);
      if (addr.port === '21118' && addr.hostname === PUBLIC_ID_SERVER) {
        return 'wss://' + PUBLIC_ID_SERVER + '/ws/id';
      }
      if (addr.port === '21119' && addr.hostname.endsWith('.rustdesk.com')) {
        return 'wss://' + addr.hostname + '/ws/relay';
      }
      throw Error('Unsupported relay host: ' + addr.hostname);
    },
  };
}

async function resolveConnection() {
  if (isPublicDemo) {
    if (serverPrefs.mode === 'custom') {
      return buildCustomConnection(serverPrefs.gatewayOrigin, serverPrefs.publicKey);
    }
    return buildPublicConnection();
  }
  const response = await fetch('./config.json', { cache: 'no-store' });
  if (!response.ok) throw Error('连接服务未配置');
  const { publicKey, gatewayOrigin = location.origin } = await response.json();
  return buildCustomConnection(gatewayOrigin, publicKey);
}

function formatErrorMessage(error) {
  const raw = String(error?.message || '');
  const code = String(error?.code || '');
  const lower = raw.toLowerCase();
  if (code === 'ID_NOT_EXIST' || code === 'OFFLINE' || lower.includes('offline') || lower.includes('does not exist')) {
    return t('errOffline');
  }
  if (lower.includes('not allowed') || lower.includes('login') || lower.includes('unauthorized')) {
    return isPublicDemo ? t('errPublicAuth') : raw;
  }
  if (code === 'WRONG_PASSWORD' || code === 'REJECTED' || lower.includes('rejected') || lower.includes('denied') || lower.includes('password')) {
    return t('errRejected');
  }
  if (code === 'TIMEOUT' || lower.includes('timeout')) {
    return t('errTimeout');
  }
  return raw || t('errTimeout');
}

/* Session toolbar & drawer helpers */
function closePopovers() {
  const qm = get('quality-menu');
  const km = get('keys-menu');
  if (qm) qm.hidden = true;
  if (km) km.hidden = true;
}

function setDrawer(kind) {
  const drawer = get('side-drawer');
  const clipPane = get('clip-pane');
  const chatPane = get('chat-pane');
  if (!drawer) return;
  if (activeDrawer === kind) kind = null;
  activeDrawer = kind;
  drawer.hidden = !kind;
  clipPane.hidden = kind !== 'clip';
  chatPane.hidden = kind !== 'chat';
  get('clip-btn')?.classList.toggle('active', kind === 'clip');
  get('chat-btn')?.classList.toggle('active', kind === 'chat');
  if (kind === 'clip') {
    get('drawer-title').textContent = t('tbClip');
    get('clip-dot').hidden = true;
  } else if (kind === 'chat') {
    get('drawer-title').textContent = t('tbChat');
    get('chat-dot').hidden = true;
    get('chat-input')?.focus();
  }
}

function updateFitButton() {
  const btn = get('fit-btn');
  if (!btn) return;
  btn.textContent = scaleOriginal ? t('tbOriginal') : t('tbFit');
  btn.classList.toggle('active', scaleOriginal);
  screenEl.classList.toggle('scale-original', scaleOriginal);
}

function updateAudioButton() {
  const btn = get('audio-btn');
  if (!btn) return;
  const muted = Boolean(current?.muted);
  btn.textContent = muted ? t('tbAudioOff') : t('tbAudioOn');
  btn.classList.toggle('active', !muted && Boolean(current?.session));
}

function updateFullscreenButton() {
  const btn = get('fs-btn');
  if (!btn) return;
  btn.textContent = document.fullscreenElement ? t('tbExitFullscreen') : t('tbFullscreen');
}

function updateStatsText(run) {
  const el = get('session-stats');
  if (!el || current !== run) return;
  const parts = [];
  if (run.videoStats) {
    if (run.videoStats.width && run.videoStats.height) {
      parts.push(`${run.videoStats.width}×${run.videoStats.height}`);
    }
    if (typeof run.videoStats.fps === 'number') {
      parts.push(`${Math.round(run.videoStats.fps)} fps`);
    }
    if (run.videoStats.codec) {
      parts.push(String(run.videoStats.codec).toUpperCase());
    }
  }
  if (typeof run.rttMs === 'number' && run.rttMs >= 0) {
    parts.push(`${run.rttMs} ms`);
  }
  el.textContent = parts.length ? parts.join(' · ') : t('statusApproved');
}

function appendChatBubble(from, text) {
  const log = get('chat-log');
  if (!log) return;
  const empty = log.querySelector('.chat-empty');
  if (empty) empty.remove();
  const bubble = document.createElement('div');
  bubble.className = 'chat-bubble ' + (from === 'me' ? 'me' : 'remote');
  bubble.textContent = text;
  log.appendChild(bubble);
  log.scrollTop = log.scrollHeight;
}

function populateDisplays(run) {
  const sel = get('display-select');
  if (!sel || !run.session) return;
  const displays = run.session.peerInfo.displays || [];
  sel.replaceChildren();
  if (displays.length <= 1) {
    sel.hidden = true;
    return;
  }
  displays.forEach((d, idx) => {
    const opt = document.createElement('option');
    opt.value = String(idx);
    opt.textContent = `${t('monitorLabel')} ${idx + 1} (${d.width}×${d.height})`;
    sel.appendChild(opt);
  });
  sel.value = String(run.session.peerInfo.currentDisplay ?? 0);
  sel.hidden = false;
}

/* Dock #end cleanly between pre-session controls bar and active session toolbar */
function dockEndButton(inSession) {
  if (inSession) {
    endBtn.className = 'tb-btn tb-btn-danger';
    endBtn.textContent = t('disconnect');
    endBtn.hidden = false;
    get('session-right')?.appendChild(endBtn);
  } else {
    endBtn.className = 'btn btn-soft';
    endBtn.textContent = t('cancelRequest');
    endBtn.hidden = true;
    controlsEl.appendChild(endBtn);
  }
}

function finish(run, message, tone = 'idle') {
  if (current !== run) return;
  current = undefined;
  closePopovers();
  setDrawer(null);
  if (document.fullscreenElement) {
    document.exitFullscreen().catch(() => {});
  }
  run.input?.detach();
  run.session?.close();
  run.audio?.close();
  run.video?.close();
  for (const socket of run.sockets) {
    try { socket.close(); } catch { /* ignore */ }
  }
  screenEl.replaceChildren();
  document.body.classList.remove('in-session');
  get('connect').hidden = false;
  get('connect-shell').hidden = false;
  deviceInput.disabled = false;
  if (passwordInput) passwordInput.disabled = false;
  get('start').disabled = false;
  get('start').textContent = t('connectBtn');
  dockEndButton(false);
  setStatus(message, tone);
  const clipRemote = get('clip-remote');
  if (clipRemote) clipRemote.value = '';
  const chatLog = get('chat-log');
  if (chatLog) {
    chatLog.innerHTML = `<div class="chat-empty">${t('chatEmpty')}</div>`;
  }
  get('clip-dot').hidden = true;
  get('chat-dot').hidden = true;
  get('display-select').hidden = true;
}

/* Wire static UI events */
endBtn.onclick = () => current && finish(current, t('statusEnded'), 'idle');
window.addEventListener('pagehide', () => current && finish(current, t('statusEnded'), 'idle'));

document.querySelectorAll('.lang-btn').forEach(btn => {
  btn.onclick = () => applyLanguage(btn.getAttribute('data-set-lang'));
});

deviceInput.addEventListener('input', () => {
  const formatted = formatDeviceId(deviceInput.value);
  if (deviceInput.value !== formatted) {
    deviceInput.value = formatted;
  }
  updateClearButton();
});

deviceInput.addEventListener('paste', event => {
  const text = event.clipboardData?.getData('text');
  if (!text) return;
  event.preventDefault();
  deviceInput.value = formatDeviceId(text);
  updateClearButton();
});

get('clear-device')?.addEventListener('click', () => {
  deviceInput.value = '';
  updateClearButton();
  deviceInput.focus();
});

get('toggle-password')?.addEventListener('click', () => {
  if (!passwordInput) return;
  passwordInput.type = passwordInput.type === 'password' ? 'text' : 'password';
});

get('clear-recent')?.addEventListener('click', () => {
  try { localStorage.removeItem(RECENT_KEY); } catch { /* ignore */ }
  renderRecent();
});

if (isPublicDemo) {
  get('mode-public')?.addEventListener('click', () => {
    saveServerPrefs({ ...serverPrefs, mode: 'public' });
    get('server-saved-msg').textContent = '';
  });
  get('mode-custom')?.addEventListener('click', () => {
    saveServerPrefs({ ...serverPrefs, mode: 'custom' });
    get('server-saved-msg').textContent = '';
  });
  get('save-server')?.addEventListener('click', () => {
    const gw = get('custom-gateway').value.trim().replace(/\/+$/, '');
    const key = get('custom-key').value.trim();
    const msgEl = get('server-saved-msg');
    try {
      buildCustomConnection(gw, key);
      saveServerPrefs({ mode: 'custom', gatewayOrigin: gw, publicKey: key });
      msgEl.style.color = '#067d6c';
      msgEl.textContent = t('savedServer');
    } catch (e) {
      msgEl.style.color = '#b42333';
      msgEl.textContent = e.message;
    }
  });
}

/* Session toolbar interactions */
get('display-select')?.addEventListener('change', event => {
  if (!current?.session || !current.video) return;
  const idx = Number(event.target.value);
  const d = current.session.peerInfo.displays[idx];
  if (!d) return;
  current.video.switchDisplay(idx);
  current.input?.setGeometry({ x: d.x, y: d.y, width: d.width, height: d.height });
  current.canvas?.focus();
});

get('quality-btn')?.addEventListener('click', event => {
  event.stopPropagation();
  const menu = get('quality-menu');
  const next = menu.hidden;
  closePopovers();
  menu.hidden = !next;
});

get('quality-menu')?.addEventListener('click', event => {
  const btn = event.target.closest('button');
  if (!btn) return;
  const q = btn.getAttribute('data-quality');
  const fps = btn.getAttribute('data-fps');
  if (q) {
    qualitySetting.quality = q;
    get('quality-menu').querySelectorAll('[data-quality]').forEach(el => {
      el.classList.toggle('selected', el.getAttribute('data-quality') === q);
    });
  }
  if (fps) {
    qualitySetting.fps = Number(fps);
    get('quality-menu').querySelectorAll('[data-fps]').forEach(el => {
      el.classList.toggle('selected', el.getAttribute('data-fps') === fps);
    });
  }
  if (current?.session) {
    try {
      current.session.send(qualityMessage({ quality: qualitySetting.quality, fps: qualitySetting.fps }));
      showToast(t('toastQualityUpdated'));
    } catch { /* ignore */ }
  }
  closePopovers();
  current?.canvas?.focus();
});

get('fit-btn')?.addEventListener('click', () => {
  scaleOriginal = !scaleOriginal;
  updateFitButton();
  current?.canvas?.focus();
});

get('audio-btn')?.addEventListener('click', () => {
  if (!current?.audio) return;
  current.muted = !current.muted;
  current.audio.setMuted(current.muted);
  updateAudioButton();
  current.canvas?.focus();
});

get('keys-btn')?.addEventListener('click', event => {
  event.stopPropagation();
  const menu = get('keys-menu');
  const next = menu.hidden;
  closePopovers();
  menu.hidden = !next;
});

get('keys-menu')?.addEventListener('click', event => {
  const btn = event.target.closest('button');
  if (!btn) return;
  const action = btn.getAttribute('data-key-action');
  const mode = btn.getAttribute('data-key-mode');
  if (action && current?.input) {
    if (action === 'cad') current.input.sendCtrlAltDel();
    else if (action === 'win') current.input.sendKeys(['MetaLeft']);
    else if (action === 'alttab') current.input.sendKeys(['AltLeft', 'Tab']);
    else if (action === 'taskmgr') current.input.sendKeys(['ControlLeft', 'ShiftLeft', 'Escape']);
    else if (action === 'lock') current.input.sendKeys(['MetaLeft', 'KeyL']);
    showToast(t('toastKeySent'));
  }
  if (mode) {
    keyboardMode = mode;
    get('keys-menu').querySelectorAll('[data-key-mode]').forEach(el => {
      el.classList.toggle('selected', el.getAttribute('data-key-mode') === mode);
    });
    current?.input?.setKeyboardMode(mode);
  }
  closePopovers();
  current?.canvas?.focus();
});

get('clip-btn')?.addEventListener('click', () => {
  closePopovers();
  setDrawer('clip');
});

get('chat-btn')?.addEventListener('click', () => {
  closePopovers();
  setDrawer('chat');
});

get('drawer-close')?.addEventListener('click', () => {
  setDrawer(null);
  current?.canvas?.focus();
});

get('clip-copy-local')?.addEventListener('click', async () => {
  const text = get('clip-remote')?.value || '';
  if (!text) return;
  try {
    await navigator.clipboard.writeText(text);
    showToast(t('toastClipCopied'));
  } catch {
    get('clip-remote').select();
    document.execCommand('copy');
    showToast(t('toastClipCopied'));
  }
});

get('clip-paste-send')?.addEventListener('click', () => {
  const input = get('clip-send-text');
  const text = input?.value || '';
  if (!text) {
    showToast(t('toastClipEmpty'));
    return;
  }
  if (current?.session) {
    current.session.send(textClipboardMessage(text));
    showToast(t('toastClipSent'));
  }
});

get('chat-form')?.addEventListener('submit', event => {
  event.preventDefault();
  const input = get('chat-input');
  const text = input?.value.trim();
  if (!text || !current?.session) return;
  current.session.send(chatMessage(text));
  appendChatBubble('me', text);
  input.value = '';
});

get('shot-btn')?.addEventListener('click', () => {
  if (!current?.canvas) return;
  try {
    const link = document.createElement('a');
    link.download = `YoriDesk-${current.peerId}-${Date.now()}.png`;
    link.href = current.canvas.toDataURL('image/png');
    link.click();
    showToast(t('toastShotSaved'));
  } catch { /* ignore */ }
  current.canvas.focus();
});

get('fs-btn')?.addEventListener('click', async () => {
  const stage = get('session-stage');
  if (!stage) return;
  try {
    if (document.fullscreenElement) await document.exitFullscreen();
    else await stage.requestFullscreen();
  } catch { /* ignore */ }
  current?.canvas?.focus();
});

document.addEventListener('fullscreenchange', updateFullscreenButton);
document.addEventListener('click', closePopovers);

/* Main connection handler */
form.onsubmit = async event => {
  event.preventDefault();
  if (current) return;
  const peerId = deviceInput.value.replace(/\s+/g, '');
  const password = passwordInput ? passwordInput.value : '';
  if (!/^\d{6,16}$/.test(peerId)) {
    setStatus(t('errInvalidId'), 'error');
    return;
  }
  if (!window.isSecureContext || typeof window.VideoDecoder !== 'function') {
    setStatus(t('errNoVideo'), 'error');
    return;
  }

  const run = {
    peerId,
    sockets: new Set(),
    muted: false,
    rttMs: -1,
    videoStats: null,
  };
  current = run;
  deviceInput.disabled = true;
  if (passwordInput) passwordInput.disabled = true;
  get('start').disabled = true;
  get('start').textContent = t('connectingBtn');
  endBtn.textContent = t('cancelRequest');
  endBtn.hidden = false;
  setStatus(t('statusRequesting'), 'waiting');

  // Create AudioPlayer inside the click gesture so browsers allow playback.
  let audioPlayer;
  try {
    audioPlayer = new AudioPlayer();
  } catch {
    audioPlayer = undefined;
  }

  try {
    const config = await resolveConnection();
    if (current !== run) {
      audioPlayer?.close?.();
      return;
    }

    const decoders = await probeDecoders().catch(() => ({}));
    const able = { h264: Boolean(decoders.h264), h265: Boolean(decoders.h265) };
    let decodeStrikes = 0;
    let lastSeen = { decodeErrors: 0, rendered: 0 };

    const canvas = document.createElement('canvas');
    canvas.tabIndex = 0;
    canvas.setAttribute('aria-label', 'Remote desktop');
    run.canvas = canvas;

    const sink = new WorkerVideoSink(new Worker('./video-worker.js', { type: 'module' }), canvas, {
      decoders,
      onStats(stats) {
        if (current !== run || !run.session) return;
        run.videoStats = stats;
        if (stats.rendered > 0) {
          canvas.dataset.rendered = 'true';
          statusEl.textContent = `${t('statusConnected')} · ${formatDeviceId(peerId)}`;
        }
        // Auto-fallback to VP9 if hardware H.264/H.265 fails repeatedly.
        const failing = stats.decodeErrors > lastSeen.decodeErrors && stats.rendered === lastSeen.rendered;
        if (stats.rendered > lastSeen.rendered) decodeStrikes = 0;
        lastSeen = { decodeErrors: stats.decodeErrors, rendered: stats.rendered };
        if (failing && (stats.codec === 'h264' || stats.codec === 'h265') && able[stats.codec] && ++decodeStrikes >= 3) {
          decodeStrikes = 0;
          able[stats.codec] = false;
          try { run.session.send(decodingMessage(able)); } catch { /* ignore */ }
        }
        updateStatsText(run);
      },
      onResize(width, height) {
        if (current !== run || !run.geometry) return;
        run.geometry = { ...run.geometry, width, height };
        run.input?.setGeometry(run.geometry);
      },
      onFatal() {
        finish(run, t('statusVideoFatal'), 'error');
      },
    });

    run.video = new VideoStream({
      sink,
      onSwitchDisplay(d) {
        if (current !== run) return;
        run.geometry = { x: d.x, y: d.y, width: d.width, height: d.height };
        run.input?.setGeometry(run.geometry);
        const sel = get('display-select');
        if (sel && !sel.hidden) sel.value = String(d.display);
      },
    });

    if (audioPlayer) {
      run.audio = new AudioStream(audioPlayer);
    }

    const onEvent = evt => {
      if (current !== run) return;
      run.video.onEvent(evt);
      run.audio?.onEvent(evt);
      if (evt.type !== 'message') return;
      const msg = evt.message;
      if (msg.union.case === 'testDelay' && !msg.union.value.fromClient) {
        run.rttMs = msg.union.value.lastDelay;
        updateStatsText(run);
      }
      const clipText = readClipboardMessage(msg);
      if (typeof clipText === 'string' && clipText.length > 0) {
        const remoteClip = get('clip-remote');
        if (remoteClip) remoteClip.value = clipText;
        if (activeDrawer !== 'clip') get('clip-dot').hidden = false;
      }
      const incomingChat = readChatMessage(msg);
      if (typeof incomingChat === 'string' && incomingChat.length > 0) {
        appendChatBubble('remote', incomingChat);
        if (activeDrawer !== 'chat') get('chat-dot').hidden = false;
      }
    };

    const result = await connectSession({
      idServer: config.idServer,
      serverKey: config.serverKey,
      peerId,
      password,
      myId: crypto.randomUUID(),
      myName: 'YoriDesk Web',
      myPlatform: 'Web',
      version: CLIENT_VERSION,
      pageIsHttps: location.protocol === 'https:',
      requireDisplay: true,
      autoAckVideo: false,
      option: videoLoginOption({
        quality: qualitySetting.quality,
        fps: qualitySetting.fps,
        ...able,
      }),
      connect: async (url, options) => {
        if (current !== run) throw Error('请求已取消');
        const socket = await connectWs(config.endpoint(url), options);
        if (current !== run) {
          socket.close();
          throw Error('请求已取消');
        }
        run.sockets.add(socket);
        return socket;
      },
      onWaitingForApproval() {
        if (current === run) setStatus(t('statusWaiting'), 'waiting');
      },
      onEvent,
    });

    const { session } = result;
    if (current !== run) {
      await session.close();
      return;
    }

    run.session = session;
    run.video.attach(session);
    run.audio?.attach(session);

    const display = session.peerInfo.displays[session.peerInfo.currentDisplay] ?? session.peerInfo.displays[0];
    run.geometry = {
      x: display?.x ?? 0,
      y: display?.y ?? 0,
      width: display?.width ?? 0,
      height: display?.height ?? 0,
    };

    saveRecent(peerId);
    get('session-peer-id').textContent = formatDeviceId(peerId);
    populateDisplays(run);

    get('connect').hidden = true;
    get('connect-shell').hidden = true;
    document.body.classList.add('in-session');
    dockEndButton(true);
    screenEl.replaceChildren(canvas);

    run.input = new InputController({
      element: canvas,
      geometry: run.geometry,
      peerPlatform: session.peerInfo.platform,
      keyboardMode,
      send: msg => session.send(msg),
    });

    updateFitButton();
    updateAudioButton();
    updateStatsText(run);
    canvas.focus();
    setStatus(t('statusApproved'), 'waiting');

    session.closed.then(() => finish(run, t('statusRemoteEnded'), 'idle'));
  } catch (error) {
    audioPlayer?.close?.();
    finish(run, t('statusFailedPrefix') + formatErrorMessage(error), 'error');
  }
};

/* Initial hydration */
renderRecent();
applyLanguage(lang);
updateClearButton();
