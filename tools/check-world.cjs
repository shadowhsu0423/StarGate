'use strict';
const path = require('node:path');
const fs = require('node:fs');
const {execFileSync} = require('node:child_process');
const root = path.resolve(__dirname, '..');
process.chdir(root);
const compiler = path.join(process.env.WINDIR, 'Microsoft.NET','Framework64','v4.0.30319','csc.exe');
const options = {stdio:'inherit',windowsHide:true,timeout:60000};
fs.mkdirSync('local',{recursive:true});
const bin = fs.mkdtempSync(path.resolve('local','suite-'));
const sources = fs.readdirSync('src/World').filter(x => x.endsWith('.cs')).map(x=> path.join('src','World',x));
sources.push(...require('./gameplay.cjs').map(f=>path.normalize(f)));
for (const test of fs.readdirSync('tests/World').filter(x=>x.endsWith('Tests.cs'))) {
  const exe = path.join(bin,test+'.exe');
  execFileSync(compiler,['/nologo','/out:'+exe,...sources,path.join('tests','World',test)],options);
  execFileSync(exe,[],options);
  console.log('PASS',test);
}
for (const test of ['tests/ui/gather.cjs','tests/check.cjs']) execFileSync(process.execPath,[test],options);
execFileSync(process.execPath,['tools/check-modules.cjs'],options);
