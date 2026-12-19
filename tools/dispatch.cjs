'use strict';
const fs=require('node:fs'), path=require('node:path'), cp=require('node:child_process');
const root=path.resolve(__dirname,'..'), local=path.join(root,'local'), model='gemini-4-neon-medium';
function check(v,e){if(!v)throw Error(e)}
function validate(t,id){
 check(/^[A-Z]\d{3}$/.test(id)&&t.id===id,'TASK_ID');
 for(const k of ['goal','context','expected','constraints','provider'])check(typeof t[k]==='string'&&t[k].trim(),'MISSING_'+k);
 for(const k of ['files','acceptance','depends'])check(Array.isArray(t[k])&&t[k].every(x=>typeof x==='string'&&x.trim())&&(k==='depends'||t[k].length),'MISSING_'+k);
 check(t.depends.every(x=>/^[A-Z]\d{3}$/.test(x)&&x!==id),'DEPENDENCY');
 check(t.files.every(x=>!x.includes('..')&&/^[\w/-][\w./-]*$/.test(x)&&!x.startsWith('/')),'PATH');
 const prompt='只輸出文字審查或待審補丁，不執行工具、不讀寫磁碟。報告修改內容、測試結果、已知問題、未完成項。任務如下：\n'+JSON.stringify(t);
 check(prompt.length<5600&&!/(?:AIza[\w-]{30}|Bearer\s+\S+|PRIVATE KEY|api[_-]?key\s*[:=])/i.test(prompt),'CONTEXT_REJECTED');return prompt
}
function quota(s,wave=false){
 let rows=s.split(/\r?\n/).map(x=>x.split('\t')).filter(x=>x[0]==='Gemini Models');
 for(const key of ['Weekly','Five Hour']){
  const match=rows.filter(x=>x[1]===key+' Limit Remaining');
  const floor=wave && key==='Five Hour' ? 1 : 15;
  check(match.length===1&&/^\d+%$/.test(match[0][2])&&parseInt(match[0][2])>=floor&&parseInt(match[0][2])<=100,'NO_VERIFIED_QUOTA');
  if(wave && key==='Five Hour'){
    const limit=Number(process.env.STUDIO_DEADLINE);
    const reset=Date.parse(match[0][3]);
    check(Number.isFinite(limit)&&Date.now()+240000<limit&&limit<=Date.now()+18000000,'WINDOW_CHANGED');
    if(Number.isFinite(reset))check(reset>Date.now()+240000,'RESET_PENDING');
  }
 }
 return rows
}
function run(bin,args,env,timeout=20000){
 const r=cp.spawnSync(bin,args,{env,cwd:root,windowsHide:true,encoding:'utf8',timeout,maxBuffer:1500000,stdio:['ignore','pipe','pipe']});
 if(r.error)throw Error(r.error.code||'EXEC_FAILED');
 if(r.status!==0 && args[0]==='--no-server'){
  let reason=r.stderr;
  try{const res=JSON.parse(r.stdout); reason+=' '+res.status+' '+res.error}catch{}
  if(/quota|exhausted|rate.limit|429/i.test(reason))throw Error('MODEL_QUOTA');
  if(/unauthorized|permission|authenticat/i.test(reason))throw Error('MODEL_AUTH');
  if(/timed?.?out|deadline exceeded/i.test(reason))throw Error('MODEL_TIMEOUT');
  if(/unavailable|overloaded|503/i.test(reason))throw Error('MODEL_UNAVAILABLE');
 }
 check(r.status===0,'CLI_'+args[0]+'_EXIT_'+r.status);return r.stdout
}
function gemini(prompt,log){
 const env={...process.env};
 for(const k of Object.keys(env))if(/^(GEMINI|GOOGLE|VERTEX|AGY_|ANTIGRAVITY|CLOUDSDK|OPENAI|ANTHROPIC)/i.test(k))delete env[k];
 const exe=path.join(env.LOCALAPPDATA,'agy','bin','agy.exe');
 check(fs.existsSync(exe),'MISSING_AGY');
 check(run(exe,['login','--status'],env).includes('Google OAuth'),'OAUTH_REQUIRED');
 const cfg=path.join(root,'tools','no-credit.json');
 check(JSON.stringify(JSON.parse(fs.readFileSync(cfg,'utf8')))==='{"useG1Credits":false}','CREDIT_GUARD');
 const wave=Number(log.id.slice(1))>=18 && Number(log.id.slice(1))<=197 && log.id[0]==='G';
 log.quota=quota(JSON.parse(run(exe,['usage','--json'],env)).response,wave);
 log.modelRequested=model;
 const raw=run(exe,['--no-server','--settings',cfg,'--mode','plan','--sandbox','--disable-slash-commands','--model',model,'--print-timeout','300s','--output-format','json','-p',prompt],env,325000);
 const res=JSON.parse(raw);
 check(res.status==='SUCCESS'&&typeof res.response==='string'&&res.response.trim(),'EMPTY_OR_BLOCKED');
 log.usage=res.usage||null;log.turns=res.num_turns;log.modelReported=res.model||null;
 return res.response
}
const providers=new Map([['gemini',gemini]]);
function main(){
 const [id,mode]=process.argv.slice(2);check(/^[A-Z]\d{3}$/.test(id),'TASK_ID');
 const t=JSON.parse(fs.readFileSync(path.join(root,'tasks',id+'.json'),'utf8')),prompt=validate(t,id);
 if(mode==='--preview'){console.log(prompt);return}
 check(mode==='--send'&&providers.has(t.provider),'PROVIDER_DISABLED_OR_PREVIEW_ONLY');
 const git=process.env.STUDIO_GIT||'git',g=(...args)=>run(git,args,process.env).trim();
 check(g('branch','--show-current')==='ai/'+t.provider+'/'+id,'WRONG_BRANCH');
 check(!g('status','--porcelain'),'DIRTY_WORKTREE');
 for(const dep of t.depends)check(fs.existsSync(path.join(root,'accepted',dep+'.md')),'WAIT_DEPENDENCY');
 fs.mkdirSync(local,{recursive:true});
 const lock=path.resolve(root,g('rev-parse','--git-common-dir'),'studio-'+t.provider+'.lock');
 const log={id,base:g('rev-parse','HEAD'),start:new Date().toISOString(),status:'blocked'};
 const handle=fs.openSync(lock,'wx');
 const prefix=path.join(local,id+'-'+Date.now());
 try{
  const answer=providers.get(t.provider)(prompt,log);
  fs.writeFileSync(prefix+'.txt',answer,{flag:'wx'});log.changed=g('status','--porcelain');
  check(!log.changed&&log.base===g('rev-parse','HEAD'),'UNEXPECTED_CHANGE');log.status='review';
 }catch(e){log.error=/^[\w.-]+$/.test(e.message)?e.message:'INVALID_RESULT';process.exitCode=1}
 finally{log.end=new Date().toISOString();fs.closeSync(handle);fs.unlinkSync(lock);fs.writeFileSync(prefix+'.json',JSON.stringify(log,null,2));console.log(log)}
}
module.exports={validate,quota};
if(require.main===module)main()

