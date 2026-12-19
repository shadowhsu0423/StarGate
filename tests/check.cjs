'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const {validate, quota} = require('../tools/dispatch.cjs');
process.chdir(path.resolve(__dirname, '..'));
const tasks = new Map();
for (const name of fs.readdirSync('tasks').filter(x => x.endsWith('.json'))) {
  const t = JSON.parse(fs.readFileSync('tasks/' + name, 'utf8'));
  assert.equal(name, t.id + '.json');
  assert.ok(validate(t, t.id).includes(t.goal));
  assert.ok(['codex','gemini'].includes(t.provider));
  tasks.set(t.id, t);
}
function visit(id, stack = []) {
  assert.ok(tasks.has(id) && !stack.includes(id), id);
  for (const dep of tasks.get(id).depends) visit(dep, [...stack, id]);
}
for (const id of tasks.keys()) visit(id);
const task = tasks.get('G001');
for (const patch of [{files:['../x']}, {files:['/secret']}, {acceptance:[]},
  {context:'x'.repeat(5600)}, {depends:['G001']}, {goal:'api_key=forbidden'}]) {
  assert.throws(() => validate({...task,...patch}, task.id));
}
assert.deepEqual(require('../tools/no-credit.json'), {useG1Credits:false});
const rows = require('../reviews/R001.json').quota.map(row => row.join('\t')).join('\n');
assert.equal(quota(rows.replaceAll('100%', '15%')).length, 2);
for (const invalid of ['', rows.split('\n')[0], rows + '\n' + rows,
  rows.replace('100%', '14%'), rows.replace('100%', '101%')]) {
  assert.throws(() => quota(invalid), /NO_VERIFIED_QUOTA/);
}
const preview = cp.execFileSync(process.execPath, ['tools/dispatch.cjs','G001','--preview'], {encoding:'utf8'});
assert.ok(preview.includes(task.goal));
for (const name of ['README.md','docs/GDD.md','docs/PLAN.md','accepted/R001.md','docs/STATUS.md']) {
  for (const [,link] of fs.readFileSync(name,'utf8').matchAll(/\]\(([^)]+)\)/g)) {
    if (!link.startsWith('https://')) assert.ok(fs.existsSync(path.resolve(path.dirname(name),link)), link);
  }
}
console.log('PASS: ' + tasks.size + ' tasks, dependencies, input guards, credits, quota, preview, links');
