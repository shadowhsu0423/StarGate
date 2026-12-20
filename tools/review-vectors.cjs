'use strict';
// Treat returned patches as plain text. No returned script is imported here.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
process.chdir(path.resolve(__dirname,'..'));
const log=fs.readFileSync('../Codex-C002/local/wave2/events.jsonl','utf8').trim().split('\n').map(s=>JSON.parse(s));
const jobs=new Map(log.map(e=>[e.id,e]));
fs.mkdirSync('local',{recursive:true});
const out=fs.mkdtempSync('local/vectors-');
const report=[];
for(const [id,e] of jobs){
 if(!/^G\d{3}$/.test(id)||id<'G081'||id>'G137'||e.state!=='review')continue;
 const row={id};report.push(row);
 try{
  const root='../Gemini-'+id+'/';
  const task=JSON.parse(fs.readFileSync(root+'tasks/'+id+'.json'));
  row.topic=task.title;
  assert.equal(task.id,id);
  assert.match(e.result,new RegExp('^'+id+'-[0-9]+\\.txt$'));
  const src=root+'local/'+e.result;
  const meta=JSON.parse(fs.readFileSync(src.replace(/txt$/,'json')));
  assert(meta.id===id&&!meta.changed&&meta.status==='review'&&meta.base===e.base);
  const parts=fs.readFileSync(src,'utf8').replaceAll('\r','').split(/^\+\+\+ /m).slice(1);
  if(id==='G103'&&parts.length===3&&parts[0].startsWith('b/proposals/G103/ClockStep.json\n@@ -0,0 +377,0 @@')&&!/^\+/m.test(parts[0])){
    parts.shift();row.discardedEmptyHeader=true;
  }
  assert.equal(parts.length,2);
  const names=new Set();
  const folder=out+'/'+id;
  fs.mkdirSync(folder);
  for(const part of parts){
   const lines=part.split('\n'),name=lines.shift().trim().replace(/^b\//,'');
   assert(task.files.includes(name)&&new RegExp('^proposals/'+id+'/\\w+\\.(json|cjs)$').test(name)&&!names.has(name));
   names.add(name);
   let body=lines.filter(x=>x.startsWith('+')).map(x=>x.slice(1)).join('\n')+'\n';
   if(name.endsWith('.json')){
    const data=JSON.parse(body);
    const cases=data.scenarios||data.cases||data.testVectors||data.vectors;
    assert(Array.isArray(cases)&&cases.length>=8);
    row.count=cases.length;
    row.keys=Object.keys(data).filter(k=>Array.isArray(data[k])&&data[k].length>=8).map(k=>k+'='+data[k].length);
    row.split=/assum|假設/i.test(body)&&/spec|requirement|confirmed|規格|需求/i.test(body);
   }else{
    if(id==='G085'){
     const original='-(exp.jumpTriggerCount * params.staminaCostPerJump)';
     assert.equal(body.split(original).length,2);
     body=body.replace(original,'exp.jumpTriggerCount === 0 ? 0 : '+original);
     row.signedZeroFix=true;
    }
    row.imports=[...body.matchAll(/require\s*\(\s*['"]([^'"]+)/g)].map(m=>m[1]);
    row.alerts=[...new Set(body.match(/\b(?:process|eval|Function|import|fetch|execSync|spawn|worker_threads|child_process|globalThis|constructor|writeFileSync|unlinkSync|openSync|rmSync|WebAssembly|prototype)\b/g)||[])];
   }
   fs.writeFileSync(folder+'/'+path.basename(name),body,{flag:'wx'});
  }
  assert(row.keys&&row.alerts);
 }catch(err){row.error=err.message.slice(0,100);}
}
fs.writeFileSync(out+'/report.json',JSON.stringify(report,null,2));
console.log(out,report.length);
for(const row of report)console.log(row.id,row.error||row.keys.join(','),row.split?'':'spec?',(row.alerts||[]).join(','), (row.imports||[]).filter(x=>! /^(node:)?(assert(\/strict)?|fs|path)$/.test(x)).join(','));
