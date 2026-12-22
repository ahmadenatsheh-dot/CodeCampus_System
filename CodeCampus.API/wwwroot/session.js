"use strict";
// randomUUID is unavailable on ordinary HTTP LAN addresses; getRandomValues is supported there.
function signalUuid(){
 if(typeof crypto.randomUUID === "function")return crypto.randomUUID();
 const b=crypto.getRandomValues(new Uint8Array(16));b[6]=(b[6]&15)|64;b[8]=(b[8]&63)|128;
 const h=Array.from(b,v=>v.toString(16).padStart(2,"0")).join("");
 return h.slice(0,8)+"-"+h.slice(8,12)+"-"+h.slice(12,16)+"-"+h.slice(16,20)+"-"+h.slice(20);
}
// The server owns the decision. Serialize signals after outstanding saves in this attempt.
function recordSignal(type) {
 const x=examSession;
 if(!x||x.finishing)return;
 flush(x);
 const eventKey=signalUuid();
 x.signals??=new Map();x.signals.set(eventKey,type);sendSignal(x,eventKey,type)
}
function sendSignal(x,eventKey,type){
 x.queue=x.queue.then(async()=>{
   for(let retry=0;retry<4&&x===examSession;retry++){
     try{
       for(const id of [...x.failed]){
         try{const savedAnswer=await api("StudentAnswer",{revision:x.revisions.get(id)||0,examAttemptId:x.a.id,questionId:id,selectedAnswer:x.values.get(id)});x.revisions.set(id,savedAnswer.revision);x.failed.delete(id);persistQueue(x)}catch{}
       }
       const result=await api("ExamAttempt/"+x.a.id+"/violation",{type,eventKey});
       x.signals.delete(eventKey);if(x===examSession&&result.isSubmitted){
         clearTimeout(x.delay);clearInterval(x.timer);discardQueue();examSession=null;clearScreens();
         clearTimeout(notice);$("#toast").textContent="";$("#toast").className="";
         root.innerHTML='<section class="endNotice" role="status"><h1>'+t("راجع مدرس المساق","Contact your course instructor")+'</h1></section>';
         document.title="CodeCampus";
       }
       return;
     }catch{await new Promise(r=>setTimeout(r,500*(retry+1)))}
   }
   if(x===examSession&&x.signals.has(eventKey)&&utc(x.a.expiresAt)>now()){
      setTimeout(()=>{if(x===examSession&&x.signals.has(eventKey))sendSignal(x,eventKey,type)},5000)
   }
 })
}
const clipType="application/x-codecampus-selection";
function editorClipboard(ev){
 const x=examSession;if(!x)return;
 const editor=ev.target.id==="answer"?ev.target:null;
 const key=x.a.id+"-"+x.qs[x.i].id;
 ev.preventDefault();
 if(editor&&ev.clipboardData){
  if(ev.type==="paste"){
    const text=ev.clipboardData.getData("text/plain");
    if(x.clip?.key===key&&x.clip.text===text.replace(/\r\n/g,"\n")&&x.clip.nonce===ev.clipboardData.getData(clipType)){
      editor.setRangeText(x.clip.text,editor.selectionStart,editor.selectionEnd,"end");
      editor.dispatchEvent(new Event("input",{bubbles:true}));return;
    }
  }else{
    const text=editor.value.slice(editor.selectionStart,editor.selectionEnd);
    if(!text)return;
    x.clip={text,key,nonce:signalUuid()};
    ev.clipboardData.setData("text/plain",text);ev.clipboardData.setData(clipType,x.clip.nonce);
    if(ev.type==="cut"){editor.setRangeText("",editor.selectionStart,editor.selectionEnd,"end");editor.dispatchEvent(new Event("input",{bubbles:true}))}
    return;
  }
 }
 recordSignal(2);
}
for(const k of ["copy","cut","paste"])document.addEventListener(k,editorClipboard,true);
document.addEventListener("drop",e=>{if(examSession){e.preventDefault();recordSignal(2)}},true);
document.addEventListener("dragstart",e=>{if(examSession)e.preventDefault()});
document.addEventListener("contextmenu",e=>{if(examSession&&e.target.id!=="answer")e.preventDefault()});
document.addEventListener("visibilitychange",()=>{if(document.hidden&&examSession)recordSignal(3)});
document.addEventListener("keyup",ev=>{if(ev.key==="PrintScreen")recordSignal(1)});
function blockedLabel(){return t("الحساب محظور. راجع إدارة المنصة.","Your account is suspended. Contact the administrator.")}
function publicationChanged(next, current) {
 const known = new Map(current.map(item => [item.id, item]));
 return next.length !== current.length || next.some(item => {
   const old = known.get(item.id);
   return !old || old.status !== item.status || old.publishAt !== item.publishAt ||
     old.title !== item.title || old.startTime !== item.startTime || old.dueAt !== item.dueAt;
 });
}
function checkSession(){
 if(token && me && !demo && !document.hidden)api("Auth/session").then(async()=>{
   if(!examSession&&!activeScreen()&&!detail&&["home","exams","homework","sections","results","calendar"].includes(page)){
     const term=await api("Semester/active");
     if(me&&!examSession&&term.id!==sem?.id)await load();
     else if(student&&!examSession&&!activeScreen()&&!detail){
       const key=request;
       const [tests,tasks]=await Promise.all([api("Exam"),api("coursework")]);
       if(key===request&&!examSession&&!activeScreen()&&!detail&&student){
         const nextExams=tests.filter(e=>by(sections,e.sectionId)||attempts.some(a=>a.examId===e.id&&!a.isSubmitted));
         const nextTasks=tasks.filter(h=>by(sections,h.sectionId));
         if(publicationChanged(nextExams,exams)||publicationChanged(nextTasks,homework))await load(true);
       }
     }
   }
 }).catch(()=>{});
}
setInterval(()=>{if(examSession)checkSession()},7000);
setInterval(()=>{if(!examSession)checkSession()},60000);
document.addEventListener("visibilitychange",()=>{if(!document.hidden)checkSession()});
function prettyAnswer(v){
 if(typeof v==='boolean'||/^(true|false)$/i.test(v))return String(v).toLowerCase()==="true"?t("صح","True"):t("خطأ","False");
 return esc(v??"—")
}
function discardQueue(){
 try{for(const k of Object.keys(sessionStorage))if(k.startsWith("cc-pending:"))sessionStorage.removeItem(k)}catch{}
}
function persistQueue(x){
 if(examSession!==x)return;
 const entries=[...new Set([...x.failed,...x.pending.keys(),x.dirty])].filter(Boolean).map(id=>[id,x.values.get(id),x.revisions.get(id)||0]);
 try{if(entries.length)sessionStorage.setItem(x.store,JSON.stringify(entries));else sessionStorage.removeItem(x.store)}catch{}
}
function restoreQueue(x){
 x.store="cc-pending:"+me.email+":"+x.a.id;
 if(now()>=utc(x.a.expiresAt)){discardQueue();return}
 let data=[];
 try{data=JSON.parse(sessionStorage.getItem(x.store)||"[]")}catch{}
 if(Array.isArray(data))for(const [id,value,rev] of data){
  if(x.qs.some(q=>q.id===id)&&typeof value==="string"&&(x.revisions.get(id)||0)===rev){
   x.values.set(id,value);x.failed.add(id)
  }
 }
 persistQueue(x);retryAnswers()
}
async function retryAnswers(){
 const x=examSession;if(!x||x.finishing||x.retrying||!x.failed.size||!navigator.onLine)return;
 if(now()>=utc(x.a.expiresAt)){discardQueue();return}
 x.retrying=true;
 try{
  const info=await api("ExamAttempt/"+x.a.id);
  if(examSession!==x||info.isSubmitted||utc(info.expiresAt)<=now())return;
  for(const id of [...x.failed])if(!x.pending.has(id))queueSave(x,id)
 }catch{if(x===examSession)scheduleRetry(x)}finally{x.retrying=false}
}
function scheduleRetry(x){
 clearTimeout(x.retry);x.delayMs=Math.min((x.delayMs||500)*2,30000);
 x.retry=setTimeout(()=>{if(x===examSession)retryAnswers()},x.delayMs)
}
window.addEventListener("online",retryAnswers);
window.addEventListener("pagehide",()=>{if(examSession)persistQueue(examSession)});
function countAnswered(){
 const x=examSession;if(!x||!$("#answeredCount"))return;
 const answered=x.qs.filter(q=>x.values.get(q.id)?.trim()).length;
 $("#answeredCount").textContent=t("تمت الإجابة عن ","Answered ")+answered+" / "+x.qs.length
}
setInterval(()=>{if(examSession&&!document.hidden)api("ExamAttempt/"+examSession.a.id+"/pulse",{}).catch(()=>{})},30000);
