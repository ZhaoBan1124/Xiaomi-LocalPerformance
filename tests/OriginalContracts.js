const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const [stockPath, candidateRoot, casesPath, outputPath] = process.argv.slice(2);
const stock = fs.readFileSync(stockPath, 'utf8');
const hash = x => crypto.createHash('sha256').update(x).digest('hex');
if(hash(fs.readFileSync(stockPath))!=='5460b42e52e0498d95989af0e214e915167fa9da427efa355bb4ec9045b8a5ff')throw Error('Unexpected factory bundle version');
const failures = [], check = (ok, label) => { if (!ok) failures.push(label); };
const enums = ['om', 'fp'].map(name => {
  const re = new RegExp('function\\(e\\)\\{[^{}]*\\}\\(' + name + '\\|\\|\\(' + name + '=\\{\\}\\)\\)');
  const hit = stock.match(re); if (!hit) throw Error('Stock enum extraction failed: ' + name);
  return '!' + hit[0] + ';';
}).join('\n');
const start = stock.indexOf('const sm='), end = stock.indexOf(';om.N56', start);
if (start < 0 || end < 0) throw Error('Stock mode constants extraction failed');
const modeCode = stock.slice(start, end + 1);
const policyStart = stock.indexOf('const g=Object(a.useMemo)((()=>{', stock.indexOf('const vB='));
const bodyStart = policyStart + 'const g=Object(a.useMemo)((()=>{'.length;
const bodyEnd = stock.indexOf('}),[m,d,p,f,u,h,t,r])', bodyStart);
if (policyStart < 0 || bodyEnd < 0) throw Error('Stock pure callback extraction failed');
const body = stock.slice(bodyStart, bodyEnd);
// Evaluate only the extracted pure enum/constants and mode callback; never the full vendor bundle.
const original = vm.runInNewContext('var om,fp,hp={Yes:1};\n' + enums + '\n' + modeCode +
  '\n({om,fp,jm,cm,lm,um,dm,fm,pm,fn:function(u,d,m,f,p,h,t,r){' + body + '}})', {}, {timeout:1000});
const cases = JSON.parse(fs.readFileSync(casesPath, 'utf8').replace(/^\uFEFF/, ''));
const matrix=[], combinations=new Set();
const models=new Set([...Object.values(original.om).filter(x=>typeof x==='string'&&/^TM\d+$/.test(x)),'UnknownModel']);
for (const c of cases.groupCases) {
  check(models.has(c.model)&&[c.battery,c.rated,c.support].every(x=>x===0||x===1),'Unexpected input');
  combinations.add([c.model,c.battery,c.rated,c.support].join(':'));
  const o = original.om;
  const expected = original.fn(c.support === 1 || original.jm.includes(c.model), c.battery === 0,
    c.rated, [o.M59A3,o.M59A2].includes(c.model), [o.M54,o.M54S].includes(c.model),
    [o.M59As,o.M59A2,o.M59A3,o.M54,o.M54S].includes(c.model), 10, () => {}).map(x => x.type);
  matrix.push([c.model,c.battery,c.rated,c.support,expected.join(',')].join('|'));
  check(JSON.stringify(expected) === JSON.stringify(c.modes), 'mode policy ' + JSON.stringify(c));
}
check(models.size===37&&combinations.size===296&&cases.groupCases.length===296,'Expected 296 unique combinations');
check(hash(body)==='9c800bc88d106f0ce84b19f3a9db3e35ce21eda18e1cb5ab89410541334136c1','Unexpected callback');
const candidateModeText = fs.readFileSync(path.join(candidateRoot, 'ui/modes.js'), 'utf8');
const candidateModes = vm.runInNewContext(candidateModeText + '\nMODE_DATA;', {}, {timeout:1000});
let modeFields = 0;
for (const n of ['cm','lm','um','dm','fm','pm']) {
  const ref = original[n], c = candidateModes[ref.type];
  for (const [target,source] of [['name','label'],['color','color'],['trailColor','trailColor'],['description','description']]) {
    check(c && c[target] === ref[source], 'mode ' + ref.type + ' ' + target); modeFields++;
  }
}
const app = fs.readFileSync(path.join(candidateRoot, 'src/LocalPerformance.cs'), 'utf8');
const apis = ['get_workLoad_mode','set_workLoad_mode','get_workLoad_mode_decepticon_enable',
  'register_battery_notify','get_turbo_engine_enable','set_turbo_engine','register_turbo_engine_changed',
  'is_support_ai_brightness','set_aibrightness','get_aibrightness_state','set_charging_protect',
  'get_charging_protect','is_support_hyper_charging','set_charging_threshold','get_charging_threshold',
  'get_battery_health_status','get_battery_original_info','get_battery_info'];
for (const api of apis) check(stock.includes('"'+api+'"') && app.includes('"'+api+'"'), 'API name ' + api);
const runtime = fs.readFileSync(path.join(candidateRoot, 'src/CandidateRuntime.cs'), 'utf8');
check(runtime.includes('DeploymentValidated=false'), 'unvalidated deployment stays blocked');
check(app.indexOf('CandidateRuntime.RequireNativeRuntime()')>=0 && app.indexOf('CandidateRuntime.RequireNativeRuntime()') < app.indexOf('Modules=BridgeStart('), 'gate before native module creation');
if(!failures.length&&process.argv[6])fs.writeFileSync(process.argv[6],matrix.join('\n')+'\n');
const report = {checkedUtc:new Date().toISOString(),candidate:"V2_Demo",source:'locally installed Xiaomi PC Manager 5.8.1.140 main.js',
  stockBundleSha256:hash(fs.readFileSync(stockPath)),pureCallbackSha256:hash(body),
  modeCasesComparedToExtractedOriginal:cases.groupCases.length,modeMetadataFieldsCompared:modeFields,
  apiNamesCrossReferenced:apis.length,boundaryAssertions:cases.additionalChecks,
  deploymentGatePresent:runtime.includes('DeploymentValidated=false')&&app.includes('CandidateRuntime.RequireNativeRuntime()'),originalInternalAlgorithmsFullyReverseEngineered:false,
  candidateNativeRuntimeTested:false,hardwareBehaviorTested:false,
  limitations:['Pure mode selection and API names only; does not prove the native implementation ran.',
    'Insert, themes, refresh timing and hosting lifecycle are application adapter behavior, not identical vendor internals.',
    'Factory model file identity is verified separately; inference and final hardware effects remain unverified.'],
  failures,passed:failures.length === 0};
fs.writeFileSync(outputPath,JSON.stringify(report,null,2));console.log(JSON.stringify(report,null,2));
if (!report.passed) process.exitCode = 1;
