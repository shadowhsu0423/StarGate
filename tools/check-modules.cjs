'use strict';
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
process.chdir(path.join(__dirname,'..'));
const opts={timeout:60000,stdio:'inherit',windowsHide:true};
fs.mkdirSync('local',{recursive:true});
const stage=fs.mkdtempSync('local/modules-');
const input=['tests/ModuleSuite.cs'];
const js=[];
for(const folder of fs.readdirSync('modules').sort()){
 if(!/^G\d{3}$/.test(folder))throw Error(folder);
 const dir='modules/'+folder;
 for(const name of fs.readdirSync(dir)){
  if(!/^\w+\.(cs|json|cjs)$/.test(name))throw Error(name);
  if(name.endsWith('.cs'))input.push(dir+'/'+name);
  if(name.endsWith('.cjs'))js.push(dir+'/'+name);
 }
}
if(js.length!==3||input.length!==133)throw Error('Incomplete suite');
for(const file of fs.readdirSync('src/World').filter(f=>f.endsWith('.cs')))input.push('src/World/'+file);
const csc=path.join(process.env.WINDIR,'Microsoft.NET','Framework64','v4.0.30319','csc.exe');
const rsp=stage+'/suite.rsp';
fs.writeFileSync(rsp,input.map(f=>path.normalize(f)).join('\n'));
cp.execFileSync(csc,['/nologo','/codepage:65001','/main:ModuleSuite','/out:'+path.join(stage,'suite.exe'),'@'+rsp],opts);
cp.execFileSync(path.resolve(stage,'suite.exe'),[],opts);
for(const test of js)cp.execFileSync(process.execPath,['--permission','--allow-fs-read='+path.dirname(path.resolve(test)),test],opts);
console.log('3 data consistency checks passed');
