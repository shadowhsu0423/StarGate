'use strict';
const fs=require('node:fs'), path=require('node:path'), cp=require('node:child_process');
const home=path.resolve(__dirname,'..','local','wave1');
const exe=path.join(process.env.LOCALAPPDATA,'agy','bin','agy.exe');
const env={...process.env};
for(const k of Object.keys(env)) if(/^(GOOGLE|GEMINI|VERTEX|AGY_|ANTIGRAVITY|CLOUDSDK|OPENAI|ANTHROPIC)/i.test(k)) delete env[k];
function read(){
  const s=JSON.parse(cp.execFileSync(exe,['usage','--json'],{encoding:'utf8',env,windowsHide:true,timeout:20000,stdio:['ignore','pipe','ignore']})).response;
  const rows=s.split(/\r?\n/).map(x=>x.split('\t')).filter(x=>x[0]==='Gemini Models');
  const q={at:Date.now()};
  for(const [name,label] of [['five','Five Hour'],['week','Weekly']]){
    const row=rows.find(r=>r[1]===label+' Limit Remaining');
    if(!row||!/^\d+%$/.test(row[2])||parseInt(row[2])>100)throw Error('Unknown usage');
    q[name]={remaining:parseInt(row[2]),reset:Date.parse(row[3])||null};
  }
  return q;
}
function update(){
  const q=read();
  const tmp=path.join(home,'quota-'+process.pid+'.tmp');
  fs.writeFileSync(tmp,JSON.stringify(q));
  fs.renameSync(tmp,path.join(home,'quota.json'));
  return q;
}
module.exports={read,update};
if(require.main===module) console.log(update());
