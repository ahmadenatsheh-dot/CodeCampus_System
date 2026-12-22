"use strict";
let detail = null,
  roster = [];
function navigation(nav) {
  const group = (title, keys) =>
    "<small>" +
    title +
    "</small>" +
    keys
      .map((k) => btn(k, ...nav[k], "nav " + (k === page ? "active" : "")))
      .join("");
  return (
    "<nav>" +
    group(t("مساحة العمل", "Workspace"), [
      "home",
      "calendar",
      ...(!student ? ["courses"] : []),
      "sections",
    ]) +
    group(t("التقييم", "Assessment"), ["homework", "exams", "results","archive"]) +
    group(t("الإعدادات", "Settings"), [
      ...(admin ? ["oversight","terms","accounts"] : []),
      "profile",
    ]) +
    "</nav>"
  );
}
const navArrow='<svg aria-hidden="true" width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M20 12H4m7-7-7 7 7 7"/></svg>';
function navText(label){return navArrow+'<span>'+label+'</span>'}
function returnLink(key,label){
 const prev=history.state?.previous;
 if(prev&&history.state.visit===workspaceVisit){
   key="navReturn";
   const d=prev.detail;
   label=d?.kind==="homeList"?t("قائمة المواد","Course list"):d?.kind==="homeSubject"?t("شعب المادة","Course sections"):d?.kind==="subject"?t("شعب المادة","Course sections"):
     d?.kind==="scope"?pages()[prev.page][0]:
     d?.kind==="section"?t("الشعبة ","Section ")+esc(by(sections,d.id)?.sectionNumber??""):
     d?.kind==="course"?t("تفاصيل المادة","Course details"):
     ["sections","results","homework","exams"].includes(prev.page)?t("قائمة المواد","Course list"):pages()[prev.page][0];
 }
 return btn(key,navText(t("العودة إلى ","Back to ")+label),"","navReturn");
}
function enrolEntries(raw){
 return [...new Set(raw.toLowerCase().split(/[,،;؛\s]+/).map(v=>v.trim()).filter(Boolean))];
}
function emailPanel(s){
 return `<section class="panel stack surface enrolPanel"><div class="enrolHeading"><span class="ccSymbol">${icon("user-plus")}</span><div><h2>${t("إضافة طلاب للشعبة","Add students")}</h2>${scheduleContext(s)}</div></div>
 <form class="stack" data-form="enroll:${s.id}">
 <div class="enrolField"><label for="mailInput">${t("البريد الإلكتروني للطالب","Student email")}</label>
 <div class="mailLine"><textarea id="mailInput" rows="1" inputmode="email" dir="ltr" autocomplete="off" spellcheck="false" placeholder="student@example.edu" aria-describedby="mailHint"></textarea><button type="button" class="ghost" id="queueMail" aria-label="${t("أضف للقائمة","Add to list")}">${icon("plus")}<span>${t("أضف للقائمة","Add to list")}</span></button></div>
 <small id="mailHint">${t("اكتب أو الصق عدة عناوين؛ اضغط Enter لسطر جديد، ثم أضفها للقائمة.","Type or paste multiple addresses. Enter starts a new line; then add them to the list.")}</small></div>
 <div class="err" role="alert"></div>
 <div><div class="mailHeading"><b>${t("قائمة الإضافة","Email list")}</b><output aria-live="polite"></output><button type="button" class="link" id="clearMail">${t("مسح الكل","Clear all")}</button></div>
 <div class="mailRows"></div></div>
 <div class="enrolEnd">${btn("section:"+s.id,t("إلغاء","Cancel"),"","link")}<button type="submit" class="btn" disabled>${t("إضافة للشعبة","Add to section")}</button></div></form></section>`
}
function mountMail(){
 const input=$("#mailInput");if(!input)return;
 const f=input.form,rows=f.querySelector(".mailRows"),submit=f.querySelector('[type=submit]'),err=f.querySelector(".err"),entries=new Set();
 const resize=()=>{input.style.height="auto";input.style.height=Math.min(input.scrollHeight,220)+"px"};
 function update(){
  submit.disabled=!entries.size||!!input.value.trim()||f.dataset.busy==="1";
  $("#clearMail").hidden=!entries.size;
  f.querySelector("output").textContent=entries.size;
  rows.innerHTML=entries.size?"":'<p>'+t("ستظهر عناوين البريد هنا للمراجعة.","Added addresses will appear here.")+'</p>';
  for(const address of entries){
   const row=document.createElement("div");row.dir="ltr";
   row.innerHTML='<span>'+esc(address[0].toUpperCase())+'</span><bdi>'+esc(address)+'</bdi><input type="hidden" name="emails" value="'+esc(address)+'"><button type="button" aria-label="'+esc(t("حذف ","Remove ")+address)+'">'+icon("x")+'</button>';
   row.lastChild.onclick=()=>{entries.delete(address);err.textContent="";update()};rows.append(row);
  }
 }
 function add(raw){
  const list=enrolEntries(raw),invalid=[];let duplicate=false,full=false;
  for(const e of list){
    if(!/^[^@\s<>]+@[^@\s.<>]+(?:\.[^@\s.<>]+)+$/.test(e)){invalid.push(e);continue}
    if(entries.has(e)){duplicate=true;continue}
    if(entries.size>=100){invalid.push(e);full=true;continue}
    entries.add(e)
  }
  input.value=invalid.join("\n");resize();
  err.textContent=full?t("الحد الأقصى 100 عنوان في الدفعة.","Limit of 100 emails per batch."):invalid.length||!list.length?t("أدخل بريدًا إلكترونيًا صحيحًا.","Enter a valid email."):duplicate?t("تم تجاهل العناوين المكررة.","Duplicate emails ignored."):"";
  update();input.focus();rows.scrollTop=rows.scrollHeight
 }
 input.oninput=()=>{err.textContent="";resize();submit.disabled=!entries.size||!!input.value.trim()||f.dataset.busy==="1"};
 input.onpaste=()=>setTimeout(resize,0);
 $("#queueMail").onclick=()=>add(input.value);
 $("#clearMail").onclick=()=>{entries.clear();input.value="";err.textContent="";update();input.focus()};
 resize();update()
}
function scheduleContext(s) {
  return s ? `<span class="sectionLabel"><bdi>${esc(s.courseName)}</bdi><span>${t("الشعبة","Section")} <bdi>${esc(s.sectionNumber)}</bdi></span></span>` : "";
}
function academicBanner() {
  return (
    '<div class="bannerArt" aria-hidden="true">' +
    identityArt("signup") +
    "</div>"
  );
}
const getRoster=id=>campusReports.roster(id,1);
async function openDetail(kind, id) {
  const target =
    kind === "section" || kind === "editSection" || kind === "enroll";
  if (student && kind !== "section") return;
  const owner = me,
    prior = detail,
    start = page;
  if(!student&&!demo&&!catalog.length&&["newSection","course","courseForm"].includes(kind))catalog=await api("Courses");
  const next = kind === "section" && !student ? await getRoster(id) : [];
  if (!me || owner !== me || detail !== prior || start !== page) return;
  clearScreens();
  roster = next;
  page =
    kind === "account"
      ? "accounts"
      : target || kind === "newSection"
        ? "sections"
        : "courses";
  detail = { kind, id };
  rememberPage(true);
  render();
  scrollTo(0, 0);
}
function pane(title, content, actions = "") {
  return (
    '<section class="panel stack surface"><div class="between wrap"><h2>' +
    title +
    "</h2>" +
    actions +
    "</div>" +
    content +
    "</section>"
  );
}
function formPage(form, content, label = save()) {
  return (
    '<form class="stack" data-form="' +
    form +
    '">' +
    content +
    submit(label) +
    "</form>"
  );
}
function profilePage() {
  const number = student ? me.studentNumber : me.employeeNumber;
  return (
    '<div class="profileGrid"><section class="profileCard panel stack"><div class="profileArt">' +
    '<svg viewBox="0 0 400 116" preserveAspectRatio="none" aria-hidden="true">'+Array.from({length:16},(_,i)=>'<path d="M-20 '+(26+i*6)+' Q80 '+(-36+i*4)+' 200 65 T420 '+(20+i*6)+'"/>').join("")+'</svg>' +
    '</div><div class="large">' +
    avatar() +
    '</div><h2 dir="auto">' +
    esc(me.fullName) +
    '</h2><span class="badge">' +
    role() +
    "</span><bdi>" +
    esc(me.email) +
    "</bdi>" +
    btn("photo", t("تغيير الصورة", "Edit photo"), "", "ghost") +
    '</section><div class="stack">' +
    pane(
      icon("user-round")+t("المعلومات الشخصية", "Personal information"),
      formPage(
        "rename",
        field(
          "fullName",
          t("الاسم الكامل", "Full name"),
          "text",
          me.fullName,
          'minlength="2" maxlength="100" dir="auto"',
        ),
        t("حفظ التغييرات", "Save changes"),
      ) +
        (!admin
          ? '<div class="between wrap split"><div><small>' +
            t(
              student ? "الرقم الجامعي" : "الرقم الوظيفي",
              student ? "Student number" : "Staff number",
            ) +
            "</small><h3>" +
            esc(number || "—") +
            "</h3></div>" +
            btn(
              "studentNo",
              number ? t("تعديل", "Edit") : t("إضافة", "Add"),
              "",
              "ghost",
            ) +
            "</div>"
          : ""),
    ) +
    pane(
      icon("shield-check")+t("أمان الحساب", "Account security"),
      "<p>" +
        t(
          "سنرسل رمز تحقّق إلى بريدك الإلكتروني عند تغيير كلمة المرور.",
          "Verify your email before setting a new password.",
        ) +
        '</p><div class="flex wrap">' +
        btn(
          "password",
          t("تغيير كلمة المرور", "Change password"),
          "",
          "ghost",
        ) +
        btn("logout", t("تسجيل الخروج", "Sign out"), "", "danger") +
        "</div>",
    ) +
    "</div></div>"
  );
}
function staffField(optional) {
  return (
    field(
      "instructorKey",
      t("بريد المدرّس المسؤول", "Responsible instructor email") +
        (optional ? t(" (اختياري)", " (optional)") : ""),
      "email",
      "",
      (optional ? "optional " : "") +
        'dir="ltr" maxlength="254" autocomplete="email" inputmode="email" placeholder="name@university.edu"',
    ) +
    (optional
      ? "<small>" +
        t(
          "أدخل البريد الإلكتروني لتعيين المادة أو الشعبة لهذا المدرّس. اتركه فارغاً لتبقى على حسابك. الأرقام الجامعية والوظيفية خاصة ولا تُستخدم هنا.",
          "Enter the instructor's email to assign this course or section to them. Leave blank to keep it assigned to your account. Student and staff numbers are private and are not used here.",
        ) +
        "</small>"
      : "")
  );
}
function sectionFields(s, c) {
  const choices = catalog
    .filter((m) => m.canTeach && m.isActive)
    .sort((a, b) => Number(b.id === c?.id) - Number(a.id === c?.id));
  if (!s && !choices.length)
    return (
      empty(
        t(
          "أنشئ مادة أولاً لتتمكن من فتح شعبة لها.",
          "Create a course before opening a section.",
        ),
      ) + btn("courseForm", t("مادة جديدة", "New course"))
    );
  const list = s
    ? ""
    : select(
        "courseId",
        t("المادة", "Course"),
        choices.map((m) => [
          m.id,
          m.courseName +
            " · " +
            m.courseCode +
            " · " +
            (m.ownerName || "—"),
        ]),
      ) + (admin ? staffField(true) : "");
  return (
    formPage(
      "section:" + (s?.id || ""),
      list +
        field(
          "displayName",
          t("اسم المدرّس الظاهر في الشعبة", "Section display name"),
          "text",
          s?.instructorName || me.fullName,
          'optional maxlength="100" dir="auto"',
        ) +
        '<div class="grid two">' +
        field(
          "sectionNumber",
          t("رقم الشعبة", "Section number"),
          "number",
          s?.sectionNumber || nextSection(choices[0]?.id),
          'min="1" max="2147483647"',
        ) +
        field(
          "maxCapacity",
          t("السعة (اختياري)", "Capacity (optional)"),
          "number",
          s?.maxCapacity ?? "",
          'optional min="1" max="2147483647" placeholder="—"',
        ) +
        "</div>",
    ) +
    (s
      ? btn(
          "toggle:" + s.id,
          s.isActive
            ? t("تعطيل الشعبة", "Deactivate")
            : t("تفعيل الشعبة", "Activate"),
          "",
          "ghost",
        )
      : "")
  );
}
function nextSection(id) {
  let n = 1;
  const used = new Set(
    sections.filter((x) => x.courseId == id).map((x) => x.sectionNumber),
  );
  while (used.has(n)) n++;
  return n;
}
document.addEventListener("change", (e) => {
  if (e.target.name === "courseId" && e.target.form?.elements.sectionNumber)
    e.target.form.elements.sectionNumber.value = nextSection(e.target.value);
});
document.addEventListener("input", (e) => {
  if (
    e.target.name === "instructorKey" &&
    e.target.form?.elements.displayName
  ) {
    const name = e.target.form.elements.displayName;
    if (!name.value || name.value === me.fullName)
      name.value = e.target.value.trim() ? "" : me.fullName;
    name.placeholder = t(
      "اسم صاحب الحساب تلقائياً",
      "Uses assigned account name",
    );
  }
  if (e.target.id === "lookup" || e.target.id === "scope") {
    const q = $("#lookup").value.trim().toLowerCase();
    let count = 0;
    document.querySelectorAll("[data-entry]").forEach((el) => {
      el.hidden =
        !el.dataset.entry.toLowerCase().includes(q) ||
        ($("#scope")?.value === "mine" && !el.dataset.mine);
      if (!el.hidden) count++;
    });
    $("#matches").textContent = count;
    $("#noMatches").hidden = count > 0;
  }
});
function directory() {
  const { kind, id } = detail || {},
    c = by(catalog, id),
    s = by(sections, id);
  const trail = (key, label) =>
    '<div class="routeBar">' + returnLink(key,label) +
    '<span class="semesterTag">'+icon("calendar-days")+esc(term())+'</span></div>';
  const all = page === "courses",
    base = trail(page, pages()[page][0]);
  if (kind === "section" && s) return sectionPage(s, base);
  if (kind === "course" && c) return coursePage(c, base);
  if (kind === "enroll" && s)
    return trail("section:" + id,t("الشعبة","Section")) +
      emailPanel(s);
  if (kind === "courseForm")
    return (
      base +
      pane(
        c ? t("تعديل المادة", "Edit course") : t("مادة جديدة", "New course"),
        formPage(
          "course:" + (c?.id || ""),
          field(
            "courseName",
            t("اسم المادة", "Course name"),
            "text",
            c?.courseName,
            'minlength="3" maxlength="100"',
          ) +
            field(
              "courseCode",
              t("رقم المادة", "Course number"),
              "text",
              c?.courseCode,
              'inputmode="numeric" pattern="[0-9]{2,20}"',
            ) +
            courseImageField(c)+(admin && !c ? staffField(true) : "") +
            area(
              "courseDescription",
              t("الوصف (اختياري)", "Description (optional)"),
              c?.courseDescription,
              false,
            ),
        ) +
          (c&&admin
            ? btn(
                "courseToggle:" + c.id,
                c.isActive
                  ? t("تعطيل المادة", "Deactivate")
                  : t("تفعيل المادة", "Activate"),
                "",
                "ghost",
              )
            : ""),
      )
    );
  if (kind === "newSection" || kind === "editSection") {
    const existing = kind === "editSection" ? s : null;
    return (
      (existing
        ? trail("section:" + id, esc(existing.courseName))
        : c
          ? trail("course:" + id, esc(c.courseName))
          : base) +
      pane(
        existing ? t("تعديل الشعبة", "Edit section") : addSection(),
        sectionFields(existing, c),
      )
    );
  }
  if(all)return courseIndex();
  const items = all ? catalog : sections;
  const entries = items
    .map((x) => {
      const list = all ? sections.filter((v) => v.courseId === x.id) : [];
      const owner = all
        ? [x.ownerName, ].filter(Boolean).join("، ")
        : x.instructorName;
      const meta = all
        ? ccCount(list.length,"groups")
        : t("الطلاب", "Students") +
          " · " +
          x.enrolled +
          (x.maxCapacity ? " / " + x.maxCapacity : "");
      return (
        '<button class="entryRow" data-entry="' +
        esc(
          [
            x.courseName,
            x.courseCode,
            owner,
            x.sectionNumber,
            x.ownerName,
          ].join(" "),
        ) +
        '" data-mine="' +
        (x.mine ? "yes" : "") +
        '" data-a="' +
        (all ? "course" : "section") +
        ":" +
        x.id +
        '"><span class="moduleIcon">' +
        icon(all ? "library" : "book-open") +
        '</span><span class="grow"><b>' +
        esc(x.courseName) +
        "</b><small>" +
        esc(x.courseCode) +
        (all ? "" : " · " + t("شعبة ", "Sec. ") + x.sectionNumber) +
        '</small></span><span class="ownerText">' +
        esc(owner || "—") +
        '</span><span class="countText">' +
        meta +
        '</span><span class="badge ' +
        (x.isActive ? "" : "off") +
        '">' +
        (x.isActive ? t("نشطة", "Active") : t("موقوفة", "Inactive")) +
        "</span></button>"
      );
    })
    .join("");
  return (
    '<div class="stack"><div class="between wrap"><h2>' +
    term() +
    "</h2>" +
    (all ? btn("courseForm", t("مادة جديدة", "New course")) : primary()) +
    '</div><div class="panel surface"><div class="tools"><input type="search" id="lookup" aria-label="' +
    t("بحث", "Search") +
    '" placeholder="' +
    t("ابحث بالاسم أو الرقم أو المدرّس", "Search name, number or instructor") +
    '">' +
    (admin
      ? '<select id="scope" aria-label="' +
        t("نطاق العرض", "Scope") +
        '"><option value="all">' +
        t("الكل", "All") +
        '</option><option value="mine">' +
        (all ? t("موادي", "My courses") : t("شعبي", "My sections")) +
        "</option></select>"
      : "") +
    '<b id="matches">' +
    items.length +
    "</b></div>" +
    entries +
    '<div id="noMatches" ' +
    (items.length ? "hidden" : "") +
    ">" +
    empty(t("لا توجد نتائج", "No results")) +
    "</div></div></div>"
  );
}
function coursePage(c, base) {
  const list = sections.filter((s) => s.courseId === c.id).sort((a,b)=>a.sectionNumber-b.sectionNumber);
  return (
    base +
    '<div class="stack">' +
    pane(
      esc(c.courseName),
      '<div class="art" data-course-picture="'+c.id+'">'+subjectDesign(c)+'</div><p>' +
        t("رقم المادة ", "Course ") +
        esc(c.courseCode) +
        "</p>" +
        (c.courseDescription ? "<p>" + esc(c.courseDescription) + "</p>" : "") +
        '<div class="flex wrap">' +
        (c.canTeach && c.isActive
          ? btn("newSection:" + c.id, addSection())
          : "") +
        (c.canManage
          ? btn(
              "courseForm:" + c.id,
              t("تعديل المادة", "Edit course"),
              "",
              "ghost",
            )
          : "") +
        "</div>",
    ) +
    pane(
      t("مسؤول المادة", "Course owner"),
      '<p><bdi>' + esc(c.ownerName || "—") + '</bdi></p>',
    ) +
    '<h2 class="ccSectionHeading">' + t("الشعب الدراسية", "Sections") +
    '<bdi>' + list.length + '</bdi></h2>' +
    cards(list) +
    "</div>"
  );
}
function sectionPage(s, base) {
  const tasks = homework.filter((h) => belongs(h,s.id)),
    tests = exams.filter((e) => belongs(e,s.id));
  const title =
    esc(s.courseName) + " · " + t("شعبة ", "Section ") + s.sectionNumber;
  const actions = student
    ? btn("leave:"+s.id,t("مغادرة الشعبة","Leave section"),"","ghost")
    :  '<div class="sectionActions">' +
      btn("enroll:" + s.id, t("إضافة طلاب", "Add students"), "", "ghost") +
      btn("newExam:" + s.id, createExam(), "", "ghost") +
      btn("createTask:" + s.id, t("واجب جديد", "New assignment"), "", "ghost") +
      btn(
        "editSection:" + s.id,
        t("تعديل الشعبة", "Edit section"),
        "",
        "ghost",
      ) +
      btn("cover:" + s.id, t("تعديل الغلاف", "Edit cover"), "", "ghost") +
      "</div>";
  return (
    base +
    '<div class="stack">' +
    pane(
      title,
      "<p>" +
        esc(s.courseCode) +
        " · " +
        esc(s.instructorName) +
        (!student && s.maxCapacity ? " · " + t("السعة القصوى ", "Capacity ") + esc(s.maxCapacity) : "") +
        "</p>" +
        actions,
      s.joinCode
        ? btn("copy:" + s.id, esc(s.joinCode), "copy", "codeChip")
        : "",
    ) +
    '<div class="detailCols"><div class="stack">' +
    pane(pages().exams[0], rows(tests)) +
    pane(
      pages().homework[0],
      tasks.map(workRow).join("") ||
        empty(t("لا توجد واجبات", "No assignments")),
    ) +
    "</div>" +
    (student
      ? pane(
          t("المواعيد القادمة", "Upcoming deadlines"),
          agenda(
            timetable().filter(
              (x) => (x.exam || x.work).sectionId === s.id && utc(x.at) > now(),
            ),
          ),
        )
      : pane(
          t("الطلاب", "Students")+" · "+s.enrolled,
          roster,
        )) +
    "</div></div>"
  );
}

function accountPage(id) {
  return (
    '<div class="crumb">' +
    returnLink("accounts", pages().accounts[0]) +
    "</div>" +
    pane(
      roleTitle(id),
      formPage(
        "account:" + id,
        account() +
          (id === "instructor"
            ? numberField("Instructor")
            : id === "student"
              ? numberField("Student")
              : ""),
      ),
    )
  );
}
// Keep navigation within this document. The API independently authorizes every resource.
const workspaceVisit = Date.now();
function rememberPage(push) {
  history[push ? "pushState" : "replaceState"](
    { visit: workspaceVisit, page, detail, previous:push && history.state?.visit===workspaceVisit ? {page:history.state.page,detail:history.state.detail,y:scrollY} : null },
    "",
  );
}
window.addEventListener("popstate", (e) => {
  if (screenStack.length) {
    backScreen(false);
    return;
  }
  if (!me || examSession || document.body.classList.contains("identity"))
    return;
  const state = e.state?.visit === workspaceVisit ? e.state : null;
  page = state && Object.hasOwn(pages(), state.page) ? state.page : "home";
  detail = state?.detail || null;
  clearScreens();
  load();
});
const belongs=(x,id)=>x.sectionId==id||x.sectionIds?.includes(+id);
function compactScope(s){
 return '<bdi>'+esc(s.courseName)+'</bdi><span class="secPill">'+t("شعبة ","Section ")+esc(s.sectionNumber)+'</span>';
}
function extraSections(id){
 const s=by(sections,id);
 if(!s)return "";
 const others=sections.filter(v=>v.courseId===s.courseId&&v.id!==s.id&&v.isActive&&v.teachingGroup===s.teachingGroup);
 if(!others.length)return "";
 return '<fieldset class="targets"><legend>'+t("إضافة شعب أخرى","Include other sections")+'</legend>'+(others.length>1?'<label class="allScope"><input type="checkbox" id="allSections">'+t("تحديد الكل","Select all")+'</label>':"")+others.map(x=>'<label><input type="checkbox" name="additionalSections" value="'+x.id+'">'+compactScope(x)+'</label>').join("")+'</fieldset>'
}
document.addEventListener("change",e=>{
 const box=e.target.closest(".targets");
 if(!box)return;
 const all=box.querySelector("#allSections"),items=[...box.querySelectorAll("[name=additionalSections]")];
 if(!all)return;
 if(e.target===all)items.forEach(i=>i.checked=all.checked);
 all.checked=items.every(i=>i.checked);
 all.indeterminate=!all.checked&&items.some(i=>i.checked);
});
const searches={};
function teachingPicker(courses=catalog){
 const selected=detail?.kind==="subject"?by(courses,detail.id):null;
 const q=searches[page+(selected?":"+selected.id:"")]||"";
 const items=page==="homework"?homework:page==="exams"?exams:[...homework,...exams];
 const group=s=>[s.courseCode,s.courseName,s.sectionNumber,s.instructorName,...items.filter(v=>belongs(v,s.id)).map(v=>v.title)].join(" ");
 const courseHtml=c=>{
  const parts=sections.filter(s=>s.courseId===c.id);
  return '<button class="scopeCard stack" data-a="subject:'+c.id+'" data-match="'+esc([c.courseName,c.courseCode,c.ownerName,...parts.map(group)].join(" "))+'"><div class="art" data-course-picture="'+c.id+'">'+subjectDesign(c)+'</div><div><h3>'+esc(c.courseName)+'</h3><small>'+esc(c.courseCode)+' · '+esc(c.ownerName||"—")+'</small></div><div class="between"><span>'+t("عدد الشعب","Sections")+'</span><bdi>'+parts.length+'</bdi></div></button>'
 };
 const sectionHtml=s=>card(s)
  .replace('<button class="card"','<button class="card" data-match="'+esc(group(s))+'"')
  .replace('data-a="section:'+s.id+'"','data-a="'+(page==="results"?"report:section":page==="sections"?"section":"scope")+':'+s.id+'"');
 const header=selected?'<span class="courseHeading">'+returnLink(page,t("المواد","Courses"))+'<bdi>'+esc(selected.courseName)+'</bdi></span>':t("اختر المادة","Choose a course");
 const step=page==="results"?'<p class="resultHint">'+(selected?t("اختر الشعبة لعرض نتائج طلابها","Choose a section to see student results"):t("اختر المادة ثم الشعبة لعرض النتائج","Choose a course, then a section"))+'</p>':"";
 const hint=t("اسم المادة أو رمزها أو الشعبة أو النشاط","Course name, code, section or activity");
 return '<div class="stack"><div class="between wrap"><h2>'+header+'</h2>'+(page==="sections"?btn("newSection"+(selected?":"+selected.id:""),addSection()):"")+'</div>'+step+'<input type="search" id="teachingSearch" aria-label="'+hint+'" placeholder="'+hint+'" value="'+esc(q)+'"><div class="'+(selected?'grid cards':'scopeGrid')+'">'+(selected?sections.filter(s=>s.courseId===selected.id).sort((a,b)=>a.sectionNumber-b.sectionNumber).map(sectionHtml):courses.map(courseHtml)).join("")+'</div><div id="emptySearch" hidden>'+empty(t("لا توجد نتائج","No matches"))+'</div></div>'
}
function applyTeachingSearch(){
 const box=$("#teachingSearch");if(!box)return;
 const q=searches[page+(detail?.kind==="subject"?":"+detail.id:"")]=box.value;
 let count=0;
 for(const item of document.querySelectorAll("[data-match]")){
  item.hidden=!item.dataset.match.toLowerCase().includes(q.trim().toLowerCase());
  if(!item.hidden)count++
 }
 $("#emptySearch").hidden=count>0
}
document.addEventListener("input",e=>{if(e.target.id==="teachingSearch")applyTeachingSearch()});
