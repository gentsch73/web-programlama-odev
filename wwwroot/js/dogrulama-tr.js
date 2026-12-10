// jQuery Validation sayıları "120.50" diye bekler; Türkçede "120,50" yazılır.
// Bu dosya number ve range kurallarını virgülü kabul edecek şekilde değiştirir.
(function ($) {
    // "120,50" → 120.5 ; nokta ya da harf varsa NaN (120.50 yazan uyarılsın)
    function sayiyaCevir(deger) {
        deger = $.trim(deger);
        return /^-?\d+(,\d+)?$/.test(deger) ? parseFloat(deger.replace(",", ".")) : NaN;
    }

    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || !isNaN(sayiyaCevir(deger));
    };

    $.validator.methods.range = function (deger, eleman, sinirlar) {
        var sayi = sayiyaCevir(deger);
        return this.optional(eleman) || (sayi >= sinirlar[0] && sayi <= sinirlar[1]);
    };
})(jQuery);
