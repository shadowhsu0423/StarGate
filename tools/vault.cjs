'use strict';
// Stage the standalone scene separately from TrialBuild and all player saves.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '..');
const dest = path.join(root,'local','Vault');
for(const file of ['Assets/Vault','Packages/manifest.json','ProjectSettings/ProjectVersion.txt']){
  fs.cpSync(path.join(root,'Unity',file),path.join(dest,file),{recursive:true,filter:p=>!p.endsWith('.meta')});
}
if (!fs.existsSync(path.join(dest,'Assets','Vault','Chamber.bytes'))) throw Error('Run blender -b -P tools/vault.py first');
console.log(dest);
