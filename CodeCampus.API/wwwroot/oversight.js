"use strict";
window.campusAdmin=(()=>{
 let q="",role="0",state="all",cursors=[0],timer,seq=0;
 function reset(){q="";role="0";state="all";cursors=[0];clearTimeout(timer);seq++}
 const roles=()=>[t("كل الأدوار","All roles"),t("مسؤول","Admin"),t("طالب","Student"),t("مدرّس","Instructor")];
 const statusLabel=x=>x.blocked?t("محظور","Blocked"):x.isActive?t("نشط","Active"):t("غير مفعّل","Inactive");
 const accountState=x=>ccBadge(statusLabel(x),x.blocked?"bad":x.isActive?"good":"idle");
 const bar=()=>'<div class="adminBar" role="search"><input type="search" id="adminLookup" dir="auto" maxlength="100" aria-label="'+t("بحث المستخدمين","Search users")+'" placeholder="'+t("الاسم أو البريد أو الرقم الجامعي / الوظيفي","Name, email or academic / staff number")+'" value="'+esc(q)+'">'+select("filterRole",t("الدور","Role"),roles().map((r,i)=>[i,r]))+select("filterState",t("الحالة","Status"),[["all",t("كل الحالات","Any status")],["active",t("نشط","Active")],["blocked",t("محظور","Blocked")]])+btn("audit:find",t("بحث","Search"))+'</div>';
 const directory=()=>'<div class="directory stack" aria-live="polite"></div>';
 const cell=(title,sub="")=>'<span><bdi>'+esc(title)+'</bdi><small><bdi>'+esc(sub)+'</bdi></small></span>';
 function mount(){
  const input=$("#adminLookup"),r=$("[name=filterRole]"),s=$("[name=filterState]");
  r.value=role;s.value=state;
  const update=()=>{q=input.value;role=r.value;state=s.value;cursors=[0];seq++;clearTimeout(timer);timer=setTimeout(find,250)};
  input.oninput=r.onchange=s.onchange=update;
  input.onkeydown=e=>{if(e.key==="Enter"){clearTimeout(timer);find()}};
  if($(".directory"))find()
 }
 async function find(){
  clearTimeout(timer);
  const ticket=++seq;
  if(!$(".directory")){
    const input=$("#adminLookup"),focused=document.activeElement===input;
    campusReports.screen(t("دليل الحسابات","Directory"),directory(),find,false);
    if(focused)input.focus({preventScroll:true})
  }
  const node=$(".directory");if(!node)return;
  node.setAttribute("aria-busy","true");
  try{
    const data=await api("oversight/users?"+new URLSearchParams({q:q.trim(),role,state,after:cursors.at(-1)}));
    if(ticket!==seq||!node.isConnected)return;
    const rows=data.items.map(x=>'<button class="recordRow" data-a="audit:user:'+x.id+'">'+cell(x.fullName,x.email)+cell(roles()[x.role],x.number||"—")+accountState(x)+'</button>').join("");
    node.innerHTML='<div class="between wrap"><h3>'+t("الحسابات","Accounts")+'</h3><small>'+t("ابحث ببداية الاسم أو البريد أو الرقم","Search by name, email or number prefix")+'</small></div><div class="reportTable">'+(rows||empty(t("لا توجد حسابات مطابقة","No matching accounts")))+'</div>'+campusReports.pager({...data,page:cursors.length},"audit:cursor:");
    node.dataset.last=data.items.at(-1)?.id||0;
  }catch(e){if(ticket===seq)node.textContent=e.message}finally{if(ticket===seq)node.removeAttribute("aria-busy")}
 }
 function line(tab,x,studentRecord){
  const {stamp,fmtScore}=campusReports;
  const context=x.courseName+" · "+t("شعبة ","Section ")+x.sectionNumber;
  let html,action="";
  if(tab==="courses")return `<div class="ccSubjectLine"><span class="ccSymbol">${icon("book-open")}</span><strong dir="auto">${esc(x.courseName)}</strong><bdi>${esc(x.courseCode)}</bdi>${ccBadge(x.isActive?t("نشطة","Active"):t("موقوفة","Inactive"),x.isActive?"good":"bad")}</div>`;
  else if(tab==="history"){
    const labels={permanent:t("حظر دائم","Permanent ban"),temporary:t("حظر مؤقت","Temporary ban"),restore:t("فك الحظر","Restored"),expired:t("انتهاء الحظر","Ban expired")};
    html='<span>'+ccBadge(labels[x.action]||x.action,["permanent","temporary"].includes(x.action)?"bad":"good")+'<small>'+esc(x.actor)+'</small></span>'+cell(x.reason,x.until?stamp(x.until):"")+cell(stamp(x.occurredAt));
  }else if(tab==="sections"){html=cell(context,x.courseCode)+cell(date(x.year))+cell(t("النتائج","Results"));action="section:"+x.id}
  else if(tab==="exams"){html=cell(x.title,context)+(studentRecord?cell(stamp(x.startTime),fmtScore(x.score)):'<span>'+ccExamState(x)+'<small>'+stamp(x.startTime)+'</small></span>')+cell(t("معاينة","Preview"));action="preview:"+x.id}
  else if(tab==="work"){html=cell(x.title,context)+cell(stamp(x.dueAt),studentRecord?fmtScore(x.submission?.score):"")+cell(x.submission?t("عرض التسليم","View submission"):t("عرض الواجب","View assignment"));action=x.submission?"submission:"+x.submission.id:"assignment:"+x.id}
  else{html=cell(x.title,stamp(x.startedAt))+cell(t("محاولة ","Attempt ")+x.attemptNumber,t("المخالفات ","Events ")+x.violationCount)+cell(fmtScore(x.totalScore));action="attempt:"+x.id}
  return action?'<button class="recordRow" data-a="report:'+action+'">'+html+'</button>':'<div class="recordRow">'+html+'</div>'
 }
 async function profile(id,tab="courses",p=1,replace=false){
  clearTimeout(timer);const ticket=++seq;
  const path="oversight/users/"+id;
  const [{person:x},data]=await Promise.all([api(path),tab==="access"?null:api(path+"/"+tab+"?page="+p)]);
  if(ticket!==seq||!admin)return;
  const learner=x.role===2;
  const tabs={courses:t("المواد","Courses"),sections:t("الشعب","Sections"),exams:t("الامتحانات","Exams"),work:t("الواجبات","Assignments"),...(learner?{attempts:t("المحاولات","Attempts"),events:t("المخالفات","Events")} : {}),history:t("سجل التدقيق","Audit log"),access:x.blocked?t("فك الحظر","Restore access"):t("حظر الحساب","Suspend")};
  const prefix="audit:tab:"+id+":";
  const meta=(label,value)=>`<div><small>${label}</small><bdi>${esc(value||"—")}</bdi></div>`;
  const access=btn(prefix+"access:1",tabs.access,x.blocked?"shield-check":"lock","ccAccess "+(x.blocked?"cc-good":"cc-bad"));
  const nav=Object.entries(tabs).filter(([k])=>k!=="access").map(([k,label])=>
    `<button type="button" data-a="${prefix+k}:1" aria-pressed="${tab===k}">${label}</button>`).join("");
  let html=`<div class="stack auditProfile" data-user="${id}" data-tab="${tab}" data-p="${p}">
   <section class="ccPerson">
    <div class="ccPersonHead">
     <span class="ccSymbol">${icon(learner?"graduation-cap":"user-round")}</span>
     <div class="ccContact"><div><strong>${roles()[x.role]}</strong>${accountState(x)}</div><bdi dir="ltr">${esc(x.email)}</bdi></div>
     ${access}
    </div>
    <div class="ccPersonData">${meta(learner?t("الرقم الجامعي","Student number"):t("الرقم الوظيفي","Staff number"),x.number)}
    ${meta(t("تاريخ الانضمام","Joined"),date(x.createdAt))}
    ${x.blocked?meta(t("انتهاء الحظر","Suspension ends"),x.suspendedUntil?campusReports.stamp(x.suspendedUntil):t("دائم","Permanent")):""}</div>
   </section>
   <div class="ccAccountNav" role="group" aria-label="${t("سجلات الحساب","Account records")}">${nav}</div>
   `;
  if(tab==="access"){
    const choice=(key,title,caption)=>`<label class="accessChoice"><input type="radio" name="action" value="${key}" ${key==="temporary"?"checked":""}><span><strong>${title}</strong><small>${caption}</small></span></label>`;
    const options=x.blocked?'<input type="hidden" name="action" value="restore">':
      `<fieldset><legend>${t("مدة الحظر","Suspension period")}</legend><div class="accessOptions">
      ${choice("temporary",t("مؤقت","Temporary"),t("يُرفع تلقائيًا في الموعد المحدد","Ends at the selected time"))}
      ${choice("permanent",t("دائم","Permanent"),t("يستمر حتى يرفعه مسؤول","Until an admin restores access"))}
      </div></fieldset>
      <label class="accessUntil">${t("تاريخ ووقت انتهاء الحظر","Suspension ends")}<input type="datetime-local" name="until" dir="ltr" required></label>`;
    const content=`<h3>${icon(x.blocked?"shield-check":"lock")}${tabs.access}</h3>${options}
      <label>${x.blocked?t("سبب رفع الحظر","Reason for restoring access"):t("سبب الحظر","Reason for suspension")}
      <textarea required maxlength="500" name="reason" dir="auto" placeholder="${t("اكتب سبب الإجراء ليظهر في سجل التدقيق","Explain this action for the audit log")}"></textarea></label>
      ${x.blocked?"":`<p class="accessNote">${t("سيُسجَّل خروج المستخدم من جميع الأجهزة، وستُسلَّم محاولات الامتحان المفتوحة بآخر إجابات محفوظة.","All sessions will end and open attempts will be submitted with saved answers.")}</p>`}`;
    html+='<section class="accessBox '+(x.blocked?'cc-good':'cc-bad')+'">'+formPage("access:"+id,content,x.blocked?t("تأكيد رفع الحظر","Restore access"):t("تأكيد الحظر","Confirm suspension"))+'</section>';
  }else html+='<div class="reportTable">'+(data.items.map(v=>line(tab,v,learner)).join("")||empty(t("لا توجد سجلات","No records")))+'</div>'+campusReports.pager(data,prefix+tab+":");
  campusReports.screen(x.fullName,html+"</div>",r=>profile(id,tab,p,r),replace);
  const until=$(".accessBox [name=until]");
  if(until){
    const sync=()=>{
      until.closest("label").hidden=until.disabled=until.form.elements.action.value==="permanent";
      const next=new Date(Date.now()+60000);
      until.min=new Date(next-next.getTimezoneOffset()*60000).toISOString().slice(0,16);
    };
    until.form.addEventListener("change",sync);
    sync();
  }
 }
 async function save(id,d){
  const until=d.action==="temporary"?new Date(d.until).toISOString():null;
  const result=await api("oversight/users/"+id+"/access",{action:d.action,until,reason:d.reason});
  if(result.self)return logout();
  await profile(id,"history",1,true);toast(t("تم تحديث الحساب","Account updated"))
 }
 function restore(node){const x=node.querySelector(".auditProfile");if(x&&x.dataset.tab!=="access")profile(x.dataset.user,x.dataset.tab,x.dataset.p,true).catch(error);else if(node.querySelector(".directory"))find()}
 function action(key){
  const [,k,id,tab,p]=key.split(":");
  if(k==="user")return profile(id);
  if(k==="tab")return profile(id,tab,p,true);
  if(k==="cursor"){if(+id>cursors.length)cursors.push(+$(".directory").dataset.last);else cursors.pop();scrollTo(0,0)}
  return find()
 }
 return {bar,directory,reset,mount,action,save,restore}
})();
