"use strict";
// Authentication state stays in memory only. No codes or recovery tickets in URLs or storage.
let recovery = {},
  grant = "",
  academicLink = {},
  audience = "Student";
const pinSteps = new Set([
  "verify-2fa",
  "confirm-email",
  "verify-reset",
  "verify-change",
  "verify-link",
]);
function syncTone() {
  document.querySelector('meta[name="theme-color"]').content =
    document.documentElement.dataset.mode === "dark" ? "#0A0A0C" : "#F8FAFC";
}
function numberField(role, value = "", required = false) {
  const learner = role === "Student";
  return field(
    learner ? "studentNumber" : "employeeNumber",
    (learner
      ? t("الرقم الجامعي", "Student number")
      : t("الرقم الجامعي أو الوظيفي", "University or staff number")) +
      (required ? "" : t(" (اختياري)", " (optional)")),
    "text",
    value,
    (required ? "" : "optional ") +
      'dir="ltr" autocomplete="off" ' +
      (learner
        ? 'inputmode="numeric" maxlength="50" pattern="[0-9]+"'
        : 'maxlength="32"'),
  );
}
function identityArt(step) {
  const green = "var(--signal)",
    paper = "var(--plate)",
    ink = "var(--diagram)",
    bg = "var(--panel)";
  const strokes = (x, y, widths) =>
    widths
      .map(
        (w, i) =>
          `<path d="M${x} ${y + i * 16}h${w}" stroke-width="5" stroke="${i === 0 ? green : ink}" opacity="${i === 0 ? 1 : 0.52}"/>`,
      )
      .join("");
  const line = (d, fill = "none", stroke = ink, sw = 1.6) =>
    `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}"/>`;
  const pane = (x, y, w, h, r = 9, fill = bg) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${ink}" stroke-width="1.7"/>`;
  const lock = (x, y) =>
    `<g transform="translate(${x} ${y})">${line("M-21 0v-18a21 21 0 0 1 42 0V0", "none", ink, 6)}${pane(-34, -4, 68, 50, 8, green)}<path d="M0 14v11" stroke="#091f18" stroke-width="6"/></g>`;
  const terminal =
    pane(-113, -84, 226, 150, 10, paper) +
    pane(-100, -71, 200, 124, 6, bg) +
    line("M-78 -40l14 11-14 11M-55 -18h18", "none", green, 5) +
    strokes(-76, 5, [70, 131, 99]);
  const envelope =
    pane(-106, -43, 212, 126, 7, paper) +
    line("M-104 -39L0 34 104 -39", bg) +
    pane(-81, -94, 162, 130, 7, bg) +
    strokes(-58, -67, [65, 113, 88]) +
    line("M-105 -39L0 30 105 -39V78H-105Z", paper) +
    line("M-105 78L-22 16M105 78L22 16") +
    line("M-16 28l11 11L19 15", "none", green, 6);
  const profile =
    pane(-107, -68, 214, 138, 9, paper) +
    pane(-92, -46, 65, 87, 6, bg) +
    `<circle cx="-60" cy="-16" r="14" fill="${green}" stroke="none"/>` +
    line("M-82 27a22 21 0 0 1 44 0Z", green, green) +
    strokes(-4, -28, [55, 87, 66, 37]);
  const key =
    line("M-25 -12H88V12H67V31H47V12H-25A42 42 0 1 1-25 -12Z", paper) +
    `<circle cx="-76" r="10" stroke="${green}" stroke-width="6"/>`;
  const folio =
    pane(-88, -80, 176, 144, 9, paper) +
    pane(-69, -61, 176, 144, 9, bg) +
    strokes(-45, -35, [64, 122, 90, 110, 75]);
  const caps =
    line("M-81 0v42Q0 100 81 42V0", paper) +
    line("M-125 -18L0 -75 125 -18 0 39Z", bg) +
    line("M0 -19L98 27V70", "none", green, 5);
  const drawings = {
    login: terminal,
    "verify-2fa": envelope,
    "confirm-email": profile + line("M34 36l14 14 28-31", "none", green, 6),
    signup: caps,
    "register-student": folio,
    "register-instructor": profile,
    recover: key,
    "forgot-password": profile + lock(78, 38),
    "verify-reset": envelope + lock(87, 30),
    "verify-change": terminal + lock(82, 30),
    "reset-password": key + lock(66, -44),
    "change-password": folio + lock(63, 32),
    "edit-number": profile,
    "verify-link": envelope + line("M-60 -11h117", "none", green, 4),
    activate: envelope + line("M-60 -14h32", "none", green, 4),
  };
  const tilted = step === "login" || step === "verify-change";
  return `<svg class="blueprint" viewBox="0 0 500 370" fill="none" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
 <defs><filter id="softLight" x="-100%" y="-100%" width="300%" height="300%"><feGaussianBlur stdDeviation="35"/></filter><pattern id="points" width="18" height="18" patternUnits="userSpaceOnUse"><circle cx="2" cy="2" r=".9" fill="${ink}" opacity=".26"/></pattern></defs>
 <ellipse cx="253" cy="195" rx="128" ry="100" filter="url(#softLight)" fill="${green}" opacity=".14"/>
 <rect width="500" height="370" fill="url(#points)"/>
 <g opacity=".32" stroke="${ink}" stroke-dasharray="4 7"><path d="M18 250L403 49M84 323L478 118M21 116L412 319M93 46L485 251M250 16V351"/></g>
 <g stroke="${ink}" opacity=".6"><path d="M16 17h14m-7-7v14M470 17h14m-7-7v14M16 353h14m-7-7v14M470 353h14m-7-7v14"/></g>
 <g transform="translate(42 56) skewY(-10)">
 ${pane(0, 0, 126, 63, 6, paper)}
 <g font-family="monospace" font-size="11" direction="ltr"><text x="12" y="18" fill="${green}">class Campus {</text><text x="21" y="34" fill="${ink}">learn();</text><text x="12" y="50" fill="${green}">}</text></g></g>
 <g transform="translate(398 70) scale(.35)">${caps}</g>
 <g transform="translate(382 275) skewY(12)">
 ${pane(0, 0, 84, 48, 6, paper)}${line("M12 26l6 6 12-14", "none", green, 3)}
 <text x="38" y="29" fill="${ink}" font-family="monospace" font-size="14" direction="ltr">4/4</text></g>
 ${line("M85 235L250 150 415 235V249L250 334 85 249Z", paper)}
 ${line("M85 235L250 320 415 235 250 150Z", bg)}
 ${line("M250 320v14M105 252l22 11", "none", green, 3)}
 ${tilted ? line("M137 246L209 209 345 275 273 312Z", paper) + Array.from({ length: 4 }, (_, r) => line("M" + (153 + 13 * r) + " " + (246 - 7 * r) + "l114 56", "none", ink, 2)).join("") : line("M141 234L250 178 359 234 250 290Z", "none", green)}
 <g transform="translate(246 151) skewY(-12)"><g class="lift">${drawings[step] || terminal}</g></g>
 <g transform="translate(368 144) skewY(14)">${pane(-2, -7, 54, 48, 6, green)}${line(tilted ? "M15 11l-7 6 7 6m16-12 7 6-7 6m-5-15-6 18" : "M11 17l9 9L37 8", "none", "#052d22", 3)}</g>
 <g transform="translate(64 153) skewY(-13)">${pane(0, 0, 72, 44, 6, paper)}${strokes(13, 15, [31, 45])}</g></svg>`;
}
function accessCopy(step) {
  const teacher = audience === "Instructor";
  const target =
    step === "verify-link"
      ? academicLink.email
      : step === "verify-change"
        ? me?.email
        : step === "verify-reset"
          ? recovery.email
          : email;
  const reg = step.startsWith("register-");
  const text = {
    login: [
      t("أهلاً بعودتك", "Welcome back"),
      t("سجّل دخولك إلى حسابك الجامعي.", "Sign in to your campus account."),
      t("تابع مساقاتك ومواعيدك", "Track your courses and deadlines"),
    ],
    signup: [
      t("إنشاء حساب", "Create account"),
      t("اختر نوع الحساب للمتابعة.", "Choose an account type to continue."),
      t("ابدأ رحلتك مع CodeCampus", "Get started with CodeCampus"),
    ],
    recover: [
      t("استعادة الحساب", "Recover account"),
      t(
        "اختر نوع الحساب الذي تريد استعادته.",
        "Select the account you want to recover.",
      ),
      t("استعادة الوصول", "Account recovery"),
    ],
    "forgot-password": [
      t("نسيت كلمة المرور؟", "Forgot password?"),
      t(
        "أدخل البريد أو الرقم المرتبط بحسابك. سنرسل الرمز إلى البريد المسجّل.",
        "Enter your email or account number. The code goes to your registered email.",
      ),
      t("العثور على حسابك", "Find your account"),
    ],
    activate: [
      t("تفعيل الحساب", "Activate account"),
      t(
        "أدخل بريد التسجيل لاستخدام رمز التفعيل.",
        "Enter your registration email to use your code.",
      ),
      t("تأكيد البريد", "Email verification"),
    ],
    "reset-password": [
      t("كلمة مرور جديدة", "New password"),
      t(
        "تم التحقق من بريدك. اختر كلمة مرور جديدة.",
        "Email verified. Choose a new password.",
      ),
      t("حماية حسابك", "Protect your account"),
    ],
    "change-password": [
      t("تغيير كلمة المرور", "Change password"),
      t(
        "تم التحقق. سجّل الدخول مجدداً بعد الحفظ.",
        "Verified. Sign in again after saving.",
      ),
      t("إعدادات الأمان", "Account security"),
    ],
    "edit-number": [
      student
        ? t("الرقم الجامعي", "Student number")
        : t("الرقم الوظيفي", "Staff number"),
      student
        ? t(
            "استخدم بريدك الجامعي المطابق للرقم. تغيير البريد يتطلب تأكيد العنوان الجديد.",
            "Use the university email matching your number. A new address must be verified.",
          )
        : t(
            "يمكنك تعديل الرقم الجامعي أو الوظيفي هنا.",
            "Update your university or staff number here.",
          ),
      t("بيانات الحساب", "Account details"),
    ],
  };
  if (reg)
    return [
      teacher
        ? t("حساب مدرّس", "Instructor account")
        : t("حساب طالب", "Student account"),
      t(
        "سنرسل رمز تفعيل إلى بريدك الإلكتروني.",
        "We’ll send an activation code to your email.",
      ),
      teacher
        ? t("حساب هيئة التدريس", "Faculty account")
        : t("حساب الطالب", "Student account"),
    ];
  if (pinSteps.has(step))
    return [
      t("تحقّق من بريدك", "Check your inbox"),
      target
        ? t(
            "أدخل رمز التحقق المكوّن من 6 أرقام المرسل إلى",
            "Enter the six-digit code sent to",
          )
        : t(
            "إذا تطابقت البيانات، أرسلنا الرمز إلى البريد المسجّل.",
            "If the details match, a code was sent to your registered email.",
          ),
      step === "verify-2fa"
        ? t("تسجيل الدخول بخطوتين", "Two-step sign-in")
        : t("التحقق من الحساب", "Account verification"),
      target,
    ];
  return text[step];
}
function roleCards(step) {
  return (
    '<div class="choices">' +
    ["Student", "Instructor"]
      .map(
        (r, i) =>
          `<button type="button" class="choice" data-a="role:${r}">${icon(i ? "book-open" : "graduation-cap")}<b>${i ? t("مدرّس", "Instructor") : t("طالب", "Student")}</b><small>${i ? t("إدارة المساقات والتقييم", "Manage courses and grading") : t("المساقات والواجبات", "Courses and assignments")}</small></button>`,
      )
      .join("") +
    "</div>" +
    (step === "recover"
      ? btn("role:Admin", t("حساب مسؤول", "Administrator account"), "", "quiet")
      : "")
  );
}
function identityFields(step) {
  const pwd = () =>
    field(
      "password",
      t("كلمة المرور", "Password"),
      "password",
      "",
      "autocomplete=current-password",
    );
  const current = () =>
    field(
      "currentPassword",
      t("كلمة المرور الحالية", "Current password"),
      "password",
      "",
      "autocomplete=current-password",
    );
  const submitText = (label) =>
    '<button class="primary" type="submit">' + label + "</button>";
  const go = (to,label) => ["login","profile","signup","recover"].includes(to)&&step!=="login"?btn("go:"+to,navText(label),"","navReturn"):btn("go:"+to,label,"","quiet");
  const back = () => go("login", t("العودة لتسجيل الدخول", "Back to sign in"));
  const cancel = () =>
    go("profile", t("العودة للملف الشخصي", "Back to profile"));
  const notice = '<div class="err" role="alert"></div>';
  if (step === "login")
    return (
      mail() +
      pwd() +
      go("recover", t("نسيت كلمة المرور؟", "Forgot password?")) +
      notice +
      submitText(t("تسجيل الدخول", "Sign in")) +
      '<div class="footlinks">' +
      go("signup", t("ليس لديك حساب؟", "Don’t have an account?")) +
      go("activate", t("تفعيل الحساب", "Activate account")) +
      "</div>"
    );
  if (step === "signup" || step === "recover") return roleCards(step) + back();
  if (step.startsWith("register-"))
    return (
      field(
        "fullName",
        t("الاسم الكامل", "Full name"),
        "text",
        "",
        "maxlength=100 autocomplete=name",
      ) +
      mail() +
      numberField(audience) +
      (audience === "Student"
        ? "<small>" +
          t(
            "عند إدخال رقمك، يجب أن يطابق الجزء قبل @ في بريدك الجامعي.",
            "If supplied, your number must match the part before @ in your university email.",
          ) +
          "</small>"
        : "") +
      pass("password", t("كلمة المرور", "Password")) +
      notice +
      submitText(t("إنشاء الحساب", "Create account")) +
      go("signup", t("تغيير نوع الحساب", "Change account type"))
    );
  if (step === "activate")
    return mail() + notice + submitText(t("متابعة", "Continue")) + back();
  if (step === "forgot-password")
    return (
      field(
        "email",
        t("البريد الإلكتروني", "Email address"),
        "email",
        recovery.email || "",
        'optional autocomplete=email placeholder="name@university.edu"',
      ) +
      (audience === "Admin"
        ? ""
        : field(
            "number",
            audience === "Student"
              ? t("الرقم الجامعي", "Student number")
              : t("الرقم الجامعي أو الوظيفي", "University or staff number"),
            "text",
            recovery.number || "",
            'optional dir="ltr" maxlength=50',
          )) +
      notice +
      submitText(t("إرسال الرمز", "Send code")) +
      go("recover", t("تغيير نوع الحساب", "Change account type"))
    );
  if (step === "edit-number")
    return (
      (student
        ? field(
            "email",
            t("البريد الجامعي", "University email"),
            "email",
            me.email,
            "autocomplete=email",
          ) +
          numberField("Student", me.studentNumber || "", true) +
          '<div class="currentPass" hidden>' +
          current() +
          "</div>"
        : numberField("Instructor", me.employeeNumber || "")) +
      notice +
      submitText(save()) +
      cancel()
    );
  const change = step === "change-password";
  return (
    (change ? current() : "") +
    pass("newPassword", t("كلمة المرور الجديدة", "New password")) +
    field(
      change ? "confirmNewPassword" : "confirmPassword",
      t("تأكيد كلمة المرور", "Confirm password"),
      "password",
      "",
      "autocomplete=new-password",
    ) +
    notice +
    submitText(t("حفظ كلمة المرور", "Save password")) +
    (change ? cancel() : go("recover", t("طلب رمز جديد", "Request a new code")))
  );
}
let stopCampusGallery = () => {};
let campusPaused = matchMedia("(prefers-reduced-motion: reduce)").matches;
function mountCampusGallery(step) {
  const box = root.querySelector(".campusGallery");
  if (!box) return;
  const slides = [
    [0,t("كلّ يوم فرصة لتتعلّم شيئًا جديدًا","Every day brings something new to learn")],
    [2,t("سؤال واحد قد يفتح لك بابًا جديدًا","One question can open a new door")],
    [1,t("فكرتك تبدأ بسطر من الكود","Your idea starts with a line of code")],
    [3,t("ما تتعلّمه اليوم يصنع فرقًا غدًا","What you learn today shapes tomorrow")]
  ];
  if (step !== "login") slides.push(...slides.splice(0,2));
  const duration = 6000, events = new AbortController(), opts = {signal:events.signal};
  const motion = matchMedia("(prefers-reduced-motion: reduce)");
  let index = 0, timer, swipe;
  box.style.setProperty("--cycle",duration+"ms");
  box.innerHTML = slides.map(([id,caption],i)=>
    `<div class="campusFrame${i===0?" current":""}" aria-hidden="${i!==0}"><img alt="" draggable="false" fetchpriority="${i===0?"high":"low"}" src="${window.previewPhotos?.[id] || "study"+id+".webp?v=4.0.5"}"><p>${caption}</p></div>`
  ).join("");
  const frames=[...box.querySelectorAll(".campusFrame")];
  box.tabIndex=0;
  box.setAttribute("aria-keyshortcuts","ArrowLeft ArrowRight Space");
  box.setAttribute("aria-description",t("اسحب لتغيير الصورة. اضغط للإيقاف أو المتابعة.","Swipe or use arrow keys to change slides. Tap or press Space to pause or resume."));
  function run() {
    clearTimeout(timer);

    const moving = !campusPaused && !document.hidden;
    box.classList.toggle("still",!moving);
    if (!moving) return;
    timer=setTimeout(()=>show(index+1),duration);
  }
  function show(next) {
    index=(next+slides.length)%slides.length;
    frames.forEach((frame,i)=>{
      frame.classList.toggle("current",i===index);
      frame.setAttribute("aria-hidden",String(i!==index));
    });
    run();
  }
  const pause=()=>{campusPaused=!campusPaused;run()};
  box.addEventListener("keydown",e=>{
    if(e.key===" "||e.key==="Enter"){e.preventDefault();pause()}
    else if(e.key==="ArrowLeft"||e.key==="ArrowRight"){
      e.preventDefault();show(index+(e.key==="ArrowRight"?1:-1)*(ar?1:-1));
    }
  },opts);
  box.addEventListener("pointerdown",e=>{
    if(!e.isPrimary||e.button!==0)return;
    if(box.hasPointerCapture && !box.hasPointerCapture(e.pointerId))box.setPointerCapture(e.pointerId);
    swipe=e;clearTimeout(timer);
  },opts);
  box.addEventListener("pointerup",e=>{
    if(!swipe||swipe.pointerId!==e.pointerId)return;
    const dx=e.clientX-swipe.clientX,dy=e.clientY-swipe.clientY;
    swipe=null;
    if(Math.abs(dx)>38&&Math.abs(dx)>Math.abs(dy)*1.3)show(index+Math.sign(dx)*(ar?1:-1));
    else if(Math.hypot(dx,dy)<8)pause();
    else run();
  },opts);
  box.addEventListener("pointercancel",()=>{swipe=null;run()},opts);
  motion.addEventListener("change",()=>{campusPaused=motion.matches;run()},opts);
  document.addEventListener("visibilitychange",run,opts);
  stopCampusGallery=()=>{events.abort();clearTimeout(timer);stopCampusGallery=()=>{}};
  show(0);
}

const resendWindows=new Map();
let activeWait,waitTick;
function sentAgain(state){
  const now=Date.now();
  state.delay=now>=state.sent+900000?60000:Math.min(600000,state.delay*2);
  state.sent=now;
  state.until=now+state.delay;
  state.errors=0;
  state.expired=false;
  state.blocked=0;
  state.generation++;
}
function startResendClock(step,target,keep=false){
  clearTimeout(waitTick);
  if(!pinSteps.has(step)){activeWait=null;return}
  const key=JSON.stringify([step,(step==="verify-link"?me?.email:target||recovery?.number||"")?.trim().toLowerCase(),step==="verify-reset"?audience:""]);
  let state=resendWindows.get(key);
  if(!state){
    const now=Date.now();
    state={key,life:["confirm-email","verify-reset"].includes(step)?600000:300000,sent:now,until:now+60000,
      delay:60000,errors:0,expired:false,generation:0,blocked:0,failures:[]};
    resendWindows.set(key,state);
  }else if(!keep && step!=="confirm-email" && state.until<=Date.now()){
    sentAgain(state);
  }
  activeWait=state;
  drawResendClock();
}
function drawResendClock(){
  clearTimeout(waitTick);
  const form=document.querySelector(".verifyBox");
  if(!form||!activeWait)return;
  const state=activeWait,now=Date.now(),locked=state.blocked>now;
  if(demo && now>=state.sent+state.life)state.expired=true;
  const box=form.querySelector(".resendPin");
  const remaining=Math.max(0,Math.ceil((state.until-now)/1000));
  form.classList.toggle("codeExpired",state.expired);
  form.elements.code.disabled=state.expired;
  const info=form.querySelector("#verifyInfo");
  info.dataset.original??=info.textContent;
  const description=locked?t("حاول مجددًا بعد انتهاء المهلة.","Try again when the waiting period ends."):
    state.expired?t("للمتابعة، اطلب رمز تحقق جديدًا.","Request a new code to continue."):info.dataset.original;
  if(info.textContent!==description)info.textContent=description;
  if(state.expired){
    const message=locked?t("أوقفنا التحقق مؤقتًا بعد عدة محاولات غير صحيحة.","Verification is temporarily paused after repeated incorrect attempts."):
      state.errors>=3?t("انتهت صلاحية الرمز بعد ٣ محاولات غير صحيحة.","This code expired after three incorrect attempts."):t("انتهت صلاحية رمز التحقق.","This verification code has expired.");
    const alert=form.querySelector(".err");
    if(alert.textContent!==message)alert.textContent=message;
    form.querySelector(".pinStatus").textContent="";
  }
  const timer=box.querySelector("time"),button=box.querySelector("button");
  button.hidden=remaining>0;
  button.textContent=authStep==="verify-2fa"&&!demo?t("سجّل الدخول لطلب رمز جديد","Sign in for a new code"):
    authStep==="verify-link"&&!demo?t("تأكيد البيانات لطلب رمز جديد","Confirm details for a new code"):
    state.expired?t("طلب رمز جديد","Request a new code"):t("إعادة إرسال الرمز","Resend code");
  timer.hidden=!remaining;
  if(!remaining){
    if(demo&&!state.expired)waitTick=setTimeout(drawResendClock,Math.max(1,state.sent+state.life-now));
    return;
  }
  const clock=String(Math.floor(remaining/60)).padStart(2,"0")+":"+String(remaining%60).padStart(2,"0");
  timer.textContent=(state.expired?t("يمكنك طلب رمز جديد بعد ","New code available in "):t("إعادة الإرسال بعد ","Resend in "))+"\u2066"+clock+"\u2069";
  waitTick=setTimeout(drawResendClock,Math.min(1000,Math.max(40,state.until-now-(remaining-1)*1000+10)));
}
function otpFailure(error){
  const state=activeWait,now=Date.now();
  if(!state)return;
  if(Number.isFinite(error.otpWait))state.until=now+error.otpWait*1000;
  if(error.otpWait!==undefined && !error.otpExpired){
    state.errors++;
    if(demo){
      state.failures=state.failures.filter(time=>time>now-900000);
      state.failures.push(now);
      if(state.failures.length>=9){error.blockSeconds=900;state.failures=[]}
    }
  }
  if(error.otpExpired&&error.attempts===0)state.errors=3;
  if(error.blockSeconds>0){
    state.blocked=state.until=now+error.blockSeconds*1000;
    state.expired=true;
  }
  if(error.otpExpired || (demo&&state.errors>=3))state.expired=true;
  const left=error.attempts??(demo?3-state.errors:null);
  if(!state.expired&&left!=null){
    const message=left===1?t("الرمز غير صحيح. بقيت محاولة واحدة.","Incorrect code. One attempt left."):t("الرمز غير صحيح. بقيت محاولتان.","Incorrect code. Two attempts left.");
    document.querySelector(".verifyBox .err").textContent=message;
  }
  drawResendClock();
}
document.addEventListener("visibilitychange",()=>{if(!document.hidden)drawResendClock()});

function verifyPanel(step,heading,desc,target) {
  const resend=btn("sendAgain",t("إعادة إرسال الرمز","Resend code"),"","quiet");
  const exit=btn(me?"go:profile":"go:login",navText(me?t("العودة للملف الشخصي","Back to profile"):t("العودة لتسجيل الدخول","Back to sign in")),"","navReturn");
  return `<main class="verifyStage"><form data-form="auth" class="accessForm verifyBox" aria-labelledby="verifyHeading">
  <svg class="pinArt" viewBox="0 0 200 110" aria-hidden="true" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-linecap="round" stroke-width="2">
   <circle cx="100" cy="55" r="52" fill="currentColor" fill-opacity=".05" stroke-opacity=".24" stroke-dasharray="2 6"/>
   <path d="M29 33v10m-5-5h10m128 31v10m-5-5h10M49 81h-9m130-49h9" stroke-opacity=".7"/>
   <path d="M63 46L96 21Q100 18 104 21L137 46V84H63Z" fill="var(--plate)"/>
   <rect width="58" height="48" x="71" y="29" rx="5" fill="var(--panel)"/>
   <path d="M91 39h18m-28 8h38" stroke-width="3" opacity=".6"/>
   <path d="M63 46L100 69L137 46V81Q137 86 132 86H68Q63 86 63 81Z" fill="var(--panel)"/>
   <path d="M64 84L96 64Q100 61 104 64L136 84" fill="var(--plate)"/>
   <circle cx="134" cy="79" r="15" fill="#047857" stroke="var(--panel)" stroke-width="3"/>
   <path d="M128 79l4 4 8-9" stroke="white" stroke-width="2.5"/>
  </svg>
  <div class="introText"><h1 id="verifyHeading">${heading}</h1><p id="verifyInfo">${desc}</p>${target?'<bdi dir="ltr">'+esc(target.replace(/^(.)([^@]*)(@.*)$/, '$1•••$3'))+'</bdi>':""}</div>
  
  <div class="otpGrid" dir="ltr">
    <input class="otpInput" aria-label="${t("رمز التحقق من ستة أرقام","Six-digit verification code")}" aria-describedby="verifyInfo verifyStatus verifyError" type="text" name="code" inputmode="numeric" autocomplete="one-time-code" required pattern="[0-9]{6}" spellcheck="false">
    ${'<span aria-hidden="true"></span>'.repeat(6)}
  </div>
  <div id="verifyError" class="err" role="alert"></div>
  <div id="verifyStatus" class="pinStatus" role="status">${t("يبدأ التحقق تلقائيًا عند اكتمال الرمز.","Verification starts automatically when the code is complete.")}</div>
  ${resend?'<div class="resendPin">'+(step==="verify-link"?"":'<span class="waitQuestion">'+t("لم يصلك الرمز؟","Didn’t get the code?")+'</span>')+resend+'<time hidden></time></div>':""}
  <div class="pinBack">${exit}</div></form></main>`;
}
function paintPin(input) {
  if(!input)return;
  const pos=input.selectionStart??0;
  input.parentElement.querySelectorAll("span").forEach((el,i)=>{
    el.textContent=input.value[i]||"";
    el.classList.toggle("slotActive",i===Math.min(pos,5));
    el.classList.toggle("slotSelected",i>=pos && i<input.selectionEnd);
  });
}
function cleanCode(value){
  return value.replace(/[٠-٩۰-۹]/g,c=>String(c.charCodeAt(0)&15)).replace(/[^0-9]/g,"").slice(0,6);
}
function enterCode(el){
  if(el.readOnly)return;
  const pos=cleanCode(el.value.slice(0,el.selectionStart)).length;
  el.value=cleanCode(el.value);
  el.setSelectionRange(pos,pos);
  el.removeAttribute("aria-invalid");
  el.form.querySelector(".err").textContent="";
  paintPin(el);
  if(el.value.length===6)el.form.requestSubmit();
}
document.addEventListener("paste",e=>{
  const el=e.target;
  if(!el.matches(".otpInput")||el.readOnly)return;
  const code=cleanCode(e.clipboardData.getData("text"));
  if(code.length===6){e.preventDefault();el.value=code;enterCode(el)}
});
document.addEventListener("selectionchange",()=>{
  if(document.activeElement?.matches(".otpInput"))paintPin(document.activeElement);
});
document.addEventListener("click",e=>{
  const el=e.target;
  if(!el.matches(".otpInput")||el.readOnly)return;
  const r=el.getBoundingClientRect();
  const slot=Math.max(0,Math.min(5,Math.floor((e.clientX-r.left)*6/r.width)));
  el.setSelectionRange(slot,slot+1);paintPin(el);
});
let campusEstimator;
function measurePassword(el){
  const track=el.closest("label")?.nextElementSibling;
  if(!track?.matches(".passGauge"))return;
  const value=el.value;
  const label=track.querySelector("strong");
  if(!value){track.dataset.level="0";label.textContent="";return}
  if(!window.campusStrength){
    campusEstimator??=import("./strength.js?v=4.0.6");
    campusEstimator.then(()=>{if(el.isConnected)measurePassword(el)}).catch(()=>{label.textContent=t("تعذّر تقييم القوة","Meter unavailable")});
    return;
  }
  const grade=window.campusStrength(value);
  const level=value.length<8||grade<2?1:grade<4||value.length<12?2:3;
  track.dataset.level=String(level);
  label.textContent=[null,t("ضعيفة","Weak"),t("متوسطة","Medium"),t("قوية","Strong")][level];
}
function updateSecrets(e){
  if(e.target.matches(".otpInput"))enterCode(e.target);
  if(e.target.matches("input[data-strength]"))measurePassword(e.target);
}
document.addEventListener("input",updateSecrets);
document.addEventListener("change",e=>{if(e.target.matches("input[data-strength]"))measurePassword(e.target)});
function checkRepeat(input){
 const form=input.form,second=form?.querySelector('[name=confirmPassword],[name=confirmNewPassword]');
 if(!second)return;
 const match=second.value===form.elements.newPassword.value;
 let note=form.querySelector(".matchNote");
 if(!note){
   note=document.createElement("small");note.className="matchNote";note.role="status";
   second.closest("label").after(note);
 }
 note.hidden=!second.value;
 note.style.color=match?"var(--cc-good)":"var(--cc-bad)";
 note.textContent=match?t("كلمتا المرور متطابقتان","Passwords match"):t("كلمتا المرور غير متطابقتين","Passwords do not match");
}
document.addEventListener("input",e=>{
 if(e.target.matches('[name=newPassword],[name=confirmNewPassword],[name=confirmPassword]'))checkRepeat(e.target);
});

function auth(step,keepClock=false) {
  stopCampusGallery();
  if (step === "login") {
    grant = "";
    academicLink = {};
    recovery = {};
  }
  authStep = step;
  clearTimeout(notice);
  $("#toast").className = "";$("#toast").textContent="";
  language();
  document.body.className = "identity";
  syncTone();
  const [heading, desc, caption, target] = accessCopy(step);
  document.title = heading + " · CodeCampus";
  root.innerHTML = `<div class="entry"><header class="accessTop"><div class="wordmark" dir="ltr"><svg viewBox="0 0 32 32" aria-hidden="true"><path d="M3 11l13-7 13 7-13 7zM5 17l11 6 11-6M5 22l11 6 11-6" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linejoin="round"/></svg>CodeCampus</div>${controls()}</header>
 ${pinSteps.has(step)?verifyPanel(step,heading,desc,target):`<div class="split">${["login","signup","register-student","register-instructor"].includes(step)?`<section class="plate campusGallery" aria-label="${t("صور الحياة الجامعية","Campus slideshow")}"></section>`:`<div class="plate">${identityArt(step)}<h2>${caption}</h2><div class="ticks" aria-hidden="true"><i></i><i></i><i></i></div></div>`}
 <div class="accessBody"><form class="accessForm" data-form="auth"><div class="introText"><h1>${heading}</h1><p>${desc}</p>${target ? '<bdi dir="ltr">' + esc(target) + "</bdi>" : ""}</div>${identityFields(step)}</form></div></div>`}</div>`;
  startResendClock(step,target,keepClock);
  mountCampusGallery(step);
  handleEmail();
  const pin=$(".otpInput");if(pin){paintPin(pin);pin.focus({preventScroll:true})}
}
function handleEmail() {
  const wrap = $(".currentPass");
  if (!wrap) return;
  wrap.hidden =
    $(".accessForm [name=email]").value.trim().toLowerCase() ===
    me.email.toLowerCase();
  wrap.querySelector("input").disabled = wrap.hidden;
}
document.addEventListener("input", (e) => {
  if (e.target.name === "email") handleEmail();
});
function translateIdentity() {
  const f = $(".accessForm"),
    entries = new FormData(f);
  auth(authStep,true);
  for (const [name, v] of entries) {
    const i = $(".accessForm").elements[name];
    if (i) i.value = v;
  }
  paintPin($(".otpInput"));document.querySelectorAll("input[data-strength]").forEach(el=>{measurePassword(el);checkRepeat(el)});
  handleEmail();
}
async function identityAction(a, id) {
  if (a === "role") {
    audience = id;
    recovery = {};
    return auth(
      authStep === "signup"
        ? id === "Student"
          ? "register-student"
          : "register-instructor"
        : "forgot-password",
    );
  }
  if (a === "go") {
    if (id === "profile") {
      grant = "";
      academicLink = {};
      return render();
    }
    return auth(id);
  }
  if (a === "sendAgain") {

    const previous=$(".otpInput"),state=activeWait;
    if(!previous||!state||state.until>Date.now()||state.pending||previous.form.getAttribute("aria-busy")==="true")return;
    if(!demo&&authStep==="verify-link")return auth("edit-number");
    if(!demo&&authStep==="verify-2fa")return auth("login");
    state.pending=true;
    previous.readOnly=true;
    try {
      if(!demo){
        if(authStep==="verify-reset")await api("Auth/forgot-password",recovery);
        else if(authStep==="confirm-email")await api("Auth/resend-verification",{email});
        else if(authStep==="verify-change")await api("Auth/request-change",{});
        else return;
      }
      sentAgain(state);
      if(!previous.isConnected)return;
      previous.disabled=false;previous.value="";paintPin(previous);previous.removeAttribute("aria-invalid");
      previous.form.querySelector(".err").textContent="";
      previous.form.querySelector(".pinStatus").textContent=t("يبدأ التحقق تلقائيًا عند اكتمال الرمز.","Verification starts automatically when the code is complete.");
      previous.focus();
      toast(demo?t("محاكاة فقط، لم يُرسل بريد فعلي.","Preview only. No email was sent."):t("تحقّق من بريدك الإلكتروني.","Check your inbox."));
    }finally{
      state.pending=false;
      previous.readOnly=false;
      drawResendClock();
    }
  }
}
async function submitIdentity(f, d) {
  if (f.getAttribute("aria-busy") === "true") return;
  const step = authStep,
    otp = pinSteps.has(step),
    msg = f.querySelector(".err");
  if(otp&&(activeWait?.expired||activeWait?.pending))return;
  const challenge=otp?activeWait:null;
  delete f.dataset.failed;
  if(otp && demo && Date.now()>=activeWait.sent+activeWait.life){drawResendClock();return}
  if (otp && !/^\d{6}$/.test(d.code)) return;
  msg.textContent = "";
  f.setAttribute("aria-busy", "true");
  f.querySelectorAll("input").forEach((i) => (i.readOnly = true));
  document
    .querySelectorAll(".identity button")
    .forEach((i) => (i.disabled = true));
  if (otp)
    f.querySelector(".pinStatus").textContent = t("جارٍ التحقق…", "Verifying…");
  try {
    if (d.email) d.email = d.email.trim().toLowerCase();
    if (
      step === "login" ||
      step.startsWith("register-") ||
      step === "activate"
    ) {
      email = d.email;
      if (step !== "activate")
        await api(
          "Auth/" +
            (step === "register-instructor" ? "apply-instructor" : step),
          d,
        );
      auth(step === "login" ? "verify-2fa" : "confirm-email");
    } else if (step === "verify-2fa") {
      const response = await api("Auth/verify-2fa", { email, code: d.code });
      token = response.token;
      sessionStorage.setItem("campus", token);
      email = "";
      await load();
    } else if (step === "confirm-email") {
      await api("Auth/confirm-email", { email, code: d.code });
      auth("login");
      toast(
        t(
          "تم تفعيل الحساب. سجّل دخولك الآن.",
          "Account activated. Sign in now.",
        ),
      );
    } else if (step === "forgot-password") {
      recovery = {
        role: audience,
        email: d.email || null,
        number: d.number?.trim() || null,
      };
      if (!recovery.email && !recovery.number)
        throw Error(t("أدخل البريد أو الرقم.", "Enter your email or number."));
      await api("Auth/forgot-password", recovery);
      auth("verify-reset");
    } else if (step === "verify-reset" || step === "verify-change") {
      const change = step === "verify-change";
      grant = (
        await api("Auth/" + step, { ...(change ? {} : recovery), code: d.code })
      ).ticket;
      auth(change ? "change-password" : "reset-password");
    } else if (step === "reset-password" || step === "change-password") {
      if (d.newPassword !== (d.confirmPassword || d.confirmNewPassword))
        throw Error(
          t("كلمتا المرور غير متطابقتين.", "Passwords do not match."),
        );
      await api("Auth/" + step, {
        ...(step === "reset-password" ? recovery : {}),
        ...d,
        ticket: grant,
      });
      logout();
      toast(
        t(
          "تم تغيير كلمة المرور. سجّل الدخول مجدداً.",
          "Password changed. Sign in again.",
        ),
      );
    } else if (step === "edit-number") {
      if (student && d.email !== me.email.toLowerCase()) {
        await api("Auth/link-academic", d);
        academicLink = { email: d.email, studentNumber: d.studentNumber };
        auth("verify-link");
        return;
      }
      await api(
        "Auth/me/" + (student ? "student-number" : "employee-number"),
        student ? { studentNumber: d.studentNumber } : d,
        "PUT",
      );
      await done();
    } else if (step === "verify-link") {
      await api("Auth/link-academic", { ...academicLink, code: d.code });
      logout();
      toast(t("سجّل الدخول بالبريد الجديد.", "Sign in with the new address."));
    }
  } catch (e) {
    f.dataset.failed="true";
    if (f.isConnected) msg.textContent = e.message;
    if (otp && f.isConnected) {
      if(e.otpWait!==undefined||e.otpExpired||e.blockSeconds)otpFailure(e);
      f.querySelector(".pinStatus").textContent = "";
      f.querySelectorAll("input").forEach((i) => (i.value = ""));
      const pin=f.elements.code;pin.setAttribute("aria-invalid","true");paintPin(pin);
      if(!pin.disabled)pin.focus();
    }
  } finally {
    if(challenge&&!f.isConnected && !f.dataset.failed)resendWindows.delete(challenge.key);
    if (f.isConnected) {
      f.removeAttribute("aria-busy");
      f.querySelectorAll("input").forEach((i) => (i.readOnly = false));
      document
        .querySelectorAll(".identity button")
        .forEach((i) => (i.disabled = false));
    }
  }
}
