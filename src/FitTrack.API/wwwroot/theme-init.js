// İlk boyamadan (first paint) önce kayıtlı temayı uygular; varsayılan Karanlık (dark) temadır.
(function () {
  try {
    var saved = localStorage.getItem('fittrack_theme_v1');
    var theme = saved === 'light' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-theme', theme);
  } catch (e) {
    document.documentElement.setAttribute('data-theme', 'dark');
  }
})();
