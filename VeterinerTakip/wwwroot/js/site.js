// Silme gibi geri alınamayan işlemler için onay penceresi.
// Kullanım: <form method="post" data-confirm="Silmek istediğinize emin misiniz?"> ... </form>
$(document).on('submit', 'form[data-confirm]', function (e) {
    if (!window.confirm($(this).data('confirm'))) {
        e.preventDefault();
    }
});

// Açık / koyu tema: seçim localStorage'da saklanır. İlk tema, sayfa çizilmeden önce
// <head> içindeki küçük betikle (_HeadAssets.cshtml) uygulanır.
(function () {
    var root = document.documentElement;

    function syncButtons() {
        var dark = root.getAttribute('data-bs-theme') === 'dark';
        document.querySelectorAll('[data-vt-theme-toggle]').forEach(function (btn) {
            btn.setAttribute('aria-pressed', dark ? 'true' : 'false');
            btn.setAttribute('title', dark ? 'Açık temaya geç' : 'Koyu temaya geç');
        });
    }

    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-vt-theme-toggle]');
        if (!btn) {
            return;
        }
        var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        root.setAttribute('data-bs-theme', next);
        try { localStorage.setItem('vt-theme', next); } catch (err) { /* gizli sekme: yalnızca bu sayfada geçerli */ }
        syncButtons();
    });

    syncButtons();
})();
