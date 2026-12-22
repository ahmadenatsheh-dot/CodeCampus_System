"use strict";
const $ = (s) => document.querySelector(s),
  root = $("#root"),
  demo = !!window.previewData;
let ar = localStorage.getItem("language") !== "en",
  token = demo ? "" : sessionStorage.getItem("campus"),
  me,
  student,
  admin,
  sem,
  sections = [],
  exams = [],
  attempts = [],
  page = "home",
  filter = "all",
  month = new Date(),
  picked = null,
  authStep = "login",
  email = "",
  examSession,
  offset = 0,
  notice,
  request = 0;
const t = (a, b) => (ar ? a : b),
  esc = (x) =>
    String(x ?? "").replace(
      /[&<>"']/g,
      (c) =>
        ({
          "&": "&amp;",
          "<": "&lt;",
          ">": "&gt;",
          '"': "&quot;",
          "'": "&#39;",
        })[c],
    ),
  icon = (n) => ICONS[n] || "",
  arr = () => '<span class="flex flip">' + icon("chevron-right") + "</span>",
  btn = (a, label, i = "", cl = "btn") =>
    '<button type="button" class="' +
    cl +
    '" data-a="' +
    a +
    '">' +
    icon(i) +
    label +
    "</button>",
  sq = (a, i, label) =>
    '<button class="square" type="button" title="' +
    esc(label) +
    '" aria-label="' +
    esc(label) +
    '" data-a="' +
    a +
    '">' +
    icon(i) +
    "</button>",
  brand =
    '<div class="brand"><span class="monogram">&lt;/&gt;</span><span>Code<em>Campus</em></span></div>',
  scene =
    '<div class="scene"><img class="sunlit" src="campus.svg" alt=""><img class="night" src="night.svg" alt=""><span class="star">✦</span><span class="star">✦</span></div>',
  lang = () => btn("lang", t("EN", "عربي"), "languages", "ghost"),
  empty = (s, i = "inbox") =>
    '<div class="empty">' + icon(i) + esc(s) + "</div>",
  now = () => Date.now() + offset,
  utc = (x) =>
    new Date(
      typeof x === "string" && !/(Z|[+-]\d\d:\d\d)$/.test(x) ? x + "Z" : x,
    ),
  fmt = (x, opts) => utc(x).toLocaleString(t("ar-PS-u-nu-latn", "en-US"), opts),
  date = (x) => fmt(x, { day: "numeric", month: "short", year: "numeric" }),
  time = (x) => fmt(x, { hour: "numeric", minute: "2-digit" }),
  dayKey = (x) => utc(x).toDateString(),
  by = (list, id) => list.find((x) => x.id == id),
  role = () =>
    student
      ? t("طالب", "Student")
      : admin
        ? t("مسؤول", "Admin")
        : t("مدرّس", "Instructor"),
  join = () => t("انضم لشعبة", "Join section"),
  save = () => t("حفظ", "Save"),
  createExam = () => t("إنشاء امتحان", "Create exam"),
  addSection = () => t("إنشاء شعبة", "Create section"),
  theme = (i) =>
    [
      "--paper:#dedfff;--pen:#33278e;--paint:linear-gradient(120deg,#4732ef,#347dff)",
      "--paper:#ffe2d6;--pen:#89320e;--paint:linear-gradient(120deg,#ff5646,#ffac23)",
      "--paper:#c6f7ef;--pen:#00594e;--paint:linear-gradient(120deg,#008c94,#20dfaf)",
    ][i % 3];
function modeLabel() {
  return document.documentElement.dataset.mode === "dark"
    ? t("الوضع الفاتح", "Light mode")
    : t("الوضع الداكن", "Dark mode");
}
function controls() {
  return (
    '<div class="flex tools">' +
    sq(
      "mode",
      document.documentElement.dataset.mode === "dark" ? "sun" : "moon",
      modeLabel(),
    ) +
    lang() +
    "</div>"
  );
}
function language() {
  document.documentElement.lang = t("ar", "en");
  document.documentElement.dir = t("rtl", "ltr");
}
function toast(msg) {
  clearTimeout(notice);
  let el = $("#toast");
  el.textContent = msg;
  el.className = "show";
  notice = setTimeout(() => (el.className = ""), 3500);
}
function error(e) {
  let el = $("#root .err");
  if (el) el.textContent = e.message;
  else toast(e.message);
}
function logout() {
  request++;
  if(examSession){clearInterval(examSession.timer);clearTimeout(examSession.delay)}
  resetCourses();window.campusAdmin?.reset();
  clearPictures();
  discardQueue();token = me = examSession = null;
  sessionStorage.removeItem("campus");
  clearScreens();
  page = "home";
  detail = null;
  catalog = [];
  roster = [];
  email = "";
  history.replaceState(null, "");
  auth("login");
}
async function api(path, data, method = data ? "POST" : "GET") {
  if (demo)
    throw Error(
      t(
        "المعاينة للقراءة فقط. شغّل المشروع لاستخدام الحسابات الحقيقية.",
        "Read-only preview. Run the project for live actions.",
      ),
    );
  const sentToken=token;
  const r = await fetch("/api/" + path, {
    method,
    cache: "no-store",
    headers: {
      ...(token ? { Authorization: "Bearer " + token } : {}),
      ...(data!=null && !(data instanceof FormData)
        ? { "Content-Type": "application/json" }
        : {}),
    },
    body:
      data instanceof FormData
        ? data
        : data !== undefined && data !== null
          ? JSON.stringify(data)
          : undefined,
    signal: AbortSignal.timeout(20000),
  }).catch(() => {
    throw Error(
      t(
        "تعذّر الاتصال بالخادم. حاول مجدداً.",
        "Connection failed. Please retry.",
      ),
    );
  });
  if (r.headers.get("date"))
    offset = Date.parse(r.headers.get("date")) - Date.now();
  const raw = await r.text();
  let body;
  try {
    body = JSON.parse(raw);
  } catch {
    body = raw;
  }
  if (sentToken && sentToken!==token) throw Error(t("انتهت الجلسة","Session ended"));
  if (r.ok) return body;
  if (r.status === 401 && token) logout();
  if(body?.message==="Account suspended."){
    const msg=blockedLabel();if($(".identity .err"))$(".identity .err").textContent=msg;
    throw Error(msg)
  }
  const message =
    body?.message || Object.values(body?.errors || {}).flat()[0] || "";
  const reasons = [
    [/Publication must/i, "اختر وقت نشر قادماً يسبق آخر موعد للدخول."],
    [/Invalid choices/i, "تحقق من الخيارات والإجابة الصحيحة."],
    [/Last active administrator/i,"لا يمكن حظر آخر مسؤول نشط."],
    [/Instructor not found/i, "لم نجد مدرّساً نشطاً بهذا البريد أو الرقم."],
    [/Instructor already assigned/i, "المدرّس مضاف لهذه المادة."],
    [
      /Course with code/i,
      "رقم المادة مستخدم لهذا المدرّس. افتح المادة لإضافة شعبة.",
    ],
    [
      /Section.*already exists/i,
      "رقم الشعبة مستخدم لهذه المادة في الفصل الحالي.",
    ],
    [/No registered student/i, "تحقق من البريد أو الرقم الجامعي لكل طالب."],
    [
      /academic email/i,
      "استخدم بريد الجامعة الذي يسبق فيه الرقم الجامعي علامة @ مباشرة.",
    ],
    [
      /invalid staff number/i,
      "أدخل رقماً وظيفياً يتضمن أرقاماً، ويمكن إضافة حروف إنجليزية أو شرطة.",
    ],
    [/invalid or expired ticket/i, "انتهت صلاحية التحقق. اطلب رمزاً جديداً."],
    [/invalid.*code|code.*expired/i, "الرمز غير صحيح أو انتهت صلاحيته."],
    [/current password is incorrect/i, "كلمة المرور الحالية غير صحيحة."],
    [/different from/i, "اختر كلمة مرور مختلفة عن الحالية."],
    [/passwords do not match/i, "كلمتا المرور غير متطابقتين."],
    [
      /already registered|already in use|already exists/i,
      "البيانات مسجلة مسبقاً.",
    ],
    [/already enrolled in another section of this course/i, "لا يمكن التسجيل في شعبتين للمادة نفسها خلال الفصل نفسه."],
    [/enrolled/i, "تحقق من تسجيل الطالب في الشعبة."],
    [/capacity/i, "الشعبة ممتلئة."],
    [/expired/i, "انتهت المهلة. اطلب رمزاً جديداً."],
    [/confirm your email/i, "فعّل بريدك الإلكتروني أولاً."],
    [/password|credentials/i, "تحقق من البريد وكلمة المرور وشروطها."],
    [/code/i, "تحقق من الرمز المدخل."],
    [/active attempt/i, "لديك محاولة نشطة. حدّث الصفحة لاستكمالها."],
    [/questions/i, "تأكد من وجود أسئلة في الامتحان."],
  ];
  if(path==="Auth/login"&&[400,401,404,409].includes(r.status))throw Error(t("تحقق من البريد الإلكتروني وكلمة المرور.","Check your email and password."));
  const fallback = {
    400: t("راجع الحقول المطلوبة.", "Check the required fields."),
    401: t(
      "تحقق من بيانات الدخول أو الرمز.",
      "Check your credentials or code.",
    ),
    403: t("لا تملك الصلاحية.", "Access denied."),
    404: t("تعذّر العثور على البيانات.", "Record not found."),
    409: t(
      "تعذّر تنفيذ الطلب بحالته الحالية.",
      "Operation unavailable in current state.",
    ),
    429: t("طلبات كثيرة، حاول لاحقاً.", "Too many requests. Try again later."),
  };
  const failure=Error(
    (r.status < 500 &&
      r.status !== 429 &&
      (ar
        ? reasons.find(([re]) => re.test(message))?.[1]
        : message.replace(/with ID '[^']*'/gi, ""))) ||
      fallback[r.status] ||
      t("حدث خطأ في الخادم.", "Server error."),
  );
  if(r.headers.has("X-OTP-Remaining"))failure.attempts=Number(r.headers.get("X-OTP-Remaining"));
  if(r.headers.get("X-OTP-Blocked")==="1"){
    failure.blockSeconds=Number(r.headers.get("Retry-After"))||900;
    failure.message=t("أوقفنا التحقق مؤقتًا. حاول مجددًا بعد انتهاء المهلة.","Verification is paused. Please try again later.");
  }
  failure.otpExpired=r.headers.get("X-OTP-Expired")==="1";
  if(r.headers.has("X-OTP-Wait"))failure.otpWait=Number(r.headers.get("X-OTP-Wait"));
  throw failure;
}
const field = (name, label, type = "text", value = "", attrs = "") =>
    "<label>" +
    label +
    '<span class="eye"><input name="' +
    name +
    '" type="' +
    type +
    '" value="' +
    esc(value) +
    '" ' +
    (attrs.includes("optional") ? "" : "required ") +
    attrs.replace("optional", "") +
    ">" +
    (type === "password"
      ? '<button type="button" data-a="eye" aria-label="' +
        t("إظهار أو إخفاء", "Toggle visibility") +
        '">' +
        icon("eye") +
        "</button>"
      : "") +
    "</span></label>",
  select = (n, l, choices) =>
    "<label>" +
    l +
    '<select name="' +
    n +
    '" required>' +
    choices
      .map(
        ([v, label]) =>
          '<option value="' + esc(v) + '">' + esc(label) + "</option>",
      )
      .join("") +
    "</select></label>",
  area = (n, l, v = "", required = true) =>
    "<label>" +
    l +
    '<textarea dir="auto" name="' +
    n +
    '" ' +
    (required ? "required" : "") +
    ">" +
    esc(v) +
    "</textarea></label>",
  pass = (n,l) =>
    field(n,l,"password","",'data-strength minlength="8" autocomplete="new-password" aria-describedby="passRules"') +
    `<div class="passGauge" data-level="0"><div>${t("قوة كلمة المرور","Password strength")}<strong role="status"></strong></div><span aria-hidden="true"></span><small id="passRules">${t("٨ أحرف على الأقل، تشمل حرفًا إنجليزيًا كبيرًا وآخر صغيرًا ورقمًا ورمزًا.","At least 8 characters, including uppercase and lowercase letters, a number and a symbol.")}</small></div>`,
  submit = (l) =>
    '<div class="err" role="alert"></div><button class="btn" type="submit">' +
    l +
    "</button>",
  account = () =>
    field(
      "fullName",
      t("الاسم الكامل", "Full name"),
      "text",
      "",
      'maxlength="100" autocomplete="name"',
    ) +
    mail() +
    pass("password", t("كلمة المرور", "Password")),
  mail = () =>
    field(
      "email",
      t("البريد الإلكتروني", "Email address"),
      "email",
      email,
      'autocomplete="email" placeholder="name@university.edu"',
    ); 
document.addEventListener("keydown",e=>{
 if(e.key==="Escape"&&document.body.classList.contains("menu"))closeDrawer();
});
const compact = matchMedia("(max-width:930px)");
function syncDrawer() {
  const aside = $("aside");
  if (!aside) return;
  const open = compact.matches
    ? document.body.classList.contains("menu")
    : !document.body.classList.contains("folded");
  aside.inert = !open;
  $("main").inert = compact.matches && open;
  $('[data-a="menu"]').setAttribute("aria-expanded", String(open));
}
function closeDrawer() {
  document.body.classList.remove("menu");
  syncDrawer();
  $('[data-a="menu"]')?.focus({ preventScroll: true });
}
compact.addEventListener("change", () => {
  document.body.classList.remove("menu");
  syncDrawer();
});
let profileReadAt = -Infinity;
async function load(navigation = false) {
  clearScreens();
  document.body.classList.remove("identity");
  const key = ++request;
  language();
  root.innerHTML = '<div class="spinner"></div>';
  try {
    // Only reuse the profile on navigation. All data requests still require server authorization.
    const reuse = navigation === true && me && performance.now() - profileReadAt < 15000;
    const user = demo ? previewData(ar).user : reuse ? me : await api("Auth/me");
    if (key !== request) return;
    if (!reuse) profileReadAt = performance.now();
    if(user.role!=="Student"&&!demo)await Promise.all([import("./reports.js?v=4.3.0"),user.role==="Admin"?import("./oversight.js?v=4.3.0"):null]);
    const academic=!["profile","terms","archive","oversight","accounts"].includes(page);
    const [term, classes, tests, tries, tasks = [], subjects = []] = demo
      ? previewData(ar).data
      : await Promise.all([
          api("Semester/active"),
          academic?api("workspace/sections"):[],
          academic?api("Exam"):[],
          academic&&user.role === "Student" ? api("ExamAttempt/my") : [],
          academic?api("coursework"):[],
          !academic||user.role==="Student"||page==="calendar"||page==="results" ? [] : api("Courses"),
        ]);
    if (key !== request) return;
    if(academic&&user.role==="Student"&&!demo){
      const running=tries.find(a=>!a.isSubmitted&&utc(a.expiresAt)>now());
      if(!running)discardQueue();
      if(running&&!by(tests,running.examId))tests.push(await api("ExamAttempt/"+running.id+"/resume"));
    }
    const members =
      detail?.kind === "section" &&
      user.role !== "Student" &&
      by(classes, detail.id)
        ? await getRoster(detail.id)
        : [];
    await loadImages(user, page==="courses"&&detail?.kind==="course"?classes.filter(s=>s.courseId==detail.id):detail?.kind==="section"?classes.filter(s=>s.id==detail.id):[], key);
    if (key !== request) return;
    clearPictures();
    me = user;
    catalog = subjects;
    roster = members;
    student = user.role === "Student";
    admin = user.role === "Admin";
    sem = term;
    sections = classes;
    const listed = item => !student || item.status !== 1 || !!item.publishAt;
    exams = tests.filter(listed)
      .filter((e) => by(classes, e.sectionId)||tries.some(a=>a.examId===e.id&&!a.isSubmitted))
      .sort((a, b) => utc(a.startTime) - utc(b.startTime));
    homework = tasks.filter(listed).filter((h) => by(classes, h.sectionId));
    attempts = tries;
    if(!history.state?.visit)rememberPage(false);
    render();
  } catch (e) {
    if (key === request)
      root.innerHTML =
        '<div class="empty"><p>' +
        esc(e.message) +
        "</p>" +
        btn("reload", t("إعادة المحاولة", "Retry"), "refresh-cw") +
        btn("logout", t("تسجيل الخروج", "Sign out"), "", "link") +
        "</div>";
  }
}
const pages = () => ({
  home: [t("الرئيسية", "Overview"), "layout-dashboard"],
  sections: [
    student ? t("مساقاتي", "My courses") : t("الشعب", "Sections"),
    "book-open",
  ],
  exams: [t("الامتحانات", "Exams"), "clipboard-list"],
  results: [t("النتائج", "Results"), "chart-no-axes-column"],
  homework: [t("الواجبات", "Assignments"), "book-open-text"],
  calendar: [t("التقويم", "Calendar"), "calendar-days"],
  archive:[t("الأرشيف الأكاديمي","Archive"),"library"],
  ...(!student ? { courses: [t("المواد", "Courses"), "library"] } : {}),
  profile: [t("الملف الشخصي", "Profile"), "user-round"],
  ...(admin
    ? {
        oversight:[t("مركز الرقابة","Oversight"),"users"],
        terms:[t("الفصول الدراسية","Semesters"),"calendar-days"],
        accounts: [t("الحسابات", "Accounts"), "users"],
      }
    : {}),
});
function art(index) {
  const shape = [
    '<rect x="104" y="26" width="106" height="63" rx="7" fill="white"/><path d="M104 39h106M142 52l-12 11 12 10m30-21 12 11-12 10m-11-26-10 32M95 88h124l-6 7H101Z"/><path d="M110 33h2m5 0h2m5 0h2" stroke-width="4"/>',
    '<ellipse rx="49" ry="17" transform="translate(155 55) rotate(-32)"/><ellipse rx="49" ry="17" transform="translate(155 55) rotate(32)"/><ellipse rx="17" ry="48" cx="155" cy="55"/><circle cx="155" cy="55" r="8" fill="white"/><circle cx="188" cy="22" r="5" fill="currentColor"/><circle cx="115" cy="43" r="4" fill="currentColor"/>',
    '<path d="M153 35v19h-43v19m43-19h43v19m-43-19v19"/><g fill="white"><rect x="134" y="13" width="38" height="24" rx="6"/><rect x="92" y="70" width="36" height="23" rx="6"/><rect x="135" y="70" width="36" height="23" rx="6"/><rect x="178" y="70" width="36" height="23" rx="6"/></g><path d="M148 25h10m-53 57h10m33 0h10m33 0h10"/>',
  ][index % 3];
  return (
    '<svg viewBox="0 0 310 110" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-linecap="round"><circle cx="155" cy="55" r="76" fill="white" opacity=".28" stroke="none"/><path d="M0 94q62 5 63-34T101 0M213 110q-5-45 60-53t45-60" opacity=".18" stroke-dasharray="5 5"/><path d="M81 64h14m-7-7v14m130-42h12m-6-6v12m26 44h8m-4-4v8" opacity=".65"/><g transform="rotate(-6 155 55)">' +
    shape +
    "</g></svg>"
  );
}
function subject(s) {
  const name = s.courseName
    .toLowerCase()
    .normalize("NFKD")
    .replace(/[\u064b-\u065f]/g, "");
  const rules = [
    [/program|coding|تطوير|برمج|web|ويب/, "laptop", 0],
    [
      /mathem|calculus|algebra|statistic|رياض|تفاضل|جبر|احصاء|معادلات/,
      "calculator",
      1,
    ],
    [/data structure|algorithm|تراكيب|تركيب البيانات|خوارزم/, "graph", 2],
    [/cyber|security|امن|تشفير/, "shield-check", 0],
    [/database|قواعد|قاعدة بيانات/, "database", 2],
    [/physic|فيزياء/, "atom", 1],
    [/network|شبكات/, "network", 2],
    [/computer|architecture|logic|حاسوب|عمارة|رقمي/, "cpu", 0],
    [/chemistry|كيمياء/, "flask-conical", 2],
    [/language|english|لغة|انجليزي|عربي/, "languages", 1],
    [/design|art|تصميم/, "palette", 1],
  ];
  const hash = Array.from(String(s.courseCode || name)).reduce(
    (v, c) => (31 * v + c.charCodeAt(0)) >>> 0,
    0,
  );
  return (
    rules.find(([pattern]) => pattern.test(name)) || [
      null,
      ["globe", "book-open-text", "graduation-cap"][hash % 3],
      hash % 3,
    ]
  );
}
function artwork(s) {
  if (s.picture)
    return '<img class="cover-photo" alt="" src="' + s.picture + '">';
  const [, symbol] = subject(s),
    idx = ["laptop", "atom", "graph"].indexOf(symbol);
  if (idx >= 0) return art(idx);
  return art(0).replace(
    /<g transform="rotate.*?<\/g>/,
    '<g transform="translate(112 12) rotate(-9 43 43) scale(3.58)" stroke-width="1.55">' +
      icon(symbol).replace(/<svg[^>]*>|<\/svg>/g, "") +
      "</g>",
  );
}
function card(s, i) {
  return (
    '<button class="card" data-a="section:' +
    s.id +
    '" style="' +
    theme(subject(s)[2]) +
    '"><div class="art"' + (s.picture?"":' data-section-cover="'+s.id+'"') + '>' +
    subjectDesign(s) +
    '<span class="pill">' +
    t("شعبة ", "Sec. ") +
    s.sectionNumber +
    '</span></div><div class="caption between"><div><h3>' +
    esc(s.courseName) +
    '</h3><small class="ccCardInfo"><bdi>' + esc(s.instructorName) + '</bdi>' +
    (s.isActive ? "" : ccBadge(t("غير نشطة","Inactive"),"bad")) +
    '</small><small class="ccMeta"><span>'+t("رمز المادة","Course code")+' <bdi>'+esc(s.courseCode)+'</bdi></span></small></div>' +
    arr() +
    "</div></button>"
  );
}
const active = (e) =>
    attempts.find(
      (a) => a.examId === e.id && !a.isSubmitted && utc(a.expiresAt) > now(),
    ),
  future = (e) => (student && e.status === 1 && !!e.publishAt) || utc(e.startTime) > now(),
  available = (e) =>
    (!student || e.status !== 1) && !future(e) &&
    (!e.endTime || utc(e.endTime) >= now()) &&
    attempts.filter((a) => a.examId === e.id).length < e.maxAttempts,
  upcoming = (e) => active(e) || future(e) || available(e),
  status = (e) =>
    !student
      ? ["", t("مسودة", "Draft"), t("منشور", "Published"), t("مغلق", "Closed")][
          e.status
        ]
      : active(e)
        ? t("استكمال", "Resume")
        : future(e)
          ? t("قادم", "Upcoming")
          : available(e)
            ? t("متاح الآن", "Open now")
            : t("منتهٍ", "Ended");
function examRow(e, i) {
  const live = student ? active(e) || available(e) : e.status === 2;
  return ccSlot(e,false,esc(status(e)),live);
}
function calendar() {
  const events = timetable();
  const y = month.getFullYear(),
    m = month.getMonth(),
    start = new Date(y, m, 1).getDay();
  let html =
    '<div class="panel cal"><div class="between"><h3>' +
    fmt(month, { month: "long", year: "numeric" }) +
    '</h3><div class="flex">' +
    sq("prev", ar ? "chevron-right" : "chevron-left", t("السابق", "Previous")) +
    sq("next", ar ? "chevron-left" : "chevron-right", t("التالي", "Next")) +
    '</div></div><div class="week">' +
    t(["ح", "ن", "ث", "ر", "خ", "ج", "س"], ["S", "M", "T", "W", "T", "F", "S"])
      .map((d) => "<span>" + d + "</span>")
      .join("") +
    "<i></i>".repeat(start);
  for (let n = 1; n <= new Date(y, m + 1, 0).getDate(); n++) {
    let d = dayKey(new Date(y, m, n));
    html +=
      '<button class="' +
      (dayKey(new Date()) === d ? "today " : "") +
      ((picked || dayKey(new Date())) === d ? "pick " : "") +
      (events.some((e) => dayKey(e.at) === d) ? "dot" : "") +
      '" data-a="day:' +
      n +
      '">' +
      n +
      "</button>";
  }
  return (
    html +
    "</div><div class=seasonList>" +
    events
      .filter(
        (e) =>
          utc(e.at).getFullYear() === y &&
          utc(e.at).getMonth() === m &&
          (!picked || page !== "calendar" || dayKey(e.at) === picked),
      )
      .map(
        ({ at, work, exam }) =>
          `<button data-a="${work ? "task:" + work.id : "exam:" + exam.id}"><b>${utc(at).getDate()}</b><span>${work ? t("واجب", "Assignment") : t("امتحان", "Exam")} · ${esc((work || exam).title)}</span><small>${time(at)}</small></button>`,
      )
      .join("") +
    "</div></div>"
  );
}
const rows = (list) =>
    list.map(examRow).join("") ||
    empty(t("لا توجد امتحانات هنا", "No exams here"), "calendar-check"),
  cards = (list) =>
    list.length
      ? '<div class="grid cards">' + list.map(card).join("") + "</div>"
      : empty(
          t("لا توجد شعب لهذا الفصل بعد", "No sections this semester yet"),
          "book-open",
        ),
  allLink = (a) => btn(a, t("عرض الكل", "View all") + arr(), "", "link"),
  primary = () =>
    student
      ? btn("join", join(), "plus")
      : btn("newSection", addSection(), "plus"),
  term = () => !sem?.type?t("لا يوجد فصل نشط","No active semester"):
    [
      "",
      t("الفصل الأول", "First semester"),
      t("الفصل الثاني", "Second semester"),
      t("الفصل الصيفي", "Summer semester"),
    ][sem.type] +
    " · " +
    utc(sem.startDate).getFullYear();
function currentSubjects(){
 const courses=new Map();
 for(const c of catalog)if(!student&&c.isActive)courses.set(c.id,{...c,count:0});
 for(const s of sections){
  if(!courses.has(s.courseId))courses.set(s.courseId,{id:s.courseId,courseName:s.courseName,courseCode:s.courseCode,ownerName:s.ownerName||s.instructorName,count:0});
  courses.get(s.courseId).count++;
 }
 return [...courses.values()].sort((a,b)=>Number(!!b.count)-Number(!!a.count))
}
function courseTiles(items,prefix){
 if(!items.length)return empty(t("لا توجد مواد","No courses"));
 return '<div class="subjectTiles">'+items.map(c=>`<button type="button" class="courseTile" data-a="${prefix}:${c.id}">
 <div class="art" data-course-picture="${c.id}">${subjectDesign(c)}</div>
 <div class="tileText"><h3>${esc(c.courseName)}</h3>
 <span class="tileTeacher">${icon("user-round")}<bdi>${esc(c.ownerName||"—")}</bdi></span>
 <div class="tileFoot"><span>${t("رمز المادة","Course code")} <bdi>${esc(c.courseCode)}</bdi></span><span>${t("الشعب","Sections")} <bdi>${c.count}</bdi></span></div></div></button>`).join("")+"</div>"
}
function sectionTiles(items,prefix,course){
 // Reuse the established section-card component so every section view
 // keeps the same cover ratio, badge placement, typography and card sizing.
 return cards(items);
}

function homeStep(){
 const courses=currentSubjects();
 if(detail.kind==="homeList")return '<div class="stack">'+returnLink("home",t("الرئيسية","Home"))+'<h2>'+t("المواد","Courses")+'</h2>'+courseTiles(courses,"homeSubject")+'</div>';
 const c=by(courses,detail.id);
 if(!c)return home();
 const items=sections.filter(s=>s.courseId==c.id).sort((a,b)=>a.sectionNumber-b.sectionNumber);
 return `<div class="stack">${returnLink("home",t("الرئيسية","Home"))}<div class="between wrap"><h2>${esc(c.courseName)}</h2>${!student&&c.canTeach&&c.isActive?btn("newSection:"+c.id,addSection(),"plus"):""}</div>
 <h3>${t("اختر الشعبة","Choose a section")}</h3>${sectionTiles(items,"section",c)}</div>`
}

function home() {
  const list = exams
    .filter((e) => (student ? upcoming(e) : e.status !== 3))
    .sort((a, b) => Number(!!active(b)) - Number(!!active(a)));
  return (
    '<div class="hero">' +
    academicBanner() +
    '<div class="intro"><div class="pill">' +
    icon("graduation-cap") +
    term() +
    "</div><h1>" +
    t("أهلاً، ", "Hello, ") +
    esc(me.fullName.split(" ")[0]) +
    "</h1><p>" +
    (student
      ? list.length
        ? t(
            list.length === 1
              ? "لديك امتحان واحد متاح أو قادم."
              : list.length === 2
                ? "لديك امتحانان متاحان أو قادمان."
                : "امتحاناتك المتاحة والقادمة: " + list.length,
            "You have " +
              list.length +
              " upcoming or open exam" +
              (list.length === 1 ? "" : "s") +
              ".",
          )
        : t(
            "جدولك خالٍ من الامتحانات القادمة.",
            "No upcoming exams on your schedule.",
          )
      : t(
          "تابع موادك وامتحاناتك لهذا الفصل.",
          "Manage your courses and exams this semester.",
        )) +
    "</p>" +
    (student?primary():btn("courseForm",t("مادة جديدة","New course"),"plus")) +
    '</div></div><section class="block"><div class="between"><h2>'+t("المواد","Courses")+"</h2>"+allLink("homeList")+"</div>"+
    courseTiles(currentSubjects().slice(0,3),"homeSubject") +
    '</section><div class="grid cols block"><div class="panel"><div class="between"><h2>' +
    t("المواعيد القادمة", "Upcoming deadlines") +
    "</h2>" +
    allLink("calendar") +
    "</div>" +
    agenda(
      timetable()
        .filter(({ work, exam }) =>
          work
            ? utc(work.dueAt) > now() && (!student || !work.count)
            : list.includes(exam) && (student || utc(exam.startTime) > now()),
        )
        .slice(0, 4),
    ) +
    "</div>" +
    calendar() +
    "</div>"
  );
}
function view() {
  if(!student&&["sections","exams","homework"].includes(page)&&(!detail||detail.kind==="subject"))return teachingPicker();
  if (!student && ["exams", "homework"].includes(page)) return assessmentList();
  if (page === "homework") return workView();
  if(page==="home"&&detail?.kind?.startsWith("home"))return homeStep();
  if (page === "home") return (!sem?.type?pane(term(),admin?btn("terms",pages().terms[0]):""):"")+home();
  if (page === "sections" || page === "courses") return directory();
  if (page === "calendar")
    return (
      '<div class="grid cols"><div class="panel"><div class="between"><h2>' +
      (picked ? date(new Date(picked)) : t("جدول المواعيد", "Schedule")) +
      "</h2>" +
      btn("clear", t("الكل", "All"), "", "link") +
      "</div>" +
      agenda(timetable().filter((e) => !picked || dayKey(e.at) === picked)) +
      "</div>" +
      calendar() +
      "</div>"
    );
  if (page === "exams") {
    let tabs = student
      ? [
          ["all", t("الكل", "All")],
          ["now", t("المتاحة", "Open")],
          ["later", t("القادمة", "Upcoming")],
        ]
      : [
          ["all", t("الكل", "All")],
          ["1", t("مسودات", "Drafts")],
          ["2", t("منشورة", "Published")],
          ["3", t("مغلقة", "Closed")],
        ];
    return (
      '<div class="stack"><div class="between wrap"><div class="tabs">' +
      tabs
        .map(([k, v]) => btn("filter:" + k, v, "", filter === k ? "on" : ""))
        .join("") +
      "</div>" +
      (student ? "" : btn("newExam", createExam(), "plus")) +
      "</div>" +
      rows(
        exams.filter(
          (e) =>
            filter === "all" ||
            (student
              ? filter === "now"
                ? active(e) || available(e)
                : future(e)
              : e.status == filter),
        ),
      ) +
      "</div>"
    );
  }
  if(page==="terms"||page==="archive")return '<section id="termOffice" class="stack"><div class="spinner"></div></section>';
  if(page==="oversight"&&admin)return campusAdmin.directory();
  if(page==="results"&&!student)return campusReports.sectionPicker();
  if (page === "results")
    return (
      '<div class="stack">' +
      (student
        ? attempts
            .filter((a) => a.isSubmitted)
            .map(
              (a) =>
                '<button class="exam" data-a="result:' +
                a.id +
                '"><div class="avatar">' +
                icon("award") +
                '</div><div class="grow"><h3>' +
                esc(
                  by(exams, a.examId)?.title || t("امتحان سابق", "Past exam"),
                ) +
                "</h3><p>" +
                date(a.submittedAt) +
                " · " +
                t("المحاولة ", "Attempt ") +
                a.attemptNumber +
                "</p></div><b>" +
                gradeBadge(a.totalScore,a.points) +
                arr() +
                "</button>",
            )
            .join("") ||
          empty(t("لا توجد محاولات مسلّمة", "No submitted attempts"))
        : rows(exams.filter((e) => e.status !== 1))) +
      homework
        .filter((h) => !student || h.count)
        .map(workRow)
        .join("") +
      "</div>"
    );
  if (page === "profile") return profilePage();
  if (page === "accounts" && admin)
    return detail?.kind === "account" ? accountPage(detail.id) : accountView();
  return home();
}
const avatar = () =>
  '<span class="avatar">' +
  (me.picture
    ? '<img alt="" src="' + me.picture + '">'
    : esc(me.fullName.trim().slice(0, 1))) +
  "</span>";
let catalog = [];
function render() {
  stopCampusGallery();
  clearScreens();
  language();
  document.body.className =
    localStorage.getItem("cc-fold") === "yes" ? "folded" : "";
  if (!Object.hasOwn(pages(), page)) page = "home";
  let nav = pages(),
    title = nav[page][0];
  document.title = title + " · CodeCampus";
  root.innerHTML =
    '<aside id="drawer"><div class="mobile closeSide">' +
    sq("hideMenu", "x", t("إغلاق", "Close")) +
    "</div>" +
    brand +
    navigation(nav) +
    '<div class="foot">' +
    '<button class="flex" data-a="profile">' +
    avatar() +
    '<div class="grow"><b>' +
    esc(me.fullName) +
    "</b><small>" +
    role() +
    "</small></div>" +
    arr() +
    '</button></div></aside><main><div><header class="between"><div class="flex"><div class="drawerButton">' +
    sq("menu", "menu", t("القائمة", "Menu")) +
    '</div><h1 class="headerTitle">' +
    title +
    '</h1></div><div class="flex">' +
    (demo ? '<b class="demo">' + t("معاينة", "Preview") + "</b>" : "") +
    '<span class="sub wide">' +
    fmt(new Date(), { weekday: "long", month: "long", day: "numeric" }) +
    "</span>" +
    sq("reload", "refresh-cw", t("تحديث", "Refresh")) +
    controls() +
    sq("alerts", "bell", t("التنبيهات", "Notifications")) +
    '</div></header>'+(admin?campusAdmin.bar():'')+'<div class="enter">' +
    view() +
    "</div></div></main>";
  $('[data-a="menu"]').setAttribute("aria-controls", "drawer");
  syncDrawer();
  document.querySelectorAll(".art[data-section-cover]").forEach(el=>readImage(el,imageRoute(el.dataset.sectionCover)));
  mountMail();mountCovers();applyTeachingSearch();if(admin)campusAdmin.mount();
  if($("#termOffice"))calendarOffice.mount();
}
const chooseSection = (id) => {
  const s = by(sections, id);
  if (!s || !s.isActive)
    throw Error(t("اختر شعبة نشطة", "Choose an active section"));
  return (
    '<input type="hidden" name="sectionId" value="' +
    s.id +
    '"><div class="fixedSection">' +
    compactScope(s) +
    "</div>"
  );
};
const dt = (x) =>
  x
    ? new Date(+utc(x) - utc(x).getTimezoneOffset() * 60000)
        .toISOString()
        .slice(0, 16)
    : "";
function examForm(s, e = {}) {
  if (!sections.some((x) => x.isActive))
    return openScreen(addSection(), primary());
  openScreen(
    e.id ? t("تعديل الامتحان", "Edit exam") : createExam(),
    chooseSection(e.sectionId || s) + (e.id?"":extraSections(s))+
      field(
        "title",
        t("عنوان الامتحان", "Exam title"),
        "text",
        e.title,
        'minlength="3" maxlength="150"',
      ) +
      field(
        "startTime",
        t("بداية الدخول", "Opens at"),
        "datetime-local",
        dt(e.startTime),
      ) +
      field(
        "endTime",
        t("آخر موعد للدخول (اختياري)", "Latest start (optional)"),
        "datetime-local",
        dt(e.endTime),
        "optional",
      ) +
      '<div class="grid two">' +
      field(
        "durationInMinutes",
        t("المدة بالدقائق", "Minutes"),
        "number",
        e.durationInMinutes || 60,
        'min="1" max="600"',
      ) +
      field(
        "maxAttempts",
        t("عدد المحاولات", "Attempts"),
        "number",
        e.maxAttempts || 1,
        'min="1" max="100"',
      ) +
      "</div>" +
      field(
        "maxAllowedViolations",
        t("حد المخالفات (اختياري)", "Violation limit (optional)"),
        "number",
        e.maxAllowedViolations,
        'optional min="0" max="100"',
      ) +
      gradePolicy(e.holdGrades) +
      publicationControls(e),
    "exam:" + (e.id || ""),
    t("حفظ المسودة", "Save draft"),
  );
}
const options = (q) => {
  try {
    let a = JSON.parse(q.optionJson);
    return Array.isArray(a) ? a.map(String) : Object.values(a).map(String);
  } catch {
    return [];
  }
};
async function showExam(e) {
  const a = active(e),
    draft = e.status === 1;
  let body =
    '<div class="examContext">' +
    scheduleContext(by(sections, detail?.kind==="scope"?detail.id:e.sectionId)) +
    ccExamState(e) +
    '</div><div class="row">' +
    icon("calendar-days") +
    " " +
    date(e.startTime) +
    " · " +
    time(e.startTime) +
    "</div>" +
    (e.endTime
      ? "<div>" +
        t("آخر موعد للدخول", "Latest start") +
        " · " +
        date(e.endTime) +
        " " +
        time(e.endTime) +
        "</div>"
      : "") +
    "<b>" +
    e.durationInMinutes +
    t(" دقيقة", " min") +
    " · " +
    t("المحاولات المسموحة ", "Attempts allowed ") +
    e.maxAttempts +
    "</b>";
  if (student) {
    if (draft) body += publicationTime(e);
    body += a
      ? btn("resume:" + e.id, t("استكمال الامتحان", "Resume exam"), "play")
      : available(e)
        ? "<p>" +
          t(
            "يبدأ المؤقت عند الضغط على زر البدء.",
            "The timer starts when you press Start.",
          ) +
          "</p>" +
          btn("start:" + e.id, t("بدء الامتحان", "Start exam"), "play")
        : "";
  } else {
    const qs = await api("Question/exam/" + e.id);
    if (draft) body += publicationNote(e, qs);
    if (draft)
      body +=
        '<div class="flex wrap">' +
        btn("newQ:" + e.id, t("إعداد الأسئلة", "Build questions"), "plus") +
        btn("editExam:" + e.id, t("تعديل", "Edit"), "pencil", "ghost") +
        (qs.length
          ? btn(
              "publish:" + e.id,
              t("نشر الآن", "Publish now"),
              "send",
              "plain",
            )
          : "") +
        btn("deleteExam:" + e.id, t("حذف", "Delete"), "trash-2", "danger") +
        "</div>";
    else {
      const list = await campusReports.list("exam",e.id,1,false);
      body+=campusReports.manage("exam",e.id,e.holdGrades);
      if (e.status === 2)
        body += btn(
          "closeExam:" + e.id,
          t("إغلاق الامتحان", "Close exam"),
          "lock",
          "danger",
        );
      body += list;
    }
    body +=
      "<h3>" +
      t("الأسئلة", "Questions") +
      " (" +
      qs.length +
      ")</h3>" +
      qs
        .map(
          (q) =>
            '<div class="row between"><div class="grow q">' +
            esc(q.questionText) +
            " (" +
            q.marks +
            ")<p>" +
            prettyAnswer(q.correctAnswer) +
            "</p></div>" +
            btn(
              "answerKey:" + e.id + ":" + q.id,
              t("تعديل الإجابة", "Edit answer"),
              "",
              "ghost",
            ) +
            (draft
              ? sq(
                  "deleteQ:" + e.id + ":" + q.id,
                  "trash-2",
                  t("حذف", "Delete"),
                )
              : "") +
            "</div>",
        )
        .join("");
  }
  openScreen(e.title, body);
  activeScreen().dataset.exam = e.id;
}
async function result(id, examId) {
  if(!student)return campusReports.attempt(id);
  const answers = await api("StudentAnswer/attempt/" + id),
    qs = student ? [] : await api("Question/exam/" + examId);
  openScreen(
    t("تفاصيل المحاولة", "Attempt details"),
    answers
      .map((a, i) => {
        const q = by(qs, a.questionId);
        return (
          '<div class="row stack"><b>' +
          esc(q?.questionText || t("الإجابة ", "Answer ") + (i + 1)) +
          '</b><pre dir="auto">' +
          prettyAnswer(a.selectedAnswer) +
          '</pre><div class="between">' +
          (a.earnedMarks ?? t("بانتظار التصحيح", "Pending grading")) +
          (q?.questionType === 3
            ? btn(
                "grade:" + a.id + ":" + q.marks,
                t("تصحيح", "Grade"),
                "pencil",
                "plain",
              )
            : "") +
          "</div></div>"
        );
      })
      .join("") || empty(t("لا توجد إجابات", "No answers")),
  );
}
async function launch(e, start) {
  const a = start
    ? await api("ExamAttempt/start", { examId: e.id })
    : active(e);
  if (!a) return load();
  let qs, answers;
  try {
    [qs, answers] = await Promise.all([
      api("Question/exam/" + e.id + "/student"),
      api("StudentAnswer/attempt/" + a.id),
    ]);
  } catch (err) {
    clearScreens();
    await load();
    throw err;
  }
  clearScreens();
  const x = (examSession = {
    a,
    e,
    qs,
    i: 0,
    values: new Map(answers.map((r) => [r.questionId, r.selectedAnswer])),
    revisions:new Map(answers.map(x=>[x.questionId,x.revision])),pending: new Map(),
    queue: Promise.resolve(),
    failed: new Set(),
  });
  restoreQueue(x);x.timer = setInterval(tick, 500);
  drawQuestion();
}
function tick() {
  const x = examSession;
  if (!x) return;
  const left = Math.ceil((utc(x.a.expiresAt) - now()) / 1000);
  if (left <= 0) {
    clearInterval(x.timer);
    clearScreens();
    finish(true);
    return;
  }
  const clock = $(".clock");
  if (clock) {
    clock.textContent = [
      Math.floor(left / 3600),
      Math.floor((left % 3600) / 60),
      left % 60,
    ]
      .map((n) => String(n).padStart(2, "0"))
      .join(":");
    clock.style.color = left < 120 ? "var(--error)" : "";
  }
}
function saved() {
  const x = examSession,
    el = $("#state");
  if (el && x)
    el.textContent = x.failed.size
      ? t("لم تُحفظ بعض الإجابات، أعد المحاولة", "Unsaved answers. Retry")
      : x.pending.size
        ? t("جارٍ الحفظ…", "Saving…")
        : "";
}
function drawQuestion() {
  language();
  const x = examSession,
    q = x.qs[x.i],
    v = x.values.get(q.id);
  root.innerHTML =
    '<div class="test stack"><div class="between wrap">' +
    brand +
    controls() +
    '</div><div class="sheet stack" style="width:100%"><div class="between wrap"><h2>' +
    esc(x.e.title) +
    '</h2><span id="answeredCount"></span><b class="clock" dir="ltr"></b></div><div class="navq flex">' +
    x.qs
      .map((r, i) =>
        btn(
          "goto:" + i,
          i + 1,
          "",
          x.i === i ? "on" : x.values.get(r.id) ? "answered" : "ghost",
        ),
      )
      .join("") +
    "</div><p>" +
    t("السؤال ", "Question ") +
    (x.i + 1) +
    " / " +
    x.qs.length +
    " · " +
    q.marks +
    t(" علامة", " points") +
    '</p><h3 class="q" dir="auto">' +
    esc(q.questionText) +
    "</h3>" +
    (q.questionType === 3
      ? "<b>" +
        esc(q.programmingLanguage) +
        '</b><textarea spellcheck="false" class="code" id="answer">' +
        esc(v ?? q.starterCode) +
        "</textarea>"
      : (q.questionType === 2 ? ["true", "false"] : options(q))
          .map(
            (o) =>
              '<label class="option"><input type="radio" name="answer" value="' +
              esc(o) +
              '" ' +
              (o === v ? "checked" : "") +
              '><span dir="auto">' +
              esc(
                q.questionType === 2
                  ? o === "true"
                    ? t("صح", "True")
                    : t("خطأ", "False")
                  : o,
              ) +
              "</span></label>",
          )
          .join("")) +
    '<div class="between wrap"><button class="link" data-a="retry" id="state"></button><div class="flex">' +
    (x.i
      ? btn("goto:" + (x.i - 1), t("السابق", "Previous"), "", "ghost")
      : "") +
    (x.i < x.qs.length - 1
      ? btn("goto:" + (x.i + 1), t("التالي", "Next"))
      : "") +
    '</div></div><div class="err"></div>' +
    btn("submitExam", t("تسليم الامتحان", "Submit exam"), "send", "plain") +
    "</div></div>";
  countAnswered();saved();
  tick();
}
function queueSave(x, id) {
  const value = x.values.get(id);
  clearTimeout(x.delay);
  x.dirty = null;
  x.pending.set(id, value);persistQueue(x);
  saved();
  x.queue = x.queue.then(async () => {
    if(x!==examSession)return;
    try {
      const response=await api("StudentAnswer", {
        revision:x.revisions.get(id)||0,
        examAttemptId: x.a.id,
        questionId: id,
        selectedAnswer: value,
      });
      x.revisions.set(id,response.revision);x.delayMs=0;x.failed.delete(id);
    } catch {
      x.failed.add(id);scheduleRetry(x);
    } finally {
      if (x.pending.get(id) === value) x.pending.delete(id);persistQueue(x);
      saved();
    }
  });
}
function flush(x) {
  if (x.dirty) queueSave(x, x.dirty);
}
document.addEventListener("input", (ev) => {
  const x = examSession;
  if (!x || !ev.target.matches("#answer,[name=answer]")) return;
  const id = x.qs[x.i].id;
  x.values.set(id, ev.target.value);
  x.dirty = id;persistQueue(x);countAnswered();
  clearTimeout(x.delay);
  if (ev.target.id === "answer") {
    x.delay = setTimeout(() => queueSave(x, id), 350);
    $("#state").textContent = t("جارٍ الحفظ…", "Saving…");
  } else queueSave(x, id);
});
async function finish(expired = false) {
  const x = examSession;
  if (!x || x.finishing) return;
  x.finishing = true;
  flush(x);
  clearScreens();
  root.innerHTML = '<div class="spinner"></div>';
  await x.queue;
  if (x !== examSession) return;
  if ((x.failed.size||x.signals?.size) && !expired && utc(x.a.expiresAt) > now()) {
    x.finishing = false;
    drawQuestion();
    return toast(
      t("أعد حفظ الإجابات قبل التسليم", "Retry saving before submitting"),
    );
  }
  try {
    await api("ExamAttempt/" + x.a.id + "/submit", {}, "POST");
    clearInterval(x.timer);
    discardQueue();examSession = null;
    page = "results";
    await load();
    toast(t("تم تسليم الامتحان", "Exam submitted"));
  } catch (e) {
    if (!examSession) return;
    x.finishing = false;
    if (utc(x.a.expiresAt) > now()) drawQuestion();
    else {
      clearInterval(x.timer);
      root.innerHTML =
        '<div class="empty">' +
        t(
          "انتهى الوقت. سيسلّم الخادم الإجابات المحفوظة.",
          "Time is up. The server submits saved answers.",
        ) +
        btn("finish", t("إعادة المحاولة", "Retry")) +
        "</div>";
    }
    error(e);
  }
}
window.addEventListener("beforeunload", (ev) => {
  if (examSession) {
    flush(examSession);
    ev.preventDefault();
    ev.returnValue = true;
  }
});
async function done() {
  clearScreens();
  rememberPage(false);
  await load();
  toast(t("تم الحفظ", "Saved"));
}
function confirmAction(action, text) {
  openScreen(
    text,
    "<p>" +
      t("هل تريد المتابعة؟", "Do you want to continue?") +
      "</p>" +
      btn("yes:" + action, t("تأكيد", "Confirm"), "check"),
  );
}
async function action(key, el) {
  if(key==="homeList"||key.startsWith("homeSubject:")){
   detail=key==="homeList"?{kind:"homeList"}:{kind:"homeSubject",id:+key.split(":")[1]};
   rememberPage(true);render();scrollTo(0,0);return
  }
  if(key.startsWith("term:"))return calendarOffice.action(key);
  if(key.startsWith("report:")&&!student)return campusReports.action(key,el);
  if(key.startsWith("audit:")&&admin)return campusAdmin.action(key,el);
  const [a, id, arg] = key.split(":"),
    s = by(sections, id),
    e = by(exams, id);
  if (a === "mode") {
    const html = document.documentElement;
    const dark = html.dataset.mode !== "dark";
    html.dataset.mode = dark ? "dark" : "light";
    localStorage.setItem("cc-mode", html.dataset.mode);
    $('meta[name="theme-color"]').content = dark ? "#0a0a0c" : "#faf9f6";
    el.title = modeLabel();
    el.setAttribute("aria-label", modeLabel());
    el.innerHTML = icon(dark ? "sun" : "moon");
    if (document.body.classList.contains("identity")) syncTone();
    return;
  }
  if (a === "photo") return editImage(null);
  if(a==="tryCover")return labPage(by(catalog,id));
  if(a==="cover")return labPage(s,true);
  if (a === "removeImage") return writeImage(id, null);
  if (a === "storeImage") return storeCrop(id);
  if (a === "lang") {
    ar = !ar;
    localStorage.setItem("language", ar ? "ar" : "en");
    if (examSession) {
      clearScreens();
      return drawQuestion();
    }
    if(activeScreen()?.refreshView) {
      const previous=activeScreen().refreshView;
      render();await previous();return
    }
    if (activeScreen()) return translateScreens();
    if (demo) return load();
    if (document.body.classList.contains("identity"))
      return translateIdentity();
    if (me) return render();
    return;
  }
  if (a === "eye") {
    let i = el.previousElementSibling;
    i.type = i.type === "text" ? "password" : "text";
    el.innerHTML = icon(i.type === "text" ? "eye-off" : "eye");
    return;
  }
  if (a === "hideMenu") return closeDrawer();
  if(a==="navReturn"){history.back();return}
  if (a === "dismiss") return backScreen(true);

  if (a === "menu") {
    if (compact.matches) {
      document.body.classList.add("menu");
      syncDrawer();
      $('[data-a="hideMenu"]').focus();
    } else {
      localStorage.setItem(
        "cc-fold",
        document.body.classList.toggle("folded") ? "yes" : "no",
      );
      syncDrawer();
    }
    return;
  }
  if (a === "logout") {
    if (demo) return toast(t("هذه معاينة", "Preview mode"));
    return logout();
  }
  if (a === "reload"&&activeScreen()?.refreshView)return activeScreen().refreshView(true);
  if (a === "reload") {
    return load();
  }
  if (document.body.classList.contains("identity"))
    return identityAction(a, id);
  if (!me) return auth(a);
  if (Object.hasOwn(pages(), a)) {
    detail = null;
    clearScreens();
    filter = "all";
    page = a;
    rememberPage(true);
    if (a === "calendar") picked = null;
    if (
      !demo &&
      ["homework", "calendar", "results", "exams", "home","courses","sections"].includes(a)
    ) {
      document.body.classList.remove("menu");
      scrollTo(0, 0);
      return load(true);
    }
    render();
    scrollTo(0, 0);
    return;
  }
  switch (a) {
    case "subject":detail={kind:"subject",id};rememberPage(true);render();scrollTo(0,0);return;
    case "scope":
      detail = { kind: "scope", id };
      filter = "all";
      rememberPage(true);
      render();
      scrollTo(0, 0);
      return;
    case "answerKey":
      return keyEditor(e, arg);
    case "taskKey":
      return keyEditor(by(homework, id));
    case "moreChoice":
      return addChoice(el.closest(".questionBlock"));
    case "removeChoice":
      return removeChoice(el);
    case "removeBlock":
      el.closest(".questionBlock").remove();
      return countQuestions();
    case "appendBlock":
      return appendQuestions(+id, 1);
    case "task":
      return openTask(by(homework, id));
    case "editDraft": {
      const task = by(homework,id);
      if (task && task.status === 1 && !student) return taskForm(task.sectionId,task);
      return load();
    }
    case "createTask":
      return taskForm(id);
    case "pdf":
      return downloadTask(id, arg);
    case "release":
      return openScreen(
        t("نشر العلامات", "Publish grades"),
        "<p>" +
          t(
            "ستظهر العلامات المصححة الآن، وأي علامة لاحقة فور تصحيحها.",
            "Graded scores will be visible now and future scores as soon as graded.",
          ) +
          "</p>" +
          btn(
            "releaseNow:" + id + ":" + arg,
            t("تأكيد النشر", "Confirm publication"),
            "send",
          ),
      );
    case "releaseNow":
      await api(
        "coursework/" + (arg === "exam" ? "exams/" : "") + id + "/release",
        {},
      );
      return done();
    case "alerts":
      return openScreen(
        t("المواعيد", "Schedule"),
        agenda(timetable().filter(({ at }) => utc(at) > now())),
      );
    case "filter":
      filter = id;
      break;
    case "clear":
      picked = null;
      break;
    case "prev":
    case "next":
      month = new Date(
        month.getFullYear(),
        month.getMonth() + (a === "prev" ? -1 : 1),
        1,
      );
      picked = null;
      break;
    case "day":
      picked = dayKey(new Date(month.getFullYear(), month.getMonth(), +id));
      detail = null;
      page = "calendar";
      break;
    case "section":
      return openDetail("section", id);
    case "catalogPage":return fetchCourses(+id);
    case "course":
      return openDetail("course", id);
    case "courseForm":
      return openDetail("courseForm", id);
    case "newSection":
      return openDetail("newSection", id);
    case "editSection":
      return openDetail("editSection", id);
    case "enroll":
      return openDetail("enroll", id);
    case "leave": return confirmAction(key,t("مغادرة الشعبة مع الاحتفاظ بالنتائج السابقة؟","Leave this section and keep past results?"));
    case "copy":
      await navigator.clipboard.writeText(s.joinCode);
      return toast(t("تم النسخ", "Copied"));
    case "join":
      return openScreen(join(), joinForm(), "join", join());
    case "studentNo":
      return auth("edit-number");
    case "password":
      await api("Auth/request-change", {});
      return auth("verify-change");
    case "account":
      if (admin) return openDetail("account", id);
      return;
    case "newExam":
      return examForm(id);
    case "editExam":
      return examForm(null, e);
    case "exam":
      return showExam(e);
    case "newQ":
      return questionPlanner(e);
    case "remove":
    case "courseToggle":
    case "toggle":
    case "publish":
    case "deleteExam":
    case "closeExam":
    case "deleteQ":
      return confirmAction(key, el.title || el.textContent);
    case "yes": {
      const item = by(sections, arg);
      if(id==="leave"){await api("workspace/sections/"+arg+"/leave",{});detail=null;return done()}
      if (id === "deleteQ") {
        await api("Question/" + key.split(":")[3], null, "DELETE");
        await done();
        return showExam(by(exams, arg));
      }
      if (id === "remove") {
        await api("Enrollment/" + arg, null, "DELETE");
        return done();
      }
      if (id === "courseToggle") {
        const c = by(catalog, arg);
        await api(
          "Courses/by-id/" + c.id + (c.isActive ? "/deactivate" : "/activate"),
          null,
          "PATCH",
        );
        catalog = await api("Courses");
        return done();
      }
      if (id === "toggle")
        await api(
          "Section/" + arg + (item.isActive ? "/deactivate" : "/activate"),
          null,
          "PATCH",
        );
      else if (id === "deleteExam") await api("Exam/" + arg, null, "DELETE");
      else
        await api(
          "Exam/" + arg + (id === "publish" ? "/publish" : "/close"),
          null,
          "PATCH",
        );
      return done();
    }
    case "grade":
      return openScreen(
        t("تصحيح", "Grade"),
        field(
          "marksAwarded",
          t("العلامة من ", "Score out of ") + arg,
          "number",
          "",
          'min="0" step="any" max="' + +arg + '"',
        ),
        "grade:" + id,
      );
    case "result":
      return result(id);
    case "review":
      return result(arg, id);
    case "start":
    case "resume":
      return launch(e, a === "start");
    case "goto":
      flush(examSession);
      examSession.i = +id;
      return drawQuestion();
    case "retry":
      flush(examSession);
      for (let i of examSession.failed) queueSave(examSession, i);
      return;
    case "submitExam":
      flush(examSession);
      return openScreen(
        t("تسليم الامتحان؟", "Submit exam?"),
        "<b>" +
          t("تمت الإجابة عن ", "Answered ") +
          examSession.qs.filter((q) => examSession.values.get(q.id)?.trim())
            .length +
          " / " +
          examSession.qs.length +
          "</b><p>" +
          t(
            "لا يمكنك تغيير الإجابات بعد التسليم.",
            "You cannot change answers after submission.",
          ) +
          "</p>" +
          btn("finish", t("تأكيد التسليم", "Confirm submission"), "check"),
      );
    case "finish":
      return finish();
  }
  render();
}
document.addEventListener("click", async (ev) => {
  if (document.body.classList.contains("menu") && !ev.target.closest("aside")) {
    closeDrawer();
    return;
  }
  const el = ev.target.closest("[data-a]");
  if (!el || el.disabled) return;
  el.disabled = true;
  try {
    await action(el.dataset.a, el);
  } catch (e) {
    error(e);
  } finally {
    el.disabled = false;
  }
});
document.addEventListener("submit", async (ev) => {
  ev.preventDefault();
  const f = ev.target,
    d = Object.fromEntries(new FormData(f)),
    [a, id] = f.dataset.form.split(":"),
    b = f.querySelector("[type=submit]");
  if (a === "auth") return submitIdentity(f, d);
  if (!b || b.disabled) return;
  b.disabled = true;
  f.querySelector(".err").textContent = "";
  try {
    for (let k of [
      "sectionId",
      "courseId",
      "instructorId",
      "maxCapacity",
      "sectionNumber",
      "durationInMinutes",
      "maxAttempts",
      "maxAllowedViolations",
      "questionType",
      "marks",
      "marksAwarded",
    ])
      if (k in d) d[k] = d[k] === "" ? null : +d[k];
    if(a==="restoreGrade"&&!student)return await campusReports.restoreEntry(id,d);
    if(a==="schedule"&&admin)return await calendarOffice.save(id,d);
    if(a==="archiveSearch")return await calendarOffice.search(d);
    if(a==="access"&&admin)return await campusAdmin.save(id,d);
    if(a==="totalMark"||a==="workMark"||a==="codeMark")return await campusReports.save(a,id,d,f);
    switch (a) {
      case "rename":
        await api("workspace/name", d, "PUT");
        break;
      case "editDraft":
        await postTask(f,null,by(homework,id));
        break;
      case "createTask":
        await postTask(f);
        break;
      case "turnIn":
        await postTask(f, id);
        break;
      case "markWork":
        await api(
          "coursework/" + id + "/submissions/" + f.dataset.form.split(":")[2],
          Number(d.score),
          "PUT",
        );
        await done();
        return openTask(by(homework, id));
      case "join":
        d.joinCode = d.joinCode.trim().toUpperCase();
        await api("Enrollment/join", d);
        break;
      case "enroll":
        f.dataset.busy="1";f.inert=true;
        await api("Enrollment/add-by-email", {
          sectionId: +id,
          emails: new FormData(f).getAll("emails"),
        });
        detail = { kind: "section", id };
        break;
      case "account":
        await api(
          id === "admin" ? "Auth/register-admin" : "Auth/admin/create-" + id,
          d,
        );
        detail = null;
        break;
      case "course":
        const image=await encodeCover(f);
        const savedCourse = await api(
          "Courses" + (id ? "/by-id/" + id : ""),
          d,
          id ? "PUT" : "POST",
        );
        if(image!==undefined){
          b.textContent=t("حفظ الغلاف…","Saving cover…");
          if(!await storeCover(savedCourse.id,image)){
            detail={kind:"courseForm",id:savedCourse.id};await load();
            return toast(t("حُفظت المادة وتعذّر تحديث الغلاف.","Course saved. Cover update failed."))
          }
        }
        detail = { kind: "course", id: savedCourse.id };
        page = "courses";
        break;
      case "section":
        const savedSection = await api(
          "Section" + (id ? "/" + id : ""),
          d,
          id ? "PUT" : "POST",
        );
        detail = { kind: "section", id: savedSection?.id || id };
        page = "sections";
        break;
      case "exam":
        d.holdGrades = d.holdGrades === "true";
        d.publishAt =
          d.publishMode === "scheduled"
            ? new Date(d.publishAt).toISOString()
            : null;
        delete d.publishMode;
        if (d.publishAt && utc(d.publishAt) <= now())
          throw Error(
            t("اختر موعد نشر قادماً", "Choose a future publication time"),
          );
        d.startTime = new Date(d.startTime).toISOString();
        d.endTime = d.endTime ? new Date(d.endTime).toISOString() : null;
        if (d.endTime && d.startTime >= d.endTime)
          throw Error(
            t(
              "آخر دخول يجب أن يكون بعد البداية",
              "Latest start must follow opening time",
            ),
          );
        d.additionalSections=new FormData(f).getAll("additionalSections").map(Number);
        const exam = await api(
          "Exam" + (id ? "/" + id : ""),
          d,
          id ? "PUT" : "POST",
        );
        await done();
        return await showExam(by(exams, id || exam.id));
      case "planner":
        return makeTemplates(id, d);
      case "batch": {
        const entries = readQuestions(f, id);
        await api("Question/batch", entries);
        await done();
        return showExam(by(exams, id));
      }
      case "key": {
        const qid = f.dataset.form.split(":")[2];
        const key = d.key.trim();
        if (!key) throw Error(t("اكتب الإجابة", "Enter an answer"));
        const info = await api(
          qid ? "Question/" + qid + "/key" : "coursework/" + id + "/key",
          key,
          "PUT",
        );
        await done();
        if (qid) await showExam(by(exams, id));
        else await openTask(by(homework, id));
        toast(t("تم تحديث العلامات · ", "Updated scores · ") + info.updated);
        return;
      }
      case "grade":
        await api("StudentAnswer/" + id + "/grade", d, "PATCH");
        break;
    }
    await done();
  } catch (e) {
    if (f.isConnected) f.querySelector(".err").textContent = e.message;
    else error(e);
  } finally {
    b.disabled = false;
    if(a==="enroll"){delete f.dataset.busy;f.inert=false;b.disabled=!f.querySelector("[name=emails]")||!!f.querySelector("#mailInput").value.trim()}
  }
});

// Pictures use bearer-authenticated requests, never public upload URLs.
const previewPictures = new Map();
function clearPictures(items = [me, ...sections]) {
  for (const entry of items)
    if (entry?.picture) URL.revokeObjectURL(entry.picture);
}
const imageRoute = (id) =>
  "/api/images/" + (id === "me" ? "avatar" : "sections/" + Number(id));
async function loadImages(user, classes, key) {
  const records = [user, ...classes];
  let pos = 0;
  async function next() {
    while (pos < records.length && key === request) {
      const entry = records[pos++],
        id = entry === user ? "me" : String(entry.id);
      try {
        let blob = previewPictures.get(id);
        if (!demo) {
          const response = await fetch(imageRoute(id), {
            headers: { Authorization: "Bearer " + token },
            cache: "no-store",
            signal: AbortSignal.timeout(6000),
          });
          if (
            response.status !== 200 ||
            !response.headers.get("content-type")?.startsWith("image/")
          )
            continue;
          blob = await response.blob();
        }
        if (blob) entry.picture = URL.createObjectURL(blob);
      } catch {
        /* Use initials and generated artwork if the image is unavailable. */
      }
    }
  }
  await Promise.all(Array.from({ length: Math.min(5, records.length) }, next));
  if (key !== request) clearPictures(records);
}
function editImage(section) {
  const id = section?.id || "me",
    current = section || me;
  const fallback = section
    ? '<div class="art cover-preview" style="' +
      theme(subject(section)[2]) +
      '">' +
      artwork(section) +
      "</div>"
    : '<div class="large flex center">' + avatar() + "</div>";
  const slider = (name, label, min, max, initial) =>
    "<label>" +
    label +
    '<input type="range" id="' +
    name +
    '" min="' +
    min +
    '" max="' +
    max +
    '" value="' +
    initial +
    '"></label>';
  openScreen(
    section
      ? t("غلاف المساق", "Course cover")
      : t("صورتك الشخصية", "Profile picture"),
    '<div id="oldPhoto">' +
      fallback +
      "</div><p>" +
      (section
        ? t(
            "يختار النظام غلافاً حسب اسم المساق عند عدم رفع صورة. يظهر التغيير لهذه الشعبة فقط.",
            "An automatic cover matches the subject. A custom image applies to this section only.",
          )
        : t(
            "تظهر صورتك في ملفك الشخصي وقائمتك.",
            "Your picture appears in your profile and navigation.",
          )) +
      "</p>" +
      '<label class="filepick">' +
      icon("image-plus") +
      t("اختر صورة", "Choose image") +
      '<input type="file" accept="image/jpeg,image/png,image/webp" id="photoFile"></label>' +
      '<small>JPG, PNG, WebP · 8 MB</small><div id="cropBox" hidden><div class="stack"><canvas id="crop" class="' +
      (section ? "banner" : "portrait") +
      '" width="' +
      (section ? 1200 : 360) +
      '" height="' +
      (section ? 640 : 360) +
      '"></canvas>' +
      slider("zoom", t("التكبير", "Zoom"), 100, 300, 100) +
      '<small class="cropHint">' + t("اسحب الصورة داخل الإطار لضبط موضعها، واستخدم التكبير للتفاصيل.", "Drag the image inside the frame to reposition it, and use zoom for fine adjustment.") + '</small>' +
      btn("storeImage:" + id, save(), "check") +
      "</div></div>" +
      (current.picture
        ? btn(
            "removeImage:" + id,
            section
              ? t("استعادة الغلاف التلقائي", "Restore automatic cover")
              : t("إزالة الصورة", "Remove picture"),
            "trash-2",
            "danger",
          )
        : ""),
  );
  const file = $("#photoFile"),
    cv = $("#crop"),
    box = $("#cropBox");
  let image, seq = 0, offsetX = 0, offsetY = 0, dragStart = null;
  const draw = () => {
    if (!image) return;
    const ctx = cv.getContext("2d"),
      scale = Math.max(cv.width / image.width, cv.height / image.height) * (+$("#zoom").value / 100),
      w = image.width * scale, h = image.height * scale,
      maxX = Math.max(0, (w - cv.width) / 2), maxY = Math.max(0, (h - cv.height) / 2);
    offsetX = Math.max(-maxX, Math.min(maxX, offsetX));
    offsetY = Math.max(-maxY, Math.min(maxY, offsetY));
    ctx.clearRect(0, 0, cv.width, cv.height);
    ctx.fillStyle = "#111114"; ctx.fillRect(0, 0, cv.width, cv.height);
    ctx.imageSmoothingEnabled = true; ctx.imageSmoothingQuality = "high";
    ctx.drawImage(image, (cv.width - w) / 2 + offsetX, (cv.height - h) / 2 + offsetY, w, h);
  };
  const screen = activeScreen();
  screen.querySelectorAll("[type=range]").forEach((i) => (i.oninput = draw));
  cv.style.touchAction = "none"; cv.style.cursor = "grab";
  cv.onpointerdown = e => { cv.setPointerCapture(e.pointerId); dragStart = {x:e.clientX,y:e.clientY,ox:offsetX,oy:offsetY}; cv.style.cursor="grabbing"; };
  cv.onpointermove = e => { if(!dragStart)return; const r=cv.getBoundingClientRect(), sx=cv.width/r.width, sy=cv.height/r.height; offsetX=dragStart.ox+(e.clientX-dragStart.x)*sx; offsetY=dragStart.oy+(e.clientY-dragStart.y)*sy; draw(); };
  const stopDrag = () => { dragStart=null; cv.style.cursor="grab"; };
  cv.onpointerup = stopDrag; cv.onpointercancel = stopDrag; cv.onlostpointercapture = stopDrag;
  activeScreen().addEventListener(
    "close",
    () => {
      seq++;
      image?.close();
    },
    { once: true },
  );
  file.onchange = async () => {
    const input = file.files[0],
      version = ++seq;
    box.hidden = true;
    $("#oldPhoto").hidden = false;
    activeScreen().querySelector(".err").textContent = "";
    if (!input) return;
    try {
      if (
        input.size > 8 * 1024 * 1024 ||
        !["image/jpeg", "image/png", "image/webp"].includes(input.type)
      )
        throw Error();
      const decoded = await createImageBitmap(input, {
        imageOrientation: "from-image",
      });
      if (version !== seq || !cv.isConnected) {
        decoded.close();
        return;
      }
      if (decoded.width * decoded.height > 36000000) {
        decoded.close();
        throw Error();
      }
      image?.close();
      image = decoded;
      $("#zoom").value = 100;
      offsetX = offsetY = 0;
      $("#oldPhoto").hidden = true;
      box.hidden = false;
      draw();
    } catch {
      error(
        Error(
          t(
            "تعذّر قراءة الصورة. اختر صورة صالحة حتى 8 ميغابايت و36 ميغابكسل.",
            "Choose a valid image up to 8 MB and 36 megapixels.",
          ),
        ),
      );
    }
  };
}
async function storeCrop(id) {
  const blob = await new Promise((resolve) =>
    $("#crop").toBlob(resolve, "image/jpeg", 0.92),
  );
  if (!blob) throw Error(t("تعذّر تجهيز الصورة", "Could not prepare image"));
  await writeImage(id, blob);
}
async function writeImage(id, blob) {
  const target = id === "me" ? me : by(sections, id);
  if (demo) {
    if (blob) previewPictures.set(id, blob);
    else previewPictures.delete(id);
  } else {
    const r = await fetch(imageRoute(id), {
      method: blob ? "PUT" : "DELETE",
      headers: {
        Authorization: "Bearer " + token,
        ...(blob ? { "Content-Type": "image/jpeg" } : {}),
      },
      body: blob || undefined,
      signal: AbortSignal.timeout(25000),
    }).catch(() => null);
    if (!r?.ok)
      throw Error(
        t(
          "تعذّر حفظ الصورة. تأكد من صلاحياتك واتصالك ثم حاول مجدداً.",
          "Image update failed. Check your access and connection.",
        ),
      );
  }
  clearPictures([target]);
  target.picture = blob ? URL.createObjectURL(blob) : null;
  clearScreens();

  render();
  toast(
    demo
      ? t("معاينة مؤقتة فقط", "Temporary preview only")
      : t("تم تحديث الصورة", "Image updated"),
  );
}
language();
if (token || demo) load();
else auth("login");
