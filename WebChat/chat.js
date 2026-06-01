(function () {
  const log = document.getElementById("log");

  function scrollBottom() {
    requestAnimationFrame(() => {
      window.scrollTo(0, document.body.scrollHeight);
    });
  }

  function rowFor(id) {
    const safe = String(id).replace(/["\\]/g, "");
    return log.querySelector(`[data-id="${safe}"]`);
  }

  function bubbleEl(row) {
    return row ? row.querySelector(".bubble") : null;
  }

  function clear() {
    log.innerHTML = "";
  }

  function appendUser(text) {
    const id = "u-" + Date.now().toString(36) + "-" + Math.random().toString(36).slice(2, 7);
    const row = document.createElement("div");
    row.className = "row user";
    row.dataset.id = id;
    const b = document.createElement("div");
    b.className = "bubble user";
    b.textContent = text;
    row.appendChild(b);
    log.appendChild(row);
    scrollBottom();
    return id;
  }

  function appendAiTyping(id) {
    const row = document.createElement("div");
    row.className = "row ai";
    row.dataset.id = id;
    const b = document.createElement("div");
    b.className = "bubble ai typing";
    for (let i = 0; i < 3; i++) {
      const d = document.createElement("span");
      d.className = "dot";
      b.appendChild(d);
    }
    row.appendChild(b);
    log.appendChild(row);
    scrollBottom();
  }

  function setAiText(id, text, isError) {
    let row = rowFor(id);
    if (!row) {
      row = document.createElement("div");
      row.className = "row ai";
      row.dataset.id = id;
      log.appendChild(row);
    }
    let b = bubbleEl(row);
    if (!b) {
      b = document.createElement("div");
      row.appendChild(b);
    }

    const targetClass = "bubble ai" + (isError ? " error" : "");

    // Rebuild content structure on first text set (transition from typing or new bubble)
    if (!b.querySelector(".bubble-text")) {
      b.className = targetClass;
      b.innerHTML = "";

      const textSpan = document.createElement("span");
      textSpan.className = "bubble-text";
      b.appendChild(textSpan);

      if (!isError) {
        const btn = document.createElement("button");
        btn.className = "tts-btn";
        btn.title = "השמע תשובה";
        btn.textContent = "🔊";
        btn.onclick = () => {
          const t = b.querySelector(".bubble-text");
          if (t && window.chrome && window.chrome.webview)
            window.chrome.webview.postMessage({ t: "tts", text: t.textContent });
        };
        b.appendChild(btn);
      }
    } else {
      b.className = targetClass;
      // If the bubble switched to error, hide the TTS button
      const btn = b.querySelector(".tts-btn");
      if (btn) btn.style.display = isError ? "none" : "";
    }

    b.querySelector(".bubble-text").textContent = text;
    scrollBottom();
  }

  function appendAiImage(id, src) {
    const row = document.createElement("div");
    row.className = "row ai";
    row.dataset.id = id;

    const b = document.createElement("div");
    b.className = "bubble ai img-bubble";

    const img = document.createElement("img");
    img.src = src;
    img.alt = "תמונה שנוצרה";
    img.onload = scrollBottom;
    b.appendChild(img);

    row.appendChild(b);
    log.appendChild(row);
    scrollBottom();
  }

  function handleMessage(ev) {
    let data = ev.data;
    if (typeof data === "string") {
      try { data = JSON.parse(data); } catch { return; }
    }
    if (!data || typeof data !== "object") return;

    const t = data.t;
    if (t === "clear")    { clear(); return; }
    if (t === "user")     { appendUser(data.text || ""); return; }
    if (t === "aiTyping") { appendAiTyping(data.id || "ai"); return; }
    if (t === "aiSet")    { setAiText(data.id || "ai", data.text || "", !!data.error); return; }
    if (t === "aiImage")  { appendAiImage(data.id || "ai-img", data.src || ""); return; }
  }

  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener("message", handleMessage);
  }
})();
