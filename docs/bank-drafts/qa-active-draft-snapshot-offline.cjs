#!/usr/bin/env node
// MathSuper: local-only historical draft snapshot screening; never connects to any service.
// Usage: node qa-active-draft-snapshot-offline.cjs /local/path/public.CurriculumDraftItems.ndjson
// Accepts a JSON array or NDJSON. Prints redacted metadata only; no import or publish capability.
"use strict";
const fs = require("node:fs");
function inspectDraftSnapshot(rows) {
  const activeStatuses=new Set(["Draft","NeedsChanges","PendingReview","Approved"]);
  const knownStatuses=new Set([...activeStatuses,"Published","Withdrawn"]);
  const expected=[{first:364,last:706,count:40},{first:713,last:994,count:40},{first:995,last:1848,count:40}];
  const counts={},issues=[],ids=new Set(),keys=new Set(),active=[];
  const isText=v=>typeof v==="string"&&v.trim().length>0;
  const parse=v=>typeof v==="string"?JSON.parse(v):v;
  for(const [i,row] of rows.entries()){
    if(!row||typeof row!=="object"||Array.isArray(row)){issues.push({row:i+1,code:"INVALID_ROW"});continue;}
    const id=row.Id, key=row.ContentKey, status=row.EditorialStatus;
    const issue=code=>issues.push({row:i+1,id:Number.isSafeInteger(id)?id:null,code});
    if(!Number.isSafeInteger(id)||id<=0)issue("INVALID_ID");else if(ids.has(id))issue("DUPLICATE_ID");else ids.add(id);
    if(!isText(key))issue("MISSING_KEY");else if(keys.has(key))issue("DUPLICATE_KEY");else keys.add(key);
    if(!knownStatuses.has(status)){issue("UNKNOWN_STATUS");continue;}
    counts[status]=(counts[status]||0)+1;
    if(!activeStatuses.has(status))continue;
    active.push(row);
    if(!Number.isSafeInteger(row.Revision)||row.Revision<0)issue("INVALID_REVISION");
    if(!isText(row.PrimarySkillKey))issue("MISSING_SKILL_KEY");
    if(!isText(row.QuestionTextAr)||!isText(row.QuestionTextEn))issue("MISSING_FLAT_BILINGUAL_QUESTION");
    if(!isText(row.DetailedSolutionAr)||!isText(row.DetailedSolutionEn))issue("MISSING_FLAT_BILINGUAL_SOLUTION");
    if(row.PublishedProblemId!=null||row.PublishedAtUtc!=null)issue("ACTIVE_ROW_HAS_PUBLICATION_LINK");
    if(row.SourceProblemId!=null&&(!Number.isSafeInteger(row.SourceProblemId)||row.SourceProblemId<=0||!isText(row.SourceFingerprint)))issue("INCOMPLETE_AMENDMENT_LINEAGE");
    try{const opts=parse(row.OptionsJson);if(!Array.isArray(opts)||opts.length!==4)issue("FLAT_OPTIONS_NOT_FOUR");}catch{issue("INVALID_OPTIONS_JSON");}
    try{const w=parse(row.WizardJson);const q=w?.Question??w?.question;const o=w?.Options??w?.options;if(!w||typeof w!=="object"||!q||!isText(q.Ar??q.ar)||!isText(q.En??q.en)||!Array.isArray(o)||o.length!==4)issue("MISSING_OR_INCOMPLETE_WIZARD");else if(o.filter(x=>(x?.IsCorrect??x?.isCorrect)===true).length!==1)issue("WIZARD_CORRECT_OPTION_NOT_UNIQUE");}catch{issue("INVALID_WIZARD_JSON");}
  }
  active.sort((a,b)=>a.Id-b.Id);
  const bounds=[];for(let i=0;i<active.length;i+=40){const p=active.slice(i,i+40);bounds.push({first:p[0].Id,last:p.at(-1).Id,count:p.length});}
  const boundsMatch=JSON.stringify(bounds)===JSON.stringify(expected);
  return {status:issues.length===0&&boundsMatch?"HISTORICAL_SHAPE_MATCH_IDENTITY_UNPROVEN":"HISTORICAL_SNAPSHOT_MISMATCH_OR_INCOMPLETE",inputRows:rows.length,activeRows:active.length,statusCounts:counts,bounds,boundsMatch,issues,identityVerified:false,recoveredConfirmed:0,approved:0,executionAllowed:false,productionReads:0,productionWrites:0,notes:["Count and bounds cannot establish identity or revision equivalence with the Dec 1 snapshot. Even a matching shape requires independent evidence.","No payload, account identifier, or review note is written by this tool."]};
}
if (require.main === module) {
  try {
    if(process.argv.length!==3) throw new Error("Supply one local snapshot file");
    const path=process.argv[2];
    if(!fs.statSync(path).isFile()) throw new Error("Regular local file required");
    const input=fs.readFileSync(path,"utf8").replace(/^\uFEFF/,"").trim();
    if(!input) throw new Error("Empty input");
    const rows=input.startsWith("[")?JSON.parse(input):input.split(/\r?\n/).filter(s=>s.trim()).map(s=>JSON.parse(s));
    if(!Array.isArray(rows))throw new Error("Expected row array");
    const report=inspectDraftSnapshot(rows);
    console.log(JSON.stringify(report,null,2));
    process.exitCode=report.boundsMatch&&report.issues.length===0?0:2;
  } catch { console.error("Local snapshot missing, unreadable or invalid. No content printed."); process.exitCode=2; }
}
module.exports={inspectDraftSnapshot};
