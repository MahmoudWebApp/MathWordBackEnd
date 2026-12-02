/* Build isolated, source-pinned existing-bank scene fixtures. No APIs, DB or application startup. */
"use strict";
const fs=require("node:fs");
const path=require("node:path");
const crypto=require("node:crypto");
const assert=require("node:assert/strict");
assert.equal(process.argv.length,4,"audit checkout and new local JSON output required");
const root=fs.realpathSync(process.argv[2]), out=path.resolve(process.argv[3]);
assert(!fs.existsSync(out),"no overwrite");
const cache=new Map();
function load(rel,sha){
  assert(/^docs\/bank-drafts\/[A-Za-z0-9_]+\.json$/.test(rel),"invalid path");
  if(cache.has(rel)){const c=cache.get(rel);assert.equal(c.sha,sha);return c.value;}
  const file=fs.realpathSync(path.join(root,rel));
  assert(file.startsWith(root+path.sep),"outside audit checkout");
  const b=fs.readFileSync(file);
  const blob=crypto.createHash("sha1").update("blob "+b.length+"\0").update(b).digest("hex");
  assert.equal(blob,sha,"source drift "+rel);
  const value=JSON.parse(b);cache.set(rel,{sha,value});return value;
}
const index=load("docs/bank-drafts/BANK_GOAL1_VISUAL_LOCALIZATION_DEPENDENCY_DELTA_20261201.json","c6422fb161f57f8f364860a2bd3e484ef3a1f74e");
assert.equal(index.visuals.length,142);
assert.equal(new Set(index.visuals.map(r=>r.problemId)).size,142);
const fixtures=[],solutionHolds=[],designHolds=[];
for(const row of index.visuals){
  assert.equal(row.executionAllowed,false);
  assert.equal(row.attachBeforeAnswer,false);
  const draftKey="existing-"+row.problemId;
  if(row.classification==="DETACH_SOLUTION_ONLY"){
    assert(!row.scene);solutionHolds.push({draftKey});continue;
  }
  if(row.classification==="QUESTION_SPEC_NOT_IMPORTABLE"){
    assert(!row.scene);designHolds.push({draftKey});continue;
  }
  assert.equal(row.classification,"STORED_SCENE_PENDING_RUNTIME_ACCEPTANCE");
  assert(["STATIC_PASS","STATIC_PASS_VIEWPORT_REVIEW"].includes(row.scene.status));
  const src=load(row.scene.path,row.scene.blob);
  const hits=src.rows.filter(x=>x.problemId===row.problemId);
  assert.equal(hits.length,1,draftKey);
  assert.equal(hits[0].sourceGuard,row.sourceGuard,draftKey);
  const scene=hits[0].request.scene;
  assert.deepEqual(Object.keys(scene).sort(),["altTextAr","altTextEn","objects","schemaVersion","viewport"]);
  fixtures.push({draftKey,sourceScene:{path:row.scene.path,blob:row.scene.blob},visibility:"QUESTION_GIVENS_CANDIDATE",fixtureOnly:true,executionAllowed:false,scene});
}
assert.equal(fixtures.length,132);
assert.equal(solutionHolds.length,1);
assert.equal(solutionHolds[0].draftKey,"existing-3055");
assert.equal(designHolds.length,9);
assert.equal(cache.size,28);
fs.writeFileSync(out,JSON.stringify({status:"OFFLINE_EXISTING_132_SCENES_NOT_RELEASE_AUTHORIZED",questionFixtures:fixtures,solutionHolds,designHolds,approved:[]},null,2)+"\n",{flag:"wx"});
console.log(JSON.stringify({sourceFiles:27,fixtures:132,solutionHolds:1,designHolds:9,approved:0,productionReads:0,productionWrites:0}));
