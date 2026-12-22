"use strict";
window.calendarOffice=(()=>{
 let all=[],year="",query="",section="",current,number=1;
 const stamp=x=>date(x)+" · "+time(x);
 const termName=x=>[null,t("الأول","First"),t("الثاني","Second"),t("الصيفي","Summer")][x.type];
 async function mount(){
  const node=$("#termOffice");if(!node)return;
  try{
   all=await api("terms");
   if(!node.isConnected)return;
   const manage=page==="terms"&&admin;
   const items=all.filter(x=>manage||x.state==="archived");
   const years=[...new Set(items.map(x=>x.academicYear))].sort().reverse();
   if(!years.includes(year))year="";
   const active=all.find(x=>x.state==="active");
   node.innerHTML=`<div class="ccTermHeader">
    <span class="ccSymbol">${icon("calendar-days")}</span>
    <div><h2>${pages()[page][0]}</h2>
    ${manage?(active?`<p>${t("الفصل الحالي","Current semester")} <strong>${esc(active.name)}</strong> <bdi dir="ltr">${esc(active.academicYear)}</bdi></p>`:`<p>${t("لا يوجد فصل نشط. جدوِل فصلاً جديداً أو فعّل فصلاً مجدولاً.","No active semester. Schedule or activate one.")}</p>`):""}</div>
    ${manage?btn("term:new",t("جدولة فصل","Schedule semester"),"plus"):""}</div>
    <div class="ccTermTools">${select("year",icon("calendar-days")+t("السنة الأكاديمية","Academic year"),[["",t("كل السنوات","All years")],...years.map(y=>[y,y])])}<span id="termCount" aria-live="polite"></span></div>
    <div id="termItems"></div>`;
   const filter=node.querySelector("select");
   filter.value=year;
   const point=(label,d)=>`<div><small>${label}</small><strong>${esc(date(d))}</strong><bdi>${esc(time(d))}</bdi></div>`;
   function draw(){
    year=filter.value;
    const rows=items.filter(x=>!year||x.academicYear===year);
    $("#termCount").innerHTML='<span>'+t("الفصول","Semesters")+'</span><bdi>'+rows.length+'</bdi>';
    $("#termItems").innerHTML=rows.map(x=>{
     const [label,tone]={active:[t("نشط","Active"),"good"],archived:[t("مؤرشف","Archived"),"idle"],scheduled:[t("مجدول","Scheduled"),"wait"]}[x.state]||[x.state,"idle"];
     const actions=x.state==="scheduled"?btn("term:edit:"+x.id,t("تعديل","Edit"),"pencil","ghost")+btn("term:ask:"+x.id,t("تفعيل الآن","Activate now")):x.state==="archived"?btn("term:archive:"+x.id,t("عرض الأرشيف","View archive"),"library","ghost"):"";
     return `<article class="ccTerm">
      <div class="ccTermTitle"><h3>${esc(x.name)}</h3>${ccBadge(label,tone)}<bdi dir="ltr">${esc(x.academicYear)}</bdi></div>
      <div class="ccRange">${point(t("بداية الفصل","Starts"),x.startDate)}${point(t("نهاية الفصل","Ends"),x.endDate)}</div>
      ${actions?'<div class="ccActions">'+actions+'</div>':""}</article>`
    }).join("")||empty(t("لا توجد فصول","No semesters"));
   }
   filter.onchange=draw;draw()
  }catch(e){node.textContent=e.message}
 }
 function edit(x={}){
  openScreen(t("بيانات الفصل","Semester details"),field("name",t("اسم الفصل","Name"),"text",x.name||"","maxlength=100")+field("academicYear",t("السنة الأكاديمية","Academic year"),"text",x.academicYear||"","maxlength=20")+select("type",t("الفصل","Semester"),[1,2,3].map(type=>[type,termName({type})]))+field("start",t("البداية المجدولة","Scheduled start"),"datetime-local",dt(x.startDate))+field("end",t("النهاية","End"),"datetime-local",dt(x.endDate))+"<small>"+t("للتفعيل الفوري، احفظ الجدول ثم اختر تفعيل الآن.","For immediate activation save the schedule, then select Activate now.")+"</small>","schedule:"+(x.id||0));
  $("[name=type]").value=x.type||1
 }
 async function save(id,d){
  await api(+id?"terms/"+id:"terms",{...d,type:+d.type,start:new Date(d.start).toISOString(),end:new Date(d.end).toISOString()},+id?"PUT":"POST");year="";return done()
 }
 let ticket=0;
 async function records(p=1,courseId=null,sectionId=null){
  const target=sectionId?$("#termContents"):courseId?$("#archiveGroups"):$("#termRows");
  const requestId=++ticket;
  const params=new URLSearchParams({page:p,level:sectionId?"content":courseId?"groups":"courses"});
  if(courseId)params.set("courseId",courseId);
  if(sectionId)params.set("sectionId",sectionId);
  if(!courseId)params.set("q",query);
  const data=await api("terms/"+current+"/archive?"+params);
  if(!target?.isConnected||requestId!==ticket)return;
  const pageLink=n=>"term:more:"+n+":"+(courseId||0);
  const pager='<div class="between wrap">'+(p>1?btn(pageLink(p-1),t("السابق","Previous"),"","ghost"):"<span></span>")+(data.more?btn(pageLink(p+1),t("التالي","Next")):"")+'</div>';
  if(!sectionId){
   target.items=data.items;
   target.innerHTML=(courseId?sectionTiles(data.items,"term:section"):courseTiles(data.items,"term:course"))+pager;
   if(!demo)observeCovers();
   return
  }
  const activity=(v,exam)=>`<${student?"div":"button"} class="archiveRow" ${student?"":'type="button" data-a="report:'+(exam?'preview':'assignment')+':'+v.id+'"'}><span class="archiveGlyph">${icon(exam?"clipboard-list":"book-open")}</span>
 <span class="archiveName"><small>${exam?t("امتحان","Exam"):t("واجب","Assignment")}</small><strong>${esc(v.title)}</strong></span>
 ${student?'<bdi>'+esc((exam?v.score:v.submission?.score)??"—")+'</bdi>':icon(ar?"chevron-left":"chevron-right")}</${student?"div":"button"}>${student&&!exam&&v.submission?.answer?'<pre dir="auto">'+esc(v.submission.answer)+'</pre>':""}`;
  target.innerHTML=(data.items.map(s=>`<article class="archiveCard"><div class="archiveHead"><div class="archiveSubject"><span class="archiveThumb" data-section-cover="${s.id}">${subjectDesign({...s,courseName:s.courseName})}</span><div><h3>${esc(s.courseName)}</h3><small>${t("الشعبة ","Section ")}${s.sectionNumber}</small></div></div>
  ${student?"":btn("report:section:"+s.id,t("النتائج","Results"),"chart-no-axes-column","ghost")}</div>
  ${s.exams.map(e=>activity(e,true)).join("")+s.work.map(w=>activity(w,false)).join("")||empty(t("لا توجد أنشطة","No activities"))}</article>`).join("")||empty(t("لا توجد شعب مطابقة","No matching sections")))+
    ""
  target.querySelectorAll("[data-section-cover]").forEach(el=>readImage(el,imageRoute(el.dataset.sectionCover)));
 }
 async function action(key){
  const [,k,id]=key.split(":");const x=by(all,id);
  if(k==="archive"){
    current=id;query=section="";
    openScreen(x.name,formPage("archiveSearch",field("subject",t("اسم المادة أو رمزها","Course name or code"),"search","","optional"),t("بحث","Search"))+'<div class="stack" id="termRows"></div>');
    return records()
  }
  if(k==="more")return records(+id,+key.split(":")[3]||null);
  if(k==="course"){
   const c=by($("#termRows").items,id);
   openScreen(c.courseName,'<h3>'+t("اختر الشعبة","Choose a section")+'</h3><div class="stack" id="archiveGroups"></div>');
   return records(1,c.id)
  }
  if(k==="section"){
   const s=by($("#archiveGroups").items,id);
   openScreen(t("الشعبة ","Section ")+s.sectionNumber,'<div class="stack" id="termContents"></div>');
   return records(1,s.courseId,s.id)
  }
  if(!admin)return;
  if(k==="new"||k==="edit")return edit(x);
  if(k==="ask")return openScreen(x.name,"<p>"+t("سيُؤرشف الفصل الحالي فوراً وتبقى المحاولات الجارية حتى نهاية مدتها. هل تريد تفعيل هذا الفصل؟","The current semester will be archived now. Open attempts keep their time. Activate this semester?")+"</p>"+btn("term:activate:"+id,t("تفعيل وأرشفة السابق","Activate and archive previous")));
  if(k==="activate"){await api("terms/"+id+"/activate",{});return done()}
 }
 return {mount,save,action,search:d=>{query=d.subject;return records()}}
})();
