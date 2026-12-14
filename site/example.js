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
  const scenarios = [t("Incoming","الوارد"),t("Reply","الردّ"),t("Closure","الإغلاق")];
  function illustrate(i) {
    const files = ["IN-003-2032-000017","OUT-003-2032-000006"];
    function page(x,y,n) {
      const on = i === n;
      return rect(x+6,y+8,206,178,bg,10,"none",.75)+rect(x,y,206,178,panel,10,on ? tone : line) +
        rect(x+17,y+20,38,24,on?tone:sub,4) +
        path(`M${x+18} ${y+22}l18 14 18-14`,bg,2) +
        label(x+135,y+37,n ? t("Reply","الردّ") : t("Received","الوارد"),on?"bright":"")+
        label(x+103,y+80,files[n],"number")+
        repeat(3,k=>rect(x+18,y+99+k*13,170-k*18,4,sub,2,"none",.42))+
        label(x+103,y+158,t("Approved","معتمدة"),"bright");
    }
    return [page(27,36,0)+path("M233 127h27v28h44m-9 -9 9 9 -9 9",tone,2.4)+page(306,69,1)+
      rect(42,228,180,35,i===2?tone:panel,18,tone)+
      label(132,251,i===2?t("Ready to close","جاهزة للإغلاق"):t("Response required","الردّ مطلوب"),i===2?"cut":"bright"),
      [t("Register the original.","سجّل الوارد."),t("Link the reply.","اربط الردّ."),t("Check before closing.","تحقّق قبل الإغلاق.")][i],
      [t("Keep the full incoming number, including any leading zeros.","احتفظ برقم الوارد كاملًا بما فيه الأصفار الأولى."),
       t("Select the approved, open original in the same unit. Registering sends no email.","اختر المراسلة المفتوحة المعتمدة في الوحدة نفسها. لا يرسل التسجيل بريدًا."),
       t("The required reply is approved. Check for pending acknowledgements and record a reason.","اعتُمد الردّ المطلوب. تحقّق من إقرارات الاستلام المعلّقة وسجّل السبب.")][i]];
  }
  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
