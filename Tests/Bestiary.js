'use strict';
const $=s=>document.querySelector(s), all=s=>Array.from(document.querySelectorAll(s));
const canvas=$('#scene'), stage=$('#stage'), viewer=$('#viewer'), shelf=$('#shelf'), statusBox=$('#status');
const small=matchMedia('(max-width:600px)'), touch=matchMedia('(pointer:coarse)');
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x)), rad=Math.PI/180, degs=[0,36,90,138,180];
const sides=['old','new'], modelUrls=new Map(), modelCache=new Map(), chapterNames='一二三四五六七';
const state={idx:0,kind:'model',version:'new',angle:36,pitch:7,zoom:1,x:0,y:0,cut:50,wire:false,spin:false,raking:false,sway:false,phase:-1};
const getData=id=>document.getElementById('data-'+id).textContent;
const press=(el,on)=>el.setAttribute('aria-pressed',on?'true':'false');
const btns=(parent,attr,v)=>all(parent+' button').forEach(el=>press(el,el.dataset[attr]===v+''));
function bytes(id){
 const raw=atob(getData(id)),v=new Uint8Array(raw.length);
 for(let i=0;i<raw.length;i++)v[i]=raw.charCodeAt(i);
 return v;
}
function url(id){
 if(!modelUrls.has(id))modelUrls.set(id,URL.createObjectURL(new Blob([bytes(id)],{type:id.startsWith('field-')?'image/jpeg':'image/webp'})));
 return modelUrls.get(id);
}
function photo(id){const pic=new Image();pic.src=url(id);return pic.decode().then(()=>pic)}
function status(text){statusBox.textContent=text;statusBox.hidden=!text}
function transform(m,x,y,z,translate){
 const a=m[0]*x+m[4]*y+m[8]*z,b=m[1]*x+m[5]*y+m[9]*z,c=m[2]*x+m[6]*y+m[10]*z;
 if(translate)return [a+m[12],b+m[13],c+m[14]];
 const s=1/(Math.hypot(a,b,c)||1);return [a*s,b*s,c*s];
}
// Match .NET BinaryWriter's UTF-8 strings, two optional UV channels and column-major transforms.
async function mesh(key,meta,ix){
 const reader=new Blob([bytes(key)]).stream().pipeThrough(new DecompressionStream('gzip'));
 const data=new DataView(await new Response(reader).arrayBuffer()),decoder=new TextDecoder('utf-8');
 let o=0,tris=0,num=0;
 const byte=()=>data.getUint8(o++),integer=()=>{o+=4;return data.getInt32(o-4,true)};
 const half=()=>{o+=2;return data.getUint16(o-2,true)};
 const floats=count=>{const a=new Float32Array(count);for(let i=0;i<count;i++,o+=4)a[i]=data.getFloat32(o,true);return a};
 function string(){
  let n=0,b,shift=0;do{b=byte();n+=(b&127)<<shift;shift+=7}while(b&128);
  o+=n;return decoder.decode(new Uint8Array(data.buffer,o-n,n))
 }
 const parts=integer(),verts=[],points=[],faces=[],lights=[];
 let animated=0;
 for(let p=0;p<parts;p++){
  const slot=string(),label=string(),matrix=floats(16),n=integer();
  if(!(n>0&&n<65536))throw new Error('Invalid vertex count in '+label);
  const pos=floats(3*n),norm=floats(3*n),col=new Uint8Array(data.buffer,o,n*4);
  o+=4*n;
  const uv=byte()?floats(n*2):null,ao=byte()?floats(n*2):null;
  // A negative material count adds one UV4 record per vertex.
  const serial=integer(),sub=Math.abs(serial),motion=serial<0?floats(n*4):null;
  const off=verts.length/21,ground=slot.startsWith('extra');
  if(motion&&!ao)throw new Error('Motion without rates in '+label);
  num+=n;
  if(!ground){
   // Current actor matrices use rotations and uniform scales. Carry matching normals even
   // if another art pass introduces a nonuniform scale.
   const m=matrix.slice();for(const i of [0,4,8]){
    const s=m[i]**2+m[i+1]**2+m[i+2]**2||1; m[i]/=s;m[i+1]/=s;m[i+2]/=s
   }
   for(let j=0;j<n;j++){
    const xyz=transform(matrix,pos[j*3],pos[j*3+1],pos[j*3+2],true);
    points.push(...xyz);
    verts.push(...xyz,...transform(m,norm[j*3],norm[j*3+1],norm[j*3+2],false),
     col[j*4]/255,col[j*4+1]/255,col[j*4+2]/255,
     uv?uv[j*2]:0,uv?uv[j*2+1]:0,ao&&ao[j*2+1]>.5?ao[j*2]:0);
    if(!motion||ao[j*2+1]<1.25){verts.push(0,0,0,0,0,0,0,0,0);continue}
    const q=4*j,rate=ao[2*j+1],x=motion[q],y=motion[q+1],z=motion[q+2],phase=motion[q+3];
    animated++;
    // Convert a mesh-space travel vector or a rotation lever to the
    // common turntable frame. Hinge and roll axes follow the part.
    if(rate<10){
     const shift=transform(matrix,x,y,z,true);
     verts.push(shift[0]-matrix[12],shift[1]-matrix[13],shift[2]-matrix[14],0,0,0,rate,phase,0);
    }else{
     const roll=rate>=30,radial=rate>=20&&!roll;
     const anchor=roll?matrix.subarray(12,15):transform(matrix,x,y,z,true);
     const axis=roll?[0,0,1]:radial?[x,0,z]:[1,0,0];
     verts.push(xyz[0]-anchor[0],xyz[1]-anchor[1],xyz[2]-anchor[2],
      ...transform(matrix,...axis,false),rate%10,phase,roll?x:radial?.09:.115);
    }
   }
  }
  for(let s=0;s<sub;s++){
   const mat=string(),count=integer(),indices=mat==='Sunlight'?lights:faces;
   if((ground&&mat!=='Grounding')||(!ground&&mat!=='Cedar'&&mat!=='Sunlight'))throw new Error('Unexpected material '+mat);
   tris+=count/3;
   for(let j=0;j<count;j++){const i=half();if(i>=n)throw new Error('Invalid index');if(!ground)indices.push(off+i)}
  }
 }
 if(o!==data.byteLength||num!==meta.vertices[ix]||tris!==meta.triangles[ix])throw new Error('Mesh totals differ for '+key);
 return {points:new Float32Array(points),vertices:new Float32Array(verts),
         animated,count:faces.length,glow:lights.length,faces:new Uint32Array(faces.concat(lights)),triangles:tris};
}
async function pair(item){
 if(modelCache.has(item.key))return modelCache.get(item.key);
 const data=await Promise.all(sides.map((s,i)=>mesh(item.key+'_'+s,item,i)));
 const min=[Infinity,Infinity,Infinity],max=min.map(x=>-x);
 for(const part of data)for(let i=0;i<part.points.length;i++){
  const j=i%3,x=part.points[i];if(x<min[j])min[j]=x;if(x>max[j])max[j]=x
 }
 const center=min.map((x,j)=>(x+max[j])/2);
 for(const part of data)for(let i=0;i<part.points.length;i++)part.points[i]-=center[i%3];
 const p={data,center,item};
 if(modelCache.size>=4)modelCache.delete(modelCache.keys().next().value);
 modelCache.set(item.key,p);return p
}

const vs=`#version 300 es
layout(location=0) in vec3 aPos;
layout(location=1) in vec3 aNormal;
layout(location=2) in vec3 aColor;
layout(location=3) in vec2 aUv;
layout(location=4) in float aAO;
layout(location=5) in vec3 aTravel;
layout(location=6) in vec3 aAxis;
layout(location=7) in vec3 aRate;
uniform vec3 uCenter,uN,uR,uU;
uniform float uSlope,uAspect,uDistance,uPhase;
uniform vec2 uOffset;
out vec3 color,normal,eye;
out vec2 uv;
out float ao;
vec3 rotateAbout(vec3 d,float s,float c){
 return c*d+s*cross(aAxis,d)+(1.0-c)*dot(aAxis,d)*aAxis;
}
void main(){
 vec3 p=aPos-uCenter;
 normal=aNormal;
 if(aRate.x>0.0&&uPhase>=0.0){
  float wave=sin(uPhase*aRate.x+aRate.y);
  if(aRate.z==0.0)p+=wave*aTravel;
  else{
   float s=aRate.z*wave,c=sqrt(max(0.0,1.0-s*s));
   p+=rotateAbout(aTravel,s,c)-aTravel;
   normal=rotateAbout(aNormal,s,c);
  }
 }
 float d=uDistance-dot(p,uN);
 vec2 xy=vec2(dot(p,uR)/(uSlope*uAspect),dot(p,uU)/uSlope);
 gl_Position=vec4(xy+uOffset*d,1.00002*d-.029,d);
 uv=aUv;color=aColor;eye=uDistance*uN-p;ao=aAO;
}`;
const fs='#version 300 es\n'+
'precision highp float;in vec3 normal,eye,color;in vec2 uv; in float ao;\n'+
'uniform vec3 uKey;uniform int uGlow,uWire; uniform sampler2D uImperial,uPlumage,uGinkgo;out vec4 outColor;\n'+
'void main(){vec3 e=normalize(eye);vec3 n=normalize(normal+vec3(.00001));if(dot(n,e)<0.)n=-n;\n'+
'float key=dot(n,uKey); float diffuse=smoothstep(-.43,.94,key); float edge=1.-clamp(dot(n,e),0.,1.); float rim=edge*edge*edge;\n'+
'float warm=clamp((color.r-color.b-.035)*3.4,0.,1.)*smoothstep(.34,.79,color.r);\n'+
'vec3 accent=mix(vec3(.62,.93,1),vec3(1,.79,.32),warm); vec3 h=normalize(e+uKey);\n'+
'float flash=pow(max(dot(n,h),0.),24.+warm*20.);float band=pow(max(1.-abs(reflect(-e,n).y-.225),0.),9.);\n'+
'vec3 light=vec3(.51,.61,.74)+diffuse*vec3(.69,.61,.48)+.115*n.y;\n'+
'vec3 paint=color*light+accent*((.14+.33*warm)*flash+(.048+.079*warm)*band+(.095+.145*warm)*rim);\n'+
'if(uv.y>1.5){vec3 silk=uv.y>5.5?texture(uGinkgo,uv-vec2(0,6)).rgb:(uv.y>3.5?texture(uPlumage,uv-vec2(0,4)).rgb:texture(uImperial,uv-vec2(0,2)).rgb);\n'+
'float trim=smoothstep(.39,.93,silk.r)*smoothstep(.28,.62,silk.g);\n'+
'vec3 enamel=silk*(vec3(.83,.87,.92)+.24*key+.12*rim);enamel+=trim*vec3(1,.71,.35)*(.085+.23*flash+.15*band);\n'+
'if(uv.y>4.5&&uv.y<5.5)enamel+=clamp(max(silk.r,silk.b)*1.21,0.,1.)*silk*(.18+.11*rim);paint=mix(paint,enamel,.927);}\n'+
'paint*=1.-ao*vec3(.59,.56,.51);if(uGlow==1)paint=color*1.077+vec3(.048,.045,.035);\n'+
'if(uWire==1)paint=paint*.245+vec3(.03,.065,.08);if(uWire==2)paint=mix(vec3(.26,.65,.63),vec3(1.,.83,.49),.56*diffuse+.33*warm+.11*rim);\n'+
'outColor=vec4(paint,1.);}';
function makeRenderer(){
 const gl=canvas.getContext('webgl2',{alpha:true,antialias:true,depth:true,powerPreference:'low-power',premultipliedAlpha:true});
 if(!gl||!window.DecompressionStream)return null;
 const program=gl.createProgram();
 function attach(type,source){
  const shader=gl.createShader(type);gl.shaderSource(shader,source);gl.compileShader(shader);
  if(!gl.getShaderParameter(shader,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(shader));
  gl.attachShader(program,shader);gl.deleteShader(shader)
 }
 attach(gl.VERTEX_SHADER,vs);attach(gl.FRAGMENT_SHADER,fs);gl.linkProgram(program);
 if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw new Error(gl.getProgramInfoLog(program));
 gl.useProgram(program);
 const u=Object.fromEntries('Center N R U Slope Aspect Distance Offset Glow Wire Key Phase'.split(' ').map(k=>[k,gl.getUniformLocation(program,'u'+k)]));
 const library=Promise.all(['Imperial','Plumage','Ginkgo'].map(async(name,j)=>{
  const pic=await photo(name);
  const t=gl.createTexture();gl.activeTexture(gl.TEXTURE0+j);gl.bindTexture(gl.TEXTURE_2D,t);
  gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,pic);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);gl.generateMipmap(gl.TEXTURE_2D);
  gl.uniform1i(gl.getUniformLocation(program,'u'+name),j);
 }));
 function upload(section){
  const vao=gl.createVertexArray(),vbo=gl.createBuffer(),ebo=gl.createBuffer(),outline=gl.createBuffer();
  gl.bindVertexArray(vao);gl.bindBuffer(gl.ARRAY_BUFFER,vbo);
  gl.bufferData(gl.ARRAY_BUFFER,section.vertices,gl.STATIC_DRAW);
  let offset=0;
  [3,3,3,2,1,3,3,3].forEach((n,i)=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,84,offset*4);offset+=n});
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ebo);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,section.faces,gl.STATIC_DRAW);
  const edges=new Uint32Array(2*section.faces.length);
  const f=section.faces;
  for(let i=0;i<f.length;i+=3)edges.set([f[i],f[i+1],f[i+1],f[i+2],f[i+2],f[i]],2*i);
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,outline);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,edges,gl.STATIC_DRAW);
  gl.bindVertexArray(null);
  return {
   display(wire){
    gl.bindVertexArray(vao);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ebo);
    gl.uniform1i(u.Wire,wire?1:0);
    if(wire){gl.enable(gl.POLYGON_OFFSET_FILL);gl.polygonOffset(1.2,1.2)}
    gl.uniform1i(u.Glow,0);gl.drawElements(gl.TRIANGLES,section.count,gl.UNSIGNED_INT,0);
    gl.uniform1i(u.Glow,1);gl.drawElements(gl.TRIANGLES,section.glow,gl.UNSIGNED_INT,section.count*4);
    if(wire){
     gl.disable(gl.POLYGON_OFFSET_FILL);gl.uniform1i(u.Wire,2);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,outline);
     gl.drawElements(gl.LINES,edges.length,gl.UNSIGNED_INT,0);
    }
    gl.bindVertexArray(null)
   },
   free(){gl.deleteVertexArray(vao);for(const b of [vbo,ebo,outline])gl.deleteBuffer(b)}
  }
 }
 let current=null,buffers=[],lastProjection='',d=0;
 gl.enable(gl.DEPTH_TEST);gl.depthFunc(gl.LEQUAL);gl.disable(gl.CULL_FACE);gl.clearColor(0,0,0,0);
 return {library,
  set(p){
   if(current===p)return;
   for(const b of buffers)b.free();current=p;buffers=p.data.map(upload);lastProjection='';
   canvas.dataset.moving=p.data[1].animated;
   gl.uniform3fv(u.Center,p.center);canvas.dataset.key=p.item.key;canvas.dataset.tris=p.data.map(a=>a.triangles).join(',');
  },
  render(){
   if(!current||gl.isContextLost())return;
   const w=stage.clientWidth,h=stage.clientHeight,px=Math.min(2,devicePixelRatio||1,2600/Math.max(w,h));
   const W=Math.max(1,Math.round(w*px)),H=Math.max(1,Math.round(h*px));
   if(canvas.width!==W||canvas.height!==H){canvas.width=W;canvas.height=H}
   gl.viewport(0,0,W,H);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
   const a=state.angle*rad,b=state.pitch*rad,sa=Math.sin(a),ca=Math.cos(a),sb=Math.sin(b),cb=Math.cos(b);
   const n=[sa*cb,sb,ca*cb],r=[-ca,0,sa],v=[-sa*sb,cb,-ca*sb];
   const slope=Math.tan(rad*15.5),aspect=W/H,stamp=[a,b,W,H].join('|');
   if(lastProjection!==stamp){
    lastProjection=stamp;d=0;
    const fitW=1/(slope*aspect*(small.matches ? .765 : .842)),fitH=1/(slope*.91);
    for(const part of current.data){
     const p=part.points;
     for(let i=0;i<p.length;i+=3){
      const x=p[i],y=p[i+1],z=p[i+2],dot=x*sa+z*ca;
      const front=y*sb+dot*cb;
      d=Math.max(d,front+Math.max(Math.abs(-x*ca+z*sa)*fitW,Math.abs(y*cb-dot*sb)*fitH))
     }
    }
   }
   const lighting=state.raking?[.927,.315,-.2]:[-.55,.73,.404];
   const key=n.map((z,i)=>z*lighting[2]+r[i]*lighting[0]+v[i]*lighting[1]);
   gl.uniform3fv(u.N,n);gl.uniform3fv(u.R,r);gl.uniform3fv(u.U,v);gl.uniform3fv(u.Key,key);
   gl.uniform1f(u.Phase,state.phase);
   gl.uniform1f(u.Slope,slope/state.zoom);gl.uniform1f(u.Aspect,aspect);gl.uniform1f(u.Distance,d);
   gl.uniform2f(u.Offset,state.x*2/w,-state.y*2/h);
   if(state.version==='split'){
    const cut=Math.round(W*state.cut*.01);
    gl.enable(gl.SCISSOR_TEST);gl.scissor(0,0,cut,H);buffers[0].display(state.wire);
    gl.scissor(cut,0,W-cut,H);buffers[1].display(state.wire);gl.disable(gl.SCISSOR_TEST)
   }else buffers[Number(state.version==='new')].display(state.wire);
   canvas.dataset.pose=[state.angle.toFixed(1),state.pitch.toFixed(1),state.zoom.toFixed(2),state.version,state.wire?'wire':'lit',state.raking?'side':'front'].join('/');
  }
 }
}

let renderer=null,sequence=0,raf=0,lastDisplay=0,group='',chosen='',modelIssue='',resumeModel=false;
const pad=n=>String(n).padStart(2,'0'),withCommas=n=>n.toLocaleString('en-US');
const imageTitle=f=>f.title+' · '+f.feature;
const angleDiff=d=>Math.abs(((d-state.angle)%360+540)%360-180);
const closest=()=>degs.reduce((a,b)=>angleDiff(a)<angleDiff(b)?a:b);
function schedule(){if(!raf)raf=requestAnimationFrame(frame)}
let previousAir=0;
function stopSway(resetPhase=false){
 state.sway=false;previousAir=0;press($('#sway'),false);
 if(resetPhase)state.phase=-1
}
function showSway(){
 const b=$('#sway');
 b.hidden=state.kind!=='model'||state.version==='old'||!Number(canvas.dataset.moving);
 if(b.hidden)stopSway(true)
}
function toggleSway(){
 const b=$('#sway');
 if(b.hidden)return;
 if(state.sway)stopSway();
 else{state.sway=true;previousAir=0;state.phase=Math.max(0,state.phase);press(b,true)}
 schedule()
}
function frame(t){
 raf=0;
 if(state.sway&&state.kind==='model'&&!document.hidden){
  if(previousAir)state.phase+=Math.min(64,t-previousAir)*.001;
  previousAir=t;schedule()
 }
 if(state.spin&&state.kind==='model'&&!document.hidden){
  if(lastDisplay)state.angle=(state.angle+Math.min(50,t-lastDisplay)*.016)%360;
  lastDisplay=t;schedule();
 }
 if(state.kind==='model'){if(renderer)renderer.render()}
 else{
  const transform='translate('+state.x+'px,'+state.y+'px) scale('+state.zoom+')';
  $('#oldImage').style.transform=$('#newImage').style.transform=transform;
 }
}
function setSpin(flag){
 state.spin=flag&&state.kind==='model';press($('#rotate'),state.spin);lastDisplay=0;
 if(state.spin)btns('#angles','deg','');schedule()
}
function tellSource(){
 const is3d=state.kind==='model';
 const mobile=small.matches||touch.matches;
 $('#hint').textContent=is3d?(mobile?'拖动旋转 · 双指缩放与平移':'拖动旋转　·　滚轮缩放　·　右键平移'):(mobile?'双指缩放 · 拖动平移':'滚轮缩放　·　拖动平移　·　双击复位');
 $('#source').textContent=is3d?(state.wire?'真实三角边':'网页布光预览'):(state.kind==='place'?'关卡内定点拍摄':modelIssue?'立体预览不可用 · 已切至实拍':'Unity 同机位拍摄');
}
function measure(){
 state.cut=Number($('#divider').value);
 $('#swipe').style.setProperty('--cut',state.cut+'%');
 $('#photos').style.setProperty('--clip',(state.version==='old'?100:state.version==='new'?0:state.cut)+'%');
 schedule()
}
function setVersion(mode){
 state.version=mode;btns('.versions','style',mode);showSway();
 $('#swipe').hidden=mode!=='split';
 if(mode==='split'&&[0,100].includes(state.cut))$('#divider').value=50;
 measure()
}
function clearView(){
 state.x=state.y=0;state.zoom=1;
}
function pointTo(angle,force=false){
 setSpin(false);state.angle=angle;state.pitch=7;clearView();
 btns('#angles','deg',angle);if(state.kind==='photo'||force)loadFigure();else schedule()
}
function reset(){stopSway(true);state.wire=false;state.raking=false;press($('#line'),false);press($('#light'),false);
 $('#divider').value=50;measure();tellSource();pointTo(36)}
function renderShelf(k){
 if(group===k)return;
 group=k;
 btns('nav','group',k);shelf.replaceChildren();
 for(let i=0;i<figures.length;i++){
  const f=figures[i];if(f.key[0]!==k)continue;
  const button=document.createElement('button');
  button.className='entry';button.dataset.key=f.key;button.dataset.idx=i;
  button.setAttribute('aria-label',imageTitle(f));button.title=imageTitle(f);
  const thumb = 36;
  button.innerHTML='<div><img decoding="async" alt="" src="'+url(f.key+'_'+thumb+'_new')+'"></div><span><small>'+pad(i+1)+'</small><strong>'+f.title+'</strong><em>'+f.feature+'</em></span>';
  button.addEventListener('click',()=>choose(i));shelf.appendChild(button);
 }
}
function showItem(f){
 const k=f.key[0];renderShelf(k);
 const entry=$('.entry[data-key="'+f.key+'"]');
 all('.entry').forEach(btn=>press(btn,btn===entry));
 if(entry.offsetTop||entry.offsetLeft){
  const a=shelf.getBoundingClientRect(),b=entry.getBoundingClientRect();
  if(b.bottom>a.bottom)shelf.scrollTop+=b.bottom-a.bottom;
  if(b.top<a.top)shelf.scrollTop-=a.top-b.top;
  if(b.right>a.right||b.left<a.left)shelf.scrollLeft+=b.left-a.left+(b.width-a.width)*.5;
 }
 $('#page').value=pad(state.idx+1)+' / '+figures.length;
 $('#name').textContent=f.title;
 $('#smallTitle').textContent=(k==='N'?'夜巡':k==='F'?'林庭':k==='S'?'六境':'第'+chapterNames[f.chapter-1]+'灯');
 $('#place').textContent=f.place;
 $('#theme').textContent=f.feature;
 $('#note').textContent=f.line;
 $('#quantity').textContent='旧版　→　新版';
 for(const [target,field] of [['#triangle','triangles'],['#vertices','vertices']]){
  $(target).innerHTML='<b>'+withCommas(f[field][0])+'</b><i>→</i>'+withCommas(f[field][1])
 }
 canvas.setAttribute('aria-label',f.title+'立体模型');
}
function fallback(reason){
 modelIssue=reason||'WebGL2 unavailable';
 $('[data-kind="model"]').disabled=true;
 $('[data-kind="model"]').title='此浏览器无法显示立体模型，可以查看棚拍或关卡实景。';
 mode('photo')
}
async function loadFigure(){
 const ticket=++sequence,f=figures[state.idx];
 const now=performance.now();
 const timer=setTimeout(()=>{if(ticket===sequence)status('正在打开'+f.title+'…')},200);
 stage.setAttribute('aria-busy','true');status('');
 try{
  if(state.kind==='model'){
   const [data]=await Promise.all([pair(f),renderer.library]);
   if(ticket!==sequence)return;
   renderer.set(data);showSway()
  }else{
   const view=state.kind==='place'?'scene':closest();
   const label=f.key+'_'+view+'_';
   const images=await Promise.all(sides.map(s=>photo(label+s)));
   if(ticket!==sequence)return;
   for(let i=0;i<2;i++){
    const target=i?$('#newImage'):$('#oldImage');
    target.src=images[i].src;target.alt=f.title+(i?'新版':'旧版')+' · '+(view==='scene'?'关卡实景':view+'度');
   }
   await Promise.all([$('#newImage').decode(),$('#oldImage').decode()]);
   if(ticket!==sequence)return;
  }
  chosen=f.key;stage.dataset.current=chosen;stage.dataset.kind=state.kind;
  stage.dataset.duration=(performance.now()-now).toFixed(1);status('');schedule();
 }catch(e){
  if(ticket===sequence){
   if(state.kind==='model'){console.error(e);fallback(e.message)}
   else status('这张照片读取失败，请切换角度或重新打开图册。')
  }
 }finally{
  clearTimeout(timer);
  if(ticket===sequence)stage.setAttribute('aria-busy','false')
 }
}
function choose(i){
 state.idx=(i+figures.length)%figures.length;
 const f=figures[state.idx];clearView();setSpin(false);stopSway(true);$('#sway').hidden=true;
 if(state.kind==='model'){state.angle=closest();state.pitch=7}
 btns('#angles','deg',state.angle);showItem(f);loadFigure()
}
let backFromWorld='model',savedPose=null;
function mode(kind){
 if(kind==='model'&&modelIssue)kind='photo';
 const returning=state.kind==='place'&&kind===backFromWorld&&savedPose&&savedPose.idx===state.idx;
 if(kind==='place'&&state.kind!=='place'){
  backFromWorld=state.kind;
  const {idx,angle,pitch,zoom,x,y,phase}=state;
  savedPose={idx,angle,pitch,zoom,x,y,phase}
 }
 state.kind=kind;setSpin(false);btns('#mode','kind',kind);
 stopSway(true);$('#sway').hidden=true;
 const still=kind!=='model';viewer.classList.toggle('is-photo',still);
 viewer.classList.toggle('on-location',kind==='place');
 $('#angles').hidden=kind==='place';$('#once').hidden=kind!=='place';
 stage.setAttribute('aria-label',still?'拖动平移图片，滚轮或双指缩放，双击复位':'拖动转动模型，滚轮或双指缩放，双击复位');
 $('#photos').hidden=!still;
 for(const el of [$('#rotate'),$('#line'),$('#light')])el.hidden=still;
 tellSource();
 if(returning){
  Object.assign(state,savedPose);btns('#angles','deg',state.angle);loadFigure()
 }else pointTo(closest(),true);
 if(kind!=='place')savedPose=null
}
function toggleLine(){
 if(state.kind!=='model')return;state.wire=!state.wire;press($('#line'),state.wire);tellSource();schedule()
}
function toggleLight(){
 if(state.kind!=='model')return;state.raking=!state.raking;press($('#light'),state.raking);schedule()
}
all('#mode button').forEach(b=>b.onclick=()=>{resumeModel=false;mode(b.dataset.kind)});
all('#angles button').forEach(b=>b.onclick=()=>pointTo(Number(b.dataset.deg)));
all('.versions button').forEach(b=>b.onclick=()=>setVersion(b.dataset.style));
all('nav button').forEach(b=>b.onclick=()=>choose(figures.findIndex(f=>f.key[0]===b.dataset.group)));
$('#prev').onclick=()=>choose(state.idx-1);$('#next').onclick=()=>choose(state.idx+1);
$('#sway').onclick=toggleSway;
$('#rotate').onclick=()=>setSpin(!state.spin);$('#line').onclick=toggleLine;$('#light').onclick=toggleLight;
$('#reset').onclick=reset;$('#help').onclick=()=>{$('#info').showModal();setSpin(false);stopSway()};
$('#close').onclick=()=>$('#info').close();
$('#info').addEventListener('click',e=>{if(e.target===$('#info'))$('#info').close()});
const divider=$('#divider');
divider.addEventListener('input',measure);
function dragCut(e){
 const b=stage.getBoundingClientRect();
 divider.value=clamp((e.clientX-b.left)*100/b.width,0,100);
 measure()
}
divider.onpointerdown=e=>{
 e.stopPropagation();e.preventDefault();divider.focus({preventScroll:true});
 divider.setPointerCapture(e.pointerId);dragCut(e)
};
divider.onpointermove=e=>{if(divider.hasPointerCapture(e.pointerId)){e.stopPropagation();dragCut(e)}};
divider.ondblclick=e=>{e.stopPropagation();divider.value=50;measure()};
function place(x,y){
 const W=stage.clientWidth,H=stage.clientHeight;
 state.x=clamp(x,-W*state.zoom*.45,W*state.zoom*.45);
 state.y=clamp(y,-H*state.zoom*.45,H*state.zoom*.45)
}
function magnify(factor,x,y,dx=0,dy=0){
 const sz=clamp(state.zoom*factor,.63,5),ratio=sz/state.zoom,b=stage.getBoundingClientRect();
 state.zoom=sz;const ax=x-b.left-b.width*.5,ay=y-b.top-b.height*.5;
 place(ax+(state.x-ax)*ratio+dx,ay+(state.y-ay)*ratio+dy);schedule()
}
stage.addEventListener('wheel',e=>{
 e.preventDefault();
 const v=e.deltaMode===1?e.deltaY*14:e.deltaY;
 magnify(Math.exp(-clamp(v,-440,440)*.0013),e.clientX,e.clientY)
},{passive:false});
stage.addEventListener('contextmenu',e=>e.preventDefault());
const active=new Map();
function pinch(){
 const [one,two]=active.values();return [Math.hypot(one.x-two.x,one.y-two.y)||1,(one.x+two.x)/2,(one.y+two.y)/2]
}
stage.onpointerdown=e=>{
 if(e.target===divider)return;
 stage.setPointerCapture(e.pointerId);
 active.set(e.pointerId,{x:e.clientX,y:e.clientY,pan:e.button!==0||e.shiftKey||state.kind!=='model'});
 setSpin(false)
};
stage.onpointermove=e=>{
 const p=active.get(e.pointerId);if(!p)return;
 const n=active.size,old=n===2?pinch():null;
 const dx=e.clientX-p.x,dy=e.clientY-p.y;p.x=e.clientX;p.y=e.clientY;
 if(old){
  const a=pinch();magnify(a[0]/old[0],old[1],old[2],a[1]-old[1],a[2]-old[2]);return
 }
 if(n>2)return;
 if(p.pan||e.shiftKey){place(state.x+dx,state.y+dy)}
 else{
  state.angle=(state.angle+dx*305/stage.clientWidth+360)%360;
  state.pitch=clamp(state.pitch+dy*134/stage.clientHeight,-86,86);
  btns('#angles','deg','')
 }
 schedule()
};
stage.onlostpointercapture=stage.onpointerup=stage.onpointercancel=e=>{active.delete(e.pointerId)};
stage.ondblclick=reset;
window.addEventListener('keydown',e=>{
 if($('#info').open||field.open||e.ctrlKey||e.altKey||e.metaKey||e.defaultPrevented)return;
 if(e.target===divider&&['ArrowLeft','ArrowRight','ArrowUp','ArrowDown','Home','End'].includes(e.key))return;
 if(e.target.tagName==='BUTTON'&&e.key===' ')return;
 const key=e.key.toLowerCase();
 if(key==='arrowleft'||key==='arrowright')choose(state.idx+(key==='arrowleft'?-1:1));
 else if(key==='c')setVersion(state.version==='split'?'new':'split');
 else if(key==='g')mode(state.kind==='place'?backFromWorld:'place');
 else if(key==='m')toggleSway();
 else if(key==='w')toggleLine();
 else if(key==='l')toggleLight();
 else if(key==='r')reset();
 else if(key===' ')setSpin(!state.spin);
 else if(/^[1-5]$/.test(key)){if(state.kind==='place')mode('photo');pointTo(degs[Number(key)-1])}
 else return;
 e.preventDefault()
});
canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();resumeModel=state.kind==='model';fallback('graphics context lost')});
canvas.addEventListener('webglcontextrestored',()=>{
 try{renderer=makeRenderer();if(renderer){modelIssue='';$('[data-kind="model"]').disabled=false;tellSource();if(resumeModel)mode('model');resumeModel=false}}catch(e){console.error(e)}
});

// Still frames only. A bright, occluded old effect is never shown by default.
const field=$('#field'),reveal=$('#reveal');
const takes=[
 ['StagReach','鹿王俯冲','看鹿王低头时露出的胸灯。两次交锋取自相同站位，离冲击分别还有约 0.73 秒和 0.71 秒。'],
 ['LionReach','三路狮袭','铜甲狮贴近时沿视线收势，玩家仍能看见护印和地面的预警。左右取自同一帧，只还原了狮子原来的视觉姿势。'],
 ['FoxReach','衔火狐近身','同一帧里，狐耳和面具收回到视线前方。可以用盾边、锤柄或地面标记对齐，查看周围留下了多少视野。'],
 ['Mirror','镜刃蝶掠过','看镜刃蝶从剑前擦过的瞬间。固定同一帧的剑与盾，把蝶翼收回去，就能看清前方的甲板和落点。'],
 ['Miner','巡矿卫长','巡矿卫长冲过时，背篓和矿晶会贴到眼前。拖过同一帧的分界线，看看地上的红线和剑柄边的金色火花。'],
 ['Knight','追雷骑士','骑士从身边掠过时，盔甲一度挡满整屏。右图是同一帧，骑士穿过视点的那一刻，近眼的模型暂时收起。'],
 ['Gryphon','石鹫俯冲','同一帧里，石鹫越过头顶时收起了靠近视线的身体。看回风环前方的落爪、弹反火花和地面。'],
 ['Dancer','舞者收扇','舞者冲过身旁后，扇柄和衣袖会贴着视线。用同一帧的两幅画面比一比，看看照影弓和月台。'],
 ['Thunder','雷使突刺','看断翼雷使从左前方突进的瞬间。画面取自同一帧，枪、脚下的箭道和判定位置保持原样。'],
 ['Armour','破架停身','弹反后雷使会停在身旁。左侧看到的是羽翼内侧，右侧是同一帧收势后的身形。雷圈还在原处。'],
 ['FencerEcho','剑客分身','手持回风环接近剑客。分身的肩甲收进脚下的断环，正前方的剑尖和交叉斩预警重新露出来。'],
 ['DanceEcho','舞者分身','持弓侧身经过镜影。右边的裙摆朝断环收拢，露出红色攻击线。左边真身脚下的圆环还在原位。'],
 ['Falling','天灯坠落','两次早期试拍都用旧灯。对比闪避时的落灯大小和脚下预警，新灯罩见「灯笼」。'],
 ['Sails','光帆掠过','两场早期试拍都选在举刃的一瞬间。近处的光帆淡出后，脚下的红线露了出来。'],
 ['Beacon','群灯坠','录制相机从原眼位转头追灯。把分界线拖过右侧灯笼，看同一帧里的灯纸、铜筋和流苏。脚下红圈保持原位。'],
 ['Sunrise','归昼日轮','同一帧里，七片弧叶和交错铜环替代实心光球。把分界线拖过守灯人的脸，看斗笠下的面孔和胸灯。']
];
let selectedTake=0,takeToken=0;
function compareField(percentage){
 const n=clamp(Number(percentage),0,100);
 reveal.value=n;reveal.setAttribute('aria-valuetext','调整前 '+n+'%，调整后 '+(100-n)+'%');
 $('#fieldshot').style.setProperty('--reveal',n+'%');
 $('#fieldRule').hidden=n===0||n===100;
 btns('#fieldModes','pct',n===0||n===100?n:50)
}
function loadTake(index){
 const key=++takeToken;
 selectedTake=index;
 const [stem,title,copy]=takes[index];
 btns('#takes','take',index);
 $('#fieldName').textContent=title;$('#fieldCopy').textContent=copy;
 compareField(0);
 const before=$('#fieldOld'),after=$('#fieldNew');
 before.alt=title+'，调整前';after.alt=title+'，调整后';
 before.src=url('field-'+stem+'Old');after.src=url('field-'+stem+'New');
 Promise.all([before.decode(),after.decode()]).then(()=>{
  if(takeToken===key&&index<6&&Number(reveal.value)===0)compareField(42)
 }).catch(()=>{if(takeToken===key)$('#fieldCopy').textContent='图片读取失败，请检查文件是否完整。'});
}
$('#try').onclick=()=>{
 setSpin(false);stopSway();
 const k=figures[state.idx].key;
 field.showModal();loadTake(({N0:2,N3:1,N4:3,S20:4,S22:4,S60:5,S62:5,S52:10,B2:6,B5:7,B6:8,B7:15})[k]??0);
 field.scrollTop=0;
};
$('#fieldClose').onclick=()=>field.close();
field.addEventListener('click',e=>{if(e.target===field)field.close()});
field.addEventListener('close',()=>{takeToken++;compareField(0)});
all('#takes button').forEach((b,i)=>b.onclick=()=>loadTake(i));
all('#fieldModes button').forEach(b=>b.onclick=()=>{takeToken++;compareField(takes[selectedTake][0]==='Beacon'&&b.dataset.pct==='50'?72:b.dataset.pct)});
let sweeping=-1;
function dragField(e){
 const rect=reveal.getBoundingClientRect();
 takeToken++;compareField(Math.round((e.clientX-rect.left)*100/rect.width))
}
reveal.onpointerdown=e=>{
 if(!e.isPrimary||e.button!==0)return;
 e.preventDefault();reveal.focus({preventScroll:true});
 sweeping=e.pointerId;reveal.setPointerCapture(e.pointerId);dragField(e)
};
reveal.onpointermove=e=>{if(e.pointerId===sweeping)dragField(e)};
reveal.onlostpointercapture=reveal.onpointercancel=reveal.onpointerup=()=>{sweeping=-1};
reveal.oninput=()=>{takeToken++;compareField(reveal.value)};
field.addEventListener('keydown',e=>{
 if(e.target===reveal)return;
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
  e.preventDefault();loadTake((selectedTake+(e.key==='ArrowLeft'?takes.length-1:1))%takes.length)
 }
});
new ResizeObserver(schedule).observe(stage);
small.addEventListener('change',tellSource);
document.addEventListener('visibilitychange',()=>{lastDisplay=0;previousAir=0;if(!document.hidden)schedule()});
try{renderer=makeRenderer()}catch(e){console.error(e)}
showItem(figures[0]);setVersion('new');if(!renderer)fallback();else mode('model');
