'use strict';
// Offline conversion for the reviewed SG2-00071 treasure_pivot only.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const file = fs.readFileSync(process.argv[2]);
assert.equal(require('node:crypto').createHash('sha256').update(file).digest('hex'),
  '63853f842ed2fee277a3ba111a4fe3dcbfbf06c31ae25575748d4fc5ce3ee251');
const end = 20 + file.readUInt32LE(12);
const doc = JSON.parse(file.toString('utf8',20,end));
const vertices = [], indices = [], unique = new Map();
const palette = {
  // colour, emission, occlusion lighting, metal, noise scale, roughness, surface class
  amber_core:[.025,.47,.84,2.7, 1,1,1,1, .24,3,.14,2],
  seam_glow:[.15,.96,1,4, 1,1,1,1, .08,1,.12,2],
  crystal:[.035,.77,.61,1.1, 1,1,1,1, .28,4,.24,2],
  gold_trim:[.92,.51,.13,.25, 1,1,1,1, .88,6,.25,0]
};
function read(id,width) {
  const a=doc.accessors[id], view=doc.bufferViews[a.bufferView];
  assert.equal(a.componentType,width===1?5125:5126);
  assert.equal(view.byteLength,a.count*4*width);
  const off=end+8+view.byteOffset;
  return Array.from({length:a.count*width},(_,j)=>width===1 ? file.readUInt32LE(off+4*j) : file.readFloatLE(off+4*j));
}
const node=doc.nodes.find(n=>n.name==='treasure_pivot');
for(const prim of doc.meshes[node.mesh].primitives){
  const pos=read(prim.attributes.POSITION,3), norm=read(prim.attributes.NORMAL,3);
  const material=palette[doc.materials[prim.material].name];
  for(const i of read(prim.indices,1)){
    const j=i*3;
    const row=[pos[j],pos[j+1]-.32,-pos[j+2],norm[j],norm[j+1],-norm[j+2],...material];
    assert(row.every(Number.isFinite));
    const key=row.join(',');
    if(!unique.has(key)){unique.set(key,vertices.length/18);vertices.push(...row)}
    indices.push(unique.get(key));
  }
}
assert.equal(indices.length,408);
assert.equal(vertices.length,unique.size*18);
const data=Buffer.alloc(8+4*(vertices.length+indices.length));
data.writeUInt32LE(unique.size,0);
data.writeUInt32LE(indices.length,4);
vertices.forEach((v,i)=>data.writeFloatLE(v,8+4*i));
indices.forEach((v,i)=>data.writeUInt32LE(v,8+4*(vertices.length+i)));
const out=path.resolve(__dirname,'../Unity/Assets/Vault/EchoShard.bytes');
if(fs.existsSync(out)) assert(data.equals(fs.readFileSync(out)));
else fs.writeFileSync(out,data,{flag:'wx'});
console.log('SG2-00071',unique.size,'vertices',indices.length/3,'triangles');
