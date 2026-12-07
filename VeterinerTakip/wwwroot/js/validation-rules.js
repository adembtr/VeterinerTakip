// Kendi doğrulama özniteliklerimizin (Helpers/ValidationAttributes.cs) tarayıcı tarafı.
// Tarihler input type="date" değerinde yyyy-MM-dd biçiminde olduğu için metin olarak karşılaştırılabilir.
(function ($) {
    var adapters = $.validator.unobtrusive.adapters;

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
        return params.extensions.split(',').indexOf(ext) >= 0 && file.size <= parseInt(params.maxbytes, 10);
    });
    adapters.add('image', ['maxbytes', 'extensions'], function (o) {
        o.rules.image = { maxbytes: o.params.maxbytes, extensions: o.params.extensions };
        o.messages.image = o.message;
    });
})(jQuery);
