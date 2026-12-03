const fs = require('fs');

const buf = fs.readFileSync('C:\\Windows\\System32\\termsrv.dll');
console.log('File size:', buf.length);

// Pattern 1: 39 81 3c 06 00 00
const p1 = Buffer.from([0x39, 0x81, 0x3c, 0x06, 0x00, 0x00]);
// Pattern 2: 8b 81 38 06 00 00 39 81 3c 06 00 00
const p2 = Buffer.from([0x8b, 0x81, 0x38, 0x06, 0x00, 0x00, 0x39, 0x81, 0x3c, 0x06, 0x00, 0x00]);
// Pattern 3: 44 8b 87 3c 06 00 00
const p3 = Buffer.from([0x44, 0x8b, 0x87, 0x3c, 0x06, 0x00, 0x00]);

function search(pat, name) {
  let idx = 0;
  while ((idx = buf.indexOf(pat, idx)) !== -1) {
    console.log(`Found ${name} at 0x${idx.toString(16)} (${idx})`);
    const slice = buf.slice(Math.max(0, idx - 8), Math.min(buf.length, idx + 24));
    console.log('Context:', slice.toString('hex').match(/../g).join(' '));
    idx += pat.length;
  }
}

search(p1, 'p1 (39 81 3c 06 00 00)');
search(p2, 'p2 (8b 81 38 06 00 00 39 81 3c 06 00 00)');
search(p3, 'p3 (44 8b 87 3c 06 00 00)');
