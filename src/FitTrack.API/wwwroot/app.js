(() => {
  'use strict';

  const STORAGE_KEY = 'fittrack_session_v1';
  const THEME_KEY = 'fittrack_theme_v1';
  const DEBOUNCE_MS = 350;

  const MEAL_LABELS = {
    Breakfast: '🌅 Kahvaltı',
    Lunch: '☀️ Öğle Yemeği',
    Dinner: '🌙 Akşam Yemeği',
    Snack: '🍎 Ara Öğün'
  };

  const SOURCE_BADGES = {
    BrandSearch: ['Marka', 'badge-blue'],
    PhotoAnalysis: ['AI Fotoğraf', 'badge-purple'],
    Manual: ['Besin', 'badge-amber']
  };

  const GOAL_LABELS = {
    FatLoss: 'Yağ Yakımı',
    MuscleGain: 'Kas Kazanımı',
    StrengthGain: 'Güç Artışı',
    Maintenance: 'Form Koruma'
  };

  // Ağ yanıtını beklemeden ilk 0ms'de bile boş ekran göstermeyen hızlı yerel Türk besin başlangıç listesi
  const INSTANT_LOCAL_FOODS = [
    { barcode: '8690579140010', name: 'Filiz Fırın Makarna', brand: 'Filiz', caloriesPer100g: 358, proteinPer100g: 11.5, carbsPer100g: 71.7, fatPer100g: 2.0, isTurkishProduct: true },
    { barcode: '8690579060936', name: 'Filiz Burgu Makarna', brand: 'Filiz', caloriesPer100g: 356, proteinPer100g: 11.0, carbsPer100g: 72.0, fatPer100g: 1.5, isTurkishProduct: true },
    { barcode: null, name: 'Filiz Tam Buğday Makarna', brand: 'Filiz', caloriesPer100g: 340, proteinPer100g: 13.0, carbsPer100g: 64.0, fatPer100g: 2.5, isTurkishProduct: true },
    { barcode: '8690565029251', name: 'Pınar Yarım Yağlı Süt', brand: 'Pınar', caloriesPer100g: 47, proteinPer100g: 3.1, carbsPer100g: 4.7, fatPer100g: 1.5, isTurkishProduct: true },
    { barcode: '8690565151563', name: 'Pınar Light Süt', brand: 'Pınar', caloriesPer100g: 33, proteinPer100g: 3.1, carbsPer100g: 5.0, fatPer100g: 0.1, isTurkishProduct: true },
    { barcode: null, name: 'Pınar Protein Süt', brand: 'Pınar', caloriesPer100g: 56, proteinPer100g: 10.0, carbsPer100g: 4.0, fatPer100g: 0.2, isTurkishProduct: true },
    { barcode: null, name: 'Sütaş Kaymaksız Yoğurt', brand: 'Sütaş', caloriesPer100g: 58, proteinPer100g: 4.0, carbsPer100g: 5.5, fatPer100g: 2.0, isTurkishProduct: true },
    { barcode: null, name: 'Sütaş Süzme Yoğurt', brand: 'Sütaş', caloriesPer100g: 127, proteinPer100g: 8.0, carbsPer100g: 5.2, fatPer100g: 8.0, isTurkishProduct: true },
    { barcode: null, name: 'Sütaş Ayran', brand: 'Sütaş', caloriesPer100g: 37, proteinPer100g: 2.0, carbsPer100g: 2.7, fatPer100g: 2.0, isTurkishProduct: true },
    { barcode: null, name: 'Eti Lifalif Yulaf Ezmesi', brand: 'Eti', caloriesPer100g: 365, proteinPer100g: 12.6, carbsPer100g: 60.7, fatPer100g: 7.0, isTurkishProduct: true },
    { barcode: '8690526829487', name: 'Eti Browni Intense Fındıklı', brand: 'Eti', caloriesPer100g: 458, proteinPer100g: 6.8, carbsPer100g: 50.0, fatPer100g: 27.0, isTurkishProduct: true },
    { barcode: null, name: 'Ülker Çikolatalı Gofret', brand: 'Ülker', caloriesPer100g: 535, proteinPer100g: 6.3, carbsPer100g: 59.0, fatPer100g: 30.0, isTurkishProduct: true },
    { barcode: null, name: 'Dardanel Ton Balığı Light (Suda)', brand: 'Dardanel', caloriesPer100g: 105, proteinPer100g: 24.0, carbsPer100g: 0.0, fatPer100g: 0.8, isTurkishProduct: true },
    { barcode: null, name: 'Haşlanmış Yumurta', brand: 'Temel Besin', caloriesPer100g: 155, proteinPer100g: 12.6, carbsPer100g: 1.1, fatPer100g: 10.6, isTurkishProduct: true },
    { barcode: null, name: 'Menemen', brand: 'Ev Yemeği', caloriesPer100g: 118, proteinPer100g: 6.2, carbsPer100g: 5.4, fatPer100g: 8.0, isTurkishProduct: true },
    { barcode: null, name: 'Mercimek Çorbası', brand: 'Ev Yemeği', caloriesPer100g: 62, proteinPer100g: 3.4, carbsPer100g: 9.0, fatPer100g: 1.4, isTurkishProduct: true },
    { barcode: null, name: 'Ezogelin Çorbası', brand: 'Ev Yemeği', caloriesPer100g: 68, proteinPer100g: 3.1, carbsPer100g: 10.5, fatPer100g: 1.5, isTurkishProduct: true },
    { barcode: null, name: 'Izgara Tavuk Göğsü (Pişmiş)', brand: 'Temel Besin', caloriesPer100g: 165, proteinPer100g: 31.0, carbsPer100g: 0.0, fatPer100g: 3.6, isTurkishProduct: true },
    { barcode: null, name: 'Izgara Tavuk But / Kalça (Pişmiş)', brand: 'Temel Besin', caloriesPer100g: 209, proteinPer100g: 26.0, carbsPer100g: 0.0, fatPer100g: 10.9, isTurkishProduct: true },
    { barcode: null, name: 'Izgara Köfte', brand: 'Türk Mutfağı', caloriesPer100g: 242, proteinPer100g: 21.0, carbsPer100g: 5.0, fatPer100g: 15.2, isTurkishProduct: true },
    { barcode: null, name: 'Pirinç Pilavı (Pişmiş)', brand: 'Ev Yemeği', caloriesPer100g: 152, proteinPer100g: 2.7, carbsPer100g: 28.5, fatPer100g: 3.1, isTurkishProduct: true },
    { barcode: null, name: 'Bulgur Pilavı (Pişmiş)', brand: 'Ev Yemeği', caloriesPer100g: 128, proteinPer100g: 3.6, carbsPer100g: 23.0, fatPer100g: 2.4, isTurkishProduct: true },
    { barcode: null, name: 'Kuru Fasulye Yemeği', brand: 'Ev Yemeği', caloriesPer100g: 118, proteinPer100g: 6.8, carbsPer100g: 16.5, fatPer100g: 2.8, isTurkishProduct: true },
    { barcode: null, name: 'Lahmacun', brand: 'Türk Mutfağı', caloriesPer100g: 225, proteinPer100g: 10.5, carbsPer100g: 28.0, fatPer100g: 7.8, isTurkishProduct: true },
    { barcode: null, name: 'Tam Yağlı Beyaz Peynir', brand: 'Temel Besin', caloriesPer100g: 265, proteinPer100g: 17.0, carbsPer100g: 2.5, fatPer100g: 21.0, isTurkishProduct: true },
    { barcode: null, name: 'Lor Peyniri', brand: 'Temel Besin', caloriesPer100g: 98, proteinPer100g: 14.0, carbsPer100g: 3.2, fatPer100g: 3.0, isTurkishProduct: true },
    { barcode: null, name: 'Tam Buğday Ekmeği', brand: 'Fırın', caloriesPer100g: 247, proteinPer100g: 10.5, carbsPer100g: 43.0, fatPer100g: 3.2, isTurkishProduct: true },
    { barcode: null, name: 'Simit', brand: 'Fırın', caloriesPer100g: 315, proteinPer100g: 10.2, carbsPer100g: 56.0, fatPer100g: 5.6, isTurkishProduct: true },
    { barcode: null, name: 'Muz', brand: 'Meyve', caloriesPer100g: 89, proteinPer100g: 1.1, carbsPer100g: 22.8, fatPer100g: 0.3, isTurkishProduct: true },
    { barcode: null, name: 'Şekersiz Fıstık Ezmesi', brand: 'Temel Besin', caloriesPer100g: 588, proteinPer100g: 25.8, carbsPer100g: 16.1, fatPer100g: 50.4, isTurkishProduct: true }
  ];

  const state = {
    session: loadSession(),
    profile: null,
    currentView: 'dashboard',
    selectedDate: todayIso(),
    photoFile: null,
    photoItems: [],
    workoutPlan: null,
    selectedWorkoutDay: 0,
    acItems: [],
    acActiveIndex: -1,
    acTimer: null,
    acAbort: null,
    selectedFood: null
  };

  // ---------- Security & Formatting Helpers ----------
  function esc(str) {
    return String(str ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function safeImageUrl(url) {
    if (!url || typeof url !== 'string') return null;
    const trimmed = url.trim();
    return /^https?:\/\//i.test(trimmed) ? trimmed : null;
  }

  function fmt(n, digits = 0) {
    const num = Number(n ?? 0);
    return Number.isFinite(num) ? num.toFixed(digits).replace(/\.0$/, '') : '0';
  }

  function todayIso() {
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  }

  function shiftDateIso(iso, deltaDays) {
    const [y, m, d] = iso.split('-').map(Number);
    const dt = new Date(y, m - 1, d + deltaDays);
    return `${dt.getFullYear()}-${String(dt.getMonth() + 1).padStart(2, '0')}-${String(dt.getDate()).padStart(2, '0')}`;
  }

  // ---------- Turkish Character Folding & Typo-Tolerant Fuzzy Search ----------
  function foldTr(s) {
    return String(s ?? '')
      .replace(/İ/g, 'i').replace(/I/g, 'i').replace(/ı/g, 'i')
      .replace(/Ş/g, 's').replace(/ş/g, 's')
      .replace(/Ğ/g, 'g').replace(/ğ/g, 'g')
      .replace(/Ü/g, 'u').replace(/ü/g, 'u')
      .replace(/Ö/g, 'o').replace(/ö/g, 'o')
      .replace(/Ç/g, 'c').replace(/ç/g, 'c')
      .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
      .toLowerCase();
  }

  function editDistance(a, b) {
    const n = a.length, m = b.length;
    if (Math.abs(n - m) > 3) return 99;
    const d = Array.from({ length: n + 1 }, (_, i) => {
      const row = new Array(m + 1).fill(0);
      row[0] = i;
      return row;
    });
    for (let j = 0; j <= m; j++) d[0][j] = j;
    for (let i = 1; i <= n; i++) {
      for (let j = 1; j <= m; j++) {
        const cost = a[i - 1] === b[j - 1] ? 0 : 1;
        d[i][j] = Math.min(d[i - 1][j] + 1, d[i][j - 1] + 1, d[i - 1][j - 1] + cost);
        if (i > 1 && j > 1 && a[i - 1] === b[j - 2] && a[i - 2] === b[j - 1]) {
          d[i][j] = Math.min(d[i][j], d[i - 2][j - 2] + 1);
        }
      }
    }
    return d[n][m];
  }

  function scoreFoodLocal(item, query) {
    const qTokens = foldTr(query).split(/[\s,\-/()]+/).filter(t => t.length >= 2);
    if (qTokens.length === 0) return 0;
    const words = foldTr(`${item.brand || ''} ${item.name}`).split(/[\s,\-/()]+/).filter(w => w.length >= 2);
    let score = 0, matched = 0;

    for (const qt of qTokens) {
      let best = 0;
      for (const cw of words) {
        if (cw === qt) { best = Math.max(best, 120); break; }
        if (cw.startsWith(qt)) { best = Math.max(best, 100); continue; }
        if (qt.length >= 3 && cw.includes(qt)) { best = Math.max(best, 70); continue; }
        if (qt.length >= 4 && cw.length >= 3) {
          const maxD = qt.length >= 7 ? 2 : 1;
          const df = editDistance(qt, cw);
          if (df <= maxD) { best = Math.max(best, 80 - df * 10); continue; }
          if (cw.length > qt.length && editDistance(qt, cw.slice(0, qt.length)) <= 1) {
            best = Math.max(best, 72);
          }
        }
      }
      if (best > 0) { matched++; score += best; }
    }
    if (matched === 0) return 0;
    if (matched === qTokens.length) score += 45;
    return score;
  }

  function searchInstantLocal(query, limit = 8) {
    return INSTANT_LOCAL_FOODS
      .map(item => ({ item, score: scoreFoodLocal(item, query) }))
      .filter(x => x.score > 0)
      .sort((a, b) => b.score - a.score)
      .slice(0, limit)
      .map(x => x.item);
  }

  // ---------- Theme Management (Default: Dark) ----------
  function getCurrentTheme() {
    return document.documentElement.getAttribute('data-theme') === 'light' ? 'light' : 'dark';
  }

  function applyTheme(theme) {
    const t = theme === 'light' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-theme', t);
    try { localStorage.setItem(THEME_KEY, t); } catch { /* ignore */ }

    const nextIcon = t === 'dark' ? '☀️' : '🌙';
    const nextLabel = t === 'dark' ? 'Aydınlık' : 'Karanlık';
    document.querySelectorAll('.theme-icon').forEach(el => { el.textContent = nextIcon; });
    document.querySelectorAll('.theme-label').forEach(el => { el.textContent = nextLabel; });
  }

  function wireTheme() {
    applyTheme(getCurrentTheme());
    const toggle = () => applyTheme(getCurrentTheme() === 'dark' ? 'light' : 'dark');
    document.getElementById('btn-theme-toggle').addEventListener('click', toggle);
    document.getElementById('btn-auth-theme').addEventListener('click', toggle);
  }

  // ---------- Session & API ----------
  function loadSession() {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw);
      if (!parsed?.accessToken) return null;
      if (parsed.expiresAtUtc && new Date(parsed.expiresAtUtc) <= new Date()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return parsed;
    } catch {
      return null;
    }
  }

  function saveSession(s) {
    state.session = s;
    if (s) localStorage.setItem(STORAGE_KEY, JSON.stringify(s));
    else localStorage.removeItem(STORAGE_KEY);
  }

  function toast(msg, isError = false) {
    const stack = document.getElementById('toast-stack');
    const el = document.createElement('div');
    el.className = `toast${isError ? ' err' : ''}`;
    el.textContent = msg;
    stack.appendChild(el);
    setTimeout(() => el.remove(), 4500);
  }

  async function api(path, { method = 'GET', body, formData, auth = true, signal } = {}) {
    const headers = {};
    if (auth && state.session?.accessToken) {
      headers['Authorization'] = `Bearer ${state.session.accessToken}`;
    }
    let payload;
    if (formData) {
      payload = formData;
    } else if (body !== undefined) {
      headers['Content-Type'] = 'application/json';
      payload = JSON.stringify(body);
    }

    const res = await fetch(path, { method, headers, body: payload, signal });
    if (res.status === 401 && auth) {
      logout('Oturum süreniz doldu, lütfen tekrar giriş yapın.');
      throw new Error('Oturum süresi doldu.');
    }
    if (res.status === 204) return null;

    let data = null;
    const text = await res.text();
    if (text) {
      try { data = JSON.parse(text); } catch { data = { title: text }; }
    }

    if (!res.ok) {
      let msg = data?.title || data?.detail || `İstek başarısız (${res.status})`;
      if (data?.errors) {
        const firstErr = Object.values(data.errors).flat()[0];
        if (firstErr) msg = firstErr;
      }
      const err = new Error(msg);
      err.status = res.status;
      throw err;
    }
    return data;
  }

  function setBusy(btn, busy, busyLabel) {
    if (!btn) return;
    if (busy) {
      btn.dataset.origHtml = btn.innerHTML;
      btn.disabled = true;
      btn.innerHTML = `<span class="spinner"></span><span>${esc(busyLabel || 'İşleniyor...')}</span>`;
    } else {
      btn.disabled = false;
      if (btn.dataset.origHtml) btn.innerHTML = btn.dataset.origHtml;
    }
  }

  function guessDefaultMeal() {
    const h = new Date().getHours();
    return h < 11 ? 'Breakfast' : h < 16 ? 'Lunch' : h < 21 ? 'Dinner' : 'Snack';
  }

  // ---------- Shell & Navigation ----------
  function showAppShell(loggedIn) {
    document.getElementById('view-auth').classList.toggle('hidden', loggedIn);
    document.getElementById('topbar').classList.toggle('hidden', !loggedIn);
    document.getElementById('app-main').classList.toggle('hidden', !loggedIn);
    document.getElementById('mobile-nav').classList.toggle('hidden', !loggedIn);
    if (loggedIn && state.session) {
      document.getElementById('user-name-pill').textContent = state.session.fullName || state.session.email;
    }
  }

  function navigate(view) {
    state.currentView = view;
    ['dashboard', 'workout', 'profile'].forEach(v => {
      document.getElementById(`view-${v}`).classList.toggle('hidden', v !== view);
    });
    document.querySelectorAll('[data-nav]').forEach(btn => {
      if (btn.classList.contains('nav-btn')) {
        btn.classList.toggle('active', btn.dataset.nav === view);
      }
    });

    if (view === 'dashboard') refreshDashboard();
    else if (view === 'workout') loadWorkoutPlan();
    else if (view === 'profile') loadProfileView();
  }

  function logout(message) {
    saveSession(null);
    state.profile = null;
    state.workoutPlan = null;
    showAppShell(false);
    if (message) toast(message);
  }

  async function bootAuthenticated() {
    showAppShell(true);
    document.getElementById('log-date').value = state.selectedDate;
    document.getElementById('active-meal-select').value = guessDefaultMeal();

    try {
      state.profile = await api('/api/profile');
      document.getElementById('onboarding-banner').classList.add('hidden');
      navigate('dashboard');
    } catch (err) {
      if (err.status === 404) {
        state.profile = null;
        document.getElementById('onboarding-banner').classList.remove('hidden');
        navigate('profile');
      } else if (state.session) {
        toast(err.message, true);
      }
    }
  }

  // ---------- 1) Auth ----------
  function wireAuth() {
    const tabLogin = document.getElementById('tab-login');
    const tabReg = document.getElementById('tab-register');
    const formLogin = document.getElementById('form-login');
    const formReg = document.getElementById('form-register');

    tabLogin.addEventListener('click', () => {
      tabLogin.classList.add('active');
      tabReg.classList.remove('active');
      formLogin.classList.remove('hidden');
      formReg.classList.add('hidden');
    });

    tabReg.addEventListener('click', () => {
      tabReg.classList.add('active');
      tabLogin.classList.remove('active');
      formReg.classList.remove('hidden');
      formLogin.classList.add('hidden');
    });

    formLogin.addEventListener('submit', async (e) => {
      e.preventDefault();
      const btn = document.getElementById('btn-login-submit');
      setBusy(btn, true, 'Giriş yapılıyor...');
      try {
        const res = await api('/api/auth/login', {
          method: 'POST',
          auth: false,
          body: {
            email: document.getElementById('login-email').value.trim(),
            password: document.getElementById('login-password').value
          }
        });
        saveSession(res);
        toast(`Hoş geldin, ${res.fullName}!`);
        await bootAuthenticated();
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });

    formReg.addEventListener('submit', async (e) => {
      e.preventDefault();
      const btn = document.getElementById('btn-reg-submit');
      setBusy(btn, true, 'Hesap oluşturuluyor...');
      try {
        const res = await api('/api/auth/register', {
          method: 'POST',
          auth: false,
          body: {
            fullName: document.getElementById('reg-name').value.trim(),
            email: document.getElementById('reg-email').value.trim(),
            password: document.getElementById('reg-password').value
          }
        });
        saveSession(res);
        toast('Hesabınız oluşturuldu! Şimdi profil hedeflerinizi belirleyelim.');
        await bootAuthenticated();
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });

    document.getElementById('btn-logout').addEventListener('click', () => logout('Çıkış yapıldı.'));
  }

  // ---------- 2) Profile & Nutrition Plan ----------
  async function loadProfileView() {
    try {
      if (!state.profile) {
        state.profile = await api('/api/profile');
      }
      populateProfileForm(state.profile);
      renderProfileMetrics(state.profile);
      await loadNutritionPlanPreview();
    } catch (err) {
      if (err.status === 404) {
        document.getElementById('onboarding-banner').classList.remove('hidden');
        document.getElementById('pf-metrics-empty').classList.remove('hidden');
        document.getElementById('pf-metrics-box').classList.add('hidden');
        document.getElementById('pf-plan-card').classList.add('hidden');
      }
    }
  }

  function populateProfileForm(p) {
    document.getElementById('pf-gender').value = p.gender;
    document.getElementById('pf-age').value = p.age;
    document.getElementById('pf-height').value = p.heightCm;
    document.getElementById('pf-weight').value = p.weightKg;
    document.getElementById('pf-activity').value = p.activityLevel;
    document.getElementById('pf-goal').value = p.goal;
    document.getElementById('pf-days').value = String(p.weeklyWorkoutDays);
  }

  function renderProfileMetrics(p) {
    if (!p || p.targetCalories == null) return;
    document.getElementById('onboarding-banner').classList.add('hidden');
    document.getElementById('pf-metrics-empty').classList.add('hidden');
    document.getElementById('pf-metrics-box').classList.remove('hidden');
    document.getElementById('pf-goal-badge').textContent = GOAL_LABELS[p.goal] || p.goal;
    document.getElementById('st-bmr').textContent = fmt(p.bmr, 0);
    document.getElementById('st-tdee').textContent = fmt(p.tdee, 0);
    document.getElementById('st-kcal').textContent = fmt(p.targetCalories, 0);
    document.getElementById('st-p').textContent = fmt(p.targetProteinG, 0);
    document.getElementById('st-c').textContent = fmt(p.targetCarbsG, 0);
    document.getElementById('st-f').textContent = fmt(p.targetFatG, 0);
  }

  async function loadNutritionPlanPreview() {
    if (!state.profile) return;
    const style = document.getElementById('plan-style-sel').value;
    const meals = document.getElementById('plan-meals-sel').value;
    try {
      const plan = await api(`/api/nutrition/plan?mealsPerDay=${encodeURIComponent(meals)}&style=${encodeURIComponent(style)}`);
      document.getElementById('pf-plan-card').classList.remove('hidden');
      const sign = plan.calorieAdjustmentPercent > 0 ? '+' : '';
      document.getElementById('st-adj-note').textContent =
        `TDEE ${sign}${fmt(plan.calorieAdjustmentPercent, 1)}% · ${fmt(plan.proteinPerKg, 1)} g/kg protein`;

      const list = document.getElementById('plan-meals-list');
      list.innerHTML = plan.meals.map(m => `
        <div class="product-item" style="display:flex; justify-content:space-between; align-items:center;">
          <div>
            <strong>${esc(m.name)}</strong>
            <span class="card-sub"> (%${fmt(m.sharePercent, 0)})</span>
          </div>
          <div style="font-size:0.84rem;">
            <strong>${fmt(m.macros.calories)} kcal</strong> ·
            P ${fmt(m.macros.proteinG)}g · K ${fmt(m.macros.carbsG)}g · Y ${fmt(m.macros.fatG)}g
          </div>
        </div>
      `).join('');
    } catch {
      // non-critical preview
    }
  }

  function wireProfile() {
    document.getElementById('form-profile').addEventListener('submit', async (e) => {
      e.preventDefault();
      const btn = document.getElementById('btn-pf-save');
      const wasFirstOnboarding = !state.profile;
      setBusy(btn, true, 'Hesaplanıyor...');
      try {
        const updated = await api('/api/profile', {
          method: 'PUT',
          body: {
            gender: document.getElementById('pf-gender').value,
            age: Number(document.getElementById('pf-age').value),
            heightCm: Number(document.getElementById('pf-height').value),
            weightKg: Number(document.getElementById('pf-weight').value),
            activityLevel: document.getElementById('pf-activity').value,
            goal: document.getElementById('pf-goal').value,
            weeklyWorkoutDays: Number(document.getElementById('pf-days').value)
          }
        });
        state.profile = updated;
        if (state.session) {
          state.session.isOnboarded = true;
          saveSession(state.session);
        }
        renderProfileMetrics(updated);
        await loadNutritionPlanPreview();
        toast(wasFirstOnboarding
          ? 'Profiliniz ve günlük makro hedefleriniz hazır!'
          : 'Profiliniz ve bilimsel hedefleriniz güncellendi.');
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });

    document.getElementById('plan-style-sel').addEventListener('change', loadNutritionPlanPreview);
    document.getElementById('plan-meals-sel').addEventListener('change', loadNutritionPlanPreview);
  }

  // ---------- 3) Dashboard & Live Autocomplete ----------
  async function refreshDashboard() {
    document.getElementById('log-date').value = state.selectedDate;
    await Promise.all([loadDailyLog(), loadWeekStrip()]);
  }

  async function loadDailyLog() {
    try {
      const log = await api(`/api/log?date=${encodeURIComponent(state.selectedDate)}`);
      renderDailyLog(log);
    } catch (err) {
      toast(err.message, true);
    }
  }

  async function loadWeekStrip() {
    const to = todayIso();
    const from = shiftDateIso(to, -6);
    try {
      const days = await api(`/api/log/summary?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`);
      const strip = document.getElementById('week-strip');
      const shortDays = ['Paz', 'Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt'];
      strip.innerHTML = days.map(d => {
        const [y, m, day] = d.date.split('-').map(Number);
        const dt = new Date(y, m - 1, day);
        const pct = Math.min(130, Math.max(0, Number(d.caloriesPercent ?? 0)));
        const over = (d.caloriesPercent ?? 0) > 105;
        const sel = d.date === state.selectedDate ? ' selected' : '';
        return `
          <div class="week-day${sel}" data-pickdate="${esc(d.date)}" title="${esc(d.date)}: ${fmt(d.totals.calories)} kcal">
            <span class="week-day-lbl">${esc(shortDays[dt.getDay()])}</span>
            <div class="week-bar-track">
              <div class="week-bar-fill${over ? ' over' : ''}" style="height:${Math.min(100, pct)}%"></div>
            </div>
            <span class="week-day-lbl">${Number(day)}</span>
          </div>`;
      }).join('');

      strip.querySelectorAll('[data-pickdate]').forEach(el => {
        el.addEventListener('click', () => {
          state.selectedDate = el.dataset.pickdate;
          refreshDashboard();
        });
      });
    } catch {
      // non-critical
    }
  }

  function renderDailyLog(log) {
    const isToday = log.date === todayIso();
    document.getElementById('day-heading').textContent = isToday
      ? 'Bugünün Beslenme Özeti'
      : `${log.date} Beslenme Özeti`;

    const taken = log.totals?.calories ?? 0;
    const target = log.targets?.calories;
    document.getElementById('kcal-taken').textContent = fmt(taken, 0);
    document.getElementById('kcal-target').textContent = target ? fmt(target, 0) : '—';

    const ring = document.getElementById('kcal-ring');
    const circumference = 414.69;
    const remEl = document.getElementById('kcal-rem');
    const badge = document.getElementById('day-pct-badge');

    if (target && target > 0) {
      const pct = log.percentOfTarget?.calories ?? 0;
      const ratio = Math.min(1, taken / target);
      ring.style.strokeDashoffset = String(circumference * (1 - ratio));
      const rem = log.remaining?.calories ?? 0;
      if (rem >= 0) {
        remEl.textContent = `${fmt(rem, 0)} kcal kaldı`;
        remEl.style.color = 'var(--primary)';
        ring.style.stroke = 'var(--primary)';
        badge.className = 'badge badge-green';
      } else {
        remEl.textContent = `${fmt(Math.abs(rem), 0)} kcal hedef üstü`;
        remEl.style.color = 'var(--rose)';
        ring.style.stroke = 'var(--rose)';
        badge.className = 'badge badge-rose';
      }
      badge.textContent = `%${fmt(pct, 0)} Hedef`;
      document.getElementById('day-subheading').textContent =
        `${log.entries.length} besin kaydı · Hedef: ${fmt(target, 0)} kcal`;
    } else {
      ring.style.strokeDashoffset = String(circumference);
      remEl.textContent = 'Hedef için profil doldurun';
      badge.textContent = 'Profil Eksik';
    }

    setMacroBar('p', log.totals?.proteinG, log.targets?.proteinG);
    setMacroBar('c', log.totals?.carbsG, log.targets?.carbsG);
    setMacroBar('f', log.totals?.fatG, log.targets?.fatG);

    renderMealGroups(log.entries || []);
  }

  function setMacroBar(code, val, target) {
    const v = Number(val ?? 0);
    const t = Number(target ?? 0);
    document.getElementById(`macro-${code}-txt`).textContent = t > 0
      ? `${fmt(v, 1)} / ${fmt(t, 0)} g`
      : `${fmt(v, 1)} g`;
    const pct = t > 0 ? Math.min(100, (v / t) * 100) : 0;
    document.getElementById(`macro-${code}-bar`).style.width = `${pct}%`;
  }

  function renderMealGroups(entries) {
    const container = document.getElementById('meals-container');
    const order = ['Breakfast', 'Lunch', 'Dinner', 'Snack'];

    if (entries.length === 0) {
      container.innerHTML = `
        <div class="card" style="text-align:center; padding:1.75rem;">
          <div style="font-weight:700;">Bu tarihte henüz besin kaydı yok</div>
          <div class="card-sub" style="margin-top:0.3rem;">Sağdaki kutuya besin adını yazmaya başlayın veya yemek fotoğrafı yükleyin.</div>
        </div>`;
      return;
    }

    container.innerHTML = order.map(meal => {
      const items = entries.filter(e => e.mealType === meal);
      if (items.length === 0) return '';
      const sumKcal = items.reduce((a, b) => a + Number(b.calories || 0), 0);
      const sumP = items.reduce((a, b) => a + Number(b.proteinG || 0), 0);
      const sumC = items.reduce((a, b) => a + Number(b.carbsG || 0), 0);
      const sumF = items.reduce((a, b) => a + Number(b.fatG || 0), 0);

      return `
        <div class="meal-group">
          <div class="meal-group-head">
            <strong>${esc(MEAL_LABELS[meal] || meal)}</strong>
            <span class="card-sub"><strong>${fmt(sumKcal, 0)} kcal</strong> · P ${fmt(sumP, 1)}g · K ${fmt(sumC, 1)}g · Y ${fmt(sumF, 1)}g</span>
          </div>
          <div>
            ${items.map(e => {
              const [srcLbl, srcCls] = SOURCE_BADGES[e.source] || ['Kayıt', 'badge-blue'];
              return `
                <div class="entry-row">
                  <div>
                    <div class="entry-title">
                      <span>${esc(e.foodName)}</span>
                      ${e.brand ? `<span class="card-sub">(${esc(e.brand)})</span>` : ''}
                      <span class="badge ${esc(srcCls)}">${esc(srcLbl)}</span>
                    </div>
                    <div class="entry-sub">
                      ${fmt(e.grams, 0)} g · <strong>${fmt(e.calories, 0)} kcal</strong> ·
                      Protein ${fmt(e.proteinG, 1)}g · Karb ${fmt(e.carbsG, 1)}g · Yağ ${fmt(e.fatG, 1)}g
                    </div>
                  </div>
                  <button type="button" class="btn btn-danger-ghost btn-sm" data-delentry="${esc(e.id)}" title="Kaydı sil">✕ Sil</button>
                </div>`;
            }).join('')}
          </div>
        </div>`;
    }).join('');

    container.querySelectorAll('[data-delentry]').forEach(btn => {
      btn.addEventListener('click', async () => {
        const id = btn.dataset.delentry;
        btn.disabled = true;
        try {
          await api(`/api/log/entries/${encodeURIComponent(id)}`, { method: 'DELETE' });
          toast('Kayıt silindi.');
          await refreshDashboard();
        } catch (err) {
          btn.disabled = false;
          toast(err.message, true);
        }
      });
    });
  }

  // ---------- Live Autocomplete Dropdown & Click-to-Select ----------
  function closeAutocomplete() {
    const dd = document.getElementById('autocomplete-dropdown');
    dd.classList.add('hidden');
    state.acActiveIndex = -1;
  }

  function mergeFoodSuggestions(localItems, remoteItems, query) {
    const seen = new Set();
    const merged = [];

    for (const item of [...localItems, ...remoteItems]) {
      const key = item.barcode
        ? `bc:${item.barcode}`
        : `nm:${foldTr(`${item.brand || ''}|${item.name}`)}`;
      if (seen.has(key)) continue;
      seen.add(key);
      merged.push(item);
    }

    return merged
      .map(it => ({ it, sc: scoreFoodLocal(it, query) + (it.isTurkishProduct ? 10 : 0) }))
      .sort((a, b) => b.sc - a.sc)
      .slice(0, 12)
      .map(x => x.it);
  }

  function renderAutocompleteDropdown(items, { loadingRemote = false, query = '' } = {}) {
    const dd = document.getElementById('autocomplete-dropdown');
    state.acItems = items;

    if (items.length === 0 && !loadingRemote) {
      dd.innerHTML = `
        <div class="ac-status" style="border-top:none;">
          <span>"${esc(query)}" için eşleşme bulunamadı. Aşağıdan manuel değer girebilirsiniz.</span>
        </div>`;
      dd.classList.remove('hidden');
      return;
    }

    const rowsHtml = items.map((item, idx) => {
      const safeImg = safeImageUrl(item.imageUrl);
      const activeCls = idx === state.acActiveIndex ? ' active' : '';
      return `
        <div class="ac-item${activeCls}" role="option" data-acidx="${idx}">
          ${safeImg
            ? `<img class="ac-thumb" src="${esc(safeImg)}" alt="" loading="lazy" />`
            : `<div class="ac-thumb">🥣</div>`}
          <div class="ac-body">
            <div class="ac-title">
              <span>${esc(item.name)}</span>
              ${item.brand ? `<span class="badge badge-blue">${esc(item.brand)}</span>` : ''}
              ${item.isTurkishProduct ? `<span class="badge badge-green">TR</span>` : ''}
            </div>
            <div class="ac-sub">
              100g: <strong>${fmt(item.caloriesPer100g, 0)} kcal</strong> ·
              P ${fmt(item.proteinPer100g, 1)}g · K ${fmt(item.carbsPer100g, 1)}g · Y ${fmt(item.fatPer100g, 1)}g
            </div>
          </div>
        </div>`;
    }).join('');

    const footerHtml = loadingRemote
      ? `<div class="ac-status"><span>Canlı veritabanı taranıyor...</span><span class="spinner"></span></div>`
      : '';

    dd.innerHTML = rowsHtml + footerHtml;
    dd.classList.remove('hidden');

    dd.querySelectorAll('.ac-item').forEach(row => {
      row.addEventListener('mousedown', (e) => {
        // blur olmadan önce seçimi yakala
        e.preventDefault();
        const idx = Number(row.dataset.acidx);
        if (state.acItems[idx]) selectFoodItem(state.acItems[idx]);
      });
    });
  }

  function selectFoodItem(item) {
    state.selectedFood = item;
    closeAutocomplete();

    document.getElementById('food-search-input').value = item.name;
    document.getElementById('btn-clear-search').classList.remove('hidden');

    const panel = document.getElementById('selected-food-panel');
    panel.classList.remove('hidden');

    document.getElementById('sel-food-title').textContent = item.name;
    document.getElementById('sel-food-brand').textContent = item.brand
      ? `${item.brand}${item.barcode ? ` · Barkod: ${item.barcode}` : ''}`
      : '100g referans değerleri otomatik dolduruldu';

    document.getElementById('sel-kcal100').textContent = `${fmt(item.caloriesPer100g, 0)} kcal`;
    document.getElementById('sel-p100').textContent = `${fmt(item.proteinPer100g, 1)} g`;
    document.getElementById('sel-c100').textContent = `${fmt(item.carbsPer100g, 1)} g`;
    document.getElementById('sel-f100').textContent = `${fmt(item.fatPer100g, 1)} g`;

    const gramInput = document.getElementById('sel-grams');
    gramInput.value = '100';
    document.querySelectorAll('[data-setgrams]').forEach(c =>
      c.classList.toggle('active', c.dataset.setgrams === '100'));

    updateSelectedFoodSummary();
    gramInput.focus();
    gramInput.select();
  }

  function updateSelectedFoodSummary() {
    const item = state.selectedFood;
    if (!item) return;
    const g = Math.max(0, Number(document.getElementById('sel-grams').value || 0));
    const k = g / 100;
    document.getElementById('sel-live-summary').textContent =
      `${fmt(g)}g = ${fmt(item.caloriesPer100g * k, 0)} kcal · P ${fmt(item.proteinPer100g * k, 1)}g · K ${fmt(item.carbsPer100g * k, 1)}g · Y ${fmt(item.fatPer100g * k, 1)}g`;
  }

  function triggerLiveAutocomplete(rawQuery) {
    const q = rawQuery.trim();
    const clearBtn = document.getElementById('btn-clear-search');
    const spinner = document.getElementById('ac-loading');

    clearBtn.classList.toggle('hidden', q.length === 0);

    if (state.acTimer) clearTimeout(state.acTimer);
    if (state.acAbort) {
      state.acAbort.abort();
      state.acAbort = null;
    }

    if (q.length < 2) {
      spinner.classList.add('hidden');
      closeAutocomplete();
      return;
    }

    // 1) Anında yerel Türkçe/yazım toleranslı eşleşmeleri göster
    const instantHits = searchInstantLocal(q, 8);
    state.acActiveIndex = instantHits.length > 0 ? 0 : -1;
    renderAutocompleteDropdown(instantHits, { loadingRemote: true, query: q });

    // 2) 350ms debounce ile hibrit sunucu + Open Food Facts araması
    state.acTimer = setTimeout(async () => {
      const ctrl = new AbortController();
      state.acAbort = ctrl;
      spinner.classList.remove('hidden');
      try {
        const res = await api(`/api/food/search?query=${encodeURIComponent(q)}&pageSize=12`, { signal: ctrl.signal });
        const merged = mergeFoodSuggestions(instantHits, res.items || [], q);
        state.acActiveIndex = merged.length > 0 ? 0 : -1;
        renderAutocompleteDropdown(merged, { loadingRemote: false, query: q });
      } catch (err) {
        if (err.name === 'AbortError') return;
        // Ağ hatasında yerel sonuçları açık tut
        renderAutocompleteDropdown(instantHits, { loadingRemote: false, query: q });
      } finally {
        if (state.acAbort === ctrl) {
          spinner.classList.add('hidden');
          state.acAbort = null;
        }
      }
    }, DEBOUNCE_MS);
  }

  function renderPhotoItemsPreview(notes) {
    const box = document.getElementById('photo-analysis-box');
    const list = document.getElementById('photo-items-list');
    const notesEl = document.getElementById('photo-notes');
    const totalEl = document.getElementById('photo-total-summary');

    if (state.photoItems.length === 0) {
      box.classList.add('hidden');
      return;
    }

    box.classList.remove('hidden');
    notesEl.textContent = notes || '';

    const updateTotals = () => {
      const totKcal = state.photoItems.reduce((a, i) => a + i.calories, 0);
      const totP = state.photoItems.reduce((a, i) => a + i.proteinG, 0);
      const totC = state.photoItems.reduce((a, i) => a + i.carbsG, 0);
      const totF = state.photoItems.reduce((a, i) => a + i.fatG, 0);
      totalEl.textContent = `Toplam: ${fmt(totKcal, 0)} kcal · P ${fmt(totP, 1)}g · K ${fmt(totC, 1)}g · Y ${fmt(totF, 1)}g`;
    };

    list.innerHTML = state.photoItems.map((it, idx) => `
      <div class="detected-item" data-didx="${idx}">
        <div style="display:flex; justify-content:space-between; align-items:center; gap:0.5rem;">
          <strong style="font-size:0.9rem;">${esc(it.name)}</strong>
          <div style="display:flex; align-items:center; gap:0.4rem;">
            <span class="badge badge-green">%${fmt((it.confidence ?? 0.85) * 100, 0)} güven</span>
            <button type="button" class="btn btn-danger-ghost btn-sm btn-rm-det" title="Öğeyi çıkar">✕</button>
          </div>
        </div>
        <div style="display:flex; justify-content:space-between; align-items:center; gap:0.6rem; flex-wrap:wrap;">
          <div class="gram-box">
            <span class="card-sub">Tahmini:</span>
            <input type="number" class="det-gram-input" value="${fmt(it.grams, 0)}" min="1" max="3000" step="5" />
            <span class="card-sub">g</span>
          </div>
          <span class="card-sub det-macros">
            <strong>${fmt(it.calories, 0)} kcal</strong> · P ${fmt(it.proteinG, 1)}g · K ${fmt(it.carbsG, 1)}g · Y ${fmt(it.fatG, 1)}g
          </span>
        </div>
      </div>
    `).join('');

    list.querySelectorAll('.detected-item').forEach(row => {
      const idx = Number(row.dataset.didx);
      const item = state.photoItems[idx];
      const gramIn = row.querySelector('.det-gram-input');
      const macrosSpan = row.querySelector('.det-macros');

      gramIn.addEventListener('input', () => {
        const g = Math.max(1, Number(gramIn.value || 1));
        const ratio = g / item.baseGrams;
        item.grams = g;
        item.calories = Math.round(item.baseCalories * ratio * 10) / 10;
        item.proteinG = Math.round(item.baseProteinG * ratio * 10) / 10;
        item.carbsG = Math.round(item.baseCarbsG * ratio * 10) / 10;
        item.fatG = Math.round(item.baseFatG * ratio * 10) / 10;
        macrosSpan.innerHTML =
          `<strong>${fmt(item.calories, 0)} kcal</strong> · P ${fmt(item.proteinG, 1)}g · K ${fmt(item.carbsG, 1)}g · Y ${fmt(item.fatG, 1)}g`;
        updateTotals();
      });

      row.querySelector('.btn-rm-det').addEventListener('click', () => {
        state.photoItems.splice(idx, 1);
        renderPhotoItemsPreview(notesEl.textContent);
      });
    });

    updateTotals();
  }

  function wireDashboard() {
    // Tarih geçişi
    document.getElementById('btn-prev-day').addEventListener('click', () => {
      state.selectedDate = shiftDateIso(state.selectedDate, -1);
      refreshDashboard();
    });
    document.getElementById('btn-next-day').addEventListener('click', () => {
      state.selectedDate = shiftDateIso(state.selectedDate, 1);
      refreshDashboard();
    });
    document.getElementById('btn-today').addEventListener('click', () => {
      state.selectedDate = todayIso();
      refreshDashboard();
    });
    document.getElementById('log-date').addEventListener('change', (e) => {
      if (e.target.value) {
        state.selectedDate = e.target.value;
        refreshDashboard();
      }
    });

    // Ekleme sekmeleri (Akıllı Arama / Fotoğraftan AI)
    document.querySelectorAll('[data-addtab]').forEach(btn => {
      btn.addEventListener('click', () => {
        const target = btn.dataset.addtab;
        document.querySelectorAll('[data-addtab]').forEach(b => b.classList.toggle('active', b === btn));
        ['search', 'photo'].forEach(t => {
          document.getElementById(`addpane-${t}`).classList.toggle('hidden', t !== target);
        });
      });
    });

    // Canlı Autocomplete Input & Klavye Desteği
    const searchInput = document.getElementById('food-search-input');
    const clearSearchBtn = document.getElementById('btn-clear-search');

    searchInput.addEventListener('input', (e) => triggerLiveAutocomplete(e.target.value));
    searchInput.addEventListener('focus', () => {
      if (searchInput.value.trim().length >= 2 && state.acItems.length > 0) {
        document.getElementById('autocomplete-dropdown').classList.remove('hidden');
      }
    });

    searchInput.addEventListener('keydown', (e) => {
      const dd = document.getElementById('autocomplete-dropdown');
      const open = !dd.classList.contains('hidden') && state.acItems.length > 0;
      if (!open) return;

      if (e.key === 'ArrowDown') {
        e.preventDefault();
        state.acActiveIndex = (state.acActiveIndex + 1) % state.acItems.length;
        renderAutocompleteDropdown(state.acItems, { loadingRemote: false, query: searchInput.value });
      } else if (e.key === 'ArrowUp') {
        e.preventDefault();
        state.acActiveIndex = (state.acActiveIndex - 1 + state.acItems.length) % state.acItems.length;
        renderAutocompleteDropdown(state.acItems, { loadingRemote: false, query: searchInput.value });
      } else if (e.key === 'Enter') {
        e.preventDefault();
        const chosen = state.acItems[Math.max(0, state.acActiveIndex)];
        if (chosen) selectFoodItem(chosen);
      } else if (e.key === 'Escape') {
        closeAutocomplete();
      }
    });

    document.addEventListener('click', (e) => {
      const wrap = document.getElementById('autocomplete-wrap');
      if (wrap && !wrap.contains(e.target)) closeAutocomplete();
    });

    clearSearchBtn.addEventListener('click', () => {
      searchInput.value = '';
      clearSearchBtn.classList.add('hidden');
      closeAutocomplete();
      searchInput.focus();
    });

    document.querySelectorAll('[data-quickq]').forEach(chip => {
      chip.addEventListener('click', () => {
        const q = chip.dataset.quickq;
        searchInput.value = q;
        searchInput.focus();
        triggerLiveAutocomplete(q);
      });
    });

    // Seçilen Besin Kartı Kontrolleri
    document.getElementById('btn-close-selected').addEventListener('click', () => {
      state.selectedFood = null;
      document.getElementById('selected-food-panel').classList.add('hidden');
    });

    document.getElementById('sel-grams').addEventListener('input', () => {
      const val = document.getElementById('sel-grams').value;
      document.querySelectorAll('[data-setgrams]').forEach(c =>
        c.classList.toggle('active', c.dataset.setgrams === val));
      updateSelectedFoodSummary();
    });

    document.querySelectorAll('[data-setgrams]').forEach(chip => {
      chip.addEventListener('click', () => {
        document.getElementById('sel-grams').value = chip.dataset.setgrams;
        document.querySelectorAll('[data-setgrams]').forEach(c => c.classList.toggle('active', c === chip));
        updateSelectedFoodSummary();
      });
    });

    document.getElementById('btn-add-selected').addEventListener('click', async (e) => {
      const btn = e.currentTarget;
      const item = state.selectedFood;
      if (!item) return;

      const grams = Number(document.getElementById('sel-grams').value);
      if (!grams || grams <= 0) {
        toast('Geçerli bir gramaj girin.', true);
        return;
      }

      const mealType = document.getElementById('active-meal-select').value;
      setBusy(btn, true, 'Ekleniyor...');
      const addViaManualFallback = () => api('/api/log/entries/manual', {
        method: 'POST',
        body: {
          foodName: String(item.name || '').slice(0, 250),
          brand: item.brand ? String(item.brand).slice(0, 150) : null,
          grams,
          caloriesPer100g: Math.min(900, Math.max(0, Number(item.caloriesPer100g || 0))),
          proteinPer100g: Math.min(100, Math.max(0, Number(item.proteinPer100g || 0))),
          carbsPer100g: Math.min(100, Math.max(0, Number(item.carbsPer100g || 0))),
          fatPer100g: Math.min(100, Math.max(0, Number(item.fatPer100g || 0))),
          mealType,
          date: state.selectedDate
        }
      });

      try {
        const cleanBarcode = item.barcode ? String(item.barcode).replace(/\D/g, '') : '';
        if (cleanBarcode.length >= 6 && cleanBarcode.length <= 30) {
          try {
            await api('/api/log/entries/product', {
              method: 'POST',
              body: { barcode: cleanBarcode, grams, mealType, date: state.selectedDate }
            });
          } catch (prodErr) {
            // Barkod dış veritabanında anlık bulunamazsa eldeki 100g değerleriyle kesintisiz kaydet
            if (prodErr.status === 404 || prodErr.status === 503) {
              await addViaManualFallback();
            } else {
              throw prodErr;
            }
          }
        } else {
          await addViaManualFallback();
        }
        toast(`${item.name} (${grams}g) günlüğe eklendi!`);
        document.getElementById('selected-food-panel').classList.add('hidden');
        state.selectedFood = null;
        searchInput.value = '';
        clearSearchBtn.classList.add('hidden');
        await refreshDashboard();
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });

    // Fotoğraftan AI Vision
    const dropzone = document.getElementById('photo-dropzone');
    const fileInput = document.getElementById('photo-file-input');
    const previewImg = document.getElementById('photo-preview-img');
    const analyzeBtn = document.getElementById('btn-analyze-photo');
    const clearBtn = document.getElementById('btn-clear-photo');

    function setPhotoFile(file) {
      if (!file) {
        state.photoFile = null;
        state.photoItems = [];
        fileInput.value = '';
        previewImg.src = '';
        previewImg.classList.add('hidden');
        clearBtn.classList.add('hidden');
        analyzeBtn.disabled = true;
        document.getElementById('photo-analysis-box').classList.add('hidden');
        return;
      }
      state.photoFile = file;
      previewImg.src = URL.createObjectURL(file);
      previewImg.classList.remove('hidden');
      clearBtn.classList.remove('hidden');
      analyzeBtn.disabled = false;
      document.getElementById('photo-analysis-box').classList.add('hidden');
    }

    dropzone.addEventListener('click', () => fileInput.click());
    dropzone.addEventListener('dragover', (e) => { e.preventDefault(); dropzone.classList.add('drag'); });
    dropzone.addEventListener('dragleave', () => dropzone.classList.remove('drag'));
    dropzone.addEventListener('drop', (e) => {
      e.preventDefault();
      dropzone.classList.remove('drag');
      if (e.dataTransfer.files?.[0]) setPhotoFile(e.dataTransfer.files[0]);
    });
    fileInput.addEventListener('change', () => {
      if (fileInput.files?.[0]) setPhotoFile(fileInput.files[0]);
    });
    clearBtn.addEventListener('click', () => setPhotoFile(null));

    analyzeBtn.addEventListener('click', async () => {
      if (!state.photoFile) return;
      setBusy(analyzeBtn, true, 'Gemini Vision analiz ediyor...');
      try {
        const fd = new FormData();
        fd.append('Image', state.photoFile);
        fd.append('Save', 'false');
        fd.append('MealType', document.getElementById('active-meal-select').value);
        fd.append('Date', state.selectedDate);

        const res = await api('/api/food/analyze-photo', { method: 'POST', formData: fd });
        state.photoItems = (res.items || []).map(i => ({
          name: i.name,
          grams: i.estimatedGrams,
          calories: i.calories,
          proteinG: i.proteinG,
          carbsG: i.carbsG,
          fatG: i.fatG,
          confidence: i.confidence,
          baseGrams: Math.max(1, i.estimatedGrams),
          baseCalories: i.calories,
          baseProteinG: i.proteinG,
          baseCarbsG: i.carbsG,
          baseFatG: i.fatG
        }));
        renderPhotoItemsPreview(res.notes);
        toast(`${state.photoItems.length} yemek öğesi tespit edildi. İnceleyip onaylayabilirsiniz.`);
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(analyzeBtn, false);
      }
    });

    document.getElementById('btn-confirm-photo').addEventListener('click', async (e) => {
      const btn = e.currentTarget;
      if (state.photoItems.length === 0) return;
      setBusy(btn, true, 'Kaydediliyor...');
      try {
        await api('/api/log/entries/photo-confirm', {
          method: 'POST',
          body: {
            mealType: document.getElementById('active-meal-select').value,
            date: state.selectedDate,
            items: state.photoItems.map(i => ({
              name: i.name,
              grams: i.grams,
              calories: i.calories,
              proteinG: i.proteinG,
              carbsG: i.carbsG,
              fatG: i.fatG
            }))
          }
        });
        toast('Fotoğraftaki öğeler günlük kaydınıza eklendi!');
        setPhotoFile(null);
        await refreshDashboard();
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });

    // Gizli/Açılır Manuel Değer Gir Formu
    const updateManualPreview = () => {
      const g = Math.max(0, Number(document.getElementById('man-grams').value || 0));
      const kcal = (Number(document.getElementById('man-kcal').value || 0) * g) / 100;
      const p = (Number(document.getElementById('man-p').value || 0) * g) / 100;
      const c = (Number(document.getElementById('man-c').value || 0) * g) / 100;
      const f = (Number(document.getElementById('man-f').value || 0) * g) / 100;
      document.getElementById('man-live-calc').textContent =
        `Eklenecek net değer (${fmt(g)}g): ${fmt(kcal, 1)} kcal · P ${fmt(p, 1)}g · K ${fmt(c, 1)}g · Y ${fmt(f, 1)}g`;
    };
    ['man-grams', 'man-kcal', 'man-p', 'man-c', 'man-f'].forEach(id =>
      document.getElementById(id).addEventListener('input', updateManualPreview));
    updateManualPreview();

    document.getElementById('form-manual').addEventListener('submit', async (e) => {
      e.preventDefault();
      const btn = document.getElementById('btn-man-submit');
      setBusy(btn, true, 'Ekleniyor...');
      try {
        await api('/api/log/entries/manual', {
          method: 'POST',
          body: {
            foodName: document.getElementById('man-name').value.trim(),
            brand: document.getElementById('man-brand').value.trim() || null,
            grams: Number(document.getElementById('man-grams').value),
            caloriesPer100g: Number(document.getElementById('man-kcal').value),
            proteinPer100g: Number(document.getElementById('man-p').value),
            carbsPer100g: Number(document.getElementById('man-c').value),
            fatPer100g: Number(document.getElementById('man-f').value),
            mealType: document.getElementById('active-meal-select').value,
            date: state.selectedDate
          }
        });
        document.getElementById('man-name').value = '';
        document.getElementById('man-brand').value = '';
        document.getElementById('manual-collapse').open = false;
        toast('Manuel besin kaydı eklendi!');
        await refreshDashboard();
      } catch (err) {
        toast(err.message, true);
      } finally {
        setBusy(btn, false);
      }
    });
  }

  // ---------- 4) Workout Plan ----------
  async function loadWorkoutPlan() {
    try {
      const plan = await api('/api/workout/plan');
      state.workoutPlan = plan;
      state.selectedWorkoutDay = plan.days?.[0]?.dayIndex ?? 0;
      renderWorkoutPlan();
    } catch (err) {
      if (err.status === 404) {
        state.workoutPlan = null;
        document.getElementById('wk-empty').classList.remove('hidden');
        document.getElementById('wk-content').classList.add('hidden');
        document.getElementById('wk-split-badge').classList.add('hidden');
        document.getElementById('wk-gen-badge').classList.add('hidden');
        document.getElementById('wk-plan-title').textContent = 'Haftalık Antrenman Programı';
      } else {
        toast(err.message, true);
      }
    }
  }

  function renderWorkoutPlan() {
    const p = state.workoutPlan;
    if (!p) return;

    document.getElementById('wk-empty').classList.add('hidden');
    document.getElementById('wk-content').classList.remove('hidden');
    document.getElementById('wk-plan-title').textContent = p.name;

    const splitBadge = document.getElementById('wk-split-badge');
    splitBadge.textContent = p.splitType;
    splitBadge.classList.remove('hidden');

    const genBadge = document.getElementById('wk-gen-badge');
    if (p.generatedBy) {
      genBadge.textContent = p.generatedBy;
      genBadge.classList.remove('hidden');
    }

    const tabsEl = document.getElementById('wk-day-tabs');
    tabsEl.innerHTML = [
      ...p.days.map(d => `
        <button type="button" class="day-tab${state.selectedWorkoutDay === d.dayIndex ? ' active' : ''}" data-wkday="${Number(d.dayIndex)}">
          Gün ${Number(d.dayIndex)}: ${esc(d.title)}
        </button>`),
      `<button type="button" class="day-tab${state.selectedWorkoutDay === 0 ? ' active' : ''}" data-wkday="0">Tüm Günler (${Number(p.days.length)})</button>`
    ].join('');

    tabsEl.querySelectorAll('[data-wkday]').forEach(btn => {
      btn.addEventListener('click', () => {
        state.selectedWorkoutDay = Number(btn.dataset.wkday);
        renderWorkoutPlan();
      });
    });

    const visibleDays = state.selectedWorkoutDay === 0
      ? p.days
      : p.days.filter(d => d.dayIndex === state.selectedWorkoutDay);

    const daysContainer = document.getElementById('wk-days-container');
    daysContainer.innerHTML = visibleDays.map(d => `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">Gün ${Number(d.dayIndex)} — ${esc(d.title)}</div>
            <div class="card-sub">${Number(d.exercises.length)} hareket</div>
          </div>
        </div>
        <div class="exercise-list">
          ${d.exercises.map(ex => `
              <div class="exercise-card">
                <div class="ex-head">
                  <div>
                    <span class="ex-num">${Number(ex.order)}</span>
                    <span class="ex-tr">${esc(ex.name)}</span>
                  </div>
                  <div class="ex-pills">
                    ${ex.muscleGroup ? `<span class="badge badge-blue">${esc(ex.muscleGroup)}</span>` : ''}
                    <span class="badge badge-green">${Number(ex.sets)} Set × ${Number(ex.repsMin)}-${Number(ex.repsMax)} Tekrar</span>
                    <span class="badge badge-amber">⏱ ${Number(ex.restSeconds)} sn dinlenme</span>
                  </div>
                </div>
                ${ex.notes ? `<div class="ex-note">${esc(ex.notes)}</div>` : ''}
              </div>`).join('')}
        </div>
      </div>
    `).join('');
  }

  async function generateWorkout(useAi, btn) {
    const otherBtn = document.getElementById(useAi ? 'btn-gen-rules' : 'btn-gen-ai');
    otherBtn.disabled = true;
    setBusy(btn, true, useAi ? 'AI program üretiyor (~10-20 sn)...' : 'Program üretiliyor...');
    try {
      const plan = await api(`/api/workout/generate?useAi=${useAi}`, { method: 'POST' });
      state.workoutPlan = plan;
      state.selectedWorkoutDay = plan.days?.[0]?.dayIndex ?? 0;
      renderWorkoutPlan();
      toast(`Yeni antrenman programınız hazır (${plan.generatedBy})!`);
    } catch (err) {
      toast(err.message, true);
      if (err.status === 404) navigate('profile');
    } finally {
      setBusy(btn, false);
      otherBtn.disabled = false;
    }
  }

  function wireWorkout() {
    document.getElementById('btn-gen-ai').addEventListener('click', (e) => generateWorkout(true, e.currentTarget));
    document.getElementById('btn-gen-rules').addEventListener('click', (e) => generateWorkout(false, e.currentTarget));
  }

  // ---------- Init ----------
  function init() {
    wireTheme();

    document.querySelectorAll('[data-nav]').forEach(el => {
      el.addEventListener('click', (e) => {
        e.preventDefault();
        navigate(el.dataset.nav);
      });
    });

    wireAuth();
    wireProfile();
    wireDashboard();
    wireWorkout();

    if (state.session) {
      bootAuthenticated();
    } else {
      showAppShell(false);
    }
  }

  document.addEventListener('DOMContentLoaded', init);
})();
