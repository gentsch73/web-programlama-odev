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

    // Dosya kutusu: seçilen dosyanın boyutu ve uzantısı (örn. hayvan fotoğrafı).
    $.validator.addMethod("dosya", function (deger, eleman, ayar) {
        if (!eleman.files || eleman.files.length === 0) return true;   // seçilmemişse sorun yok
        var dosya = eleman.files[0];
        var uzanti = "." + dosya.name.split(".").pop().toLowerCase();
        return dosya.size <= ayar.boyut && ayar.uzantilar.indexOf(uzanti) >= 0;
    });
    $.validator.unobtrusive.adapters.add("dosya", ["boyut", "uzantilar"], function (o) {
        o.rules.dosya = { boyut: parseInt(o.params.boyut, 10), uzantilar: o.params.uzantilar.split(",") };
        o.messages.dosya = o.message;
    });
})(jQuery);
