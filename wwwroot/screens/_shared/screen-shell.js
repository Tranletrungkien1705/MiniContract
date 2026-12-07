(function () {
  function esc(v) {
    return String(v == null ? '' : v)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');
  }

  function pickCI(obj, key) {
    if (!obj || typeof obj !== 'object') return undefined;
    if (key in obj) return obj[key];
    var lk = key.toLowerCase();
    for (var k in obj) {
      if (Object.prototype.hasOwnProperty.call(obj, k) && k.toLowerCase() === lk) return obj[k];
    }
    return undefined;
  }

  function extractRows(data) {
    if (!data) return [];
    if (Array.isArray(data)) return data;
    var candidates = [
      data.items, data.Items, data.data, data.Data,
      data.users, data.customers, data.summaryRows,
      data.licenses, data.records, data.files, data.folders,
      data.dispatchLogs, data.logs, data.inquiries,
      data.signatureTemplates, data.paramElements, data.baseItems,
      data.batchRows, data.requests
    ];
    for (var i = 0; i < candidates.length; i++) {
      if (Array.isArray(candidates[i])) return candidates[i];
    }
    if (typeof data === 'object') return [data];
    return [];
  }

  function inferCols(rows, configured) {
    if (configured && configured.length) return configured;
    if (!rows.length) return [{ key: 'info', label: 'Thông tin' }];
    var keys = Object.keys(rows[0]).filter(function (k) {
      var v = rows[0][k];
      return v === null || typeof v !== 'object';
    });
    return keys.slice(0, 8).map(function (k) { return { key: k, label: k }; });
  }

  async function postExport(endpoint, payload, ext) {
    var res = await fetch(endpoint, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    if (!res.ok) throw new Error('Xuất file thất bại (' + res.status + ')');
    var blob = await res.blob();
    var url = URL.createObjectURL(blob);
    if (ext === 'pdf') {
      window.open(url, '_blank');
      setTimeout(function () { URL.revokeObjectURL(url); }, 60000);
      return;
    }
    var a = document.createElement('a');
    a.href = url;
    a.download = (payload.fileName || 'QContractScreen') + '.' + ext;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
  }

  window.initQContractScreen = function (cfg) {
    var root = document.getElementById('app');
    if (!root) return;

    var state = { rows: [], raw: null, q: '' };

    root.innerHTML =
      '<div class="sc-topbar">' +
        '<div class="sc-brand">' +
          '<span class="sc-mark">QC</span>' +
          '<div><div>MiniContract — QContract eSign Pro</div><div style="font-size:11.5px;opacity:.82">' + esc(cfg.provenance) + '</div></div>' +
        '</div>' +
        '<div class="sc-nav">' +
          '<a class="sc-btn top" href="' + esc(cfg.spaRoute || '/') + '">Mở trong SPA ↗</a>' +
          '<a class="sc-btn top" href="/screens-1-1">Tất cả 110 Màn hình 1:1</a>' +
          '<a class="sc-btn top" href="/">Trang chủ MiniContract</a>' +
        '</div>' +
      '</div>' +
      '<div class="sc-wrap">' +
        '<div class="sc-card">' +
          '<div class="sc-head">' +
            '<div>' +
              '<h1 class="sc-title">' + esc(cfg.title) + '</h1>' +
              '<div class="sc-sub">' + esc(cfg.description || '') + '</div>' +
              '<div class="sc-badges">' +
                '<span class="sc-pill">' + esc(cfg.provenance) + '</span>' +
                '<span class="sc-pill teal">Thư mục: ' + esc(cfg.folder) + '</span>' +
                '<span class="sc-pill gray">' + esc(cfg.sourcePath) + '</span>' +
              '</div>' +
            '</div>' +
            '<div style="display:flex;gap:8px;flex-wrap:wrap">' +
              '<button id="btn-xlsx" class="sc-btn ghost" type="button">Xuất Excel (.xlsx)</button>' +
              '<button id="btn-pdf" class="sc-btn ghost" type="button">In / Tải PDF</button>' +
              '<button id="btn-reload" class="sc-btn" type="button">Tải lại dữ liệu</button>' +
            '</div>' +
          '</div>' +
          '<div id="sc-flash" class="sc-flash"></div>' +
          '<div id="sc-kpis" class="sc-kpi-grid"></div>' +
          '<div id="sc-action-box"></div>' +
          '<div class="sc-toolbar">' +
            '<input id="sc-q" class="sc-input" placeholder="Lọc nhanh dữ liệu trên màn hình..." />' +
            '<button id="btn-search" class="sc-btn" type="button">Tìm kiếm</button>' +
            '<span id="sc-count" style="color:var(--muted);font-size:12.5px"></span>' +
          '</div>' +
          '<div class="sc-table-wrap"><table><thead id="sc-thead"></thead><tbody id="sc-tbody"></tbody></table></div>' +
        '</div>' +
      '</div>';

    var flashEl = document.getElementById('sc-flash');
    function showFlash(ok, text) {
      flashEl.className = 'sc-flash ' + (ok ? 'ok' : 'err');
      flashEl.textContent = text;
    }

    function renderActionForm() {
      var box = document.getElementById('sc-action-box');
      if (!cfg.actionForm) { box.innerHTML = ''; return; }
      var af = cfg.actionForm;
      var html = '<div style="background:#f8fafc;border:1px solid var(--border);border-radius:8px;padding:12px;margin-bottom:14px">' +
        '<div style="font-weight:700;margin-bottom:8px">' + esc(af.title) + '</div>' +
        '<form id="sc-post-form"><div class="sc-form-grid">';
      for (var i = 0; i < af.fields.length; i++) {
        var f = af.fields[i];
        html += '<div class="sc-field"><label>' + esc(f.label) + '</label>' +
          '<input name="' + esc(f.name) + '" value="' + esc(f.defaultVal || '') + '" placeholder="' + esc(f.placeholder || '') + '" /></div>';
      }
      html += '</div><button class="sc-btn teal" type="submit">' + esc(af.submitLabel || 'Thực thi') + '</button></form></div>';
      box.innerHTML = html;

      document.getElementById('sc-post-form').addEventListener('submit', async function (e) {
        e.preventDefault();
        var fd = new FormData(e.target);
        var body = {};
        for (var j = 0; j < af.fields.length; j++) {
          var fl = af.fields[j];
          var val = fd.get(fl.name);
          if (fl.type === 'number') body[fl.name] = Number(val || 0);
          else if (fl.type === 'bool') body[fl.name] = String(val).toLowerCase() === 'true' || val === '1';
          else body[fl.name] = val;
        }
        try {
          var res = await fetch(af.endpoint, {
            method: af.method || 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
          });
          var txt = await res.text();
          var json = null;
          try { json = txt ? JSON.parse(txt) : null; } catch (e2) {}
          if (!res.ok) throw new Error((json && (json.error || json.msg || json.message)) || txt || ('HTTP ' + res.status));
          showFlash(true, (json && (json.msg || json.message)) || 'Thực thi thành công!');
          loadData();
        } catch (err) {
          showFlash(false, err.message);
        }
      });
    }

    function renderTable() {
      var kw = (document.getElementById('sc-q').value || '').trim().toLowerCase();
      var rows = state.rows;
      if (kw) {
        rows = rows.filter(function (r) { return JSON.stringify(r).toLowerCase().indexOf(kw) >= 0; });
      }
      var cols = inferCols(rows, cfg.columns);
      document.getElementById('sc-count').textContent = 'Hiển thị ' + rows.length + ' / ' + state.rows.length + ' bản ghi';

      var thead = '<tr><th>STT</th>';
      for (var c = 0; c < cols.length; c++) thead += '<th>' + esc(cols[c].label) + '</th>';
      thead += '</tr>';
      document.getElementById('sc-thead').innerHTML = thead;

      if (!rows.length) {
        document.getElementById('sc-tbody').innerHTML = '<tr><td colspan="' + (cols.length + 1) + '" style="text-align:center;color:var(--muted);padding:20px">Không có dữ liệu phù hợp.</td></tr>';
        return;
      }

      var tbody = '';
      for (var r = 0; r < rows.length; r++) {
        tbody += '<tr><td class="mono">' + (r + 1) + '</td>';
        for (var c2 = 0; c2 < cols.length; c2++) {
          var v = pickCI(rows[r], cols[c2].key);
          if (typeof v === 'boolean') {
            tbody += '<td><span class="sc-badge-bool ' + (v ? 'on' : 'off') + '">' + (v ? 'Có / Hoạt động' : 'Không') + '</span></td>';
          } else {
            tbody += '<td>' + esc(v === undefined || v === null || v === '' ? '—' : v) + '</td>';
          }
        }
        tbody += '</tr>';
      }
      document.getElementById('sc-tbody').innerHTML = tbody;
    }

    async function loadData() {
      try {
        var url = cfg.apiUrl;
        var kw = (document.getElementById('sc-q').value || '').trim();
        if (kw && cfg.searchParam) {
          url += (url.indexOf('?') >= 0 ? '&' : '?') + encodeURIComponent(cfg.searchParam) + '=' + encodeURIComponent(kw);
        }
        var res = await fetch(url, { credentials: 'same-origin' });
        var txt = await res.text();
        var data = null;
        try { data = txt ? JSON.parse(txt) : null; } catch (e) { data = { raw: txt }; }
        if (!res.ok) throw new Error((data && (data.error || data.message)) || ('HTTP ' + res.status));
        state.raw = data;
        state.rows = extractRows(data);

        var kpiEl = document.getElementById('sc-kpis');
        var kpis = [
          { k: 'Mã màn hình nguồn', v: cfg.screenName },
          { k: 'Thư mục nguồn', v: cfg.folder },
          { k: 'Số bản ghi tải từ DB', v: state.rows.length }
        ];
        if (data && typeof data.totalCount === 'number') kpis.push({ k: 'Tổng bản ghi API', v: data.totalCount });
        kpiEl.innerHTML = kpis.map(function (x) {
          return '<div class="sc-kpi"><div class="k">' + esc(x.k) + '</div><div class="v">' + esc(x.v) + '</div></div>';
        }).join('');

        renderTable();
      } catch (err) {
        showFlash(false, 'Lỗi tải dữ liệu: ' + err.message);
      }
    }

    renderActionForm();
    loadData();

    document.getElementById('btn-reload').addEventListener('click', loadData);
    document.getElementById('btn-search').addEventListener('click', renderTable);
    document.getElementById('sc-q').addEventListener('keydown', function (e) { if (e.key === 'Enter') renderTable(); });
    document.getElementById('btn-xlsx').addEventListener('click', function () {
      var cols = inferCols(state.rows, cfg.columns);
      postExport('/api/v1/export/table.xlsx', {
        title: cfg.title,
        subtitle: cfg.provenance + ' · ' + cfg.sourcePath,
        fileName: cfg.folder + '_' + cfg.screenName,
        columns: cols,
        rows: state.rows
      }, 'xlsx').catch(function (e) { showFlash(false, e.message); });
    });
    document.getElementById('btn-pdf').addEventListener('click', function () {
      var cols = inferCols(state.rows, cfg.columns);
      postExport('/api/v1/export/table.pdf', {
        title: cfg.title,
        subtitle: cfg.provenance + ' · ' + cfg.sourcePath,
        fileName: cfg.folder + '_' + cfg.screenName,
        columns: cols,
        rows: state.rows
      }, 'pdf').catch(function (e) { showFlash(false, e.message); });
    });
  };
})();
