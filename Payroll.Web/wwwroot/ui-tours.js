(() => {
  const routes = {
    "/": [
      [".home-hero", "This dashboard points to the next payroll task. Start with the main button."],
      [".desk-table", "These counts come from your existing employee and payroll records."],
      [".getting-started-checklist", "Use this checklist to set up your first payroll. Your ticks stay in this browser."]
    ],
    "/employees": [
      [".form-panel", "Add the employee details needed for payroll. Keep the government ID masked."],
      [".employee-table", "The register keeps each employee record easy to review."],
      [".empty-state, .employee-table", "After adding employees, create a pay period and enter attendance."]
    ],
    "/periods": [
      [".form-panel", "Step 1: pick the semi-monthly period and its pay date."],
      [".attendance-panel", "Step 2: choose a draft period and enter paid working days."],
      [".period-table, .attendance-table", "Save attendance before opening payroll review."]
    ],
    "/payroll": [
      [".run-controls", "Step 3: select a draft period and load its attendance."],
      [".preview-table", "Review employee days and gross pay before continuing."],
      [".action-row", "Step 4: use the available action for the current payroll state. Release follows approval."]
    ],
    "/my-payslips": [
      [".payslip-table", "Your released payslips appear here, newest first."],
      [".payslip-net", "Net pay is the amount after employee deductions."],
      [".trace-details, .payslip-file", "Open the calculation details or download your PDF."]
    ],
    "/reports": [
      [".page-head", "Reports summarize payroll records already in the system."],
      [".report-controls, .table-wrap", "Choose a period and review the contribution figures."],
      [".table-wrap", "Use the report when checking payroll before release."]
    ],
    "/rules": [
      [".page-head", "Rules control statutory calculations for a pay date."],
      [".table-wrap", "Check each effective date and source before payroll approval."],
      [".review-notice, .table-wrap", "Unverified rules can pause approval."]
    ],
    "/audit": [
      [".page-head", "The audit log records changes to payroll work."],
      [".table-wrap", "Review who made each change and when."],
      [".table-wrap", "Use this history when investigating a record."]
    ],
    "/getting-started": [
      [".page-head", "This guide explains the Owner and Employee tasks."],
      ["main", "Follow the steps in order for a first payroll."],
      ["main", "Employees can view only their own released payslips."]
    ]
  };
  let dialog, active = false, step = 0, steps = [];
  const user = () => document.querySelector(".nav-account-name")?.textContent.trim() || "visitor";
  const key = () => `payroll-tour:${user()}:${location.pathname}`;
  const safeGet = k => { try { return localStorage.getItem(k); } catch { return null; } };
  const safeSet = (k, v) => { try { localStorage.setItem(k, v); } catch { /* storage may be disabled */ } };
  function close(done) {
    document.querySelectorAll(".tour-target").forEach(e => e.classList.remove("tour-target"));
    dialog?.remove(); dialog = null; active = false;
    if (done) safeSet(key(), "done");
  }
  function show() {
    document.querySelectorAll(".tour-target").forEach(e => e.classList.remove("tour-target"));
    const [selector, copy] = steps[step];
    const target = document.querySelector(selector) || document.querySelector(".page-head, main");
    target?.classList.add("tour-target");
    target?.scrollIntoView({ block: "nearest", behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth" });
    dialog.querySelector("[data-tour-copy]").textContent = copy;
    dialog.querySelector("[data-tour-count]").textContent = `Step ${step + 1} of ${steps.length}`;
    dialog.querySelector("[data-tour-next]").textContent = step === steps.length - 1 ? "Finish" : "Next";
    dialog.querySelector("[data-tour-next]").focus();
  }
  function start() {
    close(false); steps = routes[location.pathname] || [[".page-head", "This page helps you complete a payroll task."], ["main", "Use the main action to continue."], ["main", "Help is available here whenever you need it."]];
    if (location.pathname === "/" && !document.querySelector(".desk-table")) steps = [[".home-hero", "This is the Philippine payroll workspace for employees and employers."], [".home-work", "Open your payslip list to see pay released by your employer."], [".home-work", "Your payslip shows gross pay, deductions, net pay, and the calculation details."]];
    step = 0; active = true;
    dialog = document.createElement("section"); dialog.className = "tour-dialog"; dialog.setAttribute("role", "dialog"); dialog.setAttribute("aria-modal", "true"); dialog.setAttribute("aria-labelledby", "tour-title");
    dialog.innerHTML = '<div class="tour-dialog-head"><span data-tour-count></span><button type="button" data-tour-skip>Skip tour</button></div><h2 id="tour-title">A quick guide</h2><p data-tour-copy></p><div class="tour-actions"><button type="button" data-tour-next class="primary-button">Next</button></div>';
    document.body.append(dialog);
    dialog.querySelector("[data-tour-next]").addEventListener("click", () => { if (step === steps.length - 1) close(true); else { step++; show(); } });
    dialog.querySelector("[data-tour-skip]").addEventListener("click", () => close(true));
    show();
  }
  document.addEventListener("click", e => {
    const passwordButton = e.target.closest("[data-password-toggle]");
    if (passwordButton) {
      const field = document.getElementById(passwordButton.getAttribute("aria-controls"));
      if (field) {
        const reveal = field.type === "password";
        field.type = reveal ? "text" : "password";
        passwordButton.querySelector("[data-eye-open]").hidden = !reveal;
        passwordButton.querySelector("[data-eye-closed]").hidden = reveal;
        passwordButton.setAttribute("aria-label", reveal ? "Hide password" : "Show password");
        passwordButton.title = reveal ? "Hide password" : "Show password";
        passwordButton.setAttribute("aria-pressed", String(reveal));
      }
      return;
    }
    if (e.target.closest("[data-tour-help]")) start();
    document.querySelectorAll("[data-start-check]").forEach(box => {
      const k = `payroll-check:${user()}:${box.dataset.startCheck}`;
      if (e.target === box) safeSet(k, box.checked ? "1" : "0");
    });
  });
  document.addEventListener("change", e => {
    if (e.target.matches("[data-start-check]")) safeSet(`payroll-check:${user()}:${e.target.dataset.startCheck}`, e.target.checked ? "1" : "0");
  });
  document.addEventListener("keydown", e => { if (active && e.key === "Escape") close(true); if (active && e.key === "Tab") { const controls = [...dialog.querySelectorAll("button")]; const i = controls.indexOf(document.activeElement); if (e.shiftKey && i === 0) { e.preventDefault(); controls.at(-1).focus(); } else if (!e.shiftKey && i === controls.length - 1) { e.preventDefault(); controls[0].focus(); } } });
  function init() {
    document.querySelectorAll("[data-start-check]").forEach(box => { const v = safeGet(`payroll-check:${user()}:${box.dataset.startCheck}`); if (v !== null) box.checked = v === "1"; });
    if (routes[location.pathname] && safeGet(key()) !== "done") start();
  }
  function installSearch() {
    document.querySelectorAll("table.employee-table, table.period-table, table.history-table, table.payslip-table").forEach(table => {
      if (table.dataset.searchReady) return;
      table.dataset.searchReady = "true";
      const label = document.createElement("label"); label.className = "table-search"; label.textContent = "Search this list";
      const input = document.createElement("input"); input.type = "search"; input.setAttribute("aria-label", `Search ${table.getAttribute("aria-label") || table.className.replace("-table", "")}`); input.placeholder = "Name, period, or status";
      const empty = document.createElement("p"); empty.className = "search-empty"; empty.textContent = "No matching rows. Try another search."; empty.hidden = true;
      label.append(input); table.closest(".table-wrap").before(label); table.closest(".table-wrap").after(empty);
      input.addEventListener("input", () => { const q = input.value.trim().toLocaleLowerCase(); let visible = 0; table.querySelectorAll("tbody tr").forEach(row => { const match = !q || row.textContent.toLocaleLowerCase().includes(q); row.hidden = !match; if (match && !row.classList.contains("trace-row")) visible++; }); empty.hidden = visible > 0; });
    });
  }
  const enhance = () => { init(); installSearch(); };
  document.addEventListener("DOMContentLoaded", enhance);
  document.addEventListener("enhancedload", enhance);
  let path = location.pathname;
  new MutationObserver(() => { if (path !== location.pathname) { path = location.pathname; close(false); enhance(); } }).observe(document.body, { childList: true, subtree: true });
})();
