'use strict';

const $ = id => document.getElementById(id);
const state = { files: [] };
const WEB_BACKUP_LIMIT = 512 * 1024 * 1024;
const MAX_ZIP_ENTRIES = 65535;

const fmt = n => n < 1024 ? n + ' B' :
  n < 1048576 ? (n / 1024).toFixed(1) + ' KB' :
  n < 1073741824 ? (n / 1048576).toFixed(1) + ' MB' :
  (n / 1073741824).toFixed(2) + ' GB';

function say(message) { $('message').textContent = message; }

function render() {
  const list = $('fileList');
  $('fileCount').textContent = state.files.length + ' items';
  $('backupBtn').disabled = state.files.length === 0;
  $('clearBtn').disabled = state.files.length === 0;
  list.replaceChildren();

  if (!state.files.length) {
    const empty = document.createElement('p');
    empty.className = 'empty';
    empty.textContent = 'No files selected yet.';
    list.append(empty);
    return;
  }

  state.files.slice(0, 200).forEach(file => {
    const row = document.createElement('div');
    row.className = 'file';
    const icon = document.createElement('span');
    icon.textContent = '▤';
    const meta = document.createElement('div');
    meta.className = 'meta';
    const name = document.createElement('b');
    name.textContent = file.webkitRelativePath || file.name;
    const size = document.createElement('small');
    size.textContent = fmt(file.size) + ' · ' + (file.type || 'unknown type');
    meta.append(name, size);
    row.append(icon, meta);
    list.append(row);
  });
}

function addFiles(files) {
  const seen = new Set(state.files.map(file =>
    (file.webkitRelativePath || file.name) + '|' + file.size + '|' + file.lastModified
  ));

  for (const file of files) {
    const key = (file.webkitRelativePath || file.name) + '|' + file.size + '|' + file.lastModified;
    if (!seen.has(key)) {
      state.files.push(file);
      seen.add(key);
    }
  }

  render();
  say(state.files.length + ' file(s) selected. Files remain on this device.');
}

$('pickBtn').onclick = () => $('fileInput').click();
$('filesBtn').onclick = () => $('fileInput').click();
$('folderBtn').onclick = () => $('folderInput').click();

$('fileInput').onchange = event => {
  addFiles([...event.target.files]);
  event.target.value = '';
};
$('folderInput').onchange = event => {
  addFiles([...event.target.files]);
  event.target.value = '';
};

$('dropZone').ondragover = event => {
  event.preventDefault();
  $('dropZone').style.borderColor = '#5eead4';
};
$('dropZone').ondragleave = () => { $('dropZone').style.borderColor = ''; };
$('dropZone').ondrop = event => {
  event.preventDefault();
  $('dropZone').style.borderColor = '';
  addFiles([...event.dataTransfer.files]);
};

$('clearBtn').onclick = () => {
  state.files = [];
  render();
  say('Selection cleared.');
};

$('demoBtn').onclick = () => {
  state.files = [
    new File(['Sample UUFS note'], 'sample-note.txt', { type: 'text/plain' }),
    new File(['Sample backup info'], 'backup-info.txt', { type: 'text/plain' })
  ];
  render();
  say('Sample data loaded; this is not a real USB device.');
};

const join = parts => {
  const output = new Uint8Array(parts.reduce((size, part) => size + part.length, 0));
  let offset = 0;
  for (const part of parts) {
    output.set(part, offset);
    offset += part.length;
  }
  return output;
};

const u16 = value => new Uint8Array([value & 255, (value >>> 8) & 255]);
const u32 = value => new Uint8Array([
  value & 255, (value >>> 8) & 255, (value >>> 16) & 255, (value >>> 24) & 255
]);

const crcTable = (() => {
  const table = new Uint32Array(256);
  for (let n = 0; n < 256; n++) {
    let value = n;
    for (let bit = 0; bit < 8; bit++) {
      value = value & 1 ? 0xedb88320 ^ (value >>> 1) : value >>> 1;
    }
    table[n] = value >>> 0;
  }
  return table;
})();

function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) crc = crcTable[(crc ^ byte) & 255] ^ (crc >>> 8);
  return (crc ^ 0xffffffff) >>> 0;
}

function uniqueEntryName(original, used) {
  const clean = original.replace(/^\/+/, '').replace(/\\/g, '/');
  if (!used.has(clean.toLowerCase())) {
    used.add(clean.toLowerCase());
    return clean;
  }

  const slash = clean.lastIndexOf('/');
  const directory = slash >= 0 ? clean.slice(0, slash + 1) : '';
  const filename = slash >= 0 ? clean.slice(slash + 1) : clean;
  const dot = filename.lastIndexOf('.');
  const base = dot > 0 ? filename.slice(0, dot) : filename;
  const extension = dot > 0 ? filename.slice(dot) : '';
  let index = 2;
  let candidate;
  do {
    candidate = directory + base + ' (' + index++ + ')' + extension;
  } while (used.has(candidate.toLowerCase()));
  used.add(candidate.toLowerCase());
  return candidate;
}

async function makeZip(files) {
  if (!files.length) throw new Error('No files selected.');
  if (files.length > MAX_ZIP_ENTRIES) throw new Error('ZIP supports up to 65,535 files in this web version.');

  const totalSize = files.reduce((total, file) => total + file.size, 0);
  if (!Number.isSafeInteger(totalSize) || totalSize > WEB_BACKUP_LIMIT) {
    throw new Error('Web backup limit is 512 MB. Use the Android or Windows version for larger backups.');
  }

  const encoder = new TextEncoder();
  const localParts = [];
  const centralParts = [];
  const usedNames = new Set();
  let offset = 0;

  for (const file of files) {
    const name = uniqueEntryName(file.webkitRelativePath || file.name || 'unnamed', usedNames);
    const nameBytes = encoder.encode(name);
    if (nameBytes.length > 65535) throw new Error('A filename is too long for ZIP.');

    const data = new Uint8Array(await file.arrayBuffer());
    const checksum = crc32(data);
    const now = new Date(file.lastModified || Date.now());
    const dosTime = ((now.getHours() & 31) << 11) | ((now.getMinutes() & 63) << 5) | ((Math.floor(now.getSeconds() / 2)) & 31);
    const dosDate = (((Math.max(1980, now.getFullYear()) - 1980) & 127) << 9) |
      (((now.getMonth() + 1) & 15) << 5) | (now.getDate() & 31);

    const localHeader = join([
      u32(0x04034b50), u16(20), u16(0x0800), u16(0), u16(dosTime), u16(dosDate),
      u32(checksum), u32(data.length), u32(data.length), u16(nameBytes.length), u16(0), nameBytes
    ]);

    localParts.push(localHeader, data);

    centralParts.push(join([
      u32(0x02014b50), u16(20), u16(20), u16(0x0800), u16(0), u16(dosTime), u16(dosDate),
      u32(checksum), u32(data.length), u32(data.length), u16(nameBytes.length),
      u16(0), u16(0), u16(0), u16(0), u32(0), u32(offset), nameBytes
    ]));

    offset += localHeader.length + data.length;
    if (offset > 0xffffffff) throw new Error('ZIP size limit reached (4 GB).');
  }

  const centralSize = centralParts.reduce((total, part) => total + part.length, 0);
  const endRecord = join([
    u32(0x06054b50), u16(0), u16(0), u16(files.length), u16(files.length),
    u32(centralSize), u32(offset), u16(0)
  ]);

  return new Blob([...localParts, ...centralParts, endRecord], { type: 'application/zip' });
}

$('backupBtn').onclick = async () => {
  if (!state.files.length) return;
  $('backupBtn').disabled = true;
  say('Creating backup ZIP… keep this page open.');

  try {
    const blob = await makeZip(state.files);
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'UUFS-backup-' + new Date().toISOString().slice(0, 10) + '.zip';
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 30000);
    say('ZIP download started. Extract and verify its contents before deleting or formatting the original.');
  } catch (error) {
    say('Backup failed: ' + error.message);
  } finally {
    $('backupBtn').disabled = state.files.length === 0;
  }
};

$('year').textContent = new Date().getFullYear();

if ('serviceWorker' in navigator && location.protocol.startsWith('http')) {
  addEventListener('load', () => navigator.serviceWorker.register('/sw.js').catch(() => {}));
}

render();
