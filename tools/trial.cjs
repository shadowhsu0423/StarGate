'use strict';
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const root = path.resolve(__dirname, '..');
const local = path.join(root, 'local');
fs.mkdirSync(local, {recursive:true});
const dest = fs.mkdtempSync(path.join(local,'Trial-'));
console.log(dest);
for (const item of ['Assets','Packages','ProjectSettings']) {
  fs.cpSync(path.join(root,'Unity',item),path.join(dest,item),{recursive:true});
}
fs.cpSync(path.join(root,'src','World'),path.join(dest,'Assets','World'),{recursive:true});
for (const file of require('./gameplay.cjs')) {
  fs.copyFileSync(path.join(root,file),path.join(dest,'Assets','World',path.basename(file)),fs.constants.COPYFILE_EXCL);
}
const editor = process.argv[2];
if (!editor) process.exit(0);
if (!path.isAbsolute(editor) || path.basename(editor)!=='Unity.exe') throw Error('Expected full Unity.exe path');
const log = path.join(dest,'build.log');
const child = cp.spawn(editor,['-batchmode','-quit','-projectPath',dest,'-buildTarget','Win64',
  '-executeMethod','TrialBuild.Windows','-logFile',log],{windowsHide:true,stdio:'ignore'});
const timer = setTimeout(()=>{
  console.error('Timed out, check Unity process before retrying',log);
  child.unref();
  process.exitCode=1;
},600000);
child.on('exit',code=>{
  clearTimeout(timer);
  const exe = path.join(dest,'Builds','StarGate.exe');
  if (code!==0 || !fs.existsSync(exe)) {
    console.error('Build failed',code,log);
    process.exitCode=1;
  } else console.log(exe);
});
