// Müşteri menüsü: sepet telefonda (localStorage) tutulur, onaylanınca sunucuya JSON gider.
// Sepetin her satırı bir ürün (seçenekleri ve notuyla) ya da bir menü paketidir:
// { u: ürünId, p: paketId, s: [seçenekId], n: 'not', a: adet }
(function () {
    const { kod } = window.MASA;
    const { urunler, paketler } = window.MENU;
    const anahtar = 'sofra-sepet2-' + kod;
    const AZAMI = 20;
    const kacis = (m) => String(m ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // ---------- Sepet verisi ----------

    let sepet = [];
    try { sepet = JSON.parse(localStorage.getItem(anahtar)) || []; } catch { sepet = []; }
    if (!Array.isArray(sepet)) sepet = [];

    // Menüden kalkan ürün, saati biten paket ya da silinen seçenek sepetten atılır.
    const once = sepet.length;
    sepet = sepet.filter(l => {
        if (!(l.a > 0)) return false;
        if (l.p) return !!paketler[l.p];
        const urun = urunler[l.u];
        return urun && (l.s || []).every(id => urun.secenekler.some(x => x.id === id));
    });
    const atildi = once - sepet.length;

    const satirAnahtari = (l) => (l.p ? 'p' + l.p : 'u' + l.u) + '|' + [...(l.s || [])].sort((a, b) => a - b).join(',') + '|' + (l.n || '').trim().toLocaleLowerCase('tr');

    function birimFiyat(l) {
        if (l.p) return paketler[l.p].fiyat;
        const urun = urunler[l.u];
        return urun.fiyat + (l.s || []).reduce((t, id) => t + (urun.secenekler.find(x => x.id === id)?.ek || 0), 0);
    }
    const satirAdi = (l) => l.p ? paketler[l.p].ad : urunler[l.u].ad;
    function satirDetayi(l) {
        if (l.p) return paketler[l.p].icerik;
        const urun = urunler[l.u];
        return (l.s || []).map(id => urun.secenekler.find(x => x.id === id)?.ad).filter(Boolean).join(', ');
    }

    const kaydet = () => localStorage.setItem(anahtar, JSON.stringify(sepet));
    const adetSayisi = () => sepet.reduce((t, l) => t + l.a, 0);
    const toplam = () => sepet.reduce((t, l) => t + birimFiyat(l) * l.a, 0);

    // Aynı ürün, aynı seçenek ve aynı notla eklenirse adet artar, değilse yeni satır açılır.
    function ekle(satir) {
        const k = satirAnahtari(satir);
        const var_ = sepet.find(l => satirAnahtari(l) === k);
        if (var_) var_.a = Math.min(AZAMI, var_.a + satir.a);
        else sepet.push({ ...satir, a: Math.min(AZAMI, satir.a) });
        kaydet();
        ciz();
    }

    function degistir(indeks, fark) {
        const l = sepet[indeks];
        if (!l) return;
        l.a = Math.min(AZAMI, Math.max(0, l.a + fark));
        if (l.a === 0) sepet.splice(indeks, 1);
        kaydet();
        ciz();
    }

    // Seçeneksiz ürün ve paketlerin menüdeki +/− düğmeleri, notsuz düz satırı değiştirir.
    const duzSatir = (tur, id) => sepet.findIndex(l => (tur === 'p' ? l.p === id : l.u === id && !l.p) && !(l.s || []).length && !l.n);

    // ---------- Çizim ----------

    function stepper(veri, adet, ad) {
        return `<div class="adet-kontrol">
                    <button type="button" ${veri}="-1" aria-label="${kacis(ad)} bir azalt">−</button>
                    <span>${adet}</span>
                    <button type="button" ${veri}="1" aria-label="${kacis(ad)} bir artır">+</button>
                </div>`;
    }

    function menuKontrolu(tur, id) {
        const ad = tur === 'p' ? paketler[id].ad : urunler[id].ad;
        const secenekli = tur === 'u' && urunler[id].secenekler.length > 0;
        if (secenekli) {
            const sayi = sepet.filter(l => l.u === id).reduce((t, l) => t + l.a, 0);
            return (sayi ? `<span class="sepette">Sepette ${sayi}</span>` : '') +
                `<button type="button" class="ekle-dugme" data-sec="${id}" aria-label="${kacis(ad)} seçip ekle">${sayi ? '+ Bir daha' : '+ Seç ve ekle'}</button>`;
        }
        const i = duzSatir(tur, id);
        if (i < 0) return `<button type="button" class="ekle-dugme" data-hizli-ekle="${tur}${id}" aria-label="${kacis(ad)} ekle">+ Ekle</button>`;
        return stepper(`data-satir="${i}" data-fark`, sepet[i].a, ad);
    }

    function ciz() {
        document.querySelectorAll('[data-urun]').forEach(el => {
            el.querySelector('.urun-kontrol').innerHTML = menuKontrolu('u', +el.dataset.urun);
        });
        document.querySelectorAll('[data-paket]').forEach(el => {
            el.querySelector('.urun-kontrol').innerHTML = menuKontrolu('p', +el.dataset.paket);
        });

        const sayi = adetSayisi();
        document.getElementById('sepetSayi').textContent = sayi;
        document.getElementById('sepetTutar').textContent = Sofra.tl(toplam());
        document.getElementById('sepetBar').classList.toggle('goster', sayi > 0);

        document.getElementById('sepetListe').innerHTML = sepet.map((l, i) => {
            const detay = satirDetayi(l);
            return `
            <div class="sepet-satir">
                <div class="sepet-bilgi">
                    <div class="urun-ad">${kacis(satirAdi(l))}</div>
                    ${detay ? `<div class="sepet-detay">${kacis(detay)}</div>` : ''}
                    ${l.n
                        ? `<button type="button" class="sepet-not" data-not="${i}" title="Notu değiştir">Not: ${kacis(l.n)}</button>`
                        : `<button type="button" class="sepet-not bos" data-not="${i}">+ Not ekle</button>`}
                    <div class="soluk rakam" style="font-size:.9rem">${Sofra.tl(birimFiyat(l) * l.a)}</div>
                </div>
                ${stepper(`data-satir="${i}" data-fark`, l.a, satirAdi(l))}
            </div>`;
        }).join('') || '<p class="soluk py-3 mb-0">Sepetiniz boş.</p>';
        document.getElementById('sepetToplam').textContent = Sofra.tl(toplam());
        document.getElementById('siparisVer').disabled = sayi === 0;

        if (sayi === 0 && pencere.open) pencere.close();
    }

    // ---------- Seçenek penceresi ----------

    const pencere = document.getElementById('sepetPenceresi');
    const secPencere = document.getElementById('secenekPenceresi');
    let secilenUrun = null, secAdet = 1;

    function secenekAc(id) {
        const urun = urunler[id];
        secilenUrun = id;
        secAdet = 1;
        document.getElementById('secenekBaslik').textContent = urun.ad;
        document.getElementById('secenekAciklama').textContent = urun.aciklama || '';
        document.getElementById('kalemNotu').value = '';

        // Grubu olanlar tek seçimlik (radyo), grubu olmayanlar isteğe bağlı ekleme (onay kutusu).
        const gruplar = {};
        const ekstralar = [];
        urun.secenekler.forEach(x => x.grup ? (gruplar[x.grup] ??= []).push(x) : ekstralar.push(x));
        const ekMetni = (x) => x.ek > 0 ? `<small>+${Sofra.tl(x.ek)}</small>` : '';

        let html = Object.entries(gruplar).map(([grup, liste], gi) => `
            <fieldset class="secim-grubu">
                <legend>${kacis(grup)} <span class="soluk fw-normal">· birini seçin</span></legend>
                <div class="secim-izgara">
                ${liste.map((x, i) => `
                    <input type="radio" name="g${gi}" id="sx${x.id}" value="${x.id}" ${i === 0 ? 'checked' : ''} />
                    <label for="sx${x.id}">${kacis(x.ad)}${ekMetni(x)}</label>`).join('')}
                </div>
            </fieldset>`).join('');
        if (ekstralar.length) html += `
            <fieldset class="secim-grubu">
                <legend>İsteğe göre <span class="soluk fw-normal">· istediğiniz kadar</span></legend>
                <div class="secim-izgara">
                ${ekstralar.map(x => `
                    <input type="checkbox" id="sx${x.id}" value="${x.id}" />
                    <label for="sx${x.id}">${kacis(x.ad)}${ekMetni(x)}</label>`).join('')}
                </div>
            </fieldset>`;
        document.getElementById('secenekGruplari').innerHTML = html;
        secGuncelle();
        secPencere.showModal();
    }

    const seciliIdler = () => [...secPencere.querySelectorAll('#secenekGruplari input:checked')].map(i => +i.value);

    function secGuncelle() {
        document.getElementById('secenekAdet').textContent = secAdet;
        const tutar = birimFiyat({ u: secilenUrun, s: seciliIdler() }) * secAdet;
        document.getElementById('secenekEkle').textContent = 'Sepete ekle · ' + Sofra.tl(tutar);
    }

    secPencere.addEventListener('change', secGuncelle);
    secPencere.addEventListener('click', (e) => {
        if (e.target === secPencere) secPencere.close();
        const fark = e.target.closest('[data-secenek-adet]');
        if (fark) { secAdet = Math.min(AZAMI, Math.max(1, secAdet + +fark.dataset.secenekAdet)); secGuncelle(); }
    });
    document.getElementById('secenekFormu').addEventListener('submit', (e) => {
        e.preventDefault();
        ekle({ u: secilenUrun, s: seciliIdler(), n: document.getElementById('kalemNotu').value.trim().slice(0, 120), a: secAdet });
        secPencere.close();
        Sofra.toast(urunler[secilenUrun].ad + ' sepete eklendi.');
    });

    // Sepetteki bir satırın notu: "soğansız", "az pişmiş" gibi. Not değişince aynı satır varsa birleşir.
    function notDuzenle(i) {
        const l = sepet[i];
        const yeni = prompt(`${satirAdi(l)} için mutfağa not (örn. soğansız):`, l.n || '');
        if (yeni === null) return;
        sepet.splice(i, 1);
        ekle({ ...l, n: yeni.trim().slice(0, 120) });
    }

    // ---------- Olaylar ----------

    document.addEventListener('click', (e) => {
        const t = e.target;
        const fark = t.closest('[data-fark]');
        if (fark) return degistir(+fark.dataset.satir, +fark.dataset.fark);
        const hizli = t.closest('[data-hizli-ekle]');
        if (hizli) {
            const v = hizli.dataset.hizliEkle;
            return ekle(v[0] === 'p' ? { p: +v.slice(1), s: [], n: '', a: 1 } : { u: +v.slice(1), s: [], n: '', a: 1 });
        }
        const sec = t.closest('[data-sec]');
        if (sec) return secenekAc(+sec.dataset.sec);
        const not = t.closest('[data-not]');
        if (not) return notDuzenle(+not.dataset.not);
        if (t.closest('[data-kapat]')) t.closest('dialog')?.close();
    });
    // Pencerenin dışına dokununca kapansın
    pencere.addEventListener('click', (e) => { if (e.target === pencere) pencere.close(); });
    document.getElementById('sepetAc').addEventListener('click', () => pencere.showModal());

    // Siparişi gönder
    document.getElementById('siparisVer').addEventListener('click', async (e) => {
        const dugme = e.currentTarget;
        dugme.disabled = true;
        dugme.textContent = 'Gönderiliyor…';
        try {
            const yanit = await fetch('/Masa/SiparisVer', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': Sofra.token() },
                body: JSON.stringify({
                    kod,
                    not: document.getElementById('siparisNotu').value,
                    kalemler: sepet.map(l => ({ urunId: l.u || null, kampanyaId: l.p || null, adet: l.a, secenekler: l.s || [], not: l.n || null }))
                })
            });
            if (yanit.status === 400 && !yanit.headers.get('content-type')?.includes('json') && sayfaEskidi()) return;
            const veri = await yanit.json().catch(() => ({}));
            if (!yanit.ok) throw new Error(veri.hata || 'Sipariş gönderilemedi.');

            sepet = [];
            kaydet();
            document.getElementById('siparisNotu').value = '';
            pencere.close();
            ciz();
            Sofra.toast('Siparişiniz mutfağa iletildi.');
            await Sofra.yenile('siparis');
            window.scrollTo({ top: 0, behavior: 'smooth' });
        } catch (hata) {
            Sofra.toast(hata.message);
        } finally {
            dugme.textContent = 'Siparişi onayla';
            dugme.disabled = adetSayisi() === 0;
        }
    });

    // Güvenlik anahtarı geçersiz kaldıysa (ör. aynı tarayıcıda başka hesapla giriş yapıldı)
    // müşteriye hata göstermek yerine sayfayı yenileriz. Sepet localStorage'da durduğu için kaybolmaz.
    function sayfaEskidi() {
        Sofra.toast('Sayfa yenileniyor, lütfen tekrar deneyin.');
        setTimeout(() => location.reload(), 900);
        return true;
    }

    // Garson çağır / hesabı iste
    document.querySelectorAll('[data-cagri]').forEach(d => d.addEventListener('click', async () => {
        d.disabled = true;
        try {
            const govde = new URLSearchParams({ kod, tur: d.dataset.cagri, __RequestVerificationToken: Sofra.token() });
            const yanit = await fetch('/Masa/Cagir', { method: 'POST', body: govde });
            if (yanit.status === 400 && sayfaEskidi()) return;
            const veri = await yanit.json();
            Sofra.toast(veri.mesaj);
            Sofra.yenile('cagri');
        } catch {
            Sofra.toast('İstek gönderilemedi, tekrar deneyin.');
        } finally {
            setTimeout(() => d.disabled = false, 4000);
        }
    }));

    // Garson masayı taşıdıysa sayfa yenilenir, sunucu telefonu yeni masaya yönlendirir.
    document.addEventListener('sofra:yenilendi', (e) => {
        if (e.detail === 'masa-tasindi') location.reload();
    });

    // Kategori şeridinde görünen bölümü işaretle
    const linkler = [...document.querySelectorAll('.kategori-seridi a')];
    const gozlemci = new IntersectionObserver((kayitlar) => {
        kayitlar.forEach(k => {
            if (!k.isIntersecting) return;
            linkler.forEach(l => l.classList.toggle('aktif', l.getAttribute('href') === '#' + k.target.id));
            const aktif = linkler.find(l => l.classList.contains('aktif'));
            aktif?.scrollIntoView({ block: 'nearest', inline: 'center', behavior: 'smooth' });
        });
    }, { rootMargin: '-120px 0px -65% 0px' });
    document.querySelectorAll('.menu-bolum').forEach(b => gozlemci.observe(b));

    ciz();
    if (atildi) Sofra.toast('Menüde artık olmayan ürünler sepetten çıkarıldı.');
    Sofra.yenile('ilk');
})();
