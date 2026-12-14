// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join("");
  const layer = (name, content, delay = 0) =>
    `<g class="${name}" style="--wait:${delay}ms">${content}</g>`;
  const number = n => n.toLocaleString(ar ? "ar-OM" : "en", {useGrouping:false});
  const reduce = matchMedia("(prefers-reduced-motion: reduce)");

  const scenarios = [t("Incoming","الوارد"),t("Reply","الردّ"),t("Closure","الإغلاق")];
  const control = {name:t("A referral still needs acknowledgement","إحالة بانتظار إقرار الاستلام")};
  function illustrate(i, pending) {
    const files=["IN-003-2032-000017","OUT-003-2032-000006"];
    function page(x,y,n) {
      const active=i===n, approved=!n||i===2;
      return layer("paper",rect(x+6,y+8,206,178,bg,10,"none",.75)+rect(x,y,206,178,panel,10,active?tone:line)+
        rect(x+17,y+20,38,24,active?tone:sub,4)+path(`M${x+18} ${y+22}l18 14 18-14`,bg,2)+
        label(x+135,y+37,n?t("Reply","الردّ"):t("Received","الوارد"),active?"bright":"")+
        label(x+103,y+80,files[n],"number")+
        repeat(3,k=>rect(x+18,y+99+k*13,170-k*18,4,sub,2,"none",.42))+
        label(x+103,y+158,approved?t("Approved","معتمدة"):t("Draft","مسودة"),"bright"),n*440);
    }
    const ready=i===2&&!pending;
    const reply=i?layer("draw",path("M233 127h27v28h44m-9 -9 9 9 -9 9",tone,2.4),150)+page(306,69,1):
      rect(306,69,206,178,"none",10,line)+label(409,164,t("Awaiting reply","بانتظار الردّ"),"muted");
    const badge=ready?t("Ready to close","جاهزة للإغلاق"):pending?t("Awaiting receipt","بانتظار الإقرار"):t("Response required","الردّ مطلوب");
    return [page(27,36,0)+reply+layer("seal",rect(30,228,202,35,ready?tone:panel,18,tone)+
      label(131,251,badge,ready?"cut":"bright"),i?650:220),
      pending?t("Closure blocked.","الإغلاق متوقف."):[t("Register the original.","سجّل الوارد."),t("Link the reply.","اربط الردّ."),t("Check before closing.","تحقّق قبل الإغلاق.")][i],
      pending?t("The recipient must acknowledge the referral. The required reply must also be approved.",
        "يلزم إقرار المستلم بالإحالة واعتماد الردّ المطلوب قبل الإغلاق."):[
        t("Keep the full incoming number, including any leading zeros.","احتفظ برقم الوارد كاملًا بما فيه الأصفار الأولى."),
        t("Select the approved, open original in the same unit. Registering sends no email.","اختر المراسلة المفتوحة المعتمدة في الوحدة نفسها. لا يرسل التسجيل بريدًا."),
        t("The reply is approved. Record a reason to close the original.","اعتُمد الردّ المطلوب. سجّل سبب إغلاق الأصل.")][i]];
  }

  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const controls = document.createElement("div");
  controls.className = "lab-controls";
  const caption = document.createElement("label");
  const input = document.createElement("input");
  const measure = document.createElement("bdi");
  measure.className = "setting";
  input.type = control.steps ? "range" : "checkbox";
  input.id = "lab-input";
  if (control.steps) {
    [input.min, input.max, input.step] = control.steps;
    input.value = control.initial;
  }
  caption.textContent = control.name;
  caption.htmlFor = input.id;
  const reset = document.createElement("button");
  reset.type = "button";
  reset.className = "restart";
  reset.title = t("Reset example", "إعادة ضبط المثال");
  reset.setAttribute("aria-label", reset.title);
  reset.innerHTML = '<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="2"><path d="M4 11a8 8 0 1 1 2 7M4 4v7h7"/></svg>';
  if (control.steps) controls.append(caption, input, measure, reset);
  else controls.append(input, caption, reset);
  choices.after(controls);

  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    b.addEventListener("keydown", event => {
      const forward = ar ? "ArrowLeft" : "ArrowRight";
      const backward = ar ? "ArrowRight" : "ArrowLeft";
      const key = event.key;
      if (![forward, backward, "Home", "End"].includes(key)) return;
      event.preventDefault();
      const next = key === "Home" ? 0 : key === "End" ? scenarios.length - 1 :
        (index + (key === forward ? 1 : -1) + scenarios.length) % scenarios.length;
      buttons[next].focus();
      select(next);
    });
    choices.append(b);
    return b;
  });

  let current = 1;
  function select(index, scrubbing = false) {
    current = index;
    const value = control.steps ? input.valueAsNumber : input.checked;
    if (control.steps) {
      const amount = control.describe(value);
      measure.textContent = amount;
      input.setAttribute("aria-valuetext", amount);
      input.style.setProperty("--fill", (value-input.min)/(input.max-input.min)*100+"%");
    }
    const [drawing, title, detail] = illustrate(index, value);
    const motion = !reduce.matches && !scrubbing;
    view.innerHTML = `<svg class="${motion ? "story" : ""}" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    if (motion) {
      for (const stroke of view.querySelectorAll(".draw path")) stroke.setAttribute("pathLength", "1");
    }
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  reset.addEventListener("click", () => {
    if (control.steps) input.value = control.initial;
    else input.checked = false;
    select(1);
  });
  input.addEventListener("input", () => select(current, !!control.steps));
  select(1);
  lab.hidden = false;
  const demo = document.querySelector("[data-demo]");
  demo.href = "#example";
  demo.addEventListener("click", event => {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    requestAnimationFrame(() => buttons[current].focus({preventScroll:true}));
  });
})();
