// Kendi doğrulama özniteliklerimizin (Helpers/ValidationAttributes.cs) tarayıcı tarafı.
// Tarihler input type="date" değerinde yyyy-MM-dd biçiminde olduğu için metin olarak karşılaştırılabilir.
(function ($) {
    var adapters = $.validator.unobtrusive.adapters;

    // jQuery Validation, HTML'deki min / max / step özniteliklerinden kendiliğinden kural üretir.
    // 1) Hazır "step" kuralı type="time" desteklemez ve hata fırlatır ("Step attribute on input type time is not
    //    supported"); bu hata randevu formundaki tüm doğrulamayı bozuyordu. time alanında step'i saniye olarak biz kontrol ederiz.
    var baseStep = $.validator.methods.step;
    $.validator.methods.step = function (value, element, param) {
        if (element.type !== 'time') return baseStep.call(this, value, element, param);
        if (this.optional(element)) return true;
        var m = /^(\d{1,2}):(\d{2})(?::(\d{2}))?/.exec(value);
        if (!m) return false;
        var seconds = parseInt(m[1], 10) * 3600 + parseInt(m[2], 10) * 60 + parseInt(m[3] || '0', 10);
        return seconds % parseInt(param, 10) === 0;
    };

    // 2) Hazır kuralların İngilizce varsayılan mesajları yerine Türkçe mesajlar
    $.extend($.validator.messages, {
        required: 'Bu alan zorunludur.',
        number: 'Geçerli bir sayı giriniz.',
        date: 'Geçerli bir tarih giriniz.',
        min: $.validator.format('Değer {0} veya daha büyük olmalıdır.'),
        max: $.validator.format('Değer {0} veya daha küçük olmalıdır.'),
        step: $.validator.format('Değer {0} adımlarla girilmelidir.')
    });

    // 3) Tarih alanında hem max/min özniteliği hem kendi kuralımız (NotInFuture / NotInPast) varsa,
    //    hazır kural da modeldeki Türkçe mesajı gösterir (data-msg-max / data-msg-min).
    $(function () {
        $('input[data-val-notinfuture][max]').each(function () {
            var msg = $(this).attr('data-val-notinfuture');
            $(this).attr('data-msg-max', msg).data('msgMax', msg);
        });
        $('input[data-val-notinpast][min]').each(function () {
            var msg = $(this).attr('data-val-notinpast');
            $(this).attr('data-msg-min', msg).data('msgMin', msg);
        });
    });

    $.validator.addMethod('notinfuture', function (value, element, params) {
        return this.optional(element) || value <= params.max;
    });
    adapters.add('notinfuture', ['max'], function (o) {
        o.rules.notinfuture = { max: o.params.max };
        o.messages.notinfuture = o.message;
    });

    $.validator.addMethod('notinpast', function (value, element, params) {
        return this.optional(element) || value >= params.min;
    });
    adapters.add('notinpast', ['min'], function (o) {
        o.rules.notinpast = { min: o.params.min };
        o.messages.notinpast = o.message;
    });

    $.validator.addMethod('dateafter', function (value, element, params) {
        if (this.optional(element)) return true;
        var other = $(element.form).find('[name="' + params.other + '"]').val();
        return !other || value > other;
    });
    adapters.add('dateafter', ['other'], function (o) {
        // Alan bir alt nesnedeyse (ör. "Input.NextDueDate") diğer alanın adına aynı önek eklenir
        var name = o.element.name;
        var prefix = name.substring(0, name.lastIndexOf('.') + 1);
        o.rules.dateafter = { other: prefix + o.params.other };
        o.messages.dateafter = o.message;
    });

    $.validator.addMethod('image', function (value, element, params) {
        if (!element.files || element.files.length === 0) return true;
        var file = element.files[0];
        var ext = ('.' + file.name.split('.').pop()).toLowerCase();
        // Boş (0 bayt) dosya da geçersiz: sunucudaki AllowedImageAttribute ile aynı kural
        return params.extensions.split(',').indexOf(ext) >= 0 && file.size > 0 && file.size <= parseInt(params.maxbytes, 10);
    });
    adapters.add('image', ['maxbytes', 'extensions'], function (o) {
        o.rules.image = { maxbytes: o.params.maxbytes, extensions: o.params.extensions };
        o.messages.image = o.message;
    });
})(jQuery);
