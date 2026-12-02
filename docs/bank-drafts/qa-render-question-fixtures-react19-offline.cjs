/* Offline-only MathSuper actual React component SSR harness.
 * Usage: node this-file.cjs /path/to/MathWorldFrontend /path/to/consolidated-fixtures.json /path/to/new-output-directory
 * Requires the frontend's already-installed React 19, react-dom 19 and TypeScript.
 * Never starts Next.js, calls APIs, installs packages, or reads application env/config.
 * HTML artifacts are local QA only; not release approval or full app pixel tests.
 */
"use strict";
const fs = require("node:fs");
const path = require("node:path");
const crypto = require("node:crypto");
const {createRequire} = require("node:module");
const vm = require("node:vm");
const assert = require("node:assert/strict");
const [webArg, fixtureArg, outputArg] = process.argv.slice(2);
assert(webArg && fixtureArg && outputArg, "Three required paths: web repo, fixture JSON, new output directory");
const web = fs.realpathSync(webArg);
const fixturePath = fs.realpathSync(fixtureArg);
const out = path.resolve(outputArg);
assert(!fs.existsSync(out), "Use a new empty output directory (no overwrites)");
function blob(bytes) {
  return crypto.createHash("sha1").update("blob "+bytes.length+"\0").update(bytes).digest("hex");
}
const input = fs.readFileSync(fixturePath);
assert.equal(blob(input), "050c6714e4cf54824f2f288a24aa9e5146539930", "fixture blob drift");
const data = JSON.parse(input);
assert.equal(data.status,"OFFLINE_CONSOLIDATED_QUESTION_FIXTURES_V2_NOT_RELEASE_AUTHORIZED");
assert.equal(data.questionFixtures.length,60);
assert.equal(data.solutionHolds.length,38);
assert.equal(data.approved.length,0);
const held = new Set(data.solutionHolds.map(x=>x.draftKey));
const seen = new Set();
const raw = fs.readFileSync(path.join(web,"src/components/math/GeometryDiagram.tsx"));
assert.equal(blob(raw),"73a576ceea8343436a178260e0395ca387287111","renderer blob drift");
const fromWeb = createRequire(path.join(web,"package.json"));
const React = fromWeb("react");
const ReactDOMServer = fromWeb("react-dom/server");
const reactVersion = React.version;
const domVersion = fromWeb("react-dom/package.json").version;
assert.equal(reactVersion,"19.0.0","use project's locked React, no shim");
assert.equal(domVersion,"19.0.0","use project's locked ReactDOM");
assert.equal(typeof React.useId,"function");
const ts = fromWeb("typescript");
const transpiled = ts.transpileModule(raw.toString("utf8"),{
  fileName:"GeometryDiagram.tsx",
  compilerOptions:{module:ts.ModuleKind.CommonJS,jsx:ts.JsxEmit.ReactJSX,target:ts.ScriptTarget.ES2022,strict:true},
  reportDiagnostics:true
});
assert(!transpiled.diagnostics?.some(d=>d.category===ts.DiagnosticCategory.Error),"transpilation error");
const sandboxModule = {exports:{}};
const allowed = new Set(["react","react/jsx-runtime"]);
const requireRenderer = name=>{assert(allowed.has(name),"Unexpected renderer dependency: "+name);return fromWeb(name);};
vm.runInNewContext(transpiled.outputText,{module:sandboxModule,exports:sandboxModule.exports,require:requireRenderer},{timeout:2000,filename:"pinned-GeometryDiagram.cjs"});
const {GeometryDiagram,isGeometryScene} = sandboxModule.exports;
assert.equal(typeof GeometryDiagram,"function");
assert.equal(typeof isGeometryScene,"function");
const cases = {ar:[],en:[]};
const esc = s => String(s).replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#x27;"}[c]));
for(const row of data.questionFixtures){
  assert(row.fixtureOnly===true && row.executionAllowed===false && row.visibility==="QUESTION_GIVENS_CANDIDATE");
  assert(!held.has(row.draftKey)&&!seen.has(row.draftKey)); seen.add(row.draftKey);
  const scene=row.scene;
  assert.deepEqual(Object.keys(scene).sort(),["altTextAr","altTextEn","objects","schemaVersion","viewport"]);
  assert(isGeometryScene(scene),row.draftKey+": actual component validation rejected");
  for(const locale of ["ar","en"]){
    const markup=ReactDOMServer.renderToStaticMarkup(React.createElement(GeometryDiagram,{scene,locale}),{identifierPrefix:locale+'-'+seen.size+'-'});
    assert(markup.includes('role="img"'),row.draftKey+": missing SVG role");
    assert(markup.includes('aria-label="'+esc(locale==="ar"?scene.altTextAr:scene.altTextEn)+'"'),row.draftKey+": incorrect localized aria");
    cases[locale].push('<article data-key="'+esc(row.draftKey)+'"><h2>'+esc(row.draftKey)+'</h2>'+markup+'</article>');
  }
}
const sample=data.questionFixtures[0].scene;
const clone=x=>JSON.parse(JSON.stringify(x));
const mutations=[
 ["missing-ar",s=>delete s.altTextAr],
 ["blank-en",s=>s.altTextEn=" "],
 ["long-ar",s=>s.altTextAr="ا".repeat(501)],
 ["invalid-version",s=>s.schemaVersion=2],
 ["zero-width",s=>s.viewport.width=0],
 ["duplicate-id",s=>s.objects.push(clone(s.objects[0]))],
 ["unknown-object",s=>s.objects[0].type="raw-svg"],
 ["bad-coordinate",s=>s.objects=[{id:"bad",type:"point",x:10001,y:0}]],
 ["zero-radius",s=>s.objects=[{id:"bad",type:"circle",cx:0,cy:0,r:0}]],
 ["too-many-objects",s=>s.objects=Array.from({length:101},(_,i)=>({id:"p"+i,type:"point",x:0,y:0}))]
];
for(const [id,mutate] of mutations){
 const bad=clone(sample); mutate(bad);
 assert(!isGeometryScene(bad),id+": invalid scene accepted");
 assert.equal(ReactDOMServer.renderToStaticMarkup(React.createElement(GeometryDiagram,{scene:bad,locale:"en"})),"",id+": rendered invalid scene");
}
// Browser-side inspection: actual SSR output, not copied drawing rules. Minimal local
// CSS approximates the figure classes; no claim of actual app CSS, hydration or routes.
const inspect = function(){
 const overlap=(a,b)=>Math.min(a.right,b.right)-Math.max(a.left,b.left)>1 && Math.min(a.bottom,b.bottom)-Math.max(a.top,b.top)>1;
 const round=n=>Math.round(n*100)/100;
 window.runSceneChecks=()=>{
   const ids=new Set(),dupes=[];
   const records=[...document.querySelectorAll("article[data-key]")].map(article=>{
     const svg=article.querySelector("svg[role=img]");
     const key=article.dataset.key;
     if(!svg) return {key,missingSvg:true};
     const v=svg.viewBox.baseVal;
     const geometry=[...svg.querySelectorAll("g line,g circle,g polygon,g path,g text")].filter(el=>!el.closest("defs"));
     const outside=[];
     for(const el of geometry){
       const b=el.getBBox();
       if(b.x<v.x-.01||b.y<v.y-.01||b.x+b.width>v.x+v.width+.01||b.y+b.height>v.y+v.height+.01)
         outside.push({tag:el.tagName,text:el.textContent||null,box:[b.x,b.y,b.width,b.height].map(round)});
     }
     const labels=[...svg.querySelectorAll("text")];
     const collisions=[];
     for(let i=0;i<labels.length;i++)for(let j=i+1;j<labels.length;j++){
       if(overlap(labels[i].getBoundingClientRect(),labels[j].getBoundingClientRect())) collisions.push([labels[i].textContent,labels[j].textContent]);
     }
     for(const marker of svg.querySelectorAll("marker[id]")){if(ids.has(marker.id))dupes.push(marker.id);ids.add(marker.id);}
     const box=svg.getBoundingClientRect();
     const alt=svg.getAttribute("aria-label");
     return {key,missingSvg:false,viewport:[v.width,v.height],display:[round(box.width),round(box.height)],outside,collisions,captionMatches:alt===article.querySelector("figcaption")?.textContent};
   });
   return {locale:document.documentElement.lang,direction:document.documentElement.dir,width:innerWidth,count:records.length,duplicateMarkerIds:dupes,records};
 };
};
const css="*{box-sizing:border-box}body{margin:0;padding:16px;background:#fff;color:#111;font-family:Arial,sans-serif}article{margin:0 auto 24px;max-width:760px}h2{font-size:12px;overflow-wrap:anywhere}figure{margin:16px 0;overflow:hidden;border:1px solid #ccc;border-radius:16px;padding:12px}svg{display:block;width:100%;height:auto;max-width:576px;margin:auto}figcaption{text-align:center;font-size:12px;color:#475569;margin-top:8px}";
fs.mkdirSync(out,{recursive:false});
for(const locale of ["ar","en"]){
 const html='<!doctype html><html lang="'+locale+'" dir="'+(locale==="ar"?"rtl":"ltr")+'"><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src \'none\'; style-src \'unsafe-inline\'; script-src \'unsafe-inline\'"><title>Offline scene QA</title><style>'+css+'</style><body>'+cases[locale].join("")+'<script>('+inspect.toString()+')();</script></body></html>';
 fs.writeFileSync(path.join(out,locale+".html"),html,"utf8");
}
const result={sourceRendererBlob:blob(raw),fixtureBlob:blob(input),reactVersion,domVersion,actualComponentValidationPassed:60,actualComponentSSRPassed:120,invalidCasesRejected:mutations.length,browserChecks:"PENDING",fullAppTests:0,productionReads:0,productionWrites:0};
fs.writeFileSync(path.join(out,"ssr-results.json"),JSON.stringify(result,null,2)+"\n");
console.log(JSON.stringify(result,null,2));
