(function () {
  var search = document.getElementById("log-search");
  var rows = document.getElementById("log-rows");
  var count = document.getElementById("log-count");
  var none = document.getElementById("log-none");

  function compact(value) {
    return value.toLowerCase().replace(/[^a-z0-9]/g, "");
  }

  if (search && rows && count) {
    var filter = "all";
    var total = rows.querySelectorAll(".entry").length;

    function apply() {
      var query = compact(search.value);
      var visible = 0;
      rows.querySelectorAll(".entry").forEach(function (row) {
        var statusOk = filter === "all" || row.getAttribute("data-status") === filter;
        var textOk = !query || (row.getAttribute("data-search") || "").indexOf(query) !== -1;
        var show = statusOk && textOk;
        row.hidden = !show;
        if (show) visible += 1;
      });
      var narrowed = query.length > 0 || filter !== "all";
      count.textContent = narrowed
        ? "Showing " + visible + " of " + total
        : total + (total === 1 ? " firearm" : " firearms") + " in book order";
      if (none) none.hidden = visible !== 0;
    }

    search.addEventListener("input", apply);

    document.querySelectorAll("[data-filter]").forEach(function (button) {
      button.addEventListener("click", function () {
        filter = button.getAttribute("data-filter") || "all";
        document.querySelectorAll("[data-filter]").forEach(function (other) {
          var on = other === button;
          other.classList.toggle("is-on", on);
          other.setAttribute("aria-pressed", on ? "true" : "false");
        });
        apply();
      });
    });
  }

  document.addEventListener("click", function (event) {
    var target = event.target;
    if (!target) return;
    if (target.nodeType !== 1) target = target.parentElement;
    if (!target || !target.closest) return;

    var historyButton = target.closest(".changes");
    if (historyButton) {
      var historyEntry = historyButton.closest(".entry");
      var history = historyEntry && historyEntry.querySelector(".history");
      if (!history) return;
      var historyOpen = historyButton.getAttribute("aria-expanded") === "true";
      historyButton.setAttribute("aria-expanded", historyOpen ? "false" : "true");
      historyButton.textContent = historyOpen ? "Changed" : "Hide history";
      history.classList.toggle("is-open", !historyOpen);
      history.hidden = historyOpen;
      return;
    }

    var button = target.closest(".details");
    if (!button) return;
    var entry = button.closest(".entry");
    var panel = entry && entry.querySelector(".record");
    if (!panel) return;

    var open = button.getAttribute("aria-expanded") === "true";
    button.setAttribute("aria-expanded", open ? "false" : "true");
    button.textContent = open ? "Details" : "Hide";
    panel.classList.toggle("is-open", !open);
    panel.hidden = open;
  });
})();
