// Silme gibi geri alınamayan işlemler için onay penceresi.
// Kullanım: <form method="post" data-confirm="Silmek istediğinize emin misiniz?"> ... </form>
$(document).on('submit', 'form[data-confirm]', function (e) {
    if (!window.confirm($(this).data('confirm'))) {
        e.preventDefault();
    }
});
