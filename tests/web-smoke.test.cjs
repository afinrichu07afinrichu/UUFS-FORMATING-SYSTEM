const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

class TestFile extends Blob {
  constructor(parts, name, options = {}) {
    super(parts, options);
    this.name = name;
    this.lastModified = options.lastModified ?? 1700000000000;
    this.webkitRelativePath = options.webkitRelativePath ?? '';
  }
}

function makeElement() {
  return {
    textContent: '',
    className: '',
    disabled: false,
    value: '',
    style: {},
    children: [],
    append(...items) { this.children.push(...items); },
    replaceChildren(...items) { this.children = [...items]; },
    click() { this.clicked = true; },
    remove() { this.removed = true; }
  };
}

function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) {
    crc ^= byte;
    for (let bit = 0; bit < 8; bit++) {
      crc = crc & 1 ? (crc >>> 1) ^ 0xedb88320 : crc >>> 1;
    }
  }
  return (crc ^ 0xffffffff) >>> 0;
}

test('sample selection creates a valid ZIP with unique entries and clear resets state', async () => {
  const ids = [
    'message', 'fileList', 'fileCount', 'backupBtn', 'clearBtn', 'pickBtn',
    'filesBtn', 'folderBtn', 'fileInput', 'folderInput', 'dropZone',
    'demoBtn', 'year'
  ];
  const elements = Object.fromEntries(ids.map(id => [id, makeElement()]));
  let downloadedBlob = null;
  let downloadName = '';

  const context = {
    document: {
      getElementById(id) { return elements[id]; },
      createElement() {
        const node = makeElement();
        node.click = () => { node.clicked = true; };
        return node;
      },
      body: { append() {} }
    },
    navigator: { serviceWorker: { register: async () => ({}) } },
    location: { protocol: 'https:' },
    URL: {
      createObjectURL(blob) { downloadedBlob = blob; return 'blob:test'; },
      revokeObjectURL() {}
    },
    File: TestFile,
    Blob,
    TextEncoder,
    Uint8Array,
    Uint32Array,
    Set,
    Date,
    addEventListener() {},
    setTimeout() {},
    console
  };

  vm.runInNewContext(fs.readFileSync('app.js', 'utf8'), context, { filename: 'app.js' });

  elements.demoBtn.onclick();
  assert.equal(elements.fileCount.textContent, '2 items');
  assert.equal(elements.backupBtn.disabled, false);

  const duplicate = new TestFile(['a different note'], 'sample-note.txt', {
    type: 'text/plain',
    lastModified: 1700000005000
  });
  elements.fileInput.onchange({ target: { files: [duplicate], value: '' } });
  assert.equal(elements.fileCount.textContent, '3 items');

  await elements.backupBtn.onclick();
  assert.ok(downloadedBlob instanceof Blob);
  assert.equal(downloadedBlob.type, 'application/zip');

  const bytes = new Uint8Array(await downloadedBlob.arrayBuffer());
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  const decoder = new TextDecoder();
  const names = [];
  let offset = 0;

  while (view.getUint32(offset, true) === 0x04034b50) {
    const expectedCrc = view.getUint32(offset + 14, true);
    const uncompressedSize = view.getUint32(offset + 22, true);
    const nameLength = view.getUint16(offset + 26, true);
    const extraLength = view.getUint16(offset + 28, true);
    const nameStart = offset + 30;
    const dataStart = nameStart + nameLength + extraLength;
    const name = decoder.decode(bytes.slice(nameStart, nameStart + nameLength));
    const data = bytes.slice(dataStart, dataStart + uncompressedSize);

    assert.equal(data.length, uncompressedSize);
    assert.equal(crc32(data), expectedCrc, 'ZIP entry CRC must match its data');
    names.push(name);
    offset = dataStart + uncompressedSize;
  }

  assert.equal(names.length, 3);
  assert.equal(new Set(names.map(name => name.toLowerCase())).size, 3);
  assert.ok(names.includes('sample-note.txt'));
  assert.ok(names.includes('sample-note (2).txt'));
  assert.equal(view.getUint32(offset, true), 0x02014b50, 'central directory signature');
  assert.equal(view.getUint32(bytes.length - 22, true), 0x06054b50, 'end-of-central-directory signature');
  assert.equal(view.getUint16(bytes.length - 22 + 10, true), 3, 'ZIP entry count');

  elements.clearBtn.onclick();
  assert.equal(elements.fileCount.textContent, '0 items');
  assert.equal(elements.backupBtn.disabled, true);
});
