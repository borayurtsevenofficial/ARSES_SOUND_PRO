const urlInput = document.getElementById("urlInput");
const driveSelect = document.getElementById("driveSelect");
const driveHint = document.getElementById("driveHint");
const refreshDrivesBtn = document.getElementById("refreshDrivesBtn");
const convertBtn = document.getElementById("convertBtn");
const progressSection = document.getElementById("progressSection");
const statusText = document.getElementById("statusText");
const progressPercent = document.getElementById("progressPercent");
const progressFill = document.getElementById("progressFill");
const queueList = document.getElementById("queueList");
const updateEngineBtn = document.getElementById("updateEngineBtn");

let pollTimer = null;
let customFolder = null;

async function loadDrives() {
  try {
    const prevValue = driveSelect.value;
    const res = await fetch("/api/drives");
    const data = await res.json();
    driveSelect.innerHTML = "";

    const folders = data.folders || [
      { label: "İndirilenler (Downloads)", path: data.default_dir },
    ];
    folders.forEach((f) => {
      const opt = document.createElement("option");
      opt.value = f.path;
      opt.textContent = f.label;
      driveSelect.appendChild(opt);
    });

    if (data.usb_drives && data.usb_drives.length > 0) {
      data.usb_drives.forEach((d) => {
        const opt = document.createElement("option");
        opt.value = d.path;
        opt.textContent = `USB Bellek: ${d.label} (${d.path}) — ${d.free_gb} GB boş`;
        driveSelect.appendChild(opt);
      });
      driveHint.textContent = `${data.usb_drives.length} adet USB flash bellek algılandı. İsterseniz başka klasör de seçebilirsiniz.`;
    } else {
      driveHint.textContent = "Bilgisayar klasörlerinden birini seçebilir veya 'Klasör Seç...' ile istediğiniz yeri belirleyebilirsiniz.";
    }

    if (customFolder) {
      const opt = document.createElement("option");
      opt.value = customFolder;
      opt.textContent = `Özel Klasör: ${customFolder}`;
      driveSelect.appendChild(opt);
    }

    if (prevValue && Array.from(driveSelect.options).some((o) => o.value === prevValue)) {
      driveSelect.value = prevValue;
    }
  } catch (err) {
    driveHint.textContent = "Klasörler okunamadı.";
  }
}

var pickFolderBtn = document.getElementById("pickFolderBtn");
if (pickFolderBtn) {
  pickFolderBtn.addEventListener("click", async function () {
    try {
      const res = await fetch("/api/pick-folder", { method: "POST" });
      const data = await res.json();
      if (data.ok && data.path) {
        customFolder = data.path;
        await loadDrives();
        driveSelect.value = customFolder;
      }
    } catch (e) {}
  });
}

var openFolderBtn = document.getElementById("openFolderBtn");
if (openFolderBtn) {
  openFolderBtn.addEventListener("click", async function () {
    if (!driveSelect.value) return;
    try {
      await fetch("/api/open-folder", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ path: driveSelect.value }),
      });
    } catch (e) {}
  });
}

function setProgress(pct, text) {
  progressSection.classList.remove("hidden");
  progressFill.style.width = `${pct}%`;
  progressPercent.textContent = `${pct}%`;
  statusText.textContent = text;
}

function renderQueue(items) {
  if (!items || !items.length) {
    queueList.innerHTML = "";
    return;
  }
  const labels = {
    pending: "Bekliyor",
    downloading: "İndiriliyor",
    done: "Tamamlandı",
    error: "Hatalı",
  };
  queueList.innerHTML = "";
  items.forEach((item) => {
    const li = document.createElement("li");
    li.className = "queue-item";
    li.innerHTML = `
      <span class="queue-title">${item.title}</span>
      <span class="badge badge-${item.status}">${labels[item.status] || item.status}</span>
    `;
    queueList.appendChild(li);
  });
}

async function pollStatus(jobId) {
  clearInterval(pollTimer);
  pollTimer = setInterval(async () => {
    try {
      const res = await fetch(`/api/status/${jobId}`);
      const data = await res.json();
      setProgress(data.progress, data.message);
      renderQueue(data.items);

      if (data.status === "done" || data.status === "error") {
        clearInterval(pollTimer);
        convertBtn.disabled = false;
      }
    } catch (err) {
      clearInterval(pollTimer);
      convertBtn.disabled = false;
      setProgress(0, `Hata: ${err.message}`);
    }
  }, 700);
}

var appUpdateBtn = document.getElementById("appUpdateBtn");
if (appUpdateBtn) {
  appUpdateBtn.addEventListener("click", async function () {
    appUpdateBtn.disabled = true;
    appUpdateBtn.textContent = "Kontrol ediliyor...";
    try {
      const res = await fetch("/api/app-update", { method: "POST" });
      const data = await res.json();
      appUpdateBtn.textContent = data.message || (data.ok ? "Güncelsiniz" : "Hata");
      if (data.updated) return;
      if (!data.ok && data.detail) alert("Güncelleme başarısız:\n" + data.detail);
    } catch (err) {
      appUpdateBtn.textContent = "Bağlantı hatası";
    }
    setTimeout(function () {
      appUpdateBtn.textContent = "Güncelle";
      appUpdateBtn.disabled = false;
    }, 2500);
  });
}

updateEngineBtn.addEventListener("click", async () => {
  updateEngineBtn.disabled = true;
  updateEngineBtn.textContent = "Güncelleniyor...";
  try {
    const res = await fetch("/api/update-engine", { method: "POST" });
    const data = await res.json();
    if (!res.ok) throw new Error(data.detail || "Güncelleme başarısız");
    updateEngineBtn.textContent = data.message || "Güncel!";
    setTimeout(() => {
      updateEngineBtn.textContent = "Motoru Güncelle";
      updateEngineBtn.disabled = false;
    }, 3000);
  } catch (err) {
    updateEngineBtn.textContent = "Güncelleme Hatası";
    setTimeout(() => {
      updateEngineBtn.textContent = "Motoru Güncelle";
      updateEngineBtn.disabled = false;
    }, 3000);
  }
});

convertBtn.addEventListener("click", async () => {
  const url = urlInput.value.trim();
  if (!url) {
    setProgress(0, "Lütfen önce bir video veya müzik linki yapıştırın.");
    return;
  }

  convertBtn.disabled = true;
  setProgress(5, "İstek gönderiliyor...");

  try {
    const fmtEl = document.getElementById("formatSelect");
    const res = await fetch("/api/convert", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        url,
        target_dir: driveSelect.value,
        format: fmtEl ? fmtEl.value : "mp3",
      }),
    });
    const data = await res.json();
    if (!res.ok) throw new Error(data.detail || "Dönüştürme başlatılamadı.");
    pollStatus(data.job_id);
  } catch (err) {
    convertBtn.disabled = false;
    setProgress(0, `Hata: ${err.message}`);
  }
});

async function checkEngineUpdate() {
  try {
    const res = await fetch("/api/check-update");
    const data = await res.json();
    if (data.update_available) {
      updateEngineBtn.classList.remove("hidden");
    }
  } catch (_) {}
}

refreshDrivesBtn.addEventListener("click", loadDrives);
loadDrives();
checkEngineUpdate();
setInterval(loadDrives, 6000);
