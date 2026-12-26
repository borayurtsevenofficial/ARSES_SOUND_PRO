var urlInput = document.getElementById("urlInput");
var driveSelect = document.getElementById("driveSelect");
var driveHint = document.getElementById("driveHint");
var refreshDrivesBtn = document.getElementById("refreshDrivesBtn");
var convertBtn = document.getElementById("convertBtn");
var cancelBtn = document.getElementById("cancelBtn");
var progressSection = document.getElementById("progressSection");
var statusText = document.getElementById("statusText");
var progressPercent = document.getElementById("progressPercent");
var progressFill = document.getElementById("progressFill");
var queueList = document.getElementById("queueList");
var updateEngineBtn = document.getElementById("updateEngineBtn");

var pollTimer = null;
var currentJobId = null;
var customFolder = null;

function showCancel(show) {
  if (!cancelBtn) return;
  if (show) {
    cancelBtn.className = cancelBtn.className.replace(/\bhidden\b/g, "");
  } else if (cancelBtn.className.indexOf("hidden") < 0) {
    cancelBtn.className += " hidden";
  }
}

function apiRequest(method, url, bodyObj, callback) {
  var xhr = new XMLHttpRequest();
  var sep = url.indexOf("?") >= 0 ? "&" : "?";
  xhr.open(method, url + sep + "_t=" + new Date().getTime(), true);
  if (bodyObj !== null && bodyObj !== undefined) {
    xhr.setRequestHeader("Content-Type", "application/json");
  }
  xhr.onreadystatechange = function () {
    if (xhr.readyState !== 4) return;
    var data = null;
    try {
      data = JSON.parse(xhr.responseText);
    } catch (e) {
      data = null;
    }
    callback(xhr.status, data);
  };
  xhr.onerror = function () {
    callback(0, null);
  };
  xhr.send(bodyObj ? JSON.stringify(bodyObj) : null);
}

function loadDrives() {
  var prevValue = driveSelect.value;
  apiRequest("GET", "/api/drives", null, function (status, data) {
    if (status < 200 || status >= 300 || !data) {
      driveHint.textContent = "Klasörler okunamadı.";
      return;
    }
    driveSelect.innerHTML = "";

    var folders = data.folders || [
      { label: "İndirilenler (Downloads)", path: data.default_dir }
    ];
    for (var i = 0; i < folders.length; i++) {
      var opt = document.createElement("option");
      opt.value = folders[i].path;
      opt.textContent = folders[i].label;
      driveSelect.appendChild(opt);
    }

    if (data.usb_drives && data.usb_drives.length > 0) {
      for (var j = 0; j < data.usb_drives.length; j++) {
        var d = data.usb_drives[j];
        var uopt = document.createElement("option");
        uopt.value = d.path;
        uopt.textContent = "USB Bellek: " + d.label + " (" + d.path + ") - " + d.free_gb + " GB bos";
        driveSelect.appendChild(uopt);
      }
      driveHint.textContent = data.usb_drives.length + " adet USB bellek algılandı. İsterseniz başka klasör de seçebilirsiniz.";
    } else {
      driveHint.textContent = "Bilgisayar klasörlerinden birini seçebilir veya 'Klasör Seç...' ile istediğiniz yeri belirleyebilirsiniz.";
    }

    if (customFolder) {
      var copt = document.createElement("option");
      copt.value = customFolder;
      copt.textContent = "Özel Klasör: " + customFolder;
      driveSelect.appendChild(copt);
    }

    if (prevValue) {
      for (var k = 0; k < driveSelect.options.length; k++) {
        if (driveSelect.options[k].value === prevValue) {
          driveSelect.value = prevValue;
          break;
        }
      }
    }
  });
}

function setProgress(pct, text) {
  progressSection.className = progressSection.className.replace(/\bhidden\b/g, "");
  progressFill.style.width = pct + "%";
  progressPercent.textContent = pct + "%";
  statusText.textContent = text;
}

function renderQueue(items) {
  if (!items || !items.length) {
    queueList.innerHTML = "";
    return;
  }
  var labels = {
    pending: "Bekliyor",
    downloading: "İndiriliyor",
    done: "Tamamlandı",
    error: "Hatalı"
  };
  queueList.innerHTML = "";
  for (var i = 0; i < items.length; i++) {
    var item = items[i];
    var li = document.createElement("li");
    li.className = "queue-item";
    var titleSpan = document.createElement("span");
    titleSpan.className = "queue-title";
    titleSpan.textContent = item.title;
    var badgeSpan = document.createElement("span");
    badgeSpan.className = "badge badge-" + item.status;
    badgeSpan.textContent = labels[item.status] || item.status;
    li.appendChild(titleSpan);
    li.appendChild(badgeSpan);
    queueList.appendChild(li);
  }
}

function pollStatus(jobId) {
  currentJobId = jobId;
  showCancel(true);
  clearInterval(pollTimer);
  pollTimer = setInterval(function () {
    apiRequest("GET", "/api/status/" + jobId, null, function (status, data) {
      if (status < 200 || status >= 300 || !data) {
        clearInterval(pollTimer);
        convertBtn.disabled = false;
        showCancel(false);
        setProgress(0, "Durum okunamadı.");
        return;
      }
      setProgress(data.progress, data.message);
      renderQueue(data.items);
      if (data.status === "done" || data.status === "error" || data.status === "cancelled") {
        clearInterval(pollTimer);
        currentJobId = null;
        convertBtn.disabled = false;
        showCancel(false);
      }
    });
  }, 700);
}

if (cancelBtn) {
  cancelBtn.addEventListener("click", function () {
    if (!currentJobId) return;
    var jid = currentJobId;
    currentJobId = null;
    clearInterval(pollTimer);
    showCancel(false);
    convertBtn.disabled = false;
    queueList.innerHTML = "";
    setProgress(0, "İndirme iptal edildi.");
    apiRequest("POST", "/api/cancel/" + jid, null, function () {});
  });
}

var pickFolderBtn = document.getElementById("pickFolderBtn");
if (pickFolderBtn) {
  pickFolderBtn.addEventListener("click", function () {
    apiRequest("POST", "/api/pick-folder", null, function (status, data) {
      if (data && data.ok && data.path) {
        customFolder = data.path;
        loadDrives();
        setTimeout(function () {
          driveSelect.value = customFolder;
        }, 300);
      }
    });
  });
}

var openFolderBtn = document.getElementById("openFolderBtn");
if (openFolderBtn) {
  openFolderBtn.addEventListener("click", function () {
    if (!driveSelect.value) return;
    apiRequest("POST", "/api/open-folder", { path: driveSelect.value }, function () {});
  });
}

var appUpdateBtn = document.getElementById("appUpdateBtn");
if (appUpdateBtn) {
  appUpdateBtn.addEventListener("click", function () {
    appUpdateBtn.disabled = true;
    appUpdateBtn.textContent = "Kontrol ediliyor...";
    apiRequest("POST", "/api/app-update", null, function (status, data) {
      if (data) {
        appUpdateBtn.textContent = data.message || (data.ok ? "Güncelsiniz" : "Hata");
        if (data.updated) return;
        if (!data.ok && data.detail) alert("Güncelleme başarısız:\n" + data.detail);
      } else {
        appUpdateBtn.textContent = "Bağlantı hatası";
      }
      setTimeout(function () {
        appUpdateBtn.textContent = "Güncelle";
        appUpdateBtn.disabled = false;
      }, 2500);
    });
  });
}

if (updateEngineBtn) {
  updateEngineBtn.addEventListener("click", function () {
    updateEngineBtn.disabled = true;
    updateEngineBtn.textContent = "Güncelleniyor...";
    apiRequest("POST", "/api/update-engine", null, function (status, data) {
      if (status >= 200 && status < 300 && data) {
        updateEngineBtn.textContent = data.message || "Güncel!";
      } else {
        updateEngineBtn.textContent = "Güncelleme Hatası";
      }
      setTimeout(function () {
        updateEngineBtn.textContent = "Motoru Güncelle";
        updateEngineBtn.disabled = false;
      }, 3000);
    });
  });
}

convertBtn.addEventListener("click", function () {
  var url = urlInput.value.replace(/^\s+|\s+$/g, "");
  if (!url) {
    setProgress(0, "Lütfen önce bir video veya müzik linki yapıştırın.");
    return;
  }
  convertBtn.disabled = true;
  setProgress(5, "İstek gönderiliyor...");

  var fmtEl = document.getElementById("formatSelect");
  var fmt = fmtEl ? fmtEl.value : "mp3";
  apiRequest("POST", "/api/convert", {
    url: url,
    target_dir: driveSelect.value,
    format: fmt
  }, function (status, data) {
    if (status >= 200 && status < 300 && data && data.job_id) {
      pollStatus(data.job_id);
    } else {
      convertBtn.disabled = false;
      setProgress(0, "Hata: " + ((data && data.detail) ? data.detail : "Dönüştürme başlatılamadı."));
    }
  });
});

function checkEngineUpdate() {
  apiRequest("GET", "/api/check-update", null, function (status, data) {
    if (data && data.update_available && updateEngineBtn) {
      updateEngineBtn.className = updateEngineBtn.className.replace(/\bhidden\b/g, "");
    }
  });
}

refreshDrivesBtn.addEventListener("click", function () {
  loadDrives();
  if (!currentJobId) {
    queueList.innerHTML = "";
    progressFill.style.width = "0%";
    progressPercent.textContent = "0%";
    statusText.textContent = "";
    if (progressSection.className.indexOf("hidden") < 0) {
      progressSection.className += " hidden";
    }
  }
});
loadDrives();
checkEngineUpdate();
setInterval(loadDrives, 6000);
