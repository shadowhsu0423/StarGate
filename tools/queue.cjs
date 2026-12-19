'use strict';
// One bounded run. No automatic patch application, retries or paid fallbacks.
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const root = path.resolve(__dirname,'..');
const git = process.env.STUDIO_GIT || 'git';
const dir = path.join(root,'local','wave1');
const jobs = ['G017','G006','G007','G008','G009','G010','G011','G012','G013','G014','G015','G016'];
const gitRun = (...args)=>cp.execFileSync(git,args,{cwd:root,encoding:'utf8',windowsHide:true,timeout:30000}).trim();
const base = gitRun('rev-parse','HEAD');
const start = Date.now();
const {validate} = require('./dispatch.cjs');
const owners = new Set();
for (const id of jobs) {
  const t = require('../tasks/'+id+'.json');
  validate(t,id);
  if(t.provider!=='gemini') throw Error(id);
  for(const file of t.files){
    if(!file.startsWith('proposals/') || owners.has(file)) throw Error(file);
    owners.add(file);
  }
}
if(process.argv[2]!=='--send'){console.log(jobs.length,'validated tasks');process.exit(0);}
if(gitRun('status','--porcelain')) throw Error('DIRTY');
fs.mkdirSync(dir,{recursive:true});
const log=path.join(dir,'events.jsonl');
fs.writeFileSync(log,'',{flag:'wx'});
function record(id,state,extra={}){
  fs.appendFileSync(log,JSON.stringify({id,state,at:new Date().toISOString(),base,...extra})+'\n');
}
for(const id of jobs)record(id,'queued');
for(const id of jobs){
  if(Date.now()-start>3600000 || fs.existsSync(path.join(dir,'STOP'))){record(id,'paused');break;}
  const cwd=path.resolve(root,'..','Gemini-'+id);
  record(id,'starting');
  try {
    gitRun('worktree','add','-q','-b','ai/gemini/'+id,cwd,base);
    const r=cp.spawnSync(process.execPath,['tools/dispatch.cjs',id,'--send'],{cwd,windowsHide:true,timeout:270000,encoding:'utf8'});
    const files=fs.readdirSync(path.join(cwd,'local')).filter(f=>f.endsWith('.json'));
    const info=JSON.parse(fs.readFileSync(path.join(cwd,'local',files[0]),'utf8'));
    if(r.status!==0||info.status!=='review'||info.changed){record(id,'blocked',{error:info.error||'inspect'});break;}
    record(id,'review',{result:files[0].replace('.json','.txt')});
  }catch(e){record(id,'blocked',{error:e.code||'inspect'});break;}
}
record('wave1','stopped');
