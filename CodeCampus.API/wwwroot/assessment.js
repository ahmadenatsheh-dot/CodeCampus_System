"use strict";
// Each screen replaces the current content. Keep detached DOM for Back so unsaved forms survive.
const screenStack = [];
const activeScreen = () => screenStack.at(-1)?.node;
function clearScreens() {
  for (const x of screenStack) x.node.dispatchEvent(new Event("close"));
  screenStack.length = 0;
}
function backScreen(useHistory) {
  if (!screenStack.length) return;
  if (useHistory && history.state?.depth === screenStack.length) {
    history.back();
    return;
  }
  const item = screenStack.pop();
  item.node.dispatchEvent(new Event("close"));
  item.node.replaceWith(item.previous);
  if(!student)window.campusReports?.restore(item.previous);
  if(admin)window.campusAdmin?.restore(item.previous);
  document.title = item.title;
  scrollTo(0, item.y);
}
function openScreen(title, content, form = "", label = save()) {
  const previous = activeScreen() || $(examSession ? ".test" : "main .enter");
  if (!previous) return;
  const node = document.createElement("section");
  node.className = "activityPage stack" + (examSession ? " inAttempt" : "");
  node.innerHTML =
    '<div class="between wrap"><button class="navReturn" type="button" data-a="dismiss">' +
    navText(screenStack.length?t("العودة إلى ","Back to ")+esc(activeScreen().querySelector("h2").textContent):detail?.kind==="section"?t("العودة إلى الشعبة","Back to section"):t("العودة إلى ","Back to ")+esc(pages()[page][0])) +
    "</button><small>" +
    (examSession?esc(examSession.e.title):"") +
    '</small></div><div class="activityBody panel stack"><h2>' +
    esc(title) +
    "</h2>" +
    (form
      ? formPage(form, content, label)
      : '<div class="stack">' +
        content +
        '<div class="err" role="alert"></div></div>') +
    "</div>";
  screenStack.push({ node, previous, y: scrollY, title: document.title });
  previous.replaceWith(node);
  if (!translating)
    history.pushState(
      { visit: workspaceVisit, page, detail, depth: screenStack.length },
      "",
    );
  document.title = title + " · CodeCampus";
  scrollTo(0, 0);
  const heading = node.querySelector("h2");
  heading.tabIndex = -1;
  heading.focus({ preventScroll: true });
}
function assessmentList() {
  const examPage = page === "exams",
    items = examPage ? exams : homework,
    selected = detail?.kind === "scope" ? by(sections, detail.id) : null;
  if(!selected)return teachingPicker();
  const list=items.filter(x=>belongs(x,selected.id));
  const tabs = [
    ["all", t("الكل", "All")],
    ["1", t("مسودات", "Drafts")],
    ["2", t("منشورة", "Published")],
    ["3", t("مغلقة", "Closed")],
  ];
  return (
    '<div class="stack"><div class="routeBar">' +
    returnLink("subject:"+selected.courseId,t("شعب المادة","Course sections")) +
    '</div><div class="between wrap"><div class="scopeIdentity"><h2>' +
    scheduleContext(selected) +
    '</h2><span class="staffLine">'+icon("user-round")+t("المدرّس","Instructor")+' <bdi>'+esc(selected.instructorName||"—")+'</bdi></span></div>' +
    (selected.isActive
      ? btn(
          (examPage ? "newExam:" : "createTask:") + selected.id,
          examPage ? createExam() : t("واجب جديد", "New assignment"),
        )
      : "") +
    "</div>" +
    (examPage
      ? '<div class="tabs">' +
        tabs
          .map(([k, l]) => btn("filter:" + k, l, "", filter === k ? "on" : ""))
          .join("") +
        "</div>" +
        rows(
          list.filter((x) => filter === "all" || String(x.status) === filter),
        )
      : list.map(workRow).join("") ||
        empty(t("لا توجد واجبات", "No assignments"))) +
    "</div>"
  );
}
function publicationControls(e) {
  const opts = [
    ["manual", t("مسودة حتى أنشرها يدوياً", "Draft until I publish")],
    ["scheduled", t("نشر تلقائي بموعد", "Schedule publication")],
  ];
  return (
    '<section class="publishBox stack">' +
    select(
      "publishMode",
      t("طريقة النشر", "Publication"),
      e.publishAt ? opts.reverse() : opts,
    ) +
    '<div class="publishTime" ' +
    (e.publishAt ? "" : "hidden") +
    ">" +
    field(
      "publishAt",
      t("موعد النشر", "Publish at"),
      "datetime-local",
      dt(e.publishAt),
      e.publishAt ? "" : "optional disabled",
    ) +
    "</div><small>" +
    t(
      "النشر يُظهر الامتحان للطلاب. الدخول يبدأ في الموعد المحدّد أعلاه. جميع الأوقات بتوقيت جهازك.",
      "Publishing makes the exam visible. Entry opens separately. Times use your device timezone.",
    ) +
    "</small></section>"
  );
}
document.addEventListener("change", (ev) => {
  if (ev.target.name !== "publishMode") return;
  const box = ev.target.closest(".publishBox").querySelector(".publishTime");
  const enabled = ev.target.value === "scheduled";
  box.hidden = !enabled;
  box.querySelector("input").disabled = !enabled;
  box.querySelector("input").required = enabled;
});
function publicationNote(e, qs) {
  return (
    '<div class="publishBox">' +
    (e.publishAt
      ? t("النشر المجدول", "Scheduled publication") +
        " · " +
        date(e.publishAt) +
        " · " +
        time(e.publishAt)
      : t("مسودة بانتظار النشر اليدوي", "Draft awaiting manual publication")) +
    (!qs.length && e.publishAt
      ? "<p>" +
        t(
          "أضف أسئلة قبل النشر. إذا مرّ الموعد، سيُنشر الامتحان بعد حفظ الأسئلة ما دام الدخول متاحاً أو لم يبدأ بعد.",
          "Add questions before publication. If overdue, saving questions triggers automatic publication unless entry has closed.",
        ) +
        "</p>"
      : "") +
    "</div>"
  );
}
const kinds = () => [
  "",
  t("اختيار من متعدد", "Multiple choice"),
  t("صح أو خطأ", "True or false"),
  t("برمجة", "Coding"),
];
function questionPlanner(e) {
  openScreen(
    t("إعداد الأسئلة", "Build questions"),
    "<p>" +
      esc(e.title) +
      "</p><p>" +
      t(
        "حدّد عدد الأسئلة من كل نوع. اترك الأنواع غير المطلوبة على صفر.",
        "Choose the number of each question type. Leave unused types at zero.",
      ) +
      '</p><div class="planGrid">' +
      [1, 2, 3]
        .map((k) =>
          field(
            "kind" + k,
            kinds()[k],
            "number",
            k === 1 ? 1 : 0,
            'min="0" step="1" max="100"',
          ),
        )
        .join("") +
      "</div>",
    "planner:" + e.id,
    t("تجهيز القالب", "Generate template"),
  );
}
let questionSerial = 0;
function makeTemplates(id, d) {
  if (![1, 2, 3].some((k) => +d["kind" + k] > 0))
    throw Error(
      t("اختر سؤالاً واحداً على الأقل", "Choose at least one question"),
    );
  openScreen(
    by(exams, id).title,
    '<div class="between wrap"><b id="questionTotal"></b><small>' +
      t(
        "اختر الدائرة بجانب الإجابة الصحيحة.",
        "Select the radio button next to the correct answer.",
      ) +
      '</small></div><div id="blocks" class="stack"></div><div class="flex wrap">' +
      [1, 2, 3]
        .map((k) =>
          btn(
            "appendBlock:" + k,
            t("إضافة ", "Add ") + kinds()[k],
            "",
            "ghost",
          ),
        )
        .join("") +
      "</div>",
    "batch:" + id,
    t("حفظ كل الأسئلة", "Save all questions"),
  );
  for (let k = 1; k <= 3; k++) appendQuestions(k, +d["kind" + k]);
}
function appendQuestions(kind, n) {
  for (let i = 0; i < n; i++) {
    const block = document.createElement("fieldset");
    block.className = "questionBlock stack";
    block.dataset.type = kind;
    block.dataset.key = ++questionSerial;
    block.innerHTML =
      '<div class="between wrap"><h3><span class="ordinal"></span> · ' +
      kinds()[kind] +
      "</h3>" +
      btn("removeBlock", t("حذف السؤال", "Remove question"), "", "link") +
      '</div><div class="promptGrid">' +
      area("prompt", t("السؤال", "Question")) +
      field(
        "points",
        t("العلامة", "Points"),
        "number",
        1,
        'min="0.5" max="100" step="0.5"',
      ) +
      "</div>" +
      (kind === 1
        ? '<div class="choices stack"></div>' +
          btn("moreChoice", t("إضافة خيار", "Add choice"), "", "ghost")
        : kind === 2
          ? select("truth", t("الإجابة الصحيحة", "Correct answer"), [
              ["", t("اختر الإجابة", "Select answer")],
              ["true", t("صح", "True")],
              ["false", t("خطأ", "False")],
            ])
          : field("language", t("لغة البرمجة", "Language")) +
            area(
              "starter",
              t("كود البداية (اختياري)", "Starter code (optional)"),
              "",
              false,
            ) +
            area(
              "model",
              t("حل مطابق حرفياً (اختياري)", "Exact solution (optional)"),
              "",
              false,
            ) +
            "<small>" +
            codeNote() +
            "</small>");
    $("#blocks").append(block);
    if (kind === 1) for (let j = 0; j < 4; j++) addChoice(block);
  }
  countQuestions();
}
function codeNote() {
  return t(
    "اترك الحل فارغاً للتصحيح اليدوي. إدخال حل يفعّل المطابقة النصية مع مراعاة حالة الأحرف، وقد يستبعد حلولاً صحيحة بصيغ مختلفة.",
    "Leave blank for manual marking. A supplied solution enables case-sensitive text matching. Equivalent solutions written differently may score zero.",
  );
}
function countQuestions() {
  const blocks = [...document.querySelectorAll(".questionBlock")];
  blocks.forEach(
    (b, i) =>
      (b.querySelector(".ordinal").textContent =
        t("سؤال ", "Question ") + (i + 1)),
  );
  $("#questionTotal").textContent =
    t("عدد الأسئلة · ", "Questions · ") + blocks.length;
}
function addChoice(block) {
  const row = document.createElement("div");
  row.className = "choiceRow";
  row.innerHTML =
    '<input required type="radio" aria-label="' +
    t("الإجابة الصحيحة", "Correct answer") +
    '" name="answer' +
    block.dataset.key +
    '"><input required name="choice" dir="auto" aria-label="' +
    t("نص الخيار", "Choice") +
    '" placeholder="' +
    t("اكتب الخيار", "Enter choice") +
    '">' +
    btn("removeChoice", t("حذف", "Remove"), "", "link");
  block.querySelector(".choices").append(row);
}
function removeChoice(el) {
  if (el.closest(".choices").children.length <= 2)
    return toast(t("يلزم خياران على الأقل", "Keep at least two choices"));
  el.closest(".choiceRow").remove();
}
function readQuestions(form, id) {
  const blocks = [...form.querySelectorAll(".questionBlock")];
  if (!blocks.length) throw Error(t("أضف سؤالاً", "Add a question"));
  return blocks.map((block, i) => {
    const val = (name) =>
      block.querySelector('[name="' + name + '"]').value.trim();
    const q = {
      examId: +id,
      questionText: val("prompt"),
      questionType: +block.dataset.type,
      marks: +val("points"),
    };
    if (!q.questionText)
      throw Error(t("اكتب السؤال ", "Complete question ") + (i + 1));
    if (q.questionType === 1) {
      const choices = [...block.querySelectorAll(".choiceRow")];
      const values = choices.map((r) =>
        r.querySelector("[name=choice]").value.trim(),
      );
      if (
        values.some((x) => !x) ||
        new Set(values.map((v) => v.toLowerCase())).size !== values.length
      )
        throw Error(
          t(
            "تحقق من الخيارات المكررة أو الفارغة في السؤال ",
            "Check duplicate or empty choices in question ",
          ) +
            (i + 1),
        );
      q.optionJson = JSON.stringify(values);
      q.correctAnswer =
        values[choices.findIndex((r) => r.querySelector("input").checked)];
    } else if (q.questionType === 2) q.correctAnswer = val("truth");
    else
      Object.assign(q, {
        programmingLanguage: val("language"),
        starterCode: val("starter"),
        correctAnswer: val("model") || null,
      });
    return q;
  });
}
async function keyEditor(item, qid) {
  const q = qid ? by(await api("Question/exam/" + item.id), qid) : null;
  const current = q ? q.correctAnswer : item.expected;
  let editor;
  if (q && q.questionType !== 3) {
    const opts = q.questionType === 1 ? options(q) : ["true", "false"];
    editor =
      '<fieldset class="keyOptions stack">' +
      opts
        .map(
          (o) =>
            '<label><input type="radio" name="key" required value="' +
            esc(o) +
            '" ' +
            (String(current).toLowerCase() === o.toLowerCase()
              ? "checked"
              : "") +
            '><span dir="auto">' +
            esc(
              q.questionType === 1
                ? o
                : o === "true"
                  ? t("صح", "True")
                  : t("خطأ", "False"),
            ) +
            "</span></label>",
        )
        .join("") +
      "</fieldset>";
  } else
    editor = q
      ? area("key", t("الحل الجديد", "New solution"), current) +
        "<small>" +
        codeNote() +
        "</small>"
      : field(
          "key",
          t("الإجابة النموذجية", "Answer key"),
          "text",
          current,
          'maxlength="300"',
        );
  openScreen(
    t("تعديل الإجابة الصحيحة", "Edit answer key"),
    '<h3 dir="auto">' +
      esc(q ? q.questionText : item.title) +
      "</h3>" +
      editor +
      '<div class="publishBox">' +
      t(
        "سيُعاد احتساب العلامات الحالية لهذه الإجابة، بما فيها أي تصحيح يدوي لها. تبقى سياسة نشر العلامات كما هي.",
        "Recalculates scores for this answer, replacing manual scores for it. Grade visibility stays unchanged.",
      ) +
      (!q
        ? "<p>" +
          t(
            "الملفات بلا نص تبقى للتصحيح اليدوي.",
            "File-only submissions remain manually graded.",
          ) +
          "</p>"
        : "") +
      "</div>",
    "key:" + item.id + (qid ? ":" + qid : ""),
    t("حفظ وإعادة التصحيح", "Save and regrade"),
  );
}

// Rebuild translated form labels without discarding the instructor's work.
let translating = false;
async function translateScreens() {
  const snapshots = screenStack.map(({ node }) => {
    const form = node.querySelector("form");
    const [kind, id, question] = form?.dataset.form?.split(":") || [];
    const section = form?.elements.sectionId?.value;
    const blocks = Array.from(node.querySelectorAll(".questionBlock"), (b) => [
      Number(b.dataset.type),
      b.querySelectorAll(".choiceRow").length,
    ]);
    let rebuild;
    if (node.dataset.exam)
      rebuild = () => showExam(by(exams, node.dataset.exam));
    else if (node.dataset.work)
      rebuild = () => openTask(by(homework, node.dataset.work));
    else if (kind === "exam") rebuild = () => examForm(section, by(exams, id));
    else if (kind === "editDraft") rebuild = () => taskForm(section,by(homework,id));
    else if (kind === "createTask") rebuild = () => taskForm(section);
    else if (kind === "turnIn") rebuild = () => openTask(by(homework, id));
    else if (kind === "key")
      rebuild = () => keyEditor(by(question ? exams : homework, id), question);
    else if (kind === "planner") rebuild = () => questionPlanner(by(exams, id));
    else if (kind === "batch")
      rebuild = () => {
        makeTemplates(id, { kind1: 1, kind2: 0, kind3: 0 });
        $("#blocks").replaceChildren();
        for (const [type, n] of blocks) {
          appendQuestions(type, 1);
          const b = $("#blocks").lastElementChild;
          const choices = b.querySelector(".choices");
          if (choices) {
            choices.replaceChildren();
            for (let j = 0; j < n; j++) addChoice(b);
          }
        }
        countQuestions();
      };
    return { rebuild, node };
  });
  const y = scrollY;
  translating = true;
  try {
    render();
    for (const { node, rebuild } of snapshots) {
      if (!rebuild) break;
      await rebuild();
      const old = node.querySelectorAll("input,textarea,select");
      activeScreen()
        .querySelectorAll("input,textarea,select")
        .forEach((f, i) => {
          const prev = old[i];
          if (!prev || prev.type !== f.type || f.type === "hidden") return;
          if (f.type === "radio") f.checked = prev.checked;
          else if (f.type === "file") f.files = prev.files;
          else if (f.name === prev.name) f.value = prev.value;
          if (f.name === "publishMode")
            f.dispatchEvent(new Event("change", { bubbles: true }));
        });
    }
    scrollTo(0, y);
  } finally {
    translating = false;
  }
}
