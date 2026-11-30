// Wiki search: loads search-index.json once and shows matching pages as you type. Also filters the bestiary.
(function () {
  var q = document.getElementById('q');
  var box = document.getElementById('results');
  var index = null, sel = -1;

  function load(cb) {
    if (index) return cb();
    fetch('search-index.json').then(function (r) { return r.json(); }).then(function (d) { index = d; cb(); });
  }

  function esc(s) { return s.replace(/[&<>]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;' }[c]; }); }

  function snippet(text, words) {
    var lower = text.toLowerCase(), at = -1;
    for (var i = 0; i < words.length && at < 0; i++) at = lower.indexOf(words[i]);
    var start = Math.max(0, at - 50);
    var s = esc(text.substr(start, 160));
    words.forEach(function (w) {
      if (w.length > 1) s = s.replace(new RegExp('(' + w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ')', 'ig'), '<mark>$1</mark>');
    });
    return (start > 0 ? '... ' : '') + s + ' ...';
  }

  function run() {
    var text = q.value.trim().toLowerCase();
    if (text.length < 2) { box.style.display = 'none'; return; }
    load(function () {
      var words = text.split(/\s+/).filter(Boolean);
      var hits = index.map(function (p) {
        var t = p.t.toLowerCase(), x = p.x.toLowerCase(), score = 0;
        for (var i = 0; i < words.length; i++) {
          var w = words[i];
          if (t.indexOf(w) >= 0) score += 10;
          else if (x.indexOf(w) >= 0) score += 1 + Math.min(5, x.split(w).length - 1) / 5;
          else return null;
        }
        return { p: p, s: score };
      }).filter(Boolean).sort(function (a, b) { return b.s - a.s; }).slice(0, 12);
      sel = -1;
      box.innerHTML = hits.length ? hits.map(function (h) {
        return '<a href="' + h.p.u + '"><b>' + esc(h.p.t) + '</b><span>' + snippet(h.p.x, words) + '</span></a>';
      }).join('') : '<a><span>Nothing found.</span></a>';
      box.style.display = 'block';
    });
  }

  if (q) {
    q.addEventListener('input', run);
    q.addEventListener('focus', run);
    q.addEventListener('keydown', function (e) {
      var links = box.querySelectorAll('a[href]');
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        e.preventDefault();
        sel = Math.max(0, Math.min(links.length - 1, sel + (e.key === 'ArrowDown' ? 1 : -1)));
        links.forEach(function (l, i) { l.classList.toggle('sel', i === sel); });
      } else if (e.key === 'Enter' && links.length) {
        location.href = links[Math.max(0, sel)].getAttribute('href');
      } else if (e.key === 'Escape') {
        box.style.display = 'none';
      }
    });
    document.addEventListener('click', function (e) { if (!e.target.closest('.search')) box.style.display = 'none'; });
  }

  var filter = document.getElementById('beast-filter');
  if (filter) {
    filter.addEventListener('input', function () {
      var f = filter.value.trim().toLowerCase();
      document.querySelectorAll('.beast').forEach(function (b) {
        b.style.display = !f || b.getAttribute('data-name').indexOf(f) >= 0 ? '' : 'none';
      });
    });
  }
})();
