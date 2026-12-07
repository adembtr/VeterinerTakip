// Randevu formu: klinik -> hizmet -> hekim zinciri ve boş saat butonları
// Veriler REST API'den gelir: /api/services, /api/veterinarians, /api/availability
$(function () {
    var form = $('#booking-form');
    if (!form.length) return;

    var clinic = $('#bk-clinic'), service = $('#bk-service'), vet = $('#bk-vet'),
        date = $('#bk-date'), time = $('#bk-time'), pet = $('#bk-pet'), slots = $('#bk-slots');

    function fillSelect(select, items, placeholder, textOf) {
        var current = select.val();
        select.empty().append($('<option>').val('0').text(placeholder));
        $.each(items, function (_, item) {
            select.append($('<option>').val(item.id).text(textOf(item)));
        });
        // Önceki seçim yeni listede de varsa korunur
        if (select.find('option[value="' + current + '"]').length) select.val(current);
    }

    // 1250.5 -> "1 250.50" (sitedeki para biçimiyle aynı)
    function money(value) {
        var parts = Number(value).toFixed(2).split('.');
        return parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, ' ') + '.' + parts[1];
    }

    function loadServices() {
        if (clinic.val() === '0') {
            fillSelect(service, [], '-- Önce klinik seçiniz --');
            fillSelect(vet, [], '-- Hekim seçiniz (veya aşağıdan saat seçin) --');
            loadSlots();
            return;
        }
        $.getJSON(form.data('services-url'), { clinicId: clinic.val(), active: true }, function (items) {
            fillSelect(service, items, '-- Hizmet seçiniz --', function (s) {
                return s.name + ' (' + s.durationMinutes + ' dk, ' + money(s.price) + ' ₺)';
            });
            loadVets();
        });
    }

    function loadVets() {
        if (service.val() === '0') {
            fillSelect(vet, [], '-- Hekim seçiniz (veya aşağıdan saat seçin) --');
            loadSlots();
            return;
        }
        $.getJSON(form.data('vets-url'), { serviceId: service.val() }, function (items) {
            fillSelect(vet, items, '-- Hekim seçiniz (veya aşağıdan saat seçin) --', function (v) { return v.fullName; });
            loadSlots();
        });
    }

    function loadSlots() {
        if (service.val() === '0' || !date.val()) {
            slots.addClass('text-muted').text('Hizmet ve tarih seçince hekimlerin boş saatleri burada listelenir.');
            return;
        }
        var query = { serviceId: service.val(), date: date.val(), clinicId: clinic.val() };
        if (vet.val() !== '0') query.vetId = vet.val();
        if (pet.val() !== '0') query.petId = pet.val();
        if (form.data('exclude-id')) query.excludeId = form.data('exclude-id');

        slots.text('Yükleniyor...');
        $.getJSON(form.data('slots-url'), query, function (data) {
            var result = data.veterinarians;
            slots.empty().removeClass('text-muted');
            if (!result.length) {
                slots.addClass('text-muted').text('Bu hizmeti veren hekim bulunamadı.');
                return;
            }
            $.each(result, function (_, v) {
                var group = $('<div class="mb-2">').append($('<div class="fw-semibold mb-1">').text(v.veterinarianName));
                if (!v.times.length) {
                    group.append($('<span class="text-muted">').text('Bu gün boş saat yok.'));
                }
                $.each(v.times, function (_, t) {
                    $('<button type="button" class="btn btn-sm btn-outline-primary me-1 mb-1 vt-slot">')
                        .text(t).data('vet', v.veterinarianId).data('time', t).appendTo(group);
                });
                slots.append(group);
            });
            markSelected();
        }).fail(function () {
            slots.addClass('text-muted').text('Boş saatler yüklenemedi.');
        });
    }

    // Seçili hekim + saate karşılık gelen butonu vurgula
    function markSelected() {
        slots.find('.vt-slot').each(function () {
            var b = $(this);
            var selected = String(b.data('vet')) === vet.val() && b.data('time') === (time.val() || '').substring(0, 5);
            b.toggleClass('btn-primary', selected).toggleClass('btn-outline-primary', !selected);
        });
    }

    slots.on('click', '.vt-slot', function () {
        vet.val(String($(this).data('vet')));
        time.val($(this).data('time'));
        vet.valid(); time.valid();   // jQuery validation hata mesajlarını temizle
        markSelected();
    });

    clinic.on('change', loadServices);
    service.on('change', loadVets);
    vet.on('change', loadSlots);
    date.on('change', loadSlots);
    pet.on('change', loadSlots);
    time.on('change', markSelected);

    loadSlots();
});
