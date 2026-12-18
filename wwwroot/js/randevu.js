// Randevu formu: hizmete göre hekimleri süzer, seçilen gün için boş saatleri REST API'den getirir.
// Sadece kolaylık içindir; asıl kontrolü sunucudaki RandevuServisi yapar.
(function () {
    const hizmet = document.getElementById("HizmetId");
    const tarih = document.getElementById("Tarih");
    const hekim = document.getElementById("VeterinerId");
    const saat = document.getElementById("Saat");
    const kutu = document.getElementById("bosSaatler");
    if (!hizmet || !tarih || !hekim || !saat || !kutu) return;

    let istekNo = 0;   // eski bir cevap yenisinin üstüne yazmasın

    // Seçilen hizmeti vermeyen hekimleri gizle.
    function hekimleriSuz() {
        for (const secenek of hekim.options) {
            if (!secenek.value) continue;
            const veriyor = !hizmet.value || secenek.dataset.hizmetler.split(",").includes(hizmet.value);
            secenek.hidden = !veriyor;
            if (!veriyor && secenek.selected) hekim.value = "";
        }
    }

    function yaz(metin, sinif) {
        const p = document.createElement("p");
        p.className = "small mb-0 " + sinif;
        p.textContent = metin;
        kutu.replaceChildren(p);
    }

    // Saat düğmesine basınca hekim ve saat kutuları dolar.
    function sec(dugme, veterinerId, s) {
        hekim.value = String(veterinerId);
        saat.value = s;
        kutu.querySelectorAll("button.active").forEach(b => b.classList.remove("active"));
        dugme.classList.add("active");
        if (window.jQuery && jQuery.fn.valid) {
            jQuery(hekim).valid();
            jQuery(saat).valid();
        }
    }

    async function saatleriGetir() {
        if (!hizmet.value || !tarih.value) {
            kutu.replaceChildren();
            return;
        }
        const no = ++istekNo;
        yaz("Boş saatler yükleniyor...", "text-muted");

        try {
            const adres = kutu.dataset.adres + "?hizmetId=" + encodeURIComponent(hizmet.value) +
                "&tarih=" + encodeURIComponent(tarih.value);
            const cevap = await fetch(adres, { headers: { Accept: "application/json" } });
            const veri = await cevap.json();
            if (no !== istekNo) return;

            if (!cevap.ok) return yaz(veri.hata || "Saatler alınamadı.", "text-danger");
            if (veri.length === 0) return yaz("Bu gün bu hizmet için boş saat yok, başka bir gün seçin.", "text-muted");

            const parcalar = [];
            for (const h of veri) {
                const satir = document.createElement("div");
                satir.className = "mb-2";
                const ad = document.createElement("div");
                ad.className = "small fw-semibold mb-1";
                ad.textContent = "Vet. Hek. " + h.adSoyad;
                satir.append(ad);

                for (const s of h.saatler) {
                    const dugme = document.createElement("button");
                    dugme.type = "button";
                    dugme.className = "btn btn-sm btn-outline-success me-1 mb-1";
                    dugme.textContent = s;
                    if (String(h.veterinerId) === hekim.value && s === saat.value) dugme.classList.add("active");
                    dugme.addEventListener("click", () => sec(dugme, h.veterinerId, s));
                    satir.append(dugme);
                }
                parcalar.push(satir);
            }
            kutu.replaceChildren(...parcalar);
        } catch {
            if (no === istekNo) yaz("Saatler alınamadı.", "text-danger");
        }
    }

    hizmet.addEventListener("change", () => { hekimleriSuz(); saatleriGetir(); });
    tarih.addEventListener("change", saatleriGetir);

    // Sayfa açılınca (örn. hatalı gönderimden sonra) mevcut seçimlere göre çalış.
    hekimleriSuz();
    saatleriGetir();
})();
