'use strict';
// Only approved, self-contained meshes. Ignore all other nodes and images.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const file = fs.readFileSync(process.argv[2]);
const spec={
 '--wisp':['pickup_marker','EchoWisp',252,.61,'bba0fe2f32ecbb34654a5707741486215f17d5868f56101fcb7296de7515f47f'],
 '--ore':['core_diamond','EchoOre',16,.28,'e57e5a0ef7663837d81bbb7cf0ac0908092f5f3a270ffb9aca434511a859e163'],
 '--teeth':['guard_teeth','EchoCrown',192,-.062,'e57e5a0ef7663837d81bbb7cf0ac0908092f5f3a270ffb9aca434511a859e163'],
 '--stand':['pedestal_pivot','EchoStand',364,0,'63853f842ed2fee277a3ba111a4fe3dcbfbf06c31ae25575748d4fc5ce3ee251'],
 '--plate':['plate_pivot','EchoSeal',456,.32,'78534cceea88329b9f9c84b2dbe9c776c09364b0341609bd00cc32d7c930b9f9'],
 '--shard':['treasure_pivot','EchoShard',136,.32,'63853f842ed2fee277a3ba111a4fe3dcbfbf06c31ae25575748d4fc5ce3ee251'],
 '--core':['core_weakpoint','EchoCore',208,1.02,'214118b487376508022f61faca566f018be5f2b0d9781e207a04ad1078a7e86e'],
 '--rings':['pulse_rings','EchoRings',128,.28,'e57e5a0ef7663837d81bbb7cf0ac0908092f5f3a270ffb9aca434511a859e163'],
 '--chips':['small_fragments','EchoChips',128,1.064,'bba0fe2f32ecbb34654a5707741486215f17d5868f56101fcb7296de7515f47f']
};
const [part,target,triangles,pivot,hash]=spec[process.argv[3]||'--shard'];
assert.equal(require('node:crypto').createHash('sha256').update(file).digest('hex'),hash);
const end = 20 + file.readUInt32LE(12);
const doc = JSON.parse(file.toString('utf8',20,end));
const vertices = [], indices = [], unique = new Map();
const palette = {
  niche_stone_dark:[.045,.061,.12,0, 1,1,1,1,.19,4,.6,0],
  niche_stone:[.14,.18,.30,0, 1,1,1,1,.32,3,.47,0],
  copper_ox:[.03,.52,.49,.55, 1,1,1,1,.64,3,.24,0],
  amber:[1,.165,.016,3, 1,1,1,1, .08,3,.13,2],
  bone:[.96,.60,.16,.28, 1,1,1,1, .73,6,.27,0],
  lava:[1,.44,.06,2.1, 1,1,1,1, .09,1,.21,2],
  copper:[.88,.38,.16,.42, 1,1,1,1, .82,4,.25,0],
  basalt:[.16,.2,.33,0, 1,1,1,1, .42,4,.31,0],
  plate_stone:[.055,.082,.18,0, 1,1,1,1, .17,4,.61,0],
  bronze_ox:[.10,.28,.24,0, 1,1,1,1, .75,6,.31,0],
  bronze_worn:[.92,.51,.13,.23, 1,1,1,1, .88,6,.25,0],
  iron_dark:[.04,.05,.09,0, 1,1,1,1, .68,4,.32,0],
  teal_seam:[.04,.78,.96,2, 1,1,1,1, .09,1,.12,2],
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
if(target==='EchoCore')palette.crystal=[1,.49,.05,2.6, 1,1,1,1, .16,4,.18,2];
const node=doc.nodes.find(n=>n.name===part);
// The original jewel was placed in a niche. Runtime drives its world position.
assert.deepEqual(node.translation,target==='EchoShard'?[0,1.12,0]:target==='EchoStand'?[0,.35,.28]:undefined);
assert(!node.rotation&&!node.matrix&&!node.scale);
for(const prim of doc.meshes[node.mesh].primitives){
  const pos=read(prim.attributes.POSITION,3), norm=read(prim.attributes.NORMAL,3);
  const material=palette[doc.materials[prim.material].name];
  for(const i of read(prim.indices,1)){
    const j=i*3;
    const row=[pos[j],pos[j+1]-pivot,-pos[j+2],norm[j],norm[j+1],-norm[j+2],...material];
    assert(row.every(Number.isFinite));
    const key=row.join(',');
    if(!unique.has(key)){unique.set(key,vertices.length/18);vertices.push(...row)}
    indices.push(unique.get(key));
  }
}
assert.equal(indices.length,triangles*3);
assert.equal(vertices.length,unique.size*18);
const data=Buffer.alloc(8+4*(vertices.length+indices.length));
data.writeUInt32LE(unique.size,0);
data.writeUInt32LE(indices.length,4);
vertices.forEach((v,i)=>data.writeFloatLE(v,8+4*i));
indices.forEach((v,i)=>data.writeUInt32LE(v,8+4*(vertices.length+i)));
const out=path.resolve(__dirname,'../Unity/Assets/Vault',target+'.bytes');
if(fs.existsSync(out)) assert(data.equals(fs.readFileSync(out)));
else fs.writeFileSync(out,data,{flag:'wx'});
console.log(node.name,unique.size,'vertices',indices.length/3,'triangles');
