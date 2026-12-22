"use strict";
let homework = [];
function gradePolicy(held = false) {
  const options = [
    ["false", t("تلقائياً بعد التصحيح", "Automatically once graded")],
    ["true", t("يدوياً عند نشر العلامات", "When I publish grades")],
  ];
  return select(
    "holdGrades",
    t("موعد إظهار العلامة", "Grade visibility"),
    held ? options.reverse() : options,
  );
}
function timetable() {
  return [
    ...exams.map((e) => ({ at: e.startTime, exam: e })),
    ...homework.map((h) => ({ at: h.dueAt, work: h })),
  ].sort((a, b) => utc(a.at) - utc(b.at));
}

// Shared display helpers. Keep dates, counts and labels in independent bidi runs.
function ccBadge(text,tone){
 return '<span class="ccBadge cc-'+tone+'">'+esc(text)+'</span>';
}
function ccExamTone(e){
 if(student)return active(e)||available(e)?"good":future(e)?"wait":"idle";
 return e.status===2?"good":e.status===1?"wait":"idle";
}
function ccExamState(e){return ccBadge(status(e),ccExamTone(e))}
function ccCount(n,kind="students"){
 const labels={students:["عدد الطلاب","Students"],groups:["عدد الشعب","Sections"],sent:["التسليمات","Submissions"]};
 return '<span class="ccCount">'+t(...labels[kind])+' <bdi>'+esc(n??0)+'</bdi></span>';
}
function ccSlot(item,work,badge,live){
 const tone=work && !student && item.status===1 ? "wait" : work?(live?"good":utc(item.dueAt)<now()?"bad":"wait"):ccExamTone(item);
 const section=by(sections,item.sectionId), at=work?item.dueAt:item.startTime;
 const day=utc(at).getDate(),month=fmt(at,{month:"short"});
 const context=section?`<span class="ccMeta"><bdi>${esc(section.courseName)}</bdi><span>${t("الشعبة","Section")} <bdi>${esc(section.sectionNumber)}</bdi></span></span>`:"";
 const when=`<span class="ccClock">${t(work?"موعد تسليم الواجب":"بداية الامتحان",work?"Assignment due":"Exam starts")} <bdi dir="auto">${esc(time(at))}</bdi></span>`;
 const duration=work?"":`<span><bdi>${esc(item.durationInMinutes)}</bdi> ${t("دقيقة","min")}</span>`;
 return `<button type="button" class="exam ccEvent${work?" workRow":""}" data-a="${work?"task":"exam"}:${item.id}">
 <span class="ccDay" title="${esc(date(at))}"><b>${day}</b><span>${esc(month)}</span><small>${utc(at).getFullYear()}</small></span>
 <span class="ccDetail"><span class="ccTitle"><strong dir="auto">${esc(item.title)}</strong>${work && student && item.count ? gradeBadge(item.score,item.points) : '<span class="ccBadge cc-'+tone+'">'+badge+'</span>'}</span>
 ${context}<span class="ccMeta ccWhen">${when}${duration}</span></span></button>`;
}
function agenda(entries) {
  if (!entries.length) return empty(t("لا توجد مواعيد","No events"),"calendar-days");
  return '<div class="ccAgenda">'+entries.map(({exam,work},i)=>work?workRow(work):examRow(exam,i)).join("")+'</div>';
}
function gradeBadge(score,points){
  if(score == null)return ccBadge(t("بانتظار العلامة","Pending grade"),"wait");
  return '<span class="ccBadge cc-good"><bdi dir="ltr">'+esc(points == null ? String(score) : score+" / "+points)+'</bdi></span>';
}
function publicationTime(item) {
  return '<p>' + t("موعد النشر", "Publication time") + " · " +
    esc(date(item.publishAt)) + " " + esc(time(item.publishAt)) + "</p>";
}
function workRow(h) {
  const draft = h.status === 1;
  const label = draft ? (h.publishAt ? t("مجدول","Scheduled")+" · "+date(h.publishAt)+" "+time(h.publishAt) : t("مسودة","Draft"))
    : !student ? ccCount(h.count,"sent")
    : utc(h.dueAt)<now() ? t("انتهى الموعد","Closed") : t("مطلوب","To do");
  return ccSlot(h,true,(!student && !draft) ? label : esc(label),!student || !!h.count);
}
function workView() {
  return (
    '<div class="stack"><div class="between"><h2>' +
    term() +
    "</h2>" +
    (student
      ? ""
      : btn("createTask", t("واجب جديد", "New assignment"), "plus")) +
    "</div>" +
    (homework.map(workRow).join("") ||
      empty(t("لا توجد واجبات بعد", "No assignments yet"), "book-open-text")) +
    "</div>"
  );
}
function uploadField() {
  return `<label class="pdf">${t("ملف PDF اختياري حتى 5 ميغابايت", "Optional PDF up to 5 MB")}<input type="file" name="file" accept=".pdf,application/pdf"></label>`;
}
function workPublicationControls() {
  return '<section class="publishBox stack">' +
    select("publishMode", t("طريقة نشر الواجب", "Assignment publication"), [
      ["immediate", t("نشر فوري", "Publish immediately")],
      ["manual", t("حفظ كمسودة", "Save as draft")],
      ["scheduled", t("نشر تلقائي بموعد", "Schedule automatic publication")],
    ]) +
    '<div class="publishTime" hidden>' +
    field("publishAt", t("موعد النشر", "Publish at"), "datetime-local", "", "optional disabled") +
    '</div><small>' + t("المسودة لا تظهر للطلاب. النشر المجدول يتم تلقائياً في الموعد المحدد.", "Drafts stay hidden from students. Scheduled assignments publish automatically at the selected time.") + '</small></section>';
}
function taskForm(section, draft = null) {
  if (!sections.some((s) => s.isActive))
    return openScreen(addSection(), primary());
  openScreen(
    draft ? t("تعديل المسودة ونشرها","Edit and publish draft") : t("واجب جديد", "New assignment"),
    chooseSection(section) +(draft ? (draft.sectionIds?.length>1 ? "<small>"+t("سيُطبّق التعديل على كل الشعب المرتبطة بهذا الواجب.","Changes apply to all linked sections.")+"</small>" : "") : extraSections(section))+
      field("title", t("عنوان الواجب", "Title"), "text", "", "maxlength=150") +
      area(
        "instructions",
        t("اكتب التعليمات أو أرفق ملفاً", "Add instructions or attach a file"),
        "",
        false,
      ) +
      (draft?.hasFile ? "<small>"+t("سيبقى المرفق الحالي ما لم ترفع بديلاً.","The current attachment stays unless replaced.")+"</small>" : "") +
      uploadField() +
      field("dueAt", t("آخر موعد للتسليم", "Due date"), "datetime-local", "") +
      field(
        "points",
        t("العلامة الكاملة", "Total points"),
        "number",
        10,
        "min=1 max=10000",
      ) +
      field(
        "expected",
        t(
          "إجابة قصيرة للتصحيح التلقائي (اختياري)",
          "Short answer key (optional)",
        ),
        "text",
        "",
        "optional maxlength=300",
      ) +
      "<small>" +
      t(
        "اتركها فارغة للتصحيح اليدوي. التصحيح التلقائي يطابق النص كاملاً دون تمييز حالة الأحرف.",
        "Leave blank to grade manually. Automatic scoring matches the entire text ignoring case.",
      ) +
      "</small>" +
      gradePolicy(draft?.holdGrades) +
      workPublicationControls(),
    draft ? "editDraft:"+draft.id : "createTask",
    t("حفظ الواجب", "Save assignment"),
  );
  if(draft){
    const fields=activeScreen().querySelector("form").elements;
    for(const k of ["title","instructions","points","expected"]) fields[k].value=draft[k]??"";
    fields.dueAt.value=dt(draft.dueAt);
    fields.publishMode.value=draft.publishAt?"scheduled":"manual";
    fields.publishAt.value=dt(draft.publishAt);
    fields.publishMode.dispatchEvent(new Event("change",{bubbles:true}));
  }
}
function releaseButton(id, exam) {
  return btn(
    "release:" + id + ":" + (exam ? "exam" : "work"),
    t("نشر العلامات", "Publish grades"),
    "send",
    "plain",
  );
}
async function openTask(h) {
  if (student && h.status === 1) {
    if (!h.publishAt) return;
    openScreen(h.title, scheduleContext(by(sections,h.sectionId)) + publicationTime(h) +
      '<p>' + t("آخر موعد للتسليم", "Due date") + " · " + esc(date(h.dueAt)) + " " + esc(time(h.dueAt)) + "</p>");
    if (activeScreen()) activeScreen().dataset.work = h.id;
    return;
  }
  const file = (sid) =>
    btn(
      "pdf:" + h.id + ":" + sid,
      t("تنزيل الملف", "Download PDF"),
      "book-open",
      "ghost",
    );
  let body =
    `<div class="taskMeta"><b>${t("آخر موعد", "Due")} · ${date(h.dueAt)} · ${time(h.dueAt)}</b><p>${t("العلامة الكاملة", "Points")} · ${h.points}</p></div><div class="instructions" dir="auto">${esc(h.instructions)}</div>` +
    (h.hasFile ? file(0) : "");
  if (student) {
    if (!h.count && utc(h.dueAt) > now())
      return openScreen(
        h.title,
        body +
          area(
            "answer",
            h.shortAnswer
              ? t("الإجابة القصيرة", "Short answer")
              : t("اكتب الحل أو أرفقه", "Type or attach your solution"),
            "",
            h.shortAnswer,
          ) +
          (h.shortAnswer ? "" : uploadField()) +
          "<small>" +
          t("التسليم نهائي لمرة واحدة.", "One final submission.") +
          "</small>",
        "turnIn:" + h.id,
        t("تسليم الواجب", "Submit assignment"),
      );
    body += h.count
      ? "<b>" +
        t("تم التسليم", "Submitted") +
        " · " +
        (h.score == null
          ? t("بانتظار العلامة", "Pending grade")
          : h.score + " / " + h.points) +
        "</b>"
      : t("انتهى موعد التسليم", "Submissions closed");
  } else {
    if(h.status===1){
      const state=h.publishAt?t("مجدول للنشر","Scheduled for")+" · "+date(h.publishAt)+" "+time(h.publishAt):t("مسودة غير منشورة","Unpublished draft");
      openScreen(h.title,body+ccBadge(state,"wait")+btn("editDraft:"+h.id,t("تعديل المسودة ونشرها","Edit and publish draft"),"pencil"));
      activeScreen().dataset.work=h.id;
      return;
    }
    const list = await campusReports.list("work",h.id,1,false);
    body +=
      '<section class="answerKey taskAnswer"><div><h3>' +
      t("الإجابة النموذجية", "Answer key") + '</h3>' +
      (String(h.expected ?? "").trim()
        ? '<div class="keyValue" dir="auto">' + esc(h.expected) + '</div>'
        : '<div class="keyEmpty">' + icon("book-open-text") + t("لم تُضف إجابة نموذجية بعد.", "No model answer yet.") + '</div>') +
      '</div>' +
      btn("taskKey:" + h.id, String(h.expected ?? "").trim() ? t("تعديل الإجابة", "Edit answer") : t("إضافة إجابة", "Add answer"), "", "ghost") +
      "</section>";
    body +=
      campusReports.manage("work",h.id,h.holdGrades)+
      list;
  }
  openScreen(h.title, body);
  activeScreen().dataset.work = h.id;
}
async function downloadTask(id, sid) {
  const r = await fetch("/api/coursework/" + id + "/file/" + sid, {
    headers: { Authorization: "Bearer " + token },
  });
  if (!r.ok) throw Error(t("تعذّر تنزيل الملف", "Download failed"));
  const link = document.createElement("a");
  link.href = URL.createObjectURL(await r.blob());
  link.download = +sid ? "submission.pdf" : "assignment.pdf";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 30000);
}
async function postTask(form, id, draft = null) {
  const data = new FormData(form),
    file = data.get("file");
  if (!file?.size) data.delete("file");
  else if (file.size > 5242880 || (await file.slice(0, 5).text()) !== "%PDF-")
    throw Error(t("اختر ملف PDF حتى 5 ميغابايت", "Select a PDF up to 5 MB"));
  if (
    !draft?.hasFile && !data.has("file") &&
    !String(data.get(id ? "answer" : "instructions") || "").trim()
  )
    throw Error(t("اكتب نصاً أو أرفق ملفاً", "Add text or a file"));
  if (!id) {
    const mode = data.get("publishMode");
    if (!['manual','immediate','scheduled'].includes(mode)) throw Error(t("اختر طريقة النشر", "Choose a publication mode"));
    if (mode === "scheduled") {
      const publish = new Date(data.get("publishAt"));
      if (!data.get("publishAt") || publish <= now() || publish >= new Date(data.get("dueAt"))) throw Error(t("يجب أن يسبق موعد النشر موعد التسليم", "Publication must be before the due date"));
      data.set("publishAt", publish.toISOString());
    } else data.delete("publishAt");
    const due = new Date(data.get("dueAt"));
    if (due <= now())
      throw Error(t("اختر موعداً قادماً", "Choose a future deadline"));
    data.set("dueAt", due.toISOString());
  }
  if(draft)return api("coursework/"+draft.id+"/draft",data,"PUT");
  await api(id ? "coursework/" + id + "/submit" : "coursework", data);
}
function roleTitle(r) {
  return {
    student: t("إضافة طالب", "Add student"),
    instructor: t("إضافة مدرّس", "Add instructor"),
    admin: t("إضافة مسؤول", "Add administrator"),
  }[r];
}
function accountView() {
  return (
    '<section class="people"><h2>' +
    t("إنشاء حساب", "Create account") +
    "</h2><p>" +
    t(
      "اختر نوع الحساب لتحديد صلاحياته.",
      "Choose the role for the new account.",
    ) +
    "</p>" +
    [
      [
        "student",
        "graduation-cap",
        t(
          "الانضمام للشعب وتسليم الواجبات وتقديم الامتحانات",
          "Join sections, submit assignments and take exams",
        ),
      ],
      [
        "instructor",
        "book-open-text",
        t(
          "إدارة الشعب وإنشاء الأنشطة وتصحيح التسليمات",
          "Manage sections, set coursework and mark submissions",
        ),
      ],
      [
        "admin",
        "shield-check",
        t(
          "إدارة الحسابات والمساقات وجميع الشعب",
          "Manage accounts, courses and all sections",
        ),
      ],
    ]
      .map(
        ([r, i, desc]) =>
          `<button data-a="account:${r}" class="person ${r}"><span>${icon(i)}</span><div class="grow"><b>${roleTitle(r)}</b><p>${desc}</p></div>${arr()}</button>`,
      )
      .join("") +
    "</section>"
  );
}
function joinForm() {
  return `<p>${t("أدخل الرمز المكوّن من 8 أحرف وأرقام الذي شاركه المدرّس.", "Enter the 8-character code shared by your instructor.")}</p><label class="joinEntry" dir="ltr"><input name="joinCode" aria-label="${t("رمز الشعبة", "Join code")}" autocomplete="off" spellcheck="false" autocapitalize="characters" required minlength="8" pattern="[A-Za-z0-9]{8}"><span aria-hidden="true">${"<i></i>".repeat(8)}</span></label>`;
}
document.addEventListener("input", (e) => {
  const box = e.target;
  if (box.name !== "joinCode") return;
  box.value = box.value
    .replace(/[^a-z0-9]/gi, "")
    .toUpperCase()
    .slice(0, 8);
  box.parentElement
    .querySelectorAll("i")
    .forEach((cell, i) => (cell.textContent = box.value[i] || ""));
});
