"use strict";
window.campusReports=(()=>{
 const fmtScore=v=>v==null?"—":String(Math.round(v*100)/100);
 const percent=x=>x==null?"—":fmtScore(x)+"%";
 const stamp=x=>date(x)+" · "+time(x);
 const pager=(data,prefix)=>data.page===1&&!data.more?"":'<div class="between wrap pager">'+(data.page>1?btn(prefix+(data.page-1),t("السابق","Previous"),"","ghost"):"<span></span>")+"<small>"+t("صفحة ","Page ")+data.page+"</small>"+(data.more?btn(prefix+(data.page+1),t("التالي","Next"),"","ghost"):"<span></span>")+"</div>";
 const metric=(label,v)=>'<div><small>'+label+'</small><bdi>'+esc(v)+'</bdi></div>';
 const signalLabels=()=>["",t("لقطة شاشة","Screenshot"),t("نسخ أو لصق خارجي","Clipboard"),t("مغادرة التبويب","Tab exit")];
 function sectionPicker(){
  // Group only the sections returned by the role-scoped workspace API.
  const courses=new Map();
  for(const s of sections){
   if(!courses.has(s.courseId))courses.set(s.courseId,{id:s.courseId,courseName:s.courseName,courseCode:s.courseCode,ownerName:s.courseOwnerName||s.ownerName||s.instructorName});
  }
  return courses.size ? teachingPicker([...courses.values()]) : empty(t("لا توجد شعب لعرض نتائجها","No sections with results"));
 }
 function screen(title,content,refresh,replace){
  const node=activeScreen();
  if(replace&&node){node.querySelector(".activityBody").innerHTML="<h2>"+esc(title)+"</h2>"+content+'<div class="err" role="alert"></div>'}
  else openScreen(title,content);
  if(activeScreen())activeScreen().refreshView=refresh;
 }
 async function roster(id,p){
  const data=demo?{items:window.sampleMembers,page:1}:await api("reports/sections/"+id+"/roster?page="+p);
  return '<div class="stack rosterList">'+(data.items.map(x=>'<div class="between row"><div class="grow"><b>'+esc(x.studentFullName)+'</b><p>'+esc(x.studentEmail)+'</p></div>'+sq("remove:"+x.id,"user-minus",t("إزالة","Remove"))+'</div>').join("")||empty(t("لا يوجد طلاب بعد","No students yet")))+pager(data,"report:roster:"+id+":")+'</div>'
 }
 async function list(kind,id,p=1,summary=true){
  const {section:s,data,statistics:stats,pending}=await api("reports/"+kind+"/"+id+"?page="+p+(kind!=="section"&&detail?.kind==="scope"?"&scopeId="+detail.id:""));
  const m=stats||{};
  const section=kind==="section",avg=Math.max(0,Math.min(100,Number(m.average)||0));
  const header=summary?`<div class="statsBox">
   <div class="statsCourse">${icon("book-open")}${compactScope(s)}</div>
   <div class="statsLine"><div class="avgBlock"><div class="avgCircle" style="--value:${avg}%"><bdi dir="ltr">${percent(m.average)}</bdi></div>
   <strong>${section?t("متوسط الشعبة","Section average"):t("متوسط العلامات","Average score")}</strong>
   ${section||m.mean==null?"":'<bdi dir="ltr">'+fmtScore(m.mean)+' / '+fmtScore(m.points)+'</bdi>'}</div>
   <div class="rangeBlock">
   ${metric(t("أعلى علامة","Highest score"),section?percent(m.high):fmtScore(m.highest))}
   ${metric(t("أدنى علامة","Lowest score"),section?percent(m.low):fmtScore(m.lowest))}
   </div></div>
   <div class="reviewCounts">
   ${metric(t("الطلاب المشاركون","Participants"),m.learners||0)}
   ${metric(t("تسليمات مصحّحة","Graded submissions"),(m.graded||0)+" / "+(m.count||0))}
   ${metric(t("بانتظار التصحيح","Pending review"),pending??((m.count||0)-(m.graded||0)))}
   </div></div><small>${t("يعتمد المتوسط على أفضل تسليم مصحّح لكل طالب في كل نشاط.","The average uses each student’s best graded submission per activity.")}</small>`:'<h3>'+t("التسليمات","Submissions")+" · "+(m.count||0)+'</h3>';
  return '<div class="stack reportList" data-kind="'+kind+'" data-parent="'+id+'" data-p="'+p+'" data-stats="'+Number(summary)+'">'+header+
  '<div class="reportTable">'+(data.items.map(x=>'<button class="recordRow" data-a="report:'+(x.exam?"attempt":"submission")+':'+x.id+'"><span><b dir="auto">'+esc(x.fullName)+'</b><small dir="ltr">'+esc(x.email)+'</small></span><span>'+esc(x.title)+'<small>'+(x.exam?t("محاولة ","Attempt ")+x.number+" · "+t("المخالفات ","Events ")+x.violationCount:t("واجب","Assignment"))+'</small></span><span class="recordGrade"><bdi dir="ltr">'+fmtScore(x.score)+" / "+fmtScore(x.points)+'</bdi><small>'+(x.manuallyAdjusted?t("معدلة","Adjusted"):x.score==null?t("بانتظار التصحيح","Pending"):percent(100*x.score/x.points))+'</small></span></button>').join("")||empty(t("لا توجد تسليمات بعد","No submissions yet")))+'</div>'+pager(data,"report:page:"+id+":")+'</div>'
 }
 async function restore(node){
  const record=node.querySelector(".reportList");
  if(!record)return;
  const {kind,parent,p,stats}=record.dataset;
  try{const html=await list(kind,parent,p,stats==="1");if(record.isConnected)record.outerHTML=html}catch(e){if(record.isConnected)error(e)}
 }
 async function overview(kind,id,replace=false){
  const html=await list(kind,id);
  screen(t("النتائج والإحصائيات","Results and statistics"),html,r=>overview(kind,id,r),replace);
 }
 function markForm(a,kind){
  return formPage(kind+":"+a.id,field("score",t("العلامة من ","Score out of ")+fmtScore(a.points),"number",a.score??a.totalScore??"",'step="any" min="0" max="'+Number(a.points)+'"')+(kind==="workMark"?'<input type="hidden" name="parent" value="'+a.assignmentId+'">':""),t("حفظ العلامة","Save grade"))
 }
 const identity=a=>'<div class="between wrap"><div><h3>'+esc(a.fullName)+'</h3><p dir="ltr">'+esc(a.email)+'</p></div><bdi class="badge" dir="ltr">'+fmtScore(a.score??a.totalScore)+' / '+fmtScore(a.points)+'</bdi></div>';
 async function attempt(id,replace=false,p=1){
  const {item:a,events}=await api("reports/attempts/"+id+"/detail?page="+p);
  const [qs,responses]=await Promise.all([api("Question/exam/"+a.examId),api("StudentAnswer/attempt/"+id)]);
  const answers=new Map(responses.map(x=>[x.questionId,x]));
  const labels=signalLabels();
  const duration=a.submittedAt?Math.round((utc(a.submittedAt)-utc(a.startedAt))/1000):null;
  const fact=(label,val)=>'<div><small>'+label+'</small><bdi>'+val+'</bdi></div>';
  let body=`<div class="attemptWho"><div><h3>${esc(a.fullName)}</h3><bdi dir="ltr">${esc(a.email)}</bdi></div><div><small>${t("العلامة النهائية","Final grade")}</small><br><strong dir="ltr">${fmtScore(a.totalScore)} / ${a.points}</strong></div></div><div class="attemptFacts">
  ${fact(t("رقم المحاولة","Attempt"),a.attemptNumber)}
  ${fact(t("بداية المحاولة","Started"),stamp(a.startedAt))}
  ${fact(t("وقت التسليم","Submitted"),a.submittedAt?stamp(a.submittedAt):t("لم تُسلّم","Not submitted"))}
  ${duration>0?fact(t("المدة المستغرقة","Time spent"),Math.floor(duration/60)+t(" د "," min ")+duration%60+t(" ث"," s")):""}</div>`;
  let controls="";
  if(a.isSubmitted)controls+=pane(t("تعديل العلامة النهائية","Adjust final score"),markForm(a,"totalMark")+'<small>'+t("تعديل مفتاح الإجابة لاحقاً يعيد حساب المجموع من درجات الأسئلة.","Changing the answer key later recalculates the total from question scores.")+'</small>');
  controls+=pane(t("سجل المخالفات","Proctoring log"),'<div class="metrics">'+metric(t("المجموع","Total"),a.violationCount)+metric(labels[1],a.screenshotViolations)+metric(labels[2],a.copyPasteViolations)+metric(labels[3],a.tabExitViolations)+metric(t("الحد","Limit"),a.maxAllowedViolations??"—")+'</div>'+events.items.map(x=>'<div class="between wrap"><b>'+labels[x.kind]+'</b><small>'+stamp(x.occurredAt)+'</small></div>').join("")+pager(events,"report:logs:"+id+":"));
  body+='<h3>'+t("الإجابات","Responses")+'</h3>'+qs.map((q,i)=>{
   const x=answers.get(q.id);
   return '<section class="answerPanel stack"><div class="between wrap"><b>'+t("سؤال ","Question ")+(i+1)+'</b><bdi dir="ltr">'+fmtScore(x?x.earnedMarks:0)+' / '+q.marks+'</bdi></div><p dir="auto">'+esc(q.questionText)+'</p><div class="answerPair"><div><small>'+t("إجابة الطالب","Student answer")+'</small><pre dir="auto">'+prettyAnswer(x?.selectedAnswer??t("دون إجابة","No answer"))+'</pre></div><div><small>'+t("الإجابة النموذجية","Model answer")+'</small><pre dir="auto">'+prettyAnswer(q.correctAnswer)+'</pre></div></div>'+(q.questionType===3&&x&&a.isSubmitted?formPage("codeMark:"+x.id,field("score",t("درجة السؤال","Question score"),"number",x.earnedMarks??"",'min="0" step="any" max="'+q.marks+'"')+'<input type="hidden" name="parent" value="'+id+'">'):"")+'</section>'
  }).join("");
  body+=controls+await historyList("attempt",id);screen(a.title,body,r=>attempt(id,r,p),replace)
 }
 async function submission(id,replace=false){
  const a=await api("reports/submissions/"+id+"/detail");
  screen(a.title,identity(a)+'<p>'+stamp(a.submittedAt)+'</p>'+pane(t("إجابة الطالب","Student response"),(a.answer?'<pre dir="auto">'+esc(a.answer)+'</pre>':"")+(a.hasFile?btn("pdf:"+a.assignmentId+":"+a.id,t("تنزيل الملف","Download PDF"),"","ghost"):""))+markForm(a,"workMark")+await historyList("submission",id),r=>submission(id,r),replace)
 }
 async function preview(kind,id,replace=false){
  if(kind==="preview"){
   const [e,qs]=await Promise.all([api("Exam/"+id),api("Question/exam/"+id)]);
   let body=`<div class="archIntro"><span>${icon("clipboard-list")}${t("عدد الأسئلة","Questions")} <bdi>${qs.length}</bdi></span><span>${esc(e.durationInMinutes)} ${t("دقيقة","min")}</span>${btn("report:exam:"+id,t("نتائج الامتحان","Exam results"),"chart-no-axes-column","ghost")}</div>`;
   body+=qs.map((q,i)=>{
    const choices=q.questionType===1?options(q):q.questionType===2?["true","false"]:[];
    return `<article class="examReview"><div class="between wrap"><small>${t("السؤال ","Question ")}${i+1}</small><bdi>${t("العلامة ","Points ")}${q.marks}</bdi></div>
    <h3 dir="auto">${esc(q.questionText)}</h3>${q.starterCode?'<pre dir="ltr">'+esc(q.starterCode)+'</pre>':""}
    <div class="archOptions">${choices.map(o=>`<div class="${String(o)===String(q.correctAnswer)?"rightChoice":""}"><bdi>${prettyAnswer(o)}</bdi>${String(o)===String(q.correctAnswer)?icon("check")+t("صحيحة","Correct"):""}</div>`).join("")}</div>
    ${choices.includes(String(q.correctAnswer))?"":'<h4>'+t("الإجابة النموذجية","Model answer")+'</h4><pre dir="auto">'+prettyAnswer(q.correctAnswer)+'</pre>'}</article>`
   }).join("");
   screen(e.title,body,r=>preview(kind,id,r),replace)
  }else{
   const h=await api("reports/assignments/"+id+"/detail");
   screen(h.title,`<div class="archIntro"><span>${icon("book-open")}${t("واجب","Assignment")}</span><span>${t("العلامة ","Points ")}${h.points??"—"}</span>${btn("report:work:"+id,t("التسليمات والنتائج","Submissions and results"),"chart-no-axes-column","ghost")}</div>
   <section class="brief"><h3>${t("تعليمات الواجب","Assignment instructions")}</h3><div class="briefText" dir="auto">${esc(h.instructions||t("لا توجد تعليمات إضافية","No additional instructions"))}</div>
   ${h.hasFile?btn("pdf:"+id+":0",t("تنزيل الملف","Download PDF"),"","ghost"):""}</section>
   <div class="dueLine">${icon("calendar-days")}<span>${t("موعد التسليم","Due date")}</span><bdi>${stamp(h.dueAt)}</bdi></div>`,r=>preview(kind,id,r),replace)
  }
 }
 function manage(kind,id,held){
  return '<div class="flex wrap">'+(kind==="exam"?btn("report:live:"+id,t("المراقبة المباشرة","Live monitor")):"")+btn("report:"+kind+":"+id,t("النتائج والإحصائيات","Results and statistics"),"","ghost")+
   btn("report:ask:"+id+":"+kind+":"+(held?"release":"hide"),held?t("نشر العلامات","Publish grades"):t("إخفاء العلامات","Hide grades"),"","ghost")+
   btn("report:ask:"+id+":"+kind+":retire",t("أرشفة النشاط","Archive activity"),"","danger")+'</div>'
 }
 async function live(id,p=1,replace=false){
  const fetchRows=async()=>{
   const {info:i,enrolled,waiting,stats,rows}=await api("review/live/"+id+"?page="+p);
   const s=stats||{};
   const m=metric(t("المسجلون","Enrolled"),enrolled)+metric(t("لم يبدأوا","Not started"),waiting)+metric(t("بدأوا","Started"),s.started||0)+metric(t("نشطة","Active"),s.active||0)+metric(t("مسلّمة","Submitted"),s.submitted||0)+metric(t("انتهى وقتها","Expired"),s.expired||0)+metric(t("إغلاق بالمخالفات","Limit exceeded"),s.limit||0);
   return '<h3>'+esc(i.title)+" · "+t("شعبة ","Section ")+i.sectionNumber+'</h3><div class="metrics">'+m+'</div><small>'+t("آخر تحديث ","Updated ")+time(new Date())+t(" — يتجدد كل 15 ثانية. غياب الإشارة لا يثبت انقطاع الاتصال."," — refreshes every 15s. Inactivity does not prove disconnection.")+'</small><div class="reportTable">'+(rows.items.map(x=>'<button class="recordRow" data-a="report:attempt:'+x.id+'"><span>'+esc(x.fullName)+'<small>'+esc(x.studentNumber||"—")+" · "+t("شعبة ","Section ")+(x.sectionNumber??i.sectionNumber)+'</small></span><span>'+stamp(x.startedAt)+'<small>'+(x.submittedAt?stamp(x.submittedAt):t("آخر نشاط ","Last seen ")+time(x.last))+'</small></span><span class="recordGrade">'+(x.submittedAt?t("مسلّمة","Submitted"):now()-utc(x.last)>90000?t("اتصال غير مؤكد","Signal lost"):t("نشطة","Active"))+'<small>'+x.answered+' / '+i.total+' · '+t("المخالفات ","Events ")+x.violationCount+'</small></span></button>').join("")||empty(t("لم تبدأ أي محاولة","No attempts yet")))+'</div>'+pager(rows,"report:livePage:"+id+":")
  };
  const data=await fetchRows();
  const old=$("#liveData");if(old)clearInterval(old.timer);
  screen(t("المراقبة المباشرة","Live monitor"),'<div class="stack" id="liveData">'+data+'</div>',r=>live(id,p,r),replace);
  const node=$("#liveData");
  node.timer=setInterval(async()=>{if(document.hidden||!node.isConnected||node.busy)return;node.busy=true;try{const html=await fetchRows();if(node.isConnected&&!node.contains(document.activeElement))node.innerHTML=html}catch(e){if(node.isConnected)error(e)}finally{node.busy=false}},15000);
  activeScreen().addEventListener("close",()=>clearInterval(node.timer),{once:true})
 }
 async function historyList(kind,id,p=1){
  const data=await api("review/"+kind+"/"+id+"/history?page="+p);
  const labels={manual:t("تعديل يدوي","Manual"),restore:t("استعادة","Restored"),regrade:t("تعديل المفتاح","Key updated"),"manual question":t("تعديل سؤال","Question edited"),submitted:t("تسليم","Submitted"),limit:t("تجاوز الحد","Limit exceeded"),expired:t("انتهاء الوقت","Time expired")};
  const rows=data.items.map((x,index)=>{
   const before=x.beforeScore!=null,score=x.afterScore==null?t("لم تُرصد بعد","Not graded"):fmtScore(x.afterScore);
   const label=x.action==="submitted"?t("تسليم الإجابة","Answer submitted"):labels[x.action]||x.action;
   return `<article class="historyEvent">
   <span class="historyIcon">${icon(x.action==="submitted"?"check":x.action==="restore"?"refresh-cw":"pencil")}</span>
   <div class="historyInfo"><strong>${esc(label)}</strong><div><span>${esc(x.actorName||t("النظام","System"))}</span><time>${esc(date(x.occurredAt))}</time><bdi>${esc(time(x.occurredAt))}</bdi></div>
   ${x.reason?"<p>"+esc(x.reason)+"</p>":""}</div>
   <div class="historyScore">${before?`<span>${t("السابقة","Previous")}<bdi>${fmtScore(x.beforeScore)}</bdi></span>`:""}<span>${before?t("الجديدة","New"):t("العلامة","Score")}<bdi>${score}</bdi></span></div>
   ${before?btn("report:restore:"+id+":"+kind+":"+x.id,t("استعادة العلامة السابقة","Restore prior score"),"","link"):""}</article>`
  }).join("");
  return `<div class="scoreHistory ledger"><h3>${icon("clipboard-list")}${t("سجل العلامات","Grade history")}</h3>${rows||empty(t("لا يوجد سجل سابق","No earlier changes"))}${pager(data,"report:trail:"+id+":"+kind+":")}</div>`
 }
 async function restoreEntry(id,d){
  await api("review/"+d.kind+"/"+id+"/restore/"+d.entry,{reason:d.reason});
  backScreen(false);if(d.kind==="attempt")await attempt(id,true);else await submission(id,true);toast(t("تمت الاستعادة","Grade restored"))
 }
 async function action(key,el){
  const [,kind,id,p,op]=key.split(":");
  if(kind==="live"||kind==="livePage")return live(id,p||1,kind==="livePage");
  if(kind==="trail"){el.closest(".ledger").outerHTML=await historyList(p,id,op);return}
  if(kind==="restore")return openScreen(t("استعادة العلامة السابقة","Restore grade"),area("reason",t("السبب","Reason"))+'<input type="hidden" name="entry" value="'+op+'"><input type="hidden" name="kind" value="'+p+'">',"restoreGrade:"+id,t("استعادة","Restore"));
  if(kind==="ask")return openScreen(el.textContent,'<p>'+t("هل تريد تنفيذ الإجراء الآن؟ ستبقى السجلات السابقة محفوظة.","Apply this change now? Prior records will be retained.")+'</p>'+btn("report:apply:"+id+":"+p+":"+op,t("تأكيد","Confirm")));
  if(kind==="apply"){await api("review/"+p+"/"+id+"/"+op,{});return done()}
  if(kind==="roster"){const node=el.closest(".rosterList");node.outerHTML=await roster(id,p);return}
  if(kind==="page"){const node=el.closest(".reportList");const next=await list(node.dataset.kind,id,p,node.dataset.stats==="1");node.outerHTML=next;$(".reportList")?.scrollIntoView({block:"start"});return}
  if(kind==="logs")return attempt(id,true,p);
  if(kind==="attempt")return attempt(id);
  if(kind==="submission")return submission(id);
  if(kind==="preview"||kind==="assignment")return preview(kind,id);
  return overview(kind,id)
 }
 async function save(kind,id,d){
  const score=Number(d.score);
  if(kind==="codeMark"){await api("StudentAnswer/"+id+"/grade",{marksAwarded:score},"PATCH");await attempt(d.parent,true)}
  else if(kind==="totalMark"){await api("reports/attempts/"+id+"/score",score,"PUT");await attempt(id,true)}
  else{await api("coursework/"+d.parent+"/submissions/"+id,score,"PUT");await submission(id,true)}
  toast(t("تم حفظ العلامة","Grade saved"))
 }
 return {manage,restoreEntry,sectionPicker,restore,roster,attempt,action,save,list,pager,stamp,fmtScore,screen};
})();
