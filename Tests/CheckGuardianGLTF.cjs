// Validate the in-memory bytes only. No external URI can be resolved.
const fs = require('node:fs');
const path = require('node:path');
const validate = require('gltf-validator').validateBytes;
async function main(){
 const src = process.argv[2], report = process.argv[3], rows = [];
 for(const name of fs.readdirSync(src).filter(n=>n.endsWith('.glb')).sort()){
   const bytes = new Uint8Array(fs.readFileSync(path.join(src,name)));
   const data = await validate(bytes,{uri:name,maxIssues:80,writeTimestamp:false});
   const e=data.issues;
   rows.push({name,triangles:data.info.totalTriangleCount,vertices:data.info.totalVertexCount,
              errors:e.numErrors,warnings:e.numWarnings,infos:e.numInfos,hints:e.numHints,
              messages:e.messages});
 }
 fs.writeFileSync(report,JSON.stringify(rows,null,2));
 const sum=k=>rows.reduce((n,r)=>n+r[k],0);
 console.log('Khronos glTF',rows.length,'errors',sum('errors'),'warnings',sum('warnings'),
  'info',sum('infos'),'hints',sum('hints'));
 if(sum('errors')||sum('warnings')||rows.length!==39)process.exitCode=1;
}
main().catch(e=>{console.error(e);process.exitCode=1});
