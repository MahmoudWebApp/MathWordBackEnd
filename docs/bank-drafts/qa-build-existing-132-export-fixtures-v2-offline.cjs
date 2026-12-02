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
const fixtures=[],solutionHolds=[],designHolds=[],missingContent=[];
const savedOrderOnly=new Set([477,1603,1604,1734,1900,2140,2176,2236,2264,2267,2373,2944,2966,3014,3128,3129,3139,3140,3155,3156]);
const orderEvidence=[],proposedStems=[],crossSourceStems=[],notationCandidates=[];
const canonical=load("docs/bank-drafts/BANK_GOAL1_CANONICAL_EDITORIAL_NOTATION_OVERLAY_20261201.json","4cf58dd1c58a0ed0558ae0f35167a30b19936ddd");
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
  const scene=structuredClone(hits[0].request.scene);
  if(row.problemId===3065){
    assert.equal(row.sourceGuard,"a1aba913f63736a5cb1c67e61e31b86b");
    assert.equal(row.scene.blob,"c10d70c6b49147cc90a879c6888d888be947e7bf");
    assert.equal(scene.viewport.width,540);
    const shifts=[["A-unit",488,73],["B-unit",180,138],["C-unit",488,203],["D-unit",208,268]];
    for(const [id,x,y] of shifts){
      const matches=scene.objects.filter(o=>o.id===id);
      assert.equal(matches.length,1);
      const o=matches[0];
      assert.deepEqual(o,{id,type:"segment",x1:x,y1:y,x2:x+0.25,y2:y,label:"cm"});
      o.x1+=24;o.x2+=24;
    }
    // Preserve every actual ruler, tick, numerical label and accessible text.
  }
  assert.deepEqual(Object.keys(scene).sort(),["altTextAr","altTextEn","objects","schemaVersion","viewport"]);
  const source=hits[0];
  let stems=source.originalStems, options=source.sourceOptions;
  let stemEvidence="ORIGINAL_SAVED", optionOrderEvidence="EXPLICIT_SAVED_ORDER";
  if(savedOrderOnly.has(row.problemId)){
    assert(Array.isArray(options)&&options.length===4&&options.every(o=>!Object.hasOwn(o,"order")));
    // Array order is enough to exercise rendering, never proof of live option order.
    options=options.map((o,i)=>({...o,order:i+1}));optionOrderEvidence="QA_ARRAY_ORDER_ONLY";orderEvidence.push(draftKey);
  }
  if([1603,1604].includes(row.problemId)){
    assert(!stems&&source.originalStemPreserved===false);
    assert.deepEqual(source.proposedQuestion,{Ar:"ما المتباينة التي يمثلها خط الأعداد الآتي؟",En:"Which inequality is represented by the following number line?"});
    stems=source.proposedQuestion;stemEvidence="PROPOSED_QUESTION_ONLY";proposedStems.push(draftKey);
  }
  if(row.problemId===2236){
    const matches=canonical.rows.filter(r=>r.problemId===2236);assert.equal(matches.length,1);
    const c=matches[0];assert.equal(c.correctOptionId,source.correctOptionId);
    assert.deepEqual(c.originalOptions,options);
    stems=c.before.originalStems;stemEvidence="CROSS_SOURCE_ORIGINAL_OPTIONS_MATCH";crossSourceStems.push(draftKey);
  }
  if(row.problemId===823){
    assert.equal(row.scene.blob,"e39fbd85ec70706a59fe5746c75bed1cba6f6b6a");
    assert.equal(source.correctOptionId,3283);
    assert.equal(stems.Ar.split("كل رمز ★").length,2);
    // Same mathematical given; candidate removes suspected unsupported glyph, not proven root cause.
    stems={...stems,Ar:stems.Ar.replace("كل رمز ★","كل رمز نجمة")};
    stemEvidence="AR_STAR_GLYPH_EQUIVALENT_TEST_CANDIDATE";notationCandidates.push(draftKey);
  }
  const complete=typeof stems?.Ar==="string"&&stems.Ar.trim()&&typeof stems?.En==="string"&&stems.En.trim()&&
    Array.isArray(options)&&options.length===4&&options.every((o,i)=>o.order===i+1&&Number.isInteger(o.id)&&typeof o.value==="string"&&o.value.trim()&&typeof o.correct==="boolean")&&
    new Set(options.map(o=>o.id)).size===4&&options.filter(o=>o.correct).length===1&&options.find(o=>o.correct).id===source.correctOptionId;
  if(!complete)missingContent.push(draftKey);
  fixtures.push({draftKey,sourceScene:{path:row.scene.path,blob:row.scene.blob},visibility:"QUESTION_GIVENS_CANDIDATE",fixtureOnly:true,executionAllowed:false,scene,contentAvailable:!!complete,stemEvidence,optionOrderEvidence,stems:complete?stems:null,options:complete?options:null});
}
assert.equal(fixtures.length,132);
assert.equal(solutionHolds.length,1);
assert.equal(solutionHolds[0].draftKey,"existing-3055");
assert.equal(designHolds.length,9);
assert.equal(cache.size,29);
assert.deepEqual(missingContent.sort(),["existing-2176","existing-2267","existing-3128","existing-3129","existing-477"].sort());
assert.equal(orderEvidence.length,20);assert.equal(proposedStems.length,2);assert.equal(crossSourceStems.length,1);assert.equal(notationCandidates.length,1);
fs.writeFileSync(out,JSON.stringify({status:"OFFLINE_EXISTING_132_EXPORT_FIXTURES_NOT_RELEASE_AUTHORIZED",questionFixtures:fixtures,solutionHolds,designHolds,missingContent,orderEvidence,proposedStems,crossSourceStems,notationCandidates,approved:[]},null,2)+"\n",{flag:"wx"});
console.log(JSON.stringify({sourceFiles:27,fixtures:132,missingContent,solutionHolds:1,designHolds:9,approved:0,productionReads:0,productionWrites:0}));
