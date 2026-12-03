const fs = require('fs');
const { execSync } = require('child_process');

const termsrvPath = 'C:\\Windows\\System32\\termsrv.dll';
const termsrvPatched = 'C:\\Windows\\System32\\termsrv.dll.patched';

console.log('[1/4] Reading termsrv.dll...');
const buf = fs.readFileSync(termsrvPath);

const targetPattern = Buffer.from('448b873c060000448b8f38060000453bc17514', 'hex');
const replacement =   Buffer.from('41b9000100009044898f38060000909090eb14', 'hex');

const idx = buf.indexOf(targetPattern);
console.log(`[2/4] Pattern match index: 0x${idx.toString(16)} (${idx})`);

if (idx === -1) {
  if (buf.indexOf(replacement) !== -1) {
    console.log('File is ALREADY patched! Starting TermService...');
    try { execSync('net start TermService'); } catch(e) {}
    process.exit(0);
  }
  console.error('Target pattern NOT found in termsrv.dll');
  process.exit(1);
}

// Create patched buffer
const patched = Buffer.from(buf);
replacement.copy(patched, idx);

fs.writeFileSync(termsrvPatched, patched);
console.log('[3/4] termsrv.dll.patched created successfully.');

// Copy into place
try {
  fs.copyFileSync(termsrvPatched, termsrvPath);
  console.log('[4/4] Successfully replaced termsrv.dll with patched version!');
} catch (err) {
  console.error('Direct copy failed, attempting via cmd copy:', err.message);
  try {
    execSync(`copy /Y "${termsrvPatched}" "${termsrvPath}"`);
    console.log('CMD copy succeeded!');
  } catch (err2) {
    console.error('CMD copy also failed:', err2.message);
    process.exit(1);
  }
}

// Start TermService
try {
  execSync('net start TermService');
  console.log('Remote Desktop Services (TermService) started successfully!');
} catch (err) {
  console.log('TermService start output:', err.message);
}
