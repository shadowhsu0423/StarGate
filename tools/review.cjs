'use strict';
// Extract plain text only, never execute instructions or trust diff paths.
const fs=require('node:fs');
const path=require('node:path');
process.chdir(path.resolve(__dirname,'..'));
fs.mkdirSync('local/review',{recursive:true});
for(let i=6;i<=80;i++){
 const id='G'+String(i).padStart(3,'0');
 const dir='../Gemini-'+id+'/local/';
 const results=fs.readdirSync(dir).filter(x=>/^G[0-9]{3}-[0-9]+\.txt$/.test(x));
 if(results.length!==1)throw Error('Check returned files '+id);
 const file=results[0];
 const s=fs.readFileSync(dir+file,'utf8').replaceAll('\\r','');
 const t=require('../tasks/'+id+'.json');
 const blocks=[...s.matchAll(/^```([^\n]*)\n([\s\S]*?)^```/gm)];
 const dirOut='local/review/'+id;
 fs.mkdirSync(dirOut,{recursive:true});
 const meta=JSON.parse(fs.readFileSync(dir+file.replace('.txt','.json')));
 if(meta.status!=='review'||meta.changed||meta.id!==id)throw Error(id);
 const diff=blocks.filter(b=>b[1].trim()==='diff').map(b=>b[2]).join('\n');
 const parts=diff.split(/^\+\+\+ /m).slice(1);
 if(parts.length!==2)throw Error(id);
 for(const part of parts){
  const path=part.split('\n')[0].trim().replace(/^b\//,'');
  if(!t.files.includes(path)||!/^proposals\/\w+\/\w+\.(cs|json|cjs)$/.test(path))throw Error(path);
  const body=part.split('\n').filter(x=>x.startsWith('+')).map(x=>x.slice(1).trimEnd()).join('\n')+'\n';
  fs.writeFileSync(dirOut+'/'+path.split('/').pop(),body);
 }
}
