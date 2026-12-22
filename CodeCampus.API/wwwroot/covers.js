"use strict";
let courseQuery="",onlyMine=false,courseNumber=1,courseRequest=0,courseTimer;
function resetCourses(){courseQuery="";onlyMine=false;courseNumber=1;courseRequest++;clearTimeout(courseTimer);for(const k of Object.keys(searches))delete searches[k]}
function courseIndex(){
 const hint=t("اسم المادة أو رقمها أو مالكها","Course name, code or owner");
 return '<div class="stack"><div class="between wrap"><h2>'+esc(term())+'</h2>'+btn("courseForm",t("مادة جديدة","New course"),"plus")+'</div><div class="finder"><input class="grow" type="search" id="findCourse" placeholder="'+hint+'" aria-label="'+hint+'" value="'+esc(courseQuery)+'">'+(admin?'<select id="courseScope" aria-label="'+t("الملكية","Owner")+'"><option value="all">'+t("جميع المواد","All courses")+'</option><option value="mine" '+(onlyMine?"selected":"")+'>'+t("موادي","My courses")+'</option></select>':"")+'</div><div id="catalogRows" class="stack"></div></div>'
}
async function fetchCourses(p){
 const node=$("#catalogRows"),key=++courseRequest;
 if(!node)return;
 node.setAttribute("aria-busy","true");
 try{
  const data=await api("Courses/page?"+new URLSearchParams({page:p,q:courseQuery,mine:onlyMine}));
  if(key!==courseRequest||!node.isConnected)return;
  courseNumber=p;
  for(const c of data.items)if(!by(catalog,c.id))catalog.push(c);
  node.innerHTML=lessonCards(data.items)+campusReports.pager(data,"catalogPage:");
  observeCovers()
 }catch(e){if(node.isConnected)node.textContent=e.message}finally{if(courseRequest===key)node.removeAttribute("aria-busy")}
}
function courseImageField(c){return '<h3>'+t("غلاف المادة","Course cover")+'</h3>'+coverUI(c||{})}
function observeCovers(){
 if(demo)return;
 const observer=new IntersectionObserver(entries=>{for(const entry of entries)if(entry.isIntersecting){
  observer.unobserve(entry.target);const node=entry.target;
  fetch("/api/images/courses/"+node.dataset.coursePicture,{headers:{Authorization:"Bearer "+token}}).then(async r=>{
   if(r.status!==200)return;
   const blob=await r.blob();
   if(node.isConnected&&!node.dataset.changed)showCover(node,blob)
  }).catch(()=>{})
 }},{rootMargin:"80px"});
 document.querySelectorAll("[data-course-picture]").forEach(n=>observer.observe(n))
}
function showCover(node,file){
 const img=new Image();img.alt="";img.className="lessonCover";
 img.onload=()=>{URL.revokeObjectURL(img.src);if(node.isConnected&&!node.dataset.changed)node.replaceChildren(img)};
 img.onerror=()=>URL.revokeObjectURL(img.src);
 img.src=URL.createObjectURL(file);
}
function mountCovers(){
 if($("#catalogRows")){
  fetchCourses(courseNumber);
  const update=()=>{courseQuery=$("#findCourse").value;onlyMine=$("#courseScope")?.value==="mine";clearTimeout(courseTimer);courseTimer=setTimeout(()=>fetchCourses(1),250)};
  $("#findCourse").oninput=update;if($("#courseScope"))$("#courseScope").onchange=update
 }else observeCovers();
 const lab=$(".photoLab");if(!lab)return;
 const c=by(catalog,detail?.id)||{};
 lab.readCover=initLab(c);
 const name=lab.closest("form").elements.courseName;
 name.oninput=()=>{const frame=lab.querySelector(".frame");if(!frame.querySelector("canvas,img"))frame.innerHTML=subjectDesign({...c,courseName:name.value})}
}
async function encodeCover(form){return form.querySelector(".photoLab")?.readCover?.()}
async function storeCover(id,blob){
 try{return (await fetch("/api/images/courses/"+id,{method:blob?"PUT":"DELETE",headers:{Authorization:"Bearer "+token,...(blob?{"Content-Type":"image/jpeg"}:{})},body:blob||undefined})).ok}catch{return false}
}
function subjectDesign(s){
 if(s.picture)return '<img alt="" class="lessonCover" src="'+esc(s.picture)+'">';
 const title=s.courseName||"",kind=/أمن|تشفير|security|crypt|cyber/i.test(title)?5:/شبك|network|اتصالات|communication/i.test(title)?3:/كهرب|إلكترون|الكترون|دوائر|digital|منطق|logic|circuit/i.test(title)?4:/فيزياء|physics|موجات|wave/i.test(title)?6:/رياض|تفاضل|جبر|هندس|math|calculus|algebra/i.test(title)?1:/تراكيب|خوارزم|هياكل|بيانات|structure|algorithm|data structure/i.test(title)?2:/برمج|program|object|كود|software/i.test(title)?0:7;
 const palettes=[['#0b3437','#48dbb8','#ddfff4','#ffd290'],['#172f50','#84bfef','#e9f7ff','#ffcf83'],['#133d35','#84dbaf','#ecfff4','#ffca77'],['#263747','#7dd3fc','#e0f2fe','#fbbf24'],['#30364b','#b3bdf8','#eff2ff','#ffe79e'],['#123b36','#5eead4','#e6fffb','#fbbf24'],['#3b3024','#f0b56b','#fff3df','#f8d58b'],['#30364b','#b3bdf8','#eff2ff','#ffe79e']];
 const [bg,line,light,gold]=palettes[kind]||palettes[3];
 const path=(d,c=line,w=2,o=1)=>'<path d="'+d+'" fill="none" stroke="'+c+'" stroke-width="'+w+'" opacity="'+o+'"/>',dot=(x,y,r,c)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'"/>',rect=(x,y,w,h,r,c,b="none")=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+c+'" stroke="'+b+'" stroke-width="2"/>';
 let a=rect(0,0,600,320,0,bg);
 for(let x=0;x<=600;x+=24)for(let y=4;y<320;y+=24)a+='<g opacity=".23">'+dot(x,y,1.3,line)+'</g>';
 for(let i=0;i<4;i++)a+='<ellipse cx="300" cy="160" rx="'+(242+i*36)+'" ry="'+(118+i*24)+'" transform="rotate(-17 300 160)" fill="none" stroke="'+line+'" opacity=".18"/>';
 if(kind===0){
 a+=rect(170,58,266,195,15,bg,line)+path("M171 94H436",line,1.6)+dot(191,76,5,gold)+dot(208,76,5,line)+dot(225,76,5,light);
 for(const [x,y,w,c] of [[199,119,42,gold],[254,119,67,light],[214,142,48,line],[274,142,75,light],[228,165,62,light],[302,165,38,gold],[214,188,73,line],[199,211,30,gold]])a+=rect(x,y,w,7,3,c);
 a+=rect(356,152,123,91,13,line)+path("M399 181l-18 16 18 16m37-32 18 16-18 16m-13-39-12 46",bg,6);
 a+=rect(127,106,66,54,9,light)+path("M153 118q-7 0-7 8t-6 7q6 0 6 7t7 8m14-30q7 0 7 8t6 7q-6 0-6 7t-7 8",bg,3)
 }else if(kind===1){
 const p=(u,v)=>[300+(u-v)*23,160+(u+v)*10-55*Math.sin(u*.72)*Math.cos(v*.72)];
 for(let j=-4;j<=4;j+=.5)for(let axis=0;axis<2;axis++){
 let d="";for(let i=-4;i<=4.01;i+=.125)d+=(i===-4?"M":"L")+(axis?p(i,j):p(j,i)).map(v=>v.toFixed(1)).join(" ");
 a+=path(d,axis?light:line,axis?1.65:1.3,.86)}
 a+=path("M300 267V33m-7 9 7-9 7 9M99 245L493 73m-13-1 13 1-7 10M107 75l394 170m-6-11 6 11-13 1",gold,2.7)+dot(300,160,6,gold);
 }else if(kind===2){
 a+=path("M300 77V98H201V151M300 98H399V151M201 151V197H143V239M201 197H259V239M399 151V197H341V239M399 197H457V239",line,4);
 for(const [x,y,n] of [[300,65,8],[201,149,4],[399,149,12],[143,240,2],[259,240,6],[341,240,10],[457,240,14]])a+=dot(x,y,32,bg)+dot(x,y,27,y===65?gold:y===149?line:light)+'<text x="'+x+'" y="'+(y+8)+'" font-size="23" text-anchor="middle" font-family="monospace" font-weight="bold" fill="'+bg+'">'+n+'</text>'
 }else if(kind===3){
 a+=path("M112 112Q300 28 488 112M112 208Q300 292 488 208M112 112V208M488 112V208",line,4)+[0,1,2,3].map(i=>'<circle cx="'+(150+i*100)+'" cy="'+(160+(i%2?45:-45))+'" r="22" fill="'+bg+'" stroke="'+light+'" stroke-width="4"/>').join('')+path("M150 115L250 205 350 115 450 205",gold,3);
 }else if(kind===4){
 a+=rect(205,65,190,190,18,bg,line)+rect(245,105,110,110,8,line)+Array.from({length:4},(_,i)=>path('M'+(225+i*50)+' 65V40M'+(225+i*50)+' 255V280M205 '+(85+i*50)+'H180M395 '+(85+i*50)+'H420',gold,4)).join('')+path('M270 160h60m-30-30v60',bg,8);
 }else if(kind===5){
 a+=path("M300 52L420 98V178Q410 238 300 270Q190 238 180 178V98Z",light,5)+path("M245 160l38 38 75-82",line,9)+dot(300,160,5,gold);
 }else if(kind===6){
 a+=path("M75 160Q130 45 185 160T295 160T405 160T525 160",light,5)+path("M75 205Q130 90 185 205T295 205T405 205T525 205",line,3)+path("M300 65V255",gold,3);
 }else a+=path("M300 244Q236 205 161 221V82Q227 64 300 107Q373 64 439 82V221Q364 205 300 244V107",light,5)+[0,1,2,3].map(i=>path('M186 '+(115+i*22)+'q40-8 89 14m50 0q50-22 89-14',line,4)).join('');
 return '<svg class="lessonCover" viewBox="0 0 600 320" aria-hidden="true" direction="ltr" stroke-linecap="round" stroke-linejoin="round">'+a+'</svg>'
}

function lessonCards(items){return items.length?`<div class="lessonGrid">${items.map(c=>`<article class="lesson" data-mine="${c.mine?'yes':''}" data-entry="${esc([c.courseName,c.courseCode,c.ownerName].join(' '))}">
 <button class="lessonOpen" data-a="course:${c.id}"><div class="art" data-course-picture="${c.id}">${subjectDesign(c)}</div>
 <div class="lessonBody"><div class="between">${ccBadge(c.isActive?t("نشطة","Active"):t("موقوفة","Inactive"),c.isActive?"good":"bad")}<bdi>${esc(c.courseCode)}</bdi></div>
 <h3>${esc(c.courseName)}</h3><div class="lecturer">${icon("user-round")}${esc(c.ownerName)}</div></div></button>
 <div class="lessonEnd"><span>${icon("book-open")}${ccCount(c.count,"groups")}</span>${btn("tryCover:"+c.id,t("تعديل الغلاف","Edit cover"),"image-plus","link")}</div></article>`).join("")}</div>`:empty(t("لا توجد مواد مطابقة","No matches"))}
function coverUI(c){
 return `<div class="photoLab"><div class="frame">${subjectDesign(c)}</div><input type="file" hidden accept="image/jpeg,image/png,image/webp">
 <div class="photoButtons"><button type="button" class="ghost choose">${icon("image-plus")}${t("اختيار صورة","Choose image")}</button><button type="button" class="link erase">${t("الغلاف الافتراضي","Default cover")}</button></div>
 <small>JPG · PNG · WebP · 5 MB</small>
 <div class="adjust" hidden><div class="photoButtons"><button type="button" class="ghost fit">${t("الصورة كاملة","Fit")}</button><button type="button" class="ghost fill">${t("ملء الغلاف","Fill")}</button><button type="button" class="ghost rotate">${icon("refresh-cw")}${t("تدوير","Rotate")}</button></div>
 <label>${t("التكبير","Zoom")}<input type="range" min="1" max="4" value="1" step=".01" dir="ltr"></label><small>${t("اسحب الصورة داخل الإطار لضبط موضعها.","Drag the image to reposition it.")}</small></div>
 <p role="status"></p></div>`
}
function initLab(c){
 const host=$(".photoLab"),q=k=>host.querySelector(k),file=q("input"),frame=q(".frame"),zoom=q('[type=range]'),cv=document.createElement('canvas'),key=String(c.id);
 cv.width=1200;cv.height=640;const ctx=cv.getContext("2d");
 let rotation=0,bmp,fit=true,x=0,y=0,start,seq=0,changed=false;
 function paint(){
  const w=cv.width,h=cv.height,bw=rotation%2?bmp.height:bmp.width,bh=rotation%2?bmp.width:bmp.height;
  const r=(fit?Math.min:Math.max)(w/bw,h/bh)*+zoom.value,W=bw*r,H=bh*r;
  const limit=(v,n)=>Math.min(n,Math.max(-n,v));x=limit(x,Math.max(0,W-w)/2);y=limit(y,Math.max(0,H-h)/2);
  ctx.fillStyle='#edf1f3';ctx.fillRect(0,0,w,h);ctx.imageSmoothingQuality='high';ctx.imageSmoothingQuality="high";
  ctx.save();ctx.translate(w/2+x,h/2+y);ctx.rotate(rotation*Math.PI/2);
  ctx.drawImage(bmp,-bmp.width*r/2,-bmp.height*r/2,bmp.width*r,bmp.height*r);ctx.restore();
  q('.fit').setAttribute("aria-pressed",fit);q('.fill').setAttribute("aria-pressed",!fit)
 }
 function reset(v){fit=v;x=y=0;zoom.value=1;paint()}
 q('.choose').onclick=()=>file.click();q('.erase').onclick=()=>{seq++;const saveBtn=host.closest("form")?.querySelector("[type=submit]")||$("#applyShot");if(saveBtn)saveBtn.disabled=false;changed=true;bmp?.close();bmp=null;file.value="";frame.dataset.changed="remove";if(c.sectionNumber!=null&&c.courseId){delete frame.dataset.changed;readImage(frame,"/api/images/courses/"+c.courseId)}frame.innerHTML=subjectDesign({courseName:host.closest("form")?.elements.courseName?.value||c.courseName,courseId:c.sectionNumber?c.courseId:undefined});q('.adjust').hidden=true;q('p').textContent=""};
 file.onchange=async()=>{
 const f=file.files[0];if(!f)return;file.value="";const n=++seq;
 const submit=host.closest("form")?.querySelector("[type=submit]")||$("#applyShot");
 if(submit)submit.disabled=true;
 try{
 if(!['image/jpeg','image/png','image/webp'].includes(f.type)||f.size>5242880)throw Error();
 let next;
 if(typeof createImageBitmap==="function"){next=await createImageBitmap(f,{imageOrientation:"from-image"})}
 else{const img=new Image();const url=URL.createObjectURL(f);try{img.src=url;await img.decode();next=img;next.close=()=>{}}finally{URL.revokeObjectURL(url)}}if(n!==seq){next.close();return}
 bmp?.close();bmp=next;rotation=0;changed=true;frame.dataset.changed="upload";frame.replaceChildren(cv);q('.adjust').hidden=false;q('p').textContent="";reset(true)
 }catch{q("p").textContent=t("تعذّر قراءة الصورة. اختر ملفًا صالحًا بحجم 5 ميغابايت أو أقل.","Choose a valid image up to 5 MB.")}finally{if(n===seq&&submit)submit.disabled=false}};
 q(".rotate").onclick=()=>{rotation=(rotation+1)%4;reset(fit)};
 q('.fit').onclick=()=>reset(true);q('.fill').onclick=()=>reset(false);zoom.oninput=paint;
 cv.onpointerdown=e=>{cv.setPointerCapture(e.pointerId);start=[e.clientX,e.clientY,x,y]};
 cv.onpointermove=e=>{if(!start)return;const k=cv.width/cv.getBoundingClientRect().width;x=start[2]+(e.clientX-start[0])*k;y=start[3]+(e.clientY-start[1])*k;paint()};
 cv.onlostpointercapture=()=>start=null;
 if(c.id)readImage(frame,c.sectionNumber!=null?imageRoute(c.id):"/api/images/courses/"+c.id);
 return async()=>{
  if(!changed)return undefined;
  if(!bmp)return null;
  const blob=await new Promise(resolve=>cv.toBlob(resolve,"image/jpeg",.91));
  if(!blob||blob.size>2097152)throw Error(t("تعذّر تجهيز الصورة.","Could not prepare image."));
  return blob
 };
}

async function readImage(frame,url){
 try{
  const r=await fetch(url,{headers:{Authorization:"Bearer "+token}});
  if(r.status===200)showCover(frame,await r.blob());
 }catch{/* Keep the generated cover if unavailable. */}
}
function labPage(c,section=false){
 if(!c)return;
 openScreen(t("تعديل الغلاف","Edit cover"),'<h3>'+esc(c.courseName)+'</h3>'+coverUI(c)+'<button class="btn" type="button" id="applyShot">'+save()+'</button>');
 const read=initLab(c),button=$("#applyShot");
 button.onclick=async()=>{
  button.disabled=true;
  try{
   const blob=await read();
   if(blob!==undefined){
    const ok=section?(await fetch(imageRoute(c.id),{method:blob?"PUT":"DELETE",headers:{Authorization:"Bearer "+token,...(blob?{"Content-Type":"image/jpeg"}:{})},body:blob||undefined})).ok:await storeCover(c.id,blob);
    if(!ok)throw Error(t("تعذّر حفظ الغلاف.","Could not save cover."));
   }
   if(!button.isConnected)return;
   window.addEventListener("popstate",()=>load(),{once:true});backScreen(true);
  }catch(e){button.disabled=false;error(e)}
 }
}
