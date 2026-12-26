'use strict';
// Untrusted diffs are never applied or run. Only feed expected pure C# text to the local compiler.
const fs=require('node:fs'), path=require('node:path'), cp=require('node:child_process');
const here=path.resolve(__dirname,'..'), parent=path.dirname(here);
const {status}=require(path.join(parent,'Codex-C021/tools/vault-board.cjs'));
const out=path.join(here,'local','screen');
fs.mkdirSync(out,{recursive:true});
const csc=path.join(process.env.SystemRoot,'Microsoft.NET/Framework64/v4.0.30319/csc.exe');
function review(card) {
  const {id,title,files,result}=card;
  const row={id,title,flags:[],compile:'n/a'};
  if(!/^G\d{3}$/.test(id)||!new RegExp('^'+id+'-[0-9]+[.]txt$').test(result)) throw Error('ledger');
  const dir=id<='G280'?path.join(parent,'Gemini-'+id,'local'):path.join(parent,'Codex-C021/local/relay/results');
  const lines=fs.readFileSync(path.join(dir,result),'utf8').split(/\r?\n/);
  const data=new Map();
  let active=null,declared=0;
  function finish(){
    if(active && data.get(active).length!==declared) row.flags.push('hunk-size');
    active=null;
  }
  for(const l of lines){
    if(l.startsWith('+++ ')){
      finish();
      const key=l.slice(4).trim().replace(/^b\//,'');
      if(!files.includes(key)||data.has(key)){ row.flags.push('path');continue; }
      active=key;
      declared=0;
      data.set(key,[]);
    } else if(active && l.startsWith('@@')){
      declared=Number(l.match(/\+1,(\d+)/)?.[1]||0);
    } else if(active && l.startsWith('+')) data.get(active).push(l.slice(1));
    else if(active) finish();
  }
  finish();
  if(files.some(f=>!data.get(f)?.length))row.flags.push('missing');
  const cs=[];
  for(const [k,v] of data){
    const source=v.join('\n');
    if(k.endsWith('.json'))try{JSON.parse(source)}catch{row.flags.push('json')}
    if(k.endsWith('.cs')){
      if(/System\s*\.\s*(IO|Net|Reflection|Diagnostics|Runtime\.InteropServices)|DllImport|\b(unsafe|Process|File|Directory|WebClient|Assembly|AppDomain|Environment|UnityWebRequest)\b|^\s*#(r|load)\b/m.test(source))row.flags.push('api-review');
      cs.push(source);
    }
  }
  row.flags=[...new Set(row.flags)];
  if(cs.length===2 && !row.flags.some(x=>x!=='hunk-size') && cs.every(x=>!x.includes('UnityEngine'))){
    const input=cs.map((s,i)=>{
      const filename=id+'-'+i+'.cs';
      fs.writeFileSync(path.join(out,filename),'\ufeff'+s);
      return filename;
    });
    const p=cp.spawnSync(csc,['/nologo','/target:library','/langversion:5','/out:'+id+'.dll',...input],
      {cwd:out,encoding:'utf8',windowsHide:true,timeout:12000});
    row.compile=p.status===0?'pass':'check';
    if(p.status!==0)row.errors=[...new Set((p.stdout||'').match(/CS\d+/g)||[p.error?.code||'compiler'])];
  }
  return row;
}
const lower=process.argv[2]||'G277',upper=process.argv[3]||'G999';
if(!/^G\d{3}$/.test(lower)||!/^G\d{3}$/.test(upper)||lower>upper)throw Error('Range');
const list=status().filter(t=>t.state==='review' && t.id>=lower && t.id<=upper).map(review);
fs.writeFileSync(path.join(out,'review.json'),JSON.stringify(list,null,2));
const count=key=>list.filter(r=>r.flags.includes(key)).length;
console.log({total:list.length,flagged:list.filter(r=>r.flags.length).length,
  flags:Object.fromEntries([...new Set(list.flatMap(r=>r.flags))].map(k=>[k,count(k)])),
  compiled:list.filter(r=>r.compile==='pass').length,failed:list.filter(r=>r.compile==='check').length});
