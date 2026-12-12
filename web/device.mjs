// Use the same right-aligned groups as the desktop, including legacy IDs.
// Never slice a long number or append digits from a shared verification code.
export function formatDeviceId(value) {
  const digits = value.replace(/\s/g, '');
  if (!/^\d{0,16}$/.test(digits)) return value;
  return digits.replace(/\B(?=(\d{3})+$)/g, ' ');
}

export function pastedDeviceId(value) {
  const first = value.trim().split(/[\r\n]/, 1)[0].replace(/^(?:本机设备码|设备码|このデバイスの ID|This device ID|Device ID)\s*[:：]\s*/i, '');
  if (!/^\d{1,16}$/.test(first.replace(/\s/g, ''))) return '';
  return formatDeviceId(first);
}
