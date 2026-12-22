const fs=require('node:fs'),assert=require('node:assert/strict');
const lines=fs.readFileSync('docs/SG2.md','utf8').split(/\r?\n/);
const tables=lines.filter(s=>s.startsWith('|')&&!s.startsWith('|-')).map(s=>s.slice(1,-1).split('|'));
const groups=tables.filter(r=>r.length===4&&r[0]!=='方向');
const checks=new Map(tables.filter(r=>r.length===3&&r[0]!=='類別').map(([k,...v])=>[k,v]));
const stages=lines.filter(l=>/^\d+\. /.test(l)).map(l=>l.replace(/^\d+\. /,'').split('｜'));
assert.equal(stages.length,10);assert.equal(groups.length,10);
const names=new Set(),rows=[],id=i=>'SG2-'+String(i).padStart(5,'0');
for(const [area,type,subjects,parts] of groups){
  assert.equal(subjects.split(' ').length,10);assert.equal(parts.split(' ').length,10);assert(checks.has(type));
  for(const subject of subjects.split(' '))for(const part of parts.split(' ')){
    const name=subject+'／'+part;assert(!names.has(name));names.add(name);
    const first=rows.length-rows.length%100;
    stages.forEach(([step,test],i)=>{
      const number=rows.length+1;
      rows.push([id(number),first/100+1,area,type,subject,part,i+1,step,i?id(number-1):number>first+1?id(first+10):'',i===6||i===7?checks.get(type)[i-6]:test]);
    });
  }
}
assert.equal(rows.length,10000);assert.equal(names.size,1000);
const csv=[['編號','組別','方向','類別','主題','目標','步驟','工序','組內前置','驗收依據'],...rows].map(r=>r.map(x=>'"'+String(x).replaceAll('"','""')+'"').join(',')).join('\r\n');
fs.mkdirSync('../outputs',{recursive:true});
const file='../outputs/SG2-10000.csv';
const data='\uFEFF'+csv+'\r\n';
if(fs.existsSync(file))assert(fs.readFileSync(file,'utf8')===data,'Existing CSV differs. Preserve and review it first.');
else fs.writeFileSync(file,data,{flag:'wx'});
console.log(rows[0],rows.at(-1));
